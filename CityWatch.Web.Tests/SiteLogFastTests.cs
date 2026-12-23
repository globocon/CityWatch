using CityWatch.Common.Models;
using CityWatch.Common.Services;
using CityWatch.Data;
using CityWatch.Data.Enums;
using CityWatch.Data.Models;
using CityWatch.Data.Providers;
using CityWatch.Data.Services;
using CityWatch.Web.Helpers;
using CityWatch.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using EmailOptions = CityWatch.Data.Helpers.EmailOptions;

namespace CityWatch.Web.Tests
{
    /// <summary>
    /// api/SiteLogFast must do exactly what api/SiteLogNew does. Both services are run over the same log
    /// books with everything external mocked, and every step they take is compared: reports requested,
    /// Dropbox paths, log books marked, history rows.
    /// </summary>
    [TestClass]
    public class SiteLogFastServiceTests
    {
        private string _webRoot;

        [TestInitialize]
        public void Setup()
        {
            _webRoot = Path.Combine(Path.GetTempPath(), "cw-fast-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(_webRoot, "Pdf", "Output"));
        }

        [TestCleanup]
        public void Cleanup() => Directory.Delete(_webRoot, recursive: true);

        [DataTestMethod]
        [DataRow(false, true)]
        [DataRow(true, true)]
        [DataRow(false, false)]
        [DataRow(true, false)]
        public void SameStepsAsTheOriginal(bool secondRun, bool dropboxSucceeds)
        {
            var original = Run(fast: false, secondRun, dropboxSucceeds);
            var fast = Run(fast: true, secondRun, dropboxSucceeds);

            Assert.IsTrue(original.Count(s => s.StartsWith("dropbox")) > 10, "The scenario must exercise the uploads.");
            CollectionAssert.AreEqual(original, fast, FirstDifference(original, fast));
        }

        private static string FirstDifference(List<string> a, List<string> b)
        {
            var i = a.Zip(b).TakeWhile(p => p.First == p.Second).Count();
            return $"Step {i}: original '{a.ElementAtOrDefault(i)}', fast '{b.ElementAtOrDefault(i)}'";
        }

        // Every switch in several combinations, one site whose reports fail, one with no report produced.
        private static List<ClientSiteLogBook> LogBooks()
        {
            var books = new List<ClientSiteLogBook>();
            for (var i = 1; i <= 8; i++)
            {
                var site = new ClientSite
                {
                    Id = i,
                    Name = $"Site {i}",
                    IsActive = true,
                    GuardLogEmailTo = string.Empty, // no SMTP
                    UploadGuardLog = i != 2,
                    UploadKVLog = i != 3,
                    UploadSWLog = i % 2 == 0,
                    UploadFusionLog = i % 3 != 0,
                    DisablePcarDailyLog = i == 4,
                    UploadPcarGuardLog = i >= 5,
                    UploadPcarSWLog = i == 6,
                    UploadPcarFusionLog = i >= 6
                };
                foreach (var type in new[] { LogBookType.DailyGuardLog, LogBookType.VehicleAndKeyLog })
                    books.Add(new ClientSiteLogBook { Id = i * 10 + (int)type, ClientSiteId = i, ClientSite = site, Type = type, Date = DateTime.Today.AddDays(-1) });
            }
            return books;
        }

        private List<string> Run(bool fast, bool secondRun, bool dropboxSucceeds)
        {
            var steps = new List<string>();

            string Produce(string kind, int id, PcarEntryFilter filter)
            {
                steps.Add($"report {kind} {id} {filter}");
                if (id / 10 == 7) throw new InvalidOperationException("report failed");
                if (id / 10 == 8) return string.Empty;
                var name = $"{kind}-{id}-{filter}.pdf";
                File.WriteAllText(Path.Combine(_webRoot, "Pdf", "Output", name), "pdf");
                return name;
            }

            var provider = new Mock<IClientDataProvider>();
            provider.Setup(z => z.GetClientSiteLogBooksForDailyLogBookGeneration(It.IsAny<DateTime>()))
                .Callback<DateTime>(d => steps.Add($"log books of {d:yyyyMMdd}")).Returns(LogBooks);
            provider.Setup(z => z.GetClientSiteKpiSetting(It.IsAny<int>()))
                .Returns<int>(id => new ClientSiteKpiSetting { ClientSiteId = id, DropboxImagesDir = $"/C4i/Site {id}", DropboxScheduleisActive = id != 5 });
            provider.Setup(z => z.SaveSiteLogUploadHistory(It.IsAny<SiteLogUploadHistory>()))
                .Callback<SiteLogUploadHistory>(h => steps.Add($"history {h.LogDeatils.Replace(" (Fast)", string.Empty)}"));
            provider.Setup(z => z.MarkClientSiteLogBookAsUploaded(It.IsAny<int>(), It.IsAny<string>()))
                .Callback<int, string>((id, file) => steps.Add($"marked {id} {file}"));

            var dropbox = new Mock<IDropboxService>();
            dropbox.Setup(z => z.Upload(It.IsAny<DropboxSettings>(), It.IsAny<string>(), It.IsAny<string>()))
                .Callback<DropboxSettings, string, string>((_, file, path) => steps.Add($"dropbox {file} -> {path}"))
                .ReturnsAsync(dropboxSucceeds);

            var environment = new Mock<IWebHostEnvironment>();
            environment.SetupGet(z => z.WebRootPath).Returns(_webRoot);
            var email = Options.Create(new EmailOptions { FromAddress = "noreply@test|CityWatch" });
            var configuration = new ConfigurationBuilder().Build();

            if (fast)
            {
                var guard = new Mock<IGuardLogReportFastGenerator>();
                guard.Setup(z => z.GeneratePdfReport(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<PcarEntryFilter>())).Returns<int, string, PcarEntryFilter>((id, _, f) => Produce("guard", id, f));
                guard.Setup(z => z.GeneratePdfReportSmartWand(It.IsAny<int>(), It.IsAny<PcarEntryFilter>())).Returns<int, PcarEntryFilter>((id, f) => Produce("wand", id, f));
                guard.Setup(z => z.GeneratePdfReportFusion(It.IsAny<int>(), It.IsAny<PcarEntryFilter>())).Returns<int, PcarEntryFilter>((id, f) => Produce("fusion", id, f));
                var vehicle = new Mock<IKeyVehicleLogReportFastGenerator>();
                vehicle.Setup(z => z.GeneratePdfReport(It.IsAny<int>(), It.IsAny<KvlStatusFilter>())).Returns<int, KvlStatusFilter>((id, f) => Produce($"kvl {f}", id, PcarEntryFilter.All));

                using var services = new ServiceCollection().AddScoped(_ => provider.Object).BuildServiceProvider();
                var service = new SiteLogUploadFastService(provider.Object, guard.Object, vehicle.Object, dropbox.Object, email, environment.Object,
                    Mock.Of<ILogger<SiteLogUploadFastService>>(), Options.Create(new Settings()), configuration, services.GetRequiredService<IServiceScopeFactory>());
                if (secondRun) service.ProcessDailyGuardLogsSecondRun(); else service.ProcessDailyGuardLogs();
            }
            else
            {
                var guard = new Mock<IGuardLogReportGenerator>();
                guard.Setup(z => z.GeneratePdfReport(It.IsAny<int>(), It.IsAny<string>())).Returns<int, string>((id, _) => Produce("guard", id, PcarEntryFilter.All));
                guard.Setup(z => z.GeneratePdfReportSmartWand(It.IsAny<int>())).Returns<int>(id => Produce("wand", id, PcarEntryFilter.All));
                guard.Setup(z => z.GeneratePdfReportFusion(It.IsAny<int>())).Returns<int>(id => Produce("fusion", id, PcarEntryFilter.All));
                guard.Setup(z => z.GeneratePdfReport(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<PcarEntryFilter>())).Returns<int, string, PcarEntryFilter>((id, _, f) => Produce("guard", id, f));
                guard.Setup(z => z.GeneratePdfReportSmartWand(It.IsAny<int>(), It.IsAny<PcarEntryFilter>())).Returns<int, PcarEntryFilter>((id, f) => Produce("wand", id, f));
                guard.Setup(z => z.GeneratePdfReportFusion(It.IsAny<int>(), It.IsAny<PcarEntryFilter>())).Returns<int, PcarEntryFilter>((id, f) => Produce("fusion", id, f));
                var vehicle = new Mock<IKeyVehicleLogReportGenerator>();
                vehicle.Setup(z => z.GeneratePdfReport(It.IsAny<int>(), It.IsAny<KvlStatusFilter>())).Returns<int, KvlStatusFilter>((id, f) => Produce($"kvl {f}", id, PcarEntryFilter.All));

                var service = new SiteLogUploadService(provider.Object, guard.Object, vehicle.Object, dropbox.Object, email, environment.Object,
                    Mock.Of<ILogger<SiteLogUploadService>>(), Options.Create(new Settings()), configuration);
                if (secondRun) service.ProcessDailyGuardLogsSecondRunNew(); else service.ProcessDailyGuardLogsNew();
            }

            return steps;
        }
    }

    /// <summary>
    /// The Fast PDF generators against the originals, on the real database: page count, text, links and
    /// images of every page must be the same. Reads only. Files go to a temporary web root.
    ///
    /// The originals run on one DbContext, as in the scheduler. Each Fast report gets a new one, so it
    /// cannot lean on rows another report happened to load.
    ///
    /// Run with: dotnet test CityWatch.Web.Tests --filter "TestCategory=SiteLogFastIntegration"
    /// Override the database with CITYWATCH_TEST_CONNECTION.
    /// </summary>
    [TestClass]
    [TestCategory("SiteLogFastIntegration")]
    public class SiteLogFastReportTests
    {
        private const string DefaultConnection =
            "Server=.\\SQLSERVER2025;Database=prod-citywatch;Integrated Security=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

        private static ServiceProvider _services;
        private static string _webRoot;
        private static DateTime _day;

        public TestContext TestContext { get; set; }

        [ClassInitialize]
        public static void Init(TestContext context)
        {
            var connectionString = Environment.GetEnvironmentVariable("CITYWATCH_TEST_CONNECTION") ?? DefaultConnection;
            var webProjectDir = Path.Combine(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..")), "CityWatch.Web");
            Environment.CurrentDirectory = webProjectDir; // the guard log report loads wwwroot/images by relative path

            _webRoot = Path.Combine(Path.GetTempPath(), "cw-fast-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(_webRoot, "Pdf", "Output"));
            foreach (var folder in new[] { "images", "SubdomainLogo", "SiteImage" })
            {
                var source = Path.Combine(webProjectDir, "wwwroot", folder);
                Directory.CreateDirectory(Path.Combine(_webRoot, folder));
                if (Directory.Exists(source))
                    foreach (var file in Directory.GetFiles(source))
                        File.Copy(file, Path.Combine(_webRoot, folder, Path.GetFileName(file)));
            }

            var configuration = new ConfigurationBuilder().SetBasePath(webProjectDir).AddJsonFile("appsettings.json").Build();
            var environment = new Mock<IWebHostEnvironment>();
            environment.SetupGet(z => z.WebRootPath).Returns(_webRoot);

            var services = new ServiceCollection();
            services.AddSingleton<IConfiguration>(configuration);
            services.AddLogging();
            services.AddSignalR();
            services.AddSingleton(environment.Object);
            services.Configure<Settings>(configuration.GetSection(Settings.Name));
            services.AddDbContext<CityWatchDbContext>(o => o.UseSqlServer(connectionString, s => s.CommandTimeout(120)));
            services.AddScoped<IClientDataProvider, ClientDataProvider>();
            services.AddScoped<IConfigDataProvider, ConfigDataProvider>();
            services.AddScoped<IClientSiteWandDataProvider, ClientSiteWandDataProvider>();
            services.AddScoped<GuardLogDataProvider>();
            services.AddScoped(sp => FixedInputs.Wrap(sp.GetRequiredService<GuardLogDataProvider>(), Path.Combine(_webRoot, "downloaded")));
            services.AddScoped<IGuardDataProvider, GuardDataProvider>();
            services.AddScoped<IGuardLoginDetailService, GuardLoginDetailService>();
            services.AddScoped<ILogbookDataService, LogbookDataService>();
            services.AddScoped<IUserDataProvider, UserDataProvider>();
            services.AddScoped<IGuardSettingsDataProvider, GuardSettingsDataProvider>();
            services.AddScoped<IAppConfigurationProvider, AppConfigurationProvider>();
            services.AddScoped<IIrDataProvider, IrDataProvider>();
            services.AddSingleton(new Mock<IDropboxService>(MockBehavior.Strict).Object);
            services.AddSingleton(new Mock<IGuardDocumentStorage>(MockBehavior.Strict).Object);
            services.AddScoped<IViewDataService, ViewDataService>();
            services.AddScoped<IAuditLogViewDataService, AuditLogViewDataService>();
            services.AddScoped<IGuardLogReportGenerator, GuardLogReportGenerator>();
            services.AddScoped<IKeyVehicleLogReportGenerator, KeyVehicleLogReportGenerator>();
            services.AddScoped<IGuardLogReportFastGenerator, GuardLogReportFastGenerator>();
            services.AddScoped<IKeyVehicleLogReportFastGenerator, KeyVehicleLogReportFastGenerator>();
            _services = services.BuildServiceProvider();

            // The latest day with a full set of log books.
            using var scope = _services.CreateScope();
            _day = scope.ServiceProvider.GetRequiredService<CityWatchDbContext>().ClientSiteLogBooks
                .Where(z => z.Type == LogBookType.DailyGuardLog)
                .GroupBy(z => z.Date).Where(g => g.Count() > 50)
                .OrderByDescending(g => g.Key).Select(g => g.Key).First();
        }

        [ClassCleanup]
        public static void Cleanup()
        {
            _services?.Dispose();
            Directory.Delete(_webRoot, recursive: true);
        }

        [TestMethod]
        public void GuardLog_WithMostImages() => Compare(BusiestGuardLogs(LogsWithImages), GuardLog);

        [TestMethod]
        public void GuardLog_WithMostEntries() => Compare(BusiestGuardLogs(AllLogs), GuardLog);

        [TestMethod]
        public void Fusion_WithMostImages() => Compare(BusiestGuardLogs(LogsWithImages), Fusion);

        [TestMethod]
        public void Fusion_WithMostEntries() => Compare(BusiestGuardLogs(AllLogs), Fusion);

        [TestMethod]
        public void SmartWand_WithMostEntries() => Compare(BusiestGuardLogs(AllLogs), SmartWand);

        [TestMethod]
        public void KeyVehicleLog_WithMostEntries() => Compare(Query(c => c.KeyVehicleLogs
                .Where(z => z.ClientSiteLogBook.Date == _day && z.ClientSiteLogBook.ClientSite.IsActive == true)
                .GroupBy(z => z.ClientSiteLogBookId)
                .OrderByDescending(g => g.Count()).Select(g => g.Key).Take(8)),
            (sp, id, _, fast) => fast
                ? sp.GetRequiredService<IKeyVehicleLogReportFastGenerator>().GeneratePdfReport(id)
                : sp.GetRequiredService<IKeyVehicleLogReportGenerator>().GeneratePdfReport(id),
            PcarEntryFilter.All);

        /* ---------------- helpers ---------------- */

        private delegate string Report(IServiceProvider services, int logBookId, PcarEntryFilter filter, bool fast);

        private static string GuardLog(IServiceProvider sp, int id, PcarEntryFilter filter, bool fast) => fast
            ? sp.GetRequiredService<IGuardLogReportFastGenerator>().GeneratePdfReport(id, null, filter)
            : sp.GetRequiredService<IGuardLogReportGenerator>().GeneratePdfReport(id, null, filter);

        private static string Fusion(IServiceProvider sp, int id, PcarEntryFilter filter, bool fast) => fast
            ? sp.GetRequiredService<IGuardLogReportFastGenerator>().GeneratePdfReportFusion(id, filter)
            : sp.GetRequiredService<IGuardLogReportGenerator>().GeneratePdfReportFusion(id, filter);

        private static string SmartWand(IServiceProvider sp, int id, PcarEntryFilter filter, bool fast) => fast
            ? sp.GetRequiredService<IGuardLogReportFastGenerator>().GeneratePdfReportSmartWand(id, filter)
            : sp.GetRequiredService<IGuardLogReportGenerator>().GeneratePdfReportSmartWand(id, filter);

        private static IQueryable<GuardLog> AllLogs(CityWatchDbContext c) => c.GuardLogs;

        private static IQueryable<GuardLog> LogsWithImages(CityWatchDbContext c) =>
            c.GuardLogs.Where(z => c.GuardLogsDocumentImages.Any(i => i.GuardLogId == z.Id));

        private static List<int> BusiestGuardLogs(Func<CityWatchDbContext, IQueryable<GuardLog>> logs) => Query(c => logs(c)
            .Where(z => z.ClientSiteLogBook.Date == _day && z.ClientSiteLogBook.Type == LogBookType.DailyGuardLog && z.ClientSiteLogBook.ClientSite.IsActive == true)
            .GroupBy(z => z.ClientSiteLogBookId)
            .OrderByDescending(g => g.Count()).Select(g => g.Key).Take(8));

        private static List<int> Query(Func<CityWatchDbContext, IQueryable<int>> query)
        {
            using var scope = _services.CreateScope();
            return query(scope.ServiceProvider.GetRequiredService<CityWatchDbContext>()).ToList();
        }

        private void Compare(List<int> logBookIds, Report report) =>
            Compare(logBookIds, report, PcarEntryFilter.All, PcarEntryFilter.ExcludePcar, PcarEntryFilter.OnlyPcar);

        private void Compare(List<int> logBookIds, Report report, params PcarEntryFilter[] filters)
        {
            Assert.IsTrue(logBookIds.Any(), $"No log books on {_day:d}.");

            using var originalScope = _services.CreateScope();
            var (original, fast) = (new Stopwatch(), new Stopwatch());
            var (produced, pages, images, links) = (0, 0, 0, 0);

            for (var i = 0; i < logBookIds.Count; i++)
            {
                var id = logBookIds[i];
                var filter = filters[i % filters.Length];

                original.Start();
                var expectedName = report(originalScope.ServiceProvider, id, filter, false);
                original.Stop();
                var expected = Read(expectedName);

                using var fastScope = _services.CreateScope();
                fast.Start();
                var actualName = report(fastScope.ServiceProvider, id, filter, true);
                fast.Stop();
                var actual = Read(actualName);

                Assert.AreEqual(expectedName, actualName, $"File name, log book {id} {filter}");
                Assert.AreEqual(expected.Count, actual.Count, $"Pages, log book {id} {filter}");
                for (var page = 0; page < expected.Count; page++)
                {
                    var where = $"Page {page + 1}, log book {id} {filter}";
                    Assert.AreEqual(expected[page].Text, actual[page].Text, "Text. " + where);
                    Assert.AreEqual(expected[page].Links, actual[page].Links, "Links. " + where);
                    Assert.AreEqual(expected[page].ImageHashes, actual[page].ImageHashes, "Images. " + where);
                    Assert.AreEqual(expected[page], actual[page], where);
                }

                produced += expected.Count > 0 ? 1 : 0;
                pages += expected.Count;
                images += expected.Sum(p => p.Images);
                links += expected.Sum(p => p.LinkCount);
            }

            TestContext.WriteLine($"{_day:d}: {logBookIds.Count} compared, {produced} PDFs, {pages} pages, {images} images, {links} links. Original {original.Elapsed.TotalSeconds:F1}s, fast {fast.Elapsed.TotalSeconds:F1}s. Images not downloadable: {FixedInputs.Missing}.");
            Assert.IsTrue(produced > 0, "Nothing was produced to compare.");
        }

        private sealed record Page(string Text, int Images, int LinkCount, string Links, string ImageHashes);

        private static List<Page> Read(string fileName)
        {
            var pages = new List<Page>();
            if (string.IsNullOrEmpty(fileName))
                return pages;

            var path = Path.Combine(_webRoot, "Pdf", "Output", fileName);
            using (var document = new iText.Kernel.Pdf.PdfDocument(new iText.Kernel.Pdf.PdfReader(path)))
            {
                for (var i = 1; i <= document.GetNumberOfPages(); i++)
                {
                    var page = document.GetPage(i);
                    var text = iText.Kernel.Pdf.Canvas.Parser.PdfTextExtractor.GetTextFromPage(page);
                    var links = page.GetAnnotations().Select(a => $"{a.GetRectangle()} {a.GetPdfObject().GetAsDictionary(iText.Kernel.Pdf.PdfName.A)?.Get(iText.Kernel.Pdf.PdfName.URI)}").ToList();
                    var xObjects = page.GetResources().GetResource(iText.Kernel.Pdf.PdfName.XObject);
                    var images = xObjects == null ? new List<string>() : xObjects.KeySet()
                        .Select(k => xObjects.GetAsStream(k))
                        .Where(s => iText.Kernel.Pdf.PdfName.Image.Equals(s.GetAsName(iText.Kernel.Pdf.PdfName.Subtype)))
                        .Select(s => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(s.GetBytes(false)))).ToList();
                    pages.Add(new Page(text, images.Count, links.Count, string.Join("\n", links), string.Join("\n", images)));
                }
            }
            File.Delete(path);
            return pages;
        }

        /// <summary>
        /// Gives both generators the same input, so any difference is the generator's own. Two inputs can
        /// change from one read to the next whichever generator runs: the fusion rows are sorted by time only,
        /// so rows with the same time come back in any order, and images are downloaded from storage that at
        /// times answers 503. Fusion rows are read once and handed out as copies; images are downloaded once,
        /// with retries, and then read from disk.
        /// </summary>
        public class FixedInputs : DispatchProxy
        {
            private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
            private static readonly ConcurrentDictionary<string, List<ClientSiteRadioChecksActivityStatus_History>> FusionLogs = new();
            private static readonly ConcurrentDictionary<string, Lazy<string>> Images = new();
            private static readonly MethodInfo Clone = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

            private static int _missing;
            private IGuardLogDataProvider _inner;
            private string _folder;

            public static int Missing => _missing;

            public static IGuardLogDataProvider Wrap(IGuardLogDataProvider inner, string folder)
            {
                var proxy = Create<IGuardLogDataProvider, FixedInputs>();
                ((FixedInputs)(object)proxy)._inner = inner;
                ((FixedInputs)(object)proxy)._folder = folder;
                return proxy;
            }

            protected override object Invoke(MethodInfo method, object[] args)
            {
                if (method.Name == nameof(IGuardLogDataProvider.GetGuardFusionLogs))
                {
                    var key = string.Join("|", args.Select(a => a is int[] ids ? "[" + string.Join(",", ids) + "]" : a?.ToString()));
                    return FusionLogs.GetOrAdd(key, _ => (List<ClientSiteRadioChecksActivityStatus_History>)Call(method, args))
                        .Select(Copy).ToList();
                }

                var result = Call(method, args);
                if (method.Name != nameof(IGuardLogDataProvider.GetGuardLogDocumentImaes))
                    return result;

                var images = ((List<GuardLogsDocumentImages>)result).Select(Copy).ToList();
                Parallel.ForEach(images.Where(z => z.ImagePath?.StartsWith("http") == true && (z.IsRearfile == true || z.IsTwentyfivePercentfile == true)),
                    new ParallelOptions { MaxDegreeOfParallelism = 6 },
                    z => z.ImagePath = Images.GetOrAdd(z.ImagePath, url => new Lazy<string>(() => Download(url))).Value);
                return images;
            }

            private object Call(MethodInfo method, object[] args)
            {
                try { return method.Invoke(_inner, args); }
                catch (TargetInvocationException ex) { throw ex.InnerException; }
            }

            private static T Copy<T>(T row) => (T)Clone.Invoke(row, null);

            // An image that cannot be had keeps a path to no file: missing for both generators alike.
            private string Download(string url)
            {
                var name = Uri.UnescapeDataString(Path.GetFileName(new Uri(url).AbsolutePath));
                var path = Path.Combine(_folder, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(url))).Substring(0, 16), name);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                for (var attempt = 1; attempt <= 4; attempt++)
                {
                    try
                    {
                        File.WriteAllBytes(path, Http.GetByteArrayAsync(url).GetAwaiter().GetResult());
                        return path;
                    }
                    catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound) { break; }
                    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException) { Thread.Sleep(1000 * attempt); }
                }
                Interlocked.Increment(ref _missing);
                return path;
            }
        }
    }
}
