using CityWatch.Data.Enums;
using CityWatch.Data.Models;
using CityWatch.Data.Providers;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CityWatch.Data.Tests.UnitTests.Services
{
    // P9 Issue 33: the site timesheet ZIP must cover rostered guards, not only guards who logged in.
    [TestClass]
    public class TimesheetGuardSelectionTests
    {
        private const int Site = 1;
        private const int OtherSite = 2;
        private readonly List<ClientSite> _sites = new() { new ClientSite { Id = Site, Name = "Bar" }, new ClientSite { Id = OtherSite, Name = "Other" } };
        private readonly List<GuardLogin> _logins = new();
        private readonly List<RosterSchedule> _shifts = new();
        private readonly List<Guard> _guards = new();
        private ClientDataProvider _provider;

        [TestInitialize]
        public void Setup()
        {
            // Never connects: the sets under test are replaced with lists.
            var context = new CityWatchDbContext(new DbContextOptionsBuilder<CityWatchDbContext>().UseSqlServer("Server=unused").Options, null)
            {
                GuardLogins = SetOf(_logins),
                RosterSchedules = SetOf(_shifts),
                Guards = SetOf(_guards)
            };
            _provider = new ClientDataProvider(null, null, context);
        }

        private static DbSet<T> SetOf<T>(List<T> rows) where T : class
        {
            var set = new Mock<DbSet<T>>();
            set.As<IQueryable<T>>().Setup(x => x.Provider).Returns(() => rows.AsQueryable().Provider);
            set.As<IQueryable<T>>().Setup(x => x.Expression).Returns(() => rows.AsQueryable().Expression);
            return set.Object;
        }

        private void AddShift(int? guardId, string start, Action<RosterSchedule> change = null)
        {
            var shift = new RosterSchedule
            {
                ClientSiteId = Site,
                GuardId = guardId,
                ShiftStart = DateTime.Parse(start),
                ShiftEnd = DateTime.Parse(start).AddHours(2)
            };
            change?.Invoke(shift);
            shift.ClientSite = _sites.Single(x => x.Id == shift.ClientSiteId);
            _shifts.Add(shift);
        }

        private int[] SelectedGuards() => _provider.GetGuardDetailsAll(new[] { Site }, "2026-12-14", "2026-12-20")
            .Select(x => x.GuardId).OrderBy(x => x).ToArray();

        [TestMethod]
        public void IncludesLoggedInAndRosteredGuards_OncePerGuard()
        {
            _logins.Add(new GuardLogin { GuardId = 10, ClientSiteId = Site, ClientSite = _sites[0], LoginDate = new DateTime(2026, 12, 16, 9, 0, 0) });
            AddShift(10, "2026-12-17 21:00");
            AddShift(11, "2026-12-19 22:30");
            AddShift(11, "2026-12-20 00:01");

            CollectionAssert.AreEqual(new[] { 10, 11 }, SelectedGuards());
            var rostered = _provider.GetGuardDetailsAll(new[] { Site }, "2026-12-14", "2026-12-20").Single(x => x.GuardId == 11);
            Assert.AreEqual("Bar", rostered.ClientSite.Name);
        }

        [TestMethod]
        public void IncludesShiftsUpToTheEndOfTheLastDayOnly()
        {
            AddShift(10, "2026-12-13 23:59");
            AddShift(11, "2026-12-14 00:00");
            AddShift(12, "2026-12-20 23:59");
            AddShift(13, "2026-12-21 00:00");

            CollectionAssert.AreEqual(new[] { 11, 12 }, SelectedGuards());
        }

        [TestMethod]
        public void SkipsShiftsTheGuardWillNotWork()
        {
            AddShift(null, "2026-12-17 21:00");
            AddShift(10, "2026-12-17 21:00", x => x.IsDeleted = true);
            AddShift(11, "2026-12-17 21:00", x => x.Status = RosterShiftStatus.Declined);
            AddShift(12, "2026-12-17 21:00", x => x.Status = RosterShiftStatus.Cancelled);
            AddShift(13, "2026-12-17 21:00", x => x.ReliefGuardId = 99);
            AddShift(14, "2026-12-17 21:00", x => x.ReliefProviderName = "Relief Co");
            AddShift(15, "2026-12-17 21:00", x => x.ClientSiteId = OtherSite);

            Assert.AreEqual(0, SelectedGuards().Length);
        }

        [TestMethod]
        public void GuardDetails_DoNotNeedALogin()
        {
            _guards.Add(new Guard { Id = 20, Name = "New Guard", SecurityNo = "123", State = "VIC", Provider = "VCPG", DateEnrolled = new DateTime(2026, 12, 1) });

            Assert.AreEqual("New Guard", _provider.GetGuardlogName(20, DateTime.Today));
            Assert.AreEqual("123", _provider.GetGuardLicenseNo(20, DateTime.Today));
            Assert.AreEqual("VIC", _provider.GetGuardLicenseState(20));
            Assert.AreEqual("VCPG", _provider.GetGuardCRMSupplier(20));
            Assert.AreEqual("01-DEC-2026", _provider.GetGuardEnrollment(20));
            Assert.AreEqual("", _provider.GetGuardlogName(21, DateTime.Today));
        }
    }
}
