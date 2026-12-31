using CityWatch.Data;
using CityWatch.Data.Helpers;
using CityWatch.Data.Models;
using CityWatch.Data.Providers;
using CityWatch.Web.API;
using CityWatch.Web.Helpers;
using CityWatch.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CityWatch.Web.Tests
{
    /// <summary>P1#377: the daily "Sound files played" email.</summary>
    [TestClass]
    public class FilePlayedSummaryTests
    {
        private static readonly DateTime Day = new(2026, 12, 4);

        /* The SQL is checked read-only against the dev database: CityWatchDbContext needs a real
           relational provider, and 4 Dec 2026 holds every case that matters - repeat plays, videos,
           and one patrol car play (4679458) with its copy in the visited site's book (4679459).
           Run with: dotnet test CityWatch.Web.Tests --filter "TestCategory=FilePlayedIntegration" */
        private static List<FilePlayedRecord> Read(bool includeVideos)
        {
            var connection = Environment.GetEnvironmentVariable("CITYWATCH_TEST_CONNECTION")
                ?? @"Server=.\SQLSERVER2025;Database=prod-citywatch;Integrated Security=True;TrustServerCertificate=True";

            using var context = new CityWatchDbContext(
                new DbContextOptionsBuilder<CityWatchDbContext>().UseSqlServer(connection).Options, null);
            return new FilePlayedDataProvider(context).GetFilesPlayed(Day, includeVideos);
        }

        [TestMethod, TestCategory("FilePlayedIntegration")]
        public void Reads_the_days_plays_counting_a_patrol_car_play_once_at_the_visited_site()
        {
            // 42 logbook entries, less the patrol car copy.
            var plays = Read(includeVideos: true);

            Assert.AreEqual(41, plays.Count);
            Assert.IsFalse(plays.Any(x => x.GuardLogId == 4679459));

            var carPlay = plays.Single(x => x.GuardLogId == 4679458);
            Assert.AreEqual(987, carPlay.ClientSiteId);
            Assert.AreEqual("Martha - 4 Knot Reminder", carPlay.FileName);
            Assert.IsTrue(plays.All(x => !string.IsNullOrWhiteSpace(x.GuardName)));
        }

        [TestMethod, TestCategory("FilePlayedIntegration")]
        public void Videos_are_left_out_unless_asked_for()
        {
            var plays = Read(includeVideos: false);

            Assert.AreEqual(35, plays.Count);
            Assert.IsFalse(plays.Any(x => x.FileName.StartsWith("Strobe")));
        }

        private static FilePlayedRecord Play(int site, string file) =>
            new() { ClientSiteId = site, ClientSiteName = "Site " + site, FileName = file, GuardName = "Guard" };

        [TestMethod]
        public void No_plays_says_zero()
        {
            var none = new List<FilePlayedRecord>();

            StringAssert.Contains(FilePlayedSummaryEmailBuilder.BuildSubject(Day, none), "0 plays");
            StringAssert.Contains(FilePlayedSummaryEmailBuilder.BuildBody(Day, none), "0 plays");
        }

        [TestMethod]
        public void Email_names_every_site_with_its_repeat_count_and_encodes_text()
        {
            var plays = new List<FilePlayedRecord> { Play(1, "Siren"), Play(1, "Siren"), Play(1, "siren"), Play(2, "Siren"), Play(3, "<b>Horn & Co") };

            StringAssert.Contains(FilePlayedSummaryEmailBuilder.BuildSubject(Day, plays), "5 plays at 3 sites");

            var body = FilePlayedSummaryEmailBuilder.BuildBody(Day, plays);
            foreach (var site in new[] { "Site 1", "Site 2", "Site 3" })
                StringAssert.Contains(body, site);
            StringAssert.Contains(body, ">3</td>");
            StringAssert.Contains(body, "&lt;b&gt;Horn &amp; Co");
            Assert.IsFalse(body.Contains("<b>Horn"));
        }

        [TestMethod]
        public void Sites_and_files_are_in_A_to_Z_order_whatever_their_counts()
        {
            // The busiest site and file are last alphabetically, so a count order would put them first.
            var plays = new List<FilePlayedRecord> { Play(3, "Siren"), Play(3, "Siren"), Play(3, "Siren"), Play(1, "alarm"), Play(2, "Horn") };
            plays[3].ClientSiteName = "beach";
            plays[4].ClientSiteName = "Airport";

            var body = FilePlayedSummaryEmailBuilder.BuildBody(Day, plays);

            AssertInOrder(body, "Airport", "beach", "Site 3");
            AssertInOrder(body, ">alarm</th>", ">Horn</th>", ">Siren</th>");
        }

        private static void AssertInOrder(string text, params string[] values)
        {
            var positions = values.Select(v => text.IndexOf(v, StringComparison.Ordinal)).ToList();
            Assert.IsTrue(positions.All(x => x >= 0), "missing: " + string.Join(", ", values));
            CollectionAssert.AreEqual(positions.OrderBy(x => x).ToList(), positions, string.Join(", ", values));
        }

        private static FilePlayedSummaryService Service(List<FilePlayedRecord> plays, Mock<IAlertEmailServices> email, Mock<IClientDataProvider> client)
        {
            var provider = new Mock<IFilePlayedDataProvider>();
            provider.Setup(x => x.GetFilesPlayed(It.IsAny<DateTime>(), It.IsAny<bool>())).Returns(plays);
            return new FilePlayedSummaryService(provider.Object, client.Object, email.Object,
                Options.Create(new EmailOptions()), NullLogger<FilePlayedSummaryService>.Instance);
        }

        [TestMethod]
        public async Task Several_sites_send_one_email_and_no_plays_still_sends()
        {
            foreach (var plays in new[] { new List<FilePlayedRecord> { Play(1, "A"), Play(2, "A"), Play(3, "B") }, new List<FilePlayedRecord>() })
            {
                var email = new Mock<IAlertEmailServices>();
                email.Setup(x => x.SendFilePlayedSummaryMail(It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(true);

                var result = await Service(plays, email, new Mock<IClientDataProvider>()).SendAsync(Day);

                Assert.AreEqual(plays.Count, result.Plays);
                email.Verify(x => x.SendFilePlayedSummaryMail(It.IsAny<string>(), It.IsAny<string>()), Times.Once);
            }
        }

        [TestMethod]
        public async Task Failure_is_recorded_and_returned_as_500()
        {
            var email = new Mock<IAlertEmailServices>();
            email.Setup(x => x.SendFilePlayedSummaryMail(It.IsAny<string>(), It.IsAny<string>())).ThrowsAsync(new InvalidOperationException("mail down"));
            var client = new Mock<IClientDataProvider>();

            var response = await new FilePlayedSummaryController(Service(new(), email, client)).Send("2026-12-04");

            Assert.AreEqual(500, ((ObjectResult)response).StatusCode);
            client.Verify(x => x.SaveSchedulerTaskError(It.Is<SchedulerTaskError>(e => e.ErrorMessage == "mail down" && e.PeriodStartDate == Day)), Times.Once);
        }

        [DataTestMethod]
        [DataRow("04-12-2026")]
        [DataRow("2999-01-01")]
        public async Task Bad_or_unfinished_date_is_refused(string date)
        {
            var email = new Mock<IAlertEmailServices>();

            var response = await new FilePlayedSummaryController(Service(new(), email, new Mock<IClientDataProvider>())).Send(date);

            Assert.IsInstanceOfType(response, typeof(BadRequestObjectResult));
            email.VerifyNoOtherCalls();
        }
    }
}
