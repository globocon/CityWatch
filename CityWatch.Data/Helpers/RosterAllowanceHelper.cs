using CityWatch.Data.Enums;
using CityWatch.Data.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CityWatch.Data.Helpers
{
    /// <summary>One allowance on one shift, with what it pays for that shift.</summary>
    public class ShiftAllowanceLine
    {
        public int AllowanceId { get; set; }
        public string Description { get; set; }
        /// <summary>Release / frequency from the Allowances master: Per hr, Per shift, Per day, Per week, Per Km.</summary>
        public string Fq { get; set; }
        /// <summary>Guard pay rate of the allowance (Allowances.GuardPayRate).</summary>
        public decimal Rate { get; set; }
        /// <summary>Sell rate to client of the allowance (Allowances.SellRateToClient).</summary>
        public decimal SellRate { get; set; }
        /// <summary>How many times the rate is paid on this shift (hours for Per hr; 1 or 0 otherwise).</summary>
        public decimal Quantity { get; set; }
        public decimal Amount { get; set; }
        public decimal SellAmount { get; set; }
        /// <summary>
        /// True when the allowance is already paid on an earlier shift of the same guard (Per day: same day;
        /// Per week: same roster week). Listed on the card but adds $0, so it is paid once.
        /// </summary>
        public bool IsRepeat { get; set; }
    }

    /// <summary>The fields of an Allowances row needed to cost it, for one shift.</summary>
    public class ShiftAllowanceSource
    {
        public int RosterScheduleId { get; set; }
        public int AllowanceId { get; set; }
        public string Description { get; set; }
        public string Fq { get; set; }
        public decimal GuardPayRate { get; set; }
        public decimal SellRateToClient { get; set; }
    }

    // ------------------------------------------------------------------------------------------
    // RosterAllowanceHelper - P9 Issue 33 (steps 4-5): what the allowances on a shift pay.
    //
    //   Allowances are paid ON TOP of the shift pay and shown separately; the shift pay itself
    //   (RosterPayHelper) is never changed. Per Allowances.FQ:
    //       Per hr    - rate x shift hours (same rounded hours as the card, CalculateDisplayDuration)
    //       Per shift - rate, once per shift
    //       Per day   - rate, once per guard per site per day (a 2nd shift that day lists it at $0)
    //       Per week  - rate, once per guard per site per roster week (Booking tags the guard's other
    //                   Mon-Fri shifts too; only the first one in the week pays)
    //       Per Km / anything else - rate, once per shift (no km figure on a shift yet)
    //
    //   The guard is the relief guard when one is set, otherwise the rostered guard (or provider).
    //   Same as RosterPayHelper: a company-only relief shift and a cancelled shift pay $0.
    //
    // Used by: Booking (Projects + Groups grids) and the Guard Roster popup (site + All Sites).
    // ------------------------------------------------------------------------------------------
    public static class RosterAllowanceHelper
    {
        public const string PerHour = "per hr";
        public const string PerDay = "per day";
        public const string PerWeek = "per week";

        public static bool IsWeekly(string fq) => Normalise(fq) == PerWeek;

        /// <summary>
        /// Loads the allowances of the given shifts in one query and costs them.
        /// <paramref name="weekStart"/> is the first day of the first roster week shown (Per week is paid once per 7 days from it).
        /// Every shift id is in the result (empty list when it has no allowances).
        /// </summary>
        public static async Task<Dictionary<int, List<ShiftAllowanceLine>>> LoadForShiftsAsync(
            CityWatchDbContext context, IReadOnlyCollection<RosterSchedule> shifts, DateTime weekStart)
        {
            var shiftIds = shifts.Select(s => s.Id).Distinct().ToList();
            var rows = shiftIds.Count == 0
                ? new List<ShiftAllowanceSource>()
                : await SourceQuery(context, shiftIds).ToListAsync();

            return Calculate(shifts, rows, weekStart);
        }

        /// <summary>Same as LoadForShiftsAsync, for synchronous callers (e.g. the Timesheet PDF).</summary>
        public static Dictionary<int, List<ShiftAllowanceLine>> LoadForShifts(
            CityWatchDbContext context, IReadOnlyCollection<RosterSchedule> shifts, DateTime weekStart)
        {
            var shiftIds = shifts.Select(s => s.Id).Distinct().ToList();
            var rows = shiftIds.Count == 0
                ? new List<ShiftAllowanceSource>()
                : SourceQuery(context, shiftIds).ToList();

            return Calculate(shifts, rows, weekStart);
        }

        private static IQueryable<ShiftAllowanceSource> SourceQuery(CityWatchDbContext context, List<int> shiftIds) =>
            context.RosterScheduleAllowances
                .Where(x => shiftIds.Contains(x.RosterScheduleId))
                .Select(x => new ShiftAllowanceSource
                {
                    RosterScheduleId = x.RosterScheduleId,
                    AllowanceId = x.AllowanceId,
                    Description = x.Allowance.Description,
                    Fq = x.Allowance.FQ,
                    GuardPayRate = x.Allowance.GuardPayRate,
                    SellRateToClient = x.Allowance.SellRateToClient
                });

        /// <summary>Costs the allowance rows of the given shifts. Pure, so it can be unit tested.</summary>
        public static Dictionary<int, List<ShiftAllowanceLine>> Calculate(
            IEnumerable<RosterSchedule> shifts, IEnumerable<ShiftAllowanceSource> rows, DateTime weekStart)
        {
            var rowsByShift = rows.GroupBy(r => r.RosterScheduleId).ToDictionary(g => g.Key, g => g.ToList());
            var result = new Dictionary<int, List<ShiftAllowanceLine>>();
            var alreadyPaid = new HashSet<string>();

            // Earliest shift first, so the first shift of the day / week is the one that pays.
            foreach (var shift in shifts.OrderBy(s => s.ShiftStart).ThenBy(s => s.Id))
            {
                var lines = new List<ShiftAllowanceLine>();
                result[shift.Id] = lines;
                if (!rowsByShift.TryGetValue(shift.Id, out var shiftRows)) continue;

                var earns = shift.Status != RosterShiftStatus.Cancelled && !RosterPayHelper.IsCompanyOnlyRelief(shift);
                var worker = WorkerKey(shift);

                foreach (var row in shiftRows.OrderBy(r => r.Description))
                {
                    var fq = Normalise(row.Fq);
                    decimal quantity = 1m;
                    var isRepeat = false;

                    if (fq == PerHour)
                    {
                        quantity = (decimal)DateTimeHelper.CalculateDisplayDuration(shift.ShiftStart, shift.ShiftEnd);
                    }
                    else if (fq == PerDay || fq == PerWeek)
                    {
                        var period = fq == PerDay
                            ? "D" + shift.ShiftStart.Date.ToString("yyyyMMdd")
                            : "W" + (int)Math.Floor((shift.ShiftStart.Date - weekStart.Date).TotalDays / 7);
                        var key = worker + "|" + period + "|" + row.AllowanceId;
                        if (earns)
                        {
                            isRepeat = !alreadyPaid.Add(key);
                        }
                        if (isRepeat) quantity = 0m;
                    }

                    if (!earns) quantity = 0m;

                    lines.Add(new ShiftAllowanceLine
                    {
                        AllowanceId = row.AllowanceId,
                        Description = row.Description,
                        Fq = row.Fq,
                        Rate = row.GuardPayRate,
                        SellRate = row.SellRateToClient,
                        Quantity = quantity,
                        Amount = Math.Round(row.GuardPayRate * quantity, 2),
                        SellAmount = Math.Round(row.SellRateToClient * quantity, 2),
                        IsRepeat = isRepeat
                    });
                }
            }

            return result;
        }

        /// <summary>Who is paid for the shift, per site: relief guard, else relief company, else guard, else provider.</summary>
        private static string WorkerKey(RosterSchedule s)
        {
            string who;
            if (s.ReliefGuardId.HasValue) who = "G" + s.ReliefGuardId.Value;
            else if (!string.IsNullOrWhiteSpace(s.ReliefProviderName)) who = "R" + s.ReliefProviderName.Trim();
            else if (s.GuardId.HasValue) who = "G" + s.GuardId.Value;
            else who = "P" + (s.ProviderName ?? "").Trim();
            return s.ClientSiteId + "|" + who;
        }

        private static string Normalise(string fq) => (fq ?? "").Trim().ToLowerInvariant();
    }
}
