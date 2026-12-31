using CityWatch.Data.Enums;
using CityWatch.Data.Helpers;
using CityWatch.Data.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CityWatch.Data.Tests.UnitTests.Model
{
    /// <summary>P9 Issue 33 (steps 4-5): what allowances on roster shifts pay.</summary>
    [TestClass]
    public class RosterAllowanceHelperTests
    {
        private const int Guard = 101;
        private const int OtherGuard = 202;
        private const int Site = 5;
        private const int Firearm = 1;   // $42 Per hr
        private const int FirstAid = 2;  // $8 Per day
        private const int Weekly = 3;    // $50 Per week
        private const int Meal = 4;      // $15 Per shift

        private static readonly DateTime WeekStart = new DateTime(2026, 12, 7); // Monday

        private static RosterSchedule Shift(int id, DateTime start, DateTime end, int? guardId = Guard,
            int? reliefGuardId = null, string reliefProvider = null, RosterShiftStatus status = RosterShiftStatus.Pushed) =>
            new RosterSchedule
            {
                Id = id, ClientSiteId = Site, GuardId = guardId, ReliefGuardId = reliefGuardId,
                ReliefProviderName = reliefProvider, ShiftStart = start, ShiftEnd = end, Status = status
            };

        private static ShiftAllowanceSource Row(int shiftId, int allowanceId)
        {
            var (desc, fq, rate, sell) = allowanceId switch
            {
                Firearm => ("Firearm", "Per hr", 42m, 50m),
                FirstAid => ("First Aid", "Per day", 8m, 10m),
                Weekly => ("Vehicle", "Per week", 50m, 60m),
                _ => ("Meal", "Per shift", 15m, 20m)
            };
            return new ShiftAllowanceSource
            {
                RosterScheduleId = shiftId, AllowanceId = allowanceId, Description = desc, Fq = fq,
                GuardPayRate = rate, SellRateToClient = sell
            };
        }

        private static ShiftAllowanceLine Line(Dictionary<int, List<ShiftAllowanceLine>> map, int shiftId, int allowanceId) =>
            map[shiftId].Single(l => l.AllowanceId == allowanceId);

        [TestMethod]
        public void PerHour_PaysRateTimesShiftHours()
        {
            var shift = Shift(1, WeekStart.AddHours(18), WeekStart.AddHours(23).AddMinutes(59)); // 6h after rounding

            var map = RosterAllowanceHelper.Calculate(new[] { shift }, new[] { Row(1, Firearm) }, WeekStart);

            Assert.AreEqual(6m, Line(map, 1, Firearm).Quantity);
            Assert.AreEqual(252m, Line(map, 1, Firearm).Amount);
            Assert.AreEqual(300m, Line(map, 1, Firearm).SellAmount);
        }

        [TestMethod]
        public void PerShift_PaysOncePerShift_EvenTwiceADay()
        {
            var s1 = Shift(1, WeekStart.AddHours(6), WeekStart.AddHours(10));
            var s2 = Shift(2, WeekStart.AddHours(14), WeekStart.AddHours(18));

            var map = RosterAllowanceHelper.Calculate(new[] { s1, s2 }, new[] { Row(1, Meal), Row(2, Meal) }, WeekStart);

            Assert.AreEqual(15m, Line(map, 1, Meal).Amount);
            Assert.AreEqual(15m, Line(map, 2, Meal).Amount);
        }

        [TestMethod]
        public void PerDay_PaysOncePerGuardPerDay()
        {
            var s1 = Shift(1, WeekStart.AddHours(6), WeekStart.AddHours(10));
            var s2 = Shift(2, WeekStart.AddHours(14), WeekStart.AddHours(18));
            var nextDay = Shift(3, WeekStart.AddDays(1).AddHours(6), WeekStart.AddDays(1).AddHours(10));

            var map = RosterAllowanceHelper.Calculate(new[] { s2, s1, nextDay },
                new[] { Row(1, FirstAid), Row(2, FirstAid), Row(3, FirstAid) }, WeekStart);

            Assert.AreEqual(8m, Line(map, 1, FirstAid).Amount, "earliest shift of the day pays");
            Assert.AreEqual(0m, Line(map, 2, FirstAid).Amount);
            Assert.IsTrue(Line(map, 2, FirstAid).IsRepeat);
            Assert.AreEqual(8m, Line(map, 3, FirstAid).Amount, "next day pays again");
        }

        [TestMethod]
        public void PerWeek_PaysOncePerWeek_NotTimesSevenDays()
        {
            var shifts = Enumerable.Range(0, 5)
                .Select(d => Shift(d + 1, WeekStart.AddDays(d).AddHours(8), WeekStart.AddDays(d).AddHours(16)))
                .ToList();

            var map = RosterAllowanceHelper.Calculate(shifts, shifts.Select(s => Row(s.Id, Weekly)), WeekStart);

            Assert.AreEqual(50m, map.Values.SelectMany(v => v).Sum(l => l.Amount));
            Assert.AreEqual(50m, Line(map, 1, Weekly).Amount);
            Assert.IsTrue(Line(map, 5, Weekly).IsRepeat);
        }

        [TestMethod]
        public void PerWeek_PaysAgainInTheNextWeek()
        {
            var thisWeek = Shift(1, WeekStart.AddHours(8), WeekStart.AddHours(16));
            var nextWeek = Shift(2, WeekStart.AddDays(7).AddHours(8), WeekStart.AddDays(7).AddHours(16));

            var map = RosterAllowanceHelper.Calculate(new[] { thisWeek, nextWeek }, new[] { Row(1, Weekly), Row(2, Weekly) }, WeekStart);

            Assert.AreEqual(50m, Line(map, 1, Weekly).Amount);
            Assert.AreEqual(50m, Line(map, 2, Weekly).Amount);
        }

        [TestMethod]
        public void PerWeek_IsPerGuard()
        {
            var mine = Shift(1, WeekStart.AddHours(8), WeekStart.AddHours(16));
            var theirs = Shift(2, WeekStart.AddHours(8), WeekStart.AddHours(16), guardId: OtherGuard);

            var map = RosterAllowanceHelper.Calculate(new[] { mine, theirs }, new[] { Row(1, Weekly), Row(2, Weekly) }, WeekStart);

            Assert.AreEqual(50m, Line(map, 1, Weekly).Amount);
            Assert.AreEqual(50m, Line(map, 2, Weekly).Amount);
        }

        [TestMethod]
        public void ReliefGuard_IsTheOneWhoGetsIt()
        {
            // Guard's own shift Mon, then on Tue the guard relieves someone else.
            var own = Shift(1, WeekStart.AddHours(8), WeekStart.AddHours(16));
            var relieving = Shift(2, WeekStart.AddDays(1).AddHours(8), WeekStart.AddDays(1).AddHours(16), guardId: OtherGuard, reliefGuardId: Guard);

            var map = RosterAllowanceHelper.Calculate(new[] { own, relieving }, new[] { Row(1, Weekly), Row(2, Weekly) }, WeekStart);

            Assert.IsTrue(Line(map, 2, Weekly).IsRepeat, "same guard, same week");
        }

        [TestMethod]
        public void CompanyOnlyRelief_And_Cancelled_PayNothing()
        {
            var company = Shift(1, WeekStart.AddHours(8), WeekStart.AddHours(16), reliefProvider: "GroupOne");
            var cancelled = Shift(2, WeekStart.AddDays(1).AddHours(8), WeekStart.AddDays(1).AddHours(16), status: RosterShiftStatus.Cancelled);
            var worked = Shift(3, WeekStart.AddDays(2).AddHours(8), WeekStart.AddDays(2).AddHours(16));

            var map = RosterAllowanceHelper.Calculate(new[] { company, cancelled, worked },
                new[] { Row(1, Meal), Row(2, Weekly), Row(3, Weekly) }, WeekStart);

            Assert.AreEqual(0m, Line(map, 1, Meal).Amount);
            Assert.AreEqual(0m, Line(map, 2, Weekly).Amount);
            Assert.AreEqual(50m, Line(map, 3, Weekly).Amount, "a cancelled shift doesn't use up the weekly payment");
        }

        [TestMethod]
        public void ShiftWithoutAllowances_HasEmptyList()
        {
            var shift = Shift(1, WeekStart.AddHours(8), WeekStart.AddHours(16));

            var map = RosterAllowanceHelper.Calculate(new[] { shift }, Enumerable.Empty<ShiftAllowanceSource>(), WeekStart);

            Assert.AreEqual(0, map[1].Count);
        }
    }
}
