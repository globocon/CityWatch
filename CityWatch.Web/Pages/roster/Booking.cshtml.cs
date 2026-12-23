using System.Collections.Generic;
using System.Linq;
using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using CityWatch.Data;
using CityWatch.Data.Models;
using CityWatch.Data.Providers;
using CityWatch.Data.Enums;
using CityWatch.Web.Services;
using System.IO;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using CityWatch.Data.Helpers;
using CityWatch.Web.Helpers;

namespace CityWatch.Web.Pages.roster
{
    public partial class BookingModel : PageModel
    {
        private readonly ILogger<BookingModel> _logger;
        private readonly IViewDataService _viewDataService;
        private readonly CityWatchDbContext _context;
        private readonly IClientDataProvider _clientDataProvider;
        private readonly IRosterReportGenerator _rosterReportGenerator;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly IAlertEmailServices _alertEmailServices;
        private readonly IConfigDataProvider _configDataProvider;
        private readonly IKpiSchedulesDataProvider _kpiSchedulesDataProvider;

        public BookingModel(
            ILogger<BookingModel> logger,
            IViewDataService viewDataService,
            CityWatchDbContext context,
            IClientDataProvider clientDataProvider,
            IRosterReportGenerator rosterReportGenerator,
            IWebHostEnvironment webHostEnvironment,
            IAlertEmailServices alertEmailServices,
            IConfigDataProvider configDataProvider,
            IKpiSchedulesDataProvider kpiSchedulesDataProvider)
        {
            _logger = logger;
            _viewDataService = viewDataService;
            _context = context;
            _clientDataProvider = clientDataProvider;
            _rosterReportGenerator = rosterReportGenerator;
            _webHostEnvironment = webHostEnvironment;
            _alertEmailServices = alertEmailServices;
            _configDataProvider = configDataProvider;
            _kpiSchedulesDataProvider = kpiSchedulesDataProvider;
        }

        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string WeekRange { get; set; }
        public DateTime PreviousWeek { get; set; }
        public DateTime NextWeek { get; set; }
        public string MonthLabel { get; set; }
        public List<MonthJumpOption> MonthOptions { get; set; }

        // One entry per month in the month-jump dropdown.
        public class MonthJumpOption
        {
            public string Value { get; set; }   // startDate (yyyy-MM-dd) to navigate to
            public string Label { get; set; }   // e.g. "JUN"
            public bool Selected { get; set; }  // true for the month currently on screen
        }
        public int? SelectedGroupId { get; set; }
        public int? SelectedBinderId { get; set; }
        public List<PayRate> PayRatesList { get; set; }
        public List<IncidentReportField> CallsignList { get; set; }
        public bool IsLocked { get; set; }
        public string ActiveTab { get; set; }
        public string RosterAccessRole { get; set; }
        public int? RestrictedSiteId { get; set; }
        public List<PublicHolidayDayInfo> WeeklyHolidays { get; set; }

        //P9-Issue22-ViewMode-start
        // Projects tab view mode (Weekly / Fortnight / Monthly = 1 / 2 / 4 weeks). Screen + Rollover only;
        // the PDF and the Groups tab always stay on one week (WeekRange / PreviousWeek / NextWeek).
        public string ViewMode { get; set; }
        public int ViewWeeks { get; set; }
        public string ProjectRange { get; set; }
        public DateTime ProjectPreviousStart { get; set; }
        public DateTime ProjectNextStart { get; set; }

        public static int WeeksForViewMode(string view)
        {
            switch ((view ?? "").Trim().ToLowerInvariant())
            {
                case "fortnight": return 2;
                case "monthly": return 4;
                default: return 1;
            }
        }

        // Only 1, 2 or 4 weeks are valid for the handlers; anything else falls back to 1 (Weekly).
        private static int NormaliseWeeks(int weeks) => weeks == 2 || weeks == 4 ? weeks : 1;
        //P9-Issue22-ViewMode-end

        public class PublicHolidayDayInfo
        {
            public DateTime Date { get; set; }
            public bool IsPublicHoliday { get; set; }
            public List<string> States { get; set; }
            public string Reasons { get; set; }
        }

        public void OnGet(DateTime? startDate, int? groupId, int? binderId, string tab, string view)
        {
            var today = DateTime.Today;
            var timesheet = _clientDataProvider.GetTimesheetDetails();
            DayOfWeek firstDayOfWeek = GetFirstDayOfWeek();

            if (startDate == null)
            {
                int diff = (7 + (today.DayOfWeek - firstDayOfWeek)) % 7;
                StartDate = today.AddDays(-1 * diff).Date;
            }
            else
            {
                StartDate = startDate.Value;
            }

            EndDate = StartDate.AddDays(6);
            WeekRange = $"{StartDate:dd MMM yyyy} - {EndDate:dd MMM yyyy}";
            PreviousWeek = StartDate.AddDays(-7);
            NextWeek = StartDate.AddDays(7);

            //P9-Issue22-ViewMode-start
            ViewWeeks = WeeksForViewMode(view);
            ViewMode = ViewWeeks == 2 ? "fortnight" : ViewWeeks == 4 ? "monthly" : "weekly";
            ProjectRange = $"{StartDate:dd MMM yyyy} - {StartDate.AddDays(7 * ViewWeeks - 1):dd MMM yyyy}";
            ProjectPreviousStart = StartDate.AddDays(-7 * ViewWeeks);
            ProjectNextStart = StartDate.AddDays(7 * ViewWeeks);
            //P9-Issue22-ViewMode-end

            // Month jump dropdown: lists all 12 months of the displayed year so the user can jump
            // straight to any month (no prev/next arrow stepping, which skipped months).
            // Each month navigates to the FIRST week that STARTS within that month, so the dropdown's
            // selected value always matches the week shown on screen.
            // Example: viewing June 2026 and picking "MAY" lands on Mon 04 May 2026 (the first week
            // starting in May) and the box reads "MAY" - it no longer jumps to 27 Apr and read "APR".
            MonthLabel = StartDate.ToString("MMM").ToUpper();
            MonthOptions = new List<MonthJumpOption>();
            for (int m = 1; m <= 12; m++)
            {
                var monthWeekStart = FirstWeekStartOfMonth(StartDate.Year, m, firstDayOfWeek);
                MonthOptions.Add(new MonthJumpOption
                {
                    Value = monthWeekStart.ToString("yyyy-MM-dd"),
                    Label = new DateTime(StartDate.Year, m, 1).ToString("MMM").ToUpper(),
                    Selected = m == StartDate.Month
                });
            }
            SelectedGroupId = groupId;
            SelectedBinderId = binderId;
            ActiveTab = tab ?? "projects";
            
            // Clear session restrictions if Administrator is loading the page directly without siteId
            var qSiteId = Request.Query["siteId"];
            if (User.IsInRole("Administrator") && string.IsNullOrEmpty(qSiteId))
            {
                HttpContext.Session.Remove("RestrictedSiteId");
                HttpContext.Session.Remove("BookingAccessRole");
                RestrictedSiteId = null;
                RosterAccessRole = "GSS";
            }
            else
            {
                RestrictedSiteId = HttpContext.Session.GetInt32("RestrictedSiteId");
                RosterAccessRole = HttpContext.Session.GetString("BookingAccessRole") ?? "GSS";
            }
            
            // If siteId is passed, check if it's an ROEditor access and set session
            if (!string.IsNullOrEmpty(qSiteId) && int.TryParse(qSiteId, out int sid))
            {
                // Verify if the user has ROEditor access for this site/global
                // For now, if they are coming from the Logbook (which we assume is trusted here), 
                // we set the restriction.
                HttpContext.Session.SetInt32("RestrictedSiteId", sid);
                HttpContext.Session.SetString("BookingAccessRole", "ROEditor");
                RestrictedSiteId = sid;
                RosterAccessRole = "ROEditor";
            }

            PayRatesList = _context.PayRates
                .Where(x => !x.IsDeleted)
                .ToList();

            CallsignList = _context.IncidentReportFields
                .Where(x => x.TypeId == ReportFieldType.CallSign)
                .OrderBy(x => x.Name)
                .ToList();

            // Page-level date flag: true when the displayed week is in a previous calendar month.
            // P9 Issue 65 NOTE: shift-level edit locking is NOT based on this anymore - it is
            // linked to the site's week STATUS (see GetWeekStatusLockMessageAsync). IsLocked is
            // kept date-based on purpose: it only gates the "Remove Site from Group" icon in the
            // grid, which is a structural change to the project rather than a shift edit.
            var firstDayOfCurrentMonth = new DateTime(today.Year, today.Month, 1);
            IsLocked = EndDate < firstDayOfCurrentMonth;

            // P9 Issue 22: enough days for the Projects grid header (Groups only reads the first 7).
            PopulateWeeklyHolidays(7 * ViewWeeks);

            // PCAR tab (moved from Kpi Admin/Settings > PCAR Routes): its dropdowns are only needed when the tab is shown.
            if (RosterAccessRole != "ROEditor")
                PopulatePcarDropdowns();
        }

        private void PopulateWeeklyHolidays(int days = 7)
        {
            // P9 Issue 22: days = 7 x weeks shown (Fortnight / Monthly views cover 14 / 28 days)
            var rangeEnd = StartDate.AddDays(days - 1);
            if (EndDate > rangeEnd) rangeEnd = EndDate;

            // Fetch all public holidays to handle recurring matching (Month/Day)
            // Filtering for RepeatYearly or overlapping dates
            var holidays = _context.BroadcastBannerCalendarEvents
                .Where(x => x.IsPublicHoliday && (x.RepeatYearly || (x.ExpiryDate >= StartDate && x.StartDate <= rangeEnd)))
                .ToList();

            var eventIds = holidays.Select(x => x.id).ToList();
            var holidayStates = _context.PublicHolidayStates
                .Where(x => eventIds.Contains(x.CalendarEventId) && !x.IsDeleted)
                .ToList();

            WeeklyHolidays = new List<PublicHolidayDayInfo>();
            for (int i = 0; i < days; i++)
            {
                var date = StartDate.AddDays(i).Date;
                
                // Matching logic: 
                // 1. Exact date range match
                // 2. If RepeatYearly is true, match Month and Day
                var dayHolidays = holidays.Where(h => 
                    (date >= h.StartDate.Date && date <= h.ExpiryDate.Date) || 
                    (h.RepeatYearly && h.StartDate.Month == date.Month && h.StartDate.Day == date.Day)
                ).ToList();
                
                var states = new List<string>();
                var reasonsList = new List<string>();
                bool isPh = false;
                
                foreach (var h in dayHolidays)
                {
                    var hStates = holidayStates.Where(s => s.CalendarEventId == h.id).Select(s => s.State).ToList();
                    var reasonLabel = h.TextMessage;
                    if (hStates.Count > 0)
                    {
                        reasonLabel += " (" + string.Join(", ", hStates) + ")";
                    }
                    else
                    {
                        states.Add("ALL");
                    }
                    
                    reasonsList.Add(reasonLabel);
                    isPh = true;
                    states.AddRange(hStates);
                }

                WeeklyHolidays.Add(new PublicHolidayDayInfo
                {
                    Date = date,
                    IsPublicHoliday = isPh,
                    States = states.Distinct().ToList(),
                    Reasons = string.Join("; ", reasonsList)
                });
            }
        }

        private bool[] GetPublicHolidayFlags(string siteState, DateTime start, int days = 7)
        {
            var flags = new bool[days];
            for (int i = 0; i < days; i++)
            {
                var date = start.AddDays(i).Date;
                
                var phInfo = WeeklyHolidays.FirstOrDefault(x => x.Date == date);
                if (phInfo != null && phInfo.IsPublicHoliday)
                {
                    // Applies if "ALL" is in states or if site's state matches (trimmed & case-insensitive)
                    var trimmedSiteState = siteState?.Trim().ToUpper();
                    if (phInfo.States.Contains("ALL") || (!string.IsNullOrEmpty(trimmedSiteState) && phInfo.States.Any(s => s.Trim().ToUpper() == trimmedSiteState)))
                    {
                        flags[i] = true;
                    }
                }
            }
            return flags;
        }

        private string[] GetPublicHolidayReasons(string siteState, DateTime start, int days = 7)
        {
            var reasons = new string[days];
            for (int i = 0; i < days; i++)
            {
                var date = start.AddDays(i).Date;

                var phInfo = WeeklyHolidays.FirstOrDefault(x => x.Date == date);
                if (phInfo != null && phInfo.IsPublicHoliday)
                {
                    var trimmedSiteState = siteState?.Trim().ToUpper();
                    if (phInfo.States.Contains("ALL") || (!string.IsNullOrEmpty(trimmedSiteState) && phInfo.States.Any(s => s.Trim().ToUpper() == trimmedSiteState)))
                    {
                        reasons[i] = phInfo.Reasons;
                    }
                }
                reasons[i] = reasons[i] ?? "";
            }
            return reasons;
        }

        public JsonResult OnGetAlertRecipientsPreview(int id, string type)
        {
            var toAddresses = new List<string>();

            var companyDetails = _context.CompanyDetails.FirstOrDefault();
            if (companyDetails != null && !string.IsNullOrEmpty(companyDetails.ROMail))
            {
                var splitRO = companyDetails.ROMail.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var em in splitRO)
                {
                    if (!toAddresses.Contains(em.Trim())) toAddresses.Add(em.Trim());
                }
            }

            var siteIds = new List<int>();

            if (type == "project") // UI "Project" maps to RosterGroup
            {
                var projectLinks = _context.RosterBinderProjects.Where(bp => bp.RosterGroupId == id).ToList();
                foreach (var link in projectLinks)
                {
                    var project = _context.RosterBinders.FirstOrDefault(b => b.Id == link.RosterBinderId);
                    if (project != null && !string.IsNullOrEmpty(project.AlertEmailRecipients))
                    {
                        var splits = project.AlertEmailRecipients.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
                        foreach (var em in splits)
                            if (!toAddresses.Contains(em.Trim())) toAddresses.Add(em.Trim());
                    }
                }
                
                var groupSites = _context.RosterGroupSites.Where(gs => gs.RosterGroupId == id).Select(gs => gs.ClientSiteId).ToList();
                var scheduleSites = _context.RosterSchedules.Where(s => s.RosterGroupId == id && !s.IsDeleted).Select(s => s.ClientSiteId).ToList();
                siteIds.AddRange(groupSites);
                siteIds.AddRange(scheduleSites);
            }
            else if (type == "group") // UI "Group" maps to RosterBinder
            {
                var groupLinks = _context.RosterBinderProjects.Where(bp => bp.RosterBinderId == id).ToList();
                foreach (var link in groupLinks)
                {
                    var group = _context.RosterGroups.FirstOrDefault(g => g.Id == link.RosterGroupId);
                    if (group != null && !string.IsNullOrEmpty(group.AlertEmailRecipients))
                    {
                        var splits = group.AlertEmailRecipients.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
                        foreach (var em in splits)
                            if (!toAddresses.Contains(em.Trim())) toAddresses.Add(em.Trim());
                    }
                    
                    var groupSites = _context.RosterGroupSites.Where(gs => gs.RosterGroupId == link.RosterGroupId).Select(gs => gs.ClientSiteId).ToList();
                    var scheduleSites = _context.RosterSchedules.Where(s => s.RosterGroupId == link.RosterGroupId && !s.IsDeleted).Select(s => s.ClientSiteId).ToList();
                    siteIds.AddRange(groupSites);
                    siteIds.AddRange(scheduleSites);
                }
            }

            foreach (var siteId in siteIds.Distinct())
            {
                try
                {
                    var kpiSetting = _clientDataProvider.GetClientSiteKpiSetting(siteId);
                    if (kpiSetting != null && kpiSetting.KPITelematicsFieldID.HasValue)
                    {
                        var manager = _clientDataProvider.GetKPITelematicsDetails(kpiSetting.KPITelematicsFieldID.Value);
                        if (manager != null && !string.IsNullOrEmpty(manager.Email) && !toAddresses.Contains(manager.Email.Trim()))
                        {
                            toAddresses.Add(manager.Email.Trim());
                        }
                    }
                }
                catch { }
            }

            return new JsonResult(new { success = true, emails = string.Join(", ", toAddresses) });
        }

        public JsonResult OnGetSearchProjects(string search)
        {
            var projects = _context.RosterGroups
                .Where(x => !x.IsDeleted && (string.IsNullOrEmpty(search) || x.Name.Contains(search)))
                .OrderBy(x => x.Name)
                .Select(x => new { id = x.Id, text = x.Name })
                .ToList();

            return new JsonResult(new { results = projects });
        }

        public async Task<JsonResult> OnGetLoadRoster(int groupId, DateTime startDate, int weeks = 1)
        {
            // P9 Issue 22: weeks = 1 (Weekly), 2 (Fortnight) or 4 (Monthly) - Projects tab view mode
            weeks = NormaliseWeeks(weeks);
            var totalDays = 7 * weeks;

            this.StartDate = startDate;
            this.EndDate = startDate.AddDays(6);
            PopulateWeeklyHolidays(totalDays);

            var endDate = startDate.AddDays(totalDays).AddSeconds(-1);

            var groupSitesQuery = _context.RosterGroupSites
                .Where(x => x.RosterGroupId == groupId);

            // Filter by Restricted Site if ROEditor
            var rSiteId = HttpContext.Session.GetInt32("RestrictedSiteId");
            var role = HttpContext.Session.GetString("BookingAccessRole");
            if (role == "ROEditor" && rSiteId.HasValue)
            {
                groupSitesQuery = groupSitesQuery.Where(x => x.ClientSiteId == rSiteId.Value);
            }

            var groupSites = await groupSitesQuery
                .Include(x => x.ClientSite)
                .ThenInclude(x => x.ClientType)
                .ToListAsync();

            var schedules = await _context.RosterSchedules
                .Where(x => x.RosterGroupId == groupId && !x.IsDeleted && x.ShiftStart >= startDate && x.ShiftStart <= endDate)
                .Include(x => x.Guard)
                .Include(x => x.ReliefGuard)
                .Include(x => x.Callsign)
                .Include(x => x.PayRate)
                .ToListAsync();

            // P9 Issue 33: allowances per shift, costed separately from the shift pay
            var allowanceMap = await RosterAllowanceHelper.LoadForShiftsAsync(_context, schedules, startDate);

            // Site Status Integration (Read-Only)
            // Fetches the current roster status (Paid, Invoiced, Cancelled) for each site from RosterSiteWeekStatuses.
            // This is used to display status stamps in the Booking grid for informational purposes.
            var siteIds = groupSites.Select(gs => gs.ClientSiteId).ToList();
            // P9 Issue 22: one status per displayed week (status is stored per site per week start)
            var weekStarts = Enumerable.Range(0, weeks).Select(w => startDate.AddDays(7 * w)).ToList();
            // Range filter (parameterised) rather than weekStarts.Contains(...): EF inlines a DateTime
            // list as string literals, which SQL Server fails to convert for this column.
            var periodEnd = startDate.AddDays(totalDays);
            var weekStatuses = (await _context.RosterSiteWeekStatuses
                .Where(x => siteIds.Contains(x.ClientSiteId) && x.StartDate >= startDate && x.StartDate < periodEnd)
                .ToListAsync())
                .Where(x => weekStarts.Contains(x.StartDate))
                .ToList();

            // Same rule as before, per week: saved status, else "Live" when the site has shifts that week.
            string StatusFor(int siteId, DateTime weekStart)
            {
                var weekEnd = weekStart.AddDays(7);
                return weekStatuses.FirstOrDefault(ws => ws.ClientSiteId == siteId && ws.StartDate == weekStart)?.Status
                    ?? (schedules.Any(s => s.ClientSiteId == siteId && s.ShiftStart >= weekStart && s.ShiftStart < weekEnd) ? "Live" : "");
            }

            var rosterData = groupSites.Select(gs => new
            {
                siteId = gs.ClientSiteId,
                siteName = gs.ClientSite.Name,
                clientTypeName = gs.ClientSite.ClientType?.Name ?? "N/A",
                // Injection of status for UI stamp rendering (first displayed week)
                status = StatusFor(gs.ClientSiteId, startDate),
                weekStatuses = weekStarts.Select(ws => StatusFor(gs.ClientSiteId, ws)).ToList(),
                isPublicHoliday = GetPublicHolidayFlags(gs.ClientSite.State, startDate, totalDays),
                publicHolidayReasons = GetPublicHolidayReasons(gs.ClientSite.State, startDate, totalDays),
                days = Enumerable.Range(0, totalDays).Select(dayOffset =>
                {
                    var targetDate = startDate.AddDays(dayOffset);
                    // Keep a guard's continuous (back-to-back) shifts together instead of letting
                    // another guard slot in between them. e.g. Shane 08:00-16:00 + 16:00-20:00 stay
                    // adjacent, with Jesse 15:00-23:00 after the block. See RosterShiftSorter.
                    return RosterShiftSorter.OrderByContinuousBlocks(
                            schedules.Where(s => s.ClientSiteId == gs.ClientSiteId && s.ShiftStart.Date == targetDate.Date))
                        .Select(s => new
                        {
                            id = s.Id,
                            guardId = s.GuardId,
                            guardName = s.GuardId.HasValue ? s.Guard.Name : (s.ProviderName ?? "Unassigned"),
                            guardLicense = s.GuardId.HasValue ? (s.Guard.SecurityNo ?? "N/A") : (string.IsNullOrEmpty(s.ProviderName) ? "N/A" : "External"),
                            guardState = s.GuardId.HasValue ? (s.Guard.State ?? "N/A") : "N/A",
                            guardMobile = s.GuardId.HasValue ? (s.Guard.Mobile ?? "N/A") : "N/A",
                            guardProvider = !string.IsNullOrEmpty(s.ProviderName) ? s.ProviderName : (s.GuardId.HasValue ? (s.Guard.Provider ?? "N/A") : "N/A"),
                            providerName = s.ProviderName,
                            payRateId = s.PayRateId,
                            payRateName = s.PayRate != null ? s.PayRate.Description : "N/A",
                            shiftStart = s.ShiftStart.ToString("HH:mm"),
                            shiftEnd = s.ShiftEnd.ToString("HH:mm"),
                            callsignId = s.CallsignId,
                            callsignName = s.Callsign?.Name ?? "",
                            status = (int)s.Status,
                            durationHours = DateTimeHelper.CalculateDisplayDuration(s.ShiftStart, s.ShiftEnd),
                            payRate = RosterPayHelper.GetGuardPayRate(s),
                            sellRate = RosterPayHelper.GetSellRate(s),
                            reliefGuardId = s.ReliefGuardId,
                            reliefGuardName = s.ReliefGuard?.Name ?? "",
                            reliefGuardLicense = s.ReliefGuardId.HasValue ? (s.ReliefGuard.SecurityNo ?? "N/A") : "",
                            reliefProviderName = s.ReliefProviderName ?? "",
                            reliefReason = s.ReliefReason ?? "",
                            reliefReasonOther = s.ReliefReasonOther ?? "",
                            shiftType = s.ShiftType ?? "Regular",
                            adhocOffsiteText = s.AdhocOffsiteText ?? "",
                            allowances = allowanceMap[s.Id]
                        })
                        .ToList();
                }).ToList()
            }).ToList();

            var firstRow = rosterData.FirstOrDefault();
            return new JsonResult(new
            {
                results = rosterData,
                projectStatus = firstRow?.status ?? "Live",
                // P9 Issue 22: per-week project status for the Fortnight / Monthly header
                projectStatuses = weekStarts.Select((ws, i) => new
                {
                    weekStart = ws.ToString("yyyy-MM-dd"),
                    status = firstRow != null ? firstRow.weekStatuses[i] : "Live"
                }).ToList()
            });
        }

        public JsonResult OnGetSearchProviders(string search, int? siteId)
        {
            var providerNames = new List<string>();

            if (siteId.HasValue && siteId.Value > 0)
            {
                var mainProviders = _context.RosterSchedules
                    .Where(x => x.ClientSiteId == siteId.Value && !x.IsDeleted && !string.IsNullOrEmpty(x.ProviderName))
                    .Select(x => x.ProviderName)
                    .Distinct()
                    .ToList();

                var reliefProviders = _context.RosterSchedules
                    .Where(x => x.ClientSiteId == siteId.Value && !x.IsDeleted && !string.IsNullOrEmpty(x.ReliefProviderName))
                    .Select(x => x.ReliefProviderName)
                    .Distinct()
                    .ToList();

                providerNames = mainProviders.Union(reliefProviders).Distinct().ToList();
            }

            var query = _viewDataService.ProviderList
                .Where(x => !string.IsNullOrEmpty(x.Text) && x.Text != "Select");

            if (providerNames.Any())
            {
                query = query.Where(x => providerNames.Contains(x.Text, StringComparer.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(x => x.Text.Contains(search, StringComparison.OrdinalIgnoreCase));
            }

            var providers = query
                .Select(x => new { id = x.Value, text = x.Text })
                .ToList();

            return new JsonResult(new { results = providers });
        }

        public async Task<IActionResult> OnPostDeleteSiteFromGroup(int groupId, int siteId)
        {
            // 1. Remove site from group
            var groupSite = await _context.RosterGroupSites
                .FirstOrDefaultAsync(x => x.RosterGroupId == groupId && x.ClientSiteId == siteId);

            if (groupSite != null)
            {
                _context.RosterGroupSites.Remove(groupSite);

                // 2. Cascade delete all shifts for this site in this group
                var shifts = await _context.RosterSchedules
                    .Where(x => x.RosterGroupId == groupId && x.ClientSiteId == siteId)
                    .ToListAsync();

                if (shifts.Any())
                {
                    _context.RosterSchedules.RemoveRange(shifts);
                }

                await _context.SaveChangesAsync();
                return new JsonResult(new { success = true });
            }

            return new JsonResult(new { success = false, message = "Site not found in group." });
        }

        public async Task<IActionResult> OnPostAddSiteToGroup(int groupId, int siteId)
        {
            if (groupId <= 0)
            {
                return new JsonResult(new { success = false, message = "Invalid Project ID. Please select a valid project." });
            }

            var exists = await _context.RosterGroupSites.AnyAsync(x => x.RosterGroupId == groupId && x.ClientSiteId == siteId);
            if (!exists)
            {
                _context.RosterGroupSites.Add(new RosterGroupSite
                {
                    RosterGroupId = groupId,
                    ClientSiteId = siteId
                });
                await _context.SaveChangesAsync();
                return new JsonResult(new { success = true });
            }
            return new JsonResult(new { success = false, message = "This site is already added to the group." });
        }

        // P9 Issue 65: shift edit locking is linked to the site's week STATUS, not the calendar month.
        // Live / Disputed (or no status set yet) = editable; Invoiced / Paid / Cancelled = locked.
        private static readonly string[] LockedWeekStatuses = { "Invoiced", "Paid", "Cancelled" };

        private async Task<string> GetWeekStatusLockMessageAsync(int clientSiteId, DateTime shiftDate)
        {
            var weekStart = StartOfWeek(shiftDate, GetFirstDayOfWeek());
            var status = await _context.RosterSiteWeekStatuses
                .Where(x => x.ClientSiteId == clientSiteId && x.StartDate == weekStart)
                .Select(x => x.Status)
                .FirstOrDefaultAsync();

            if (!string.IsNullOrEmpty(status) && LockedWeekStatuses.Contains(status, StringComparer.OrdinalIgnoreCase))
            {
                return $"This week is locked because its status is '{status}'. Change the status to Live or Disputed to make changes.";
            }

            return null;
        }

        //p7-RolloverOverlapFix-start
        // Shared "is this guard already rostered at this time?" check.
        //
        // WHY THIS EXISTS: the same rule already lives inline inside OnPostAddShift (Validation 3),
        // so adding/editing a shift by hand is protected. OnPostRolloverRoster had NO such check at
        // all - its only guard was a DUPLICATE test (x.ShiftStart == newStart), which needs the start
        // times to match to the minute. Real case: guard already had 22:00-23:59, rollover copied a
        // 21:29-23:59 shift on top of it. 21:29 != 22:00 so it was not a "duplicate" and went straight
        // in, double-booking the guard. Both shifts had no audit rows, which is how we traced them
        // back to rollover.
        //
        // The clauses below are copied EXACTLY as they are in OnPostAddShift so both paths behave
        // identically. OnPostAddShift is deliberately left untouched in this change so the existing
        // add/edit screen keeps working exactly as before; it can be migrated onto this method later.
        // If the rule is ever changed, change it in BOTH places.
        // Issue 83: "who is working the shift" now comes from RosterConflictHelper (shared with
        // OnPostAddShift) so a company-only relief frees the rostered guard in both paths.
        private async Task<RosterSchedule> FindConflictingShiftAsync(int guardIdToCheck, DateTime start, DateTime end, int excludeShiftId)
        {
            return await _context.RosterSchedules
                .Where(RosterConflictHelper.IsWorkedBy(guardIdToCheck))
                .Where(x => !x.IsDeleted && x.Id != excludeShiftId && x.Status != RosterShiftStatus.Cancelled &&
                            ((start >= x.ShiftStart && start < x.ShiftEnd) ||
                             (end > x.ShiftStart && end <= x.ShiftEnd) ||
                             (start <= x.ShiftStart && end >= x.ShiftEnd)))
                .Include(x => x.ClientSite)
                .FirstOrDefaultAsync();
        }
        //p7-RolloverOverlapFix-end

        //p7-PayRateOverwriteFix (12 Oct 2026, PR #1845): removed the "decimal? payRate = null" parameter that sat
        // after adhocOffsiteText. REVERT: add ", decimal? payRate = null" back before "bool ignoreUnavailability".
        // Full revert list for this fix: DbScript/383_Create_Table_PayRatesHist.sql, "HOW TO REVERT".
        public async Task<IActionResult> OnPostAddShift(int groupId, int siteId, DateTime start, DateTime end, int? guardId, string providerName, int? payRateId, int? shiftId, int? callsignId, int? reliefGuardId, string reliefProviderName, string reliefReason, string reliefReasonOther, string shiftType, int? status, string adhocOffsiteText, bool ignoreUnavailability = false, string allowanceIds = null, bool allowancesSubmitted = false)
        {
            // P9 Issue 33 (steps 4-5): allowanceIds = comma list of Allowances.Id picked in the popup.
            // Only applied when allowancesSubmitted is true, so other callers (drag/copy, split, status
            // changes) that don't send allowances leave the shift's allowances as they are.

            //p7-PayRateOverwriteFix-start (12 Oct 2026, Dileep, PR #1845)
            // A shift save must NEVER change the master pay rate.
            //
            // WHAT WAS HERE: since 11 May 2026 (commit 24adf0ae) this handler took a "payRate" value from
            // the shift popup and copied it into PayRates.GuardPayRate - the MASTER rate shared by every
            // guard and every shift on that Rate Profile. A shift only stores PayRateId, so there was
            // nowhere per-shift for the value to go; one shift save changed pay for everyone.
            //
            // WHAT IT BROKE: on 10 Oct 2026 Guard Pay for "Prixcar - Sat (2026)" went to $0.00 on live and
            // guards were paid wrong (reported by Bruno, CityWatch). Shift 12072 (Webb Dock, Sat 10 Oct
            // 18:00, guard relieved by GroupOne only) was saved twice with "no major changes" just
            // before. Since PR #1841 (8 Oct) a company-only relief shift shows a $0
            // rate on purpose, and the Guard Roster popup posts that hidden card rate back on save /
            // drag-copy - so this line wrote $0 into the master rate with nobody typing anything. The
            // Booking popup did the same if a plain number was typed into its Pay Rate box.
            // Reproduced on test.c4i-system.com 12 Oct: $40 rate -> shift saved with "0" -> master $0.00.
            //
            // NOW: the popups only DISPLAY the profile's rate. Master rates change only in
            // Admin > Settings > HR Settings > Pay Rates, and every change is recorded with who/when/
            // old/new in PayRatesHist (DbScript 383, History button on that grid).
            //
            // REVERT (not recommended - brings the $0 bug back): restore the parameter above and this block:
            //   if (payRateId.HasValue && payRate.HasValue)
            //   {
            //       var pr = await _context.PayRates.FindAsync(payRateId.Value);
            //       if (pr != null && pr.GuardPayRate != payRate.Value)
            //       {
            //           pr.GuardPayRate = payRate.Value;
            //           // No need for separate save here, it will be saved with the shift
            //       }
            //   }
            //p7-PayRateOverwriteFix-end

            // Lock Check (P9 Issue 65: linked to week STATUS, not calendar month)
            var addShiftLockMessage = await GetWeekStatusLockMessageAsync(siteId, start);
            if (addShiftLockMessage != null)
            {
                return new JsonResult(new { success = false, message = addShiftLockMessage });
            }

            // Validation: Time range check (00:01 - 23:59)
            if (start.TimeOfDay == TimeSpan.Zero || end.TimeOfDay == TimeSpan.Zero)
            {
                return new JsonResult(new { success = false, message = "Time values of 00:00 or 24:00 are not allowed. Minimum value is 00:01 and maximum is 23:59." });
            }

            // Validation 1: Start Date < End Date
            if (start >= end)
            {
                return new JsonResult(new { success = false, message = "Shift End Time must be greater than Start Time." });
            }

            // Validation 2: Guard OR Provider must be selected (Unless Cancelled)
            if (!guardId.HasValue && string.IsNullOrEmpty(providerName) && shiftType != "Cancelled")
            {
                return new JsonResult(new { success = false, message = "Please select a Guard or a Subcontractor Provider." });
            }

            // Validation 3: Conflict Detection (If Guard is selected)
            // If a relief guard or relief provider is assigned, the main guard is not actually working this shift.
            // Therefore, we skip the conflict and unavailability checks for the main guard for this specific shift instance.
            if (guardId.HasValue && !reliefGuardId.HasValue && string.IsNullOrEmpty(reliefProviderName))
            {
                // Issue 83: a shift the guard was released from (relief guard OR company-only relief) is not a clash.
                var conflict = await _context.RosterSchedules
                    .Where(RosterConflictHelper.IsWorkedBy(guardId.Value))
                    .Where(x => !x.IsDeleted && x.Id != (shiftId ?? 0) && x.Status != RosterShiftStatus.Cancelled &&
                                ((start >= x.ShiftStart && start < x.ShiftEnd) ||
                                 (end > x.ShiftStart && end <= x.ShiftEnd) ||
                                 (start <= x.ShiftStart && end >= x.ShiftEnd)))
                    .Include(x => x.ClientSite)
                    .FirstOrDefaultAsync();

                if (conflict != null)
                {
                    var guard = await _context.Guards.FindAsync(guardId);
                    return new JsonResult(new { success = false, message = $"Conflict: Guard {guard.Name} is currently assigned to {conflict.ClientSite.Name} from {conflict.ShiftStart:HH:mm} to {conflict.ShiftEnd:HH:mm}." });
                }

                // Check Guard Unavailability
                var unavailGuard = await _context.GuardUnavailabilities
                    .Where(u => u.GuardId == guardId && start.Date <= u.ToDate.Date && end.Date >= u.FromDate.Date)
                    .FirstOrDefaultAsync();
                
                if (unavailGuard != null && !ignoreUnavailability)
                {
                    var guard = await _context.Guards.FindAsync(guardId);
                    return new JsonResult(new { success = false, isUnavailConflict = true, message = $"{guard.Name} cannot be rostered on as they are marked unavailable during this period (reasons {unavailGuard.Reason}, {unavailGuard.FromDate:dd MMMM yyyy} – {unavailGuard.ToDate:dd MMMM yyyy}). Please select another guard or adjust their HR records." });
                }
            }

            if (reliefGuardId.HasValue)
            {
                var reliefConflict = await _context.RosterSchedules
                    .Where(RosterConflictHelper.IsWorkedBy(reliefGuardId.Value))
                    .Where(x => !x.IsDeleted && x.Id != (shiftId ?? 0) && x.Status != RosterShiftStatus.Cancelled &&
                                ((start >= x.ShiftStart && start < x.ShiftEnd) ||
                                 (end > x.ShiftStart && end <= x.ShiftEnd) ||
                                 (start <= x.ShiftStart && end >= x.ShiftEnd)))
                    .Include(x => x.ClientSite)
                    .FirstOrDefaultAsync();

                if (reliefConflict != null)
                {
                    var guard = await _context.Guards.FindAsync(reliefGuardId);
                    return new JsonResult(new { success = false, message = $"Conflict: Relief Guard {guard.Name} is currently assigned to {reliefConflict.ClientSite.Name} from {reliefConflict.ShiftStart:HH:mm} to {reliefConflict.ShiftEnd:HH:mm}." });
                }

                var unavailRelief = await _context.GuardUnavailabilities
                    .Where(u => u.GuardId == reliefGuardId && start.Date <= u.ToDate.Date && end.Date >= u.FromDate.Date)
                    .FirstOrDefaultAsync();

                if (unavailRelief != null && !ignoreUnavailability)
                {
                    var guard = await _context.Guards.FindAsync(reliefGuardId);
                    return new JsonResult(new { success = false, isUnavailConflict = true, message = $"Relief Guard {guard.Name} cannot be rostered on as they are marked unavailable during this period (reasons {unavailRelief.Reason}, {unavailRelief.FromDate:dd MMMM yyyy} – {unavailRelief.ToDate:dd MMMM yyyy}). Please select another guard or adjust their HR records." });
                }
            }

            if (shiftId.HasValue && shiftId.Value > 0)
            {
                var existing = await _context.RosterSchedules.FindAsync(shiftId.Value);
                if (existing == null) return new JsonResult(new { success = false, message = "Shift not found." });

                // Capture old values for detailed logging
                var oldGuardId = existing.GuardId;
                var oldReliefGuardId = existing.ReliefGuardId;
                var oldStart = existing.ShiftStart;
                var oldEnd = existing.ShiftEnd;
                int oldStatusVal = (int)existing.Status;

                // Update the entity
                existing.ClientSiteId = siteId;
                existing.ShiftStart = start;
                existing.ShiftEnd = end;
                existing.GuardId = guardId;
                existing.ProviderName = providerName;
                existing.ReliefGuardId = reliefGuardId;
                existing.ReliefProviderName = reliefProviderName;
                existing.ReliefReason = reliefReason;
                existing.PayRateId = payRateId;
                existing.CallsignId = callsignId;
                existing.ReliefReasonOther = reliefReasonOther;
                existing.AdhocOffsiteText = adhocOffsiteText;

                var finalShiftType = shiftType;
                var finalStatus = RosterShiftStatus.Pushed;

                if (shiftType == "RegularAccepted") { finalShiftType = "Regular"; finalStatus = RosterShiftStatus.Accepted; }
                else if (shiftType == "AdhocAccepted") { finalShiftType = "Adhoc"; finalStatus = RosterShiftStatus.Accepted; }
                else if (shiftType == "Declined") { finalShiftType = "Regular"; finalStatus = RosterShiftStatus.Declined; }
                else if (shiftType == "Missed") { finalShiftType = "Regular"; finalStatus = RosterShiftStatus.Missed; }
                else if (shiftType == "Cancelled") { finalShiftType = "Regular"; finalStatus = RosterShiftStatus.Cancelled; }
                else if (shiftType == "Adhoc") { finalShiftType = "Adhoc"; finalStatus = RosterShiftStatus.Pushed; }
                else { finalShiftType = "Regular"; finalStatus = RosterShiftStatus.Pushed; }

                existing.ShiftType = finalShiftType;
                existing.Status = finalStatus;



                // 1. Save the actual shift change first
                await _context.SaveChangesAsync();

                // P9 Issue 33: allowances picked in the popup
                var allowancesChanged = allowancesSubmitted && await SaveShiftAllowancesAsync(existing, allowanceIds);

                // Queue web cancellation email if applicable
                if (finalStatus == RosterShiftStatus.Declined || finalStatus == RosterShiftStatus.Cancelled)
                {
                    try
                    {
                        var userName = HttpContext.User.Identity?.Name ?? "Admin";
                        bool isGuard = HttpContext.User.IsInRole("Guard");
                        string cancelledBy = isGuard ? $"Guard|{userName}" : userName;
                        
                        await _alertEmailServices.QueueWebShiftCancellation(existing, "Cancelled via Web Portal", cancelledBy);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to queue web shift cancellation email.");
                    }
                }
                else if ((reliefGuardId.HasValue && oldReliefGuardId != reliefGuardId) || (!string.IsNullOrEmpty(reliefProviderName) && oldReliefGuardId == null))
                {
                    try
                    {
                        var userName = HttpContext.User.Identity?.Name ?? "Admin";
                        await _alertEmailServices.QueueReliefGuardAssigned(existing, userName);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to queue relief guard email.");
                    }
                }
                else
                {
                    try { await _alertEmailServices.RemoveFromQueue(existing); } catch { }
                }

                // 2. Build a detailed change message
                try
                {
                    var changes = new List<string>();
                    if (oldGuardId != guardId) changes.Add("Guard changed");
                    if (oldReliefGuardId != reliefGuardId) 
                    {
                        if (reliefGuardId.HasValue) changes.Add("Relief Guard added");
                        else changes.Add("Relief Guard removed");
                    }
                    if (oldStart != start || oldEnd != end) changes.Add("Time changed");
                    if (oldStatusVal != (int)finalStatus) changes.Add($"Status changed to {finalStatus}");
                    if (allowancesChanged) changes.Add("Allowances changed");

                    string detailedMessage = changes.Count > 0 ? string.Join(", ", changes) : "Shift updated (no major changes)";

                    var userIdString = HttpContext.User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.Sid)?.Value;
                    int? parsedUserId = null;
                    if (!string.IsNullOrEmpty(userIdString) && int.TryParse(userIdString, out int uid))
                    {
                        parsedUserId = uid;
                    }

                    _context.RosterScheduleAuditLogs.Add(new RosterScheduleAuditLog
                    {
                        RosterScheduleId = existing.Id,
                        ActionTime = DateTime.Now,
                        UserId = parsedUserId,
                        ActionSource = "Web",
                        Action = "Edited",
                        Details = detailedMessage,
                        IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                        Platform = Request.Headers["User-Agent"].ToString(),
                        OldStatus = oldStatusVal,
                        NewStatus = (int)existing.Status
                    });
                    await _context.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to create detailed roster audit log for Edit.");
                }
                
                // Real-time broadcast
                var hub = (Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Common.Models.UpdateHub>)HttpContext.RequestServices.GetService(typeof(Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Common.Models.UpdateHub>));
                if (hub != null && guardId.HasValue)
                {
                    await hub.Clients.All.SendAsync("RefreshRoster", guardId.Value.ToString());
                }

                var mobileHub = (Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Data.Services.MobileAppSignalRHub>)HttpContext.RequestServices.GetService(typeof(Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Data.Services.MobileAppSignalRHub>));
                if (mobileHub != null)
                {
                    await mobileHub.Clients.All.SendAsync("RefreshRoster", new { siteId = existing.ClientSiteId });
                }

                return new JsonResult(new { success = true, id = existing.Id });
            }
            else
            {
                var finalShiftType = shiftType;
                var finalStatus = RosterShiftStatus.Pushed;

                if (shiftType == "RegularAccepted") { finalShiftType = "Regular"; finalStatus = RosterShiftStatus.Accepted; }
                else if (shiftType == "AdhocAccepted") { finalShiftType = "Adhoc"; finalStatus = RosterShiftStatus.Accepted; }
                else if (shiftType == "Declined") { finalShiftType = "Regular"; finalStatus = RosterShiftStatus.Declined; }
                else if (shiftType == "Missed") { finalShiftType = "Regular"; finalStatus = RosterShiftStatus.Missed; }
                else if (shiftType == "Cancelled") { finalShiftType = "Regular"; finalStatus = RosterShiftStatus.Cancelled; }
                else if (shiftType == "Adhoc") { finalShiftType = "Adhoc"; finalStatus = RosterShiftStatus.Pushed; }
                else { finalShiftType = "Regular"; finalStatus = RosterShiftStatus.Pushed; }



                var schedule = new RosterSchedule
                {
                    RosterGroupId = groupId,
                    ClientSiteId = siteId,
                    ShiftStart = start,
                    ShiftEnd = end,
                    GuardId = guardId,
                    ProviderName = providerName,
                    ReliefGuardId = reliefGuardId,
                    ReliefProviderName = reliefProviderName,
                    ReliefReason = reliefReason,
                    Status = finalStatus,
                    PayRateId = payRateId,
                    CallsignId = callsignId,
                    ReliefReasonOther = reliefReasonOther,
                    ShiftType = finalShiftType,
                    AdhocOffsiteText = adhocOffsiteText
                };
                _context.RosterSchedules.Add(schedule);
                await _context.SaveChangesAsync();

                // P9 Issue 33: allowances picked in the popup (needs the new shift's Id)
                if (allowancesSubmitted)
                {
                    await SaveShiftAllowancesAsync(schedule, allowanceIds);
                }

                try
                {
                    var userIdString = HttpContext.User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.Sid)?.Value;
                    int? parsedUserId = null;
                    if (!string.IsNullOrEmpty(userIdString) && int.TryParse(userIdString, out int uid))
                    {
                        parsedUserId = uid;
                    }

                    _context.RosterScheduleAuditLogs.Add(new RosterScheduleAuditLog
                    {
                        RosterScheduleId = schedule.Id, // Captured after SaveChanges
                        ActionTime = DateTime.Now,
                        UserId = parsedUserId,
                        ActionSource = "Web",
                        Action = "Created",
                        Details = "Shift created by admin.",
                        IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                        Platform = Request.Headers["User-Agent"].ToString(),
                        OldStatus = null,
                        NewStatus = (int)schedule.Status
                    });
                    await _context.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to create roster audit log for Add.");
                }

                // Real-time broadcast
                var hubNew = (Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Common.Models.UpdateHub>)HttpContext.RequestServices.GetService(typeof(Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Common.Models.UpdateHub>));
                if (hubNew != null && guardId.HasValue)
                {
                    await hubNew.Clients.All.SendAsync("RefreshRoster", guardId.Value.ToString());
                }

                var mobileHubNew = (Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Data.Services.MobileAppSignalRHub>)HttpContext.RequestServices.GetService(typeof(Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Data.Services.MobileAppSignalRHub>));
                if (mobileHubNew != null)
                {
                    await mobileHubNew.Clients.All.SendAsync("RefreshRoster", new { siteId = schedule.ClientSiteId });
                }

                return new JsonResult(new { success = true, id = schedule.Id });
            }
        }

        //P9-Issue47-SundayPush-start
        // ------------------------------------------------------------------------------------------
        // P9 Issue 47 - "Push to tomorrow": move a SUNDAY shift to the next Monday (same times).
        // Called from the Projects grid (right-click a Sunday card, or drag it off the right edge of
        // the Sunday cell). Only the dates move: guard, relief, status, type, pay rate, callsign and
        // allowances stay as they are. Same safety rules as editing a shift by hand:
        //   - neither the Sunday's week nor the Monday's week may be locked (Invoiced/Paid/Cancelled)
        //   - the guard working the shift must not already be rostered at the new time
        //   - guard unavailability on the new day asks for confirmation (ignoreUnavailability)
        // ------------------------------------------------------------------------------------------
        public async Task<IActionResult> OnPostPushShiftToNextDay(int id, bool ignoreUnavailability = false)
        {
            var shift = await _context.RosterSchedules.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
            if (shift == null) return new JsonResult(new { success = false, message = "Shift not found." });

            if (shift.ShiftStart.DayOfWeek != DayOfWeek.Sunday)
                return new JsonResult(new { success = false, message = "Only a Sunday shift can be pushed to the next day." });

            var newStart = shift.ShiftStart.AddDays(1);
            var newEnd = shift.ShiftEnd.AddDays(1);

            var lockMessage = await GetWeekStatusLockMessageAsync(shift.ClientSiteId, shift.ShiftStart)
                              ?? await GetWeekStatusLockMessageAsync(shift.ClientSiteId, newStart);
            if (lockMessage != null) return new JsonResult(new { success = false, message = lockMessage });

            // Who is actually working it - same rule as OnPostAddShift / rollover: a relief guard works it
            // instead of the rostered guard; a company-only relief (provider) frees the rostered guard.
            int? workingGuardId = null;
            if (shift.ReliefGuardId.HasValue) workingGuardId = shift.ReliefGuardId;
            else if (shift.GuardId.HasValue && string.IsNullOrEmpty(shift.ReliefProviderName)) workingGuardId = shift.GuardId;

            if (workingGuardId.HasValue)
            {
                var conflict = await FindConflictingShiftAsync(workingGuardId.Value, newStart, newEnd, shift.Id);
                if (conflict != null)
                {
                    var guard = await _context.Guards.FindAsync(workingGuardId.Value);
                    return new JsonResult(new { success = false, message = $"Conflict: Guard {guard?.Name} is already assigned to {conflict.ClientSite?.Name} on {conflict.ShiftStart:ddd dd MMM} from {conflict.ShiftStart:HH:mm} to {conflict.ShiftEnd:HH:mm}." });
                }

                var unavail = await _context.GuardUnavailabilities
                    .Where(u => u.GuardId == workingGuardId && newStart.Date <= u.ToDate.Date && newEnd.Date >= u.FromDate.Date)
                    .FirstOrDefaultAsync();
                if (unavail != null && !ignoreUnavailability)
                {
                    var guard = await _context.Guards.FindAsync(workingGuardId.Value);
                    return new JsonResult(new { success = false, isUnavailConflict = true, message = $"{guard?.Name} is marked unavailable during this period (reasons {unavail.Reason}, {unavail.FromDate:dd MMMM yyyy} – {unavail.ToDate:dd MMMM yyyy})." });
                }
            }

            var oldStart = shift.ShiftStart;
            shift.ShiftStart = newStart;
            shift.ShiftEnd = newEnd;
            await _context.SaveChangesAsync();

            try
            {
                var userIdString = HttpContext.User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.Sid)?.Value;
                int? parsedUserId = int.TryParse(userIdString, out int uid) ? uid : (int?)null;

                _context.RosterScheduleAuditLogs.Add(new RosterScheduleAuditLog
                {
                    RosterScheduleId = shift.Id,
                    ActionTime = DateTime.Now,
                    UserId = parsedUserId,
                    ActionSource = "Web",
                    Action = "Edited",
                    Details = $"Time changed: pushed from {oldStart:ddd dd MMM yyyy} to {newStart:ddd dd MMM yyyy} (Push to tomorrow).",
                    IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                    Platform = Request.Headers["User-Agent"].ToString(),
                    OldStatus = (int)shift.Status,
                    NewStatus = (int)shift.Status
                });
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create roster audit log for Push to tomorrow.");
            }

            // Real-time broadcast - same as editing a shift
            try
            {
                var hub = (Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Common.Models.UpdateHub>)HttpContext.RequestServices.GetService(typeof(Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Common.Models.UpdateHub>));
                if (hub != null && shift.GuardId.HasValue)
                    await hub.Clients.All.SendAsync("RefreshRoster", shift.GuardId.Value.ToString());

                var mobileHub = (Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Data.Services.MobileAppSignalRHub>)HttpContext.RequestServices.GetService(typeof(Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Data.Services.MobileAppSignalRHub>));
                if (mobileHub != null)
                    await mobileHub.Clients.All.SendAsync("RefreshRoster", new { siteId = shift.ClientSiteId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to broadcast roster refresh after Push to tomorrow.");
            }

            return new JsonResult(new { success = true, id = shift.Id, newDate = newStart.ToString("ddd dd MMM yyyy") });
        }
        //P9-Issue47-SundayPush-end

        // ------------------------------------------------------------------------------------------
        // P9 Issue 33 (steps 4-5) - Allowances on a shift (Add/Edit Shift > Allowances).
        // ------------------------------------------------------------------------------------------

        /// <summary>Allowances that can be picked in the shift popup (Admin > Settings > HR Settings > Allowances).</summary>
        public JsonResult OnGetSearchAllowances()
        {
            var results = _configDataProvider.GetAllowances()
                .Select(a => new
                {
                    id = a.Id,
                    description = a.Description,
                    fq = a.FQ ?? "",
                    rate = a.GuardPayRate,
                    sellRate = a.SellRateToClient
                })
                .ToList();
            return new JsonResult(new { results });
        }

        /// <summary>Allowances saved on one shift, for the Edit Shift popup. Includes ones since removed from the master list.</summary>
        public async Task<JsonResult> OnGetShiftAllowances(int shiftId)
        {
            var results = await _context.RosterScheduleAllowances
                .Where(x => x.RosterScheduleId == shiftId)
                .OrderBy(x => x.Allowance.Description)
                .Select(x => new
                {
                    id = x.AllowanceId,
                    description = x.Allowance.Description,
                    fq = x.Allowance.FQ ?? "",
                    rate = x.Allowance.GuardPayRate,
                    sellRate = x.Allowance.SellRateToClient
                })
                .ToListAsync();
            return new JsonResult(new { results });
        }

        /// <summary>
        /// Makes the shift's allowances exactly the ones picked (each allowance once only).
        /// A "Per week" allowance is paid once a week, but is shown on every day the guard works:
        /// adding one also tags the guard's other Mon-Fri shifts at the same site in the same roster
        /// week, and removing one takes it off them again. RosterAllowanceHelper pays it only once.
        /// Returns true when anything on this shift changed.
        /// </summary>
        private async Task<bool> SaveShiftAllowancesAsync(RosterSchedule shift, string allowanceIds)
        {
            var requestedIds = (allowanceIds ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(x => int.TryParse(x, out var id) ? id : 0)
                .Where(id => id > 0)
                .Distinct()
                .ToList();

            var current = await _context.RosterScheduleAllowances
                .Where(x => x.RosterScheduleId == shift.Id)
                .ToListAsync();
            var currentIds = current.Select(x => x.AllowanceId).ToHashSet();

            // Only real allowances; a removed (IsDeleted) one may stay if the shift already had it.
            var involvedIds = requestedIds.Union(currentIds).ToList();
            var masters = await _context.Allowances
                .Where(a => involvedIds.Contains(a.Id))
                .Select(a => new { a.Id, a.FQ, a.IsDeleted })
                .ToListAsync();
            var keepIds = masters
                .Where(a => requestedIds.Contains(a.Id) && (!a.IsDeleted || currentIds.Contains(a.Id)))
                .Select(a => a.Id)
                .ToHashSet();

            var removed = current.Where(x => !keepIds.Contains(x.AllowanceId)).ToList();
            var addedIds = keepIds.Where(id => !currentIds.Contains(id)).ToList();
            if (removed.Count == 0 && addedIds.Count == 0) return false;

            _context.RosterScheduleAllowances.RemoveRange(removed);
            foreach (var id in addedIds)
            {
                _context.RosterScheduleAllowances.Add(new RosterScheduleAllowance { RosterScheduleId = shift.Id, AllowanceId = id });
            }

            // Per week: copy to / remove from the guard's other shifts this roster week at this site.
            var weeklyIds = masters.Where(a => RosterAllowanceHelper.IsWeekly(a.FQ)).Select(a => a.Id).ToHashSet();
            var weeklyAdded = addedIds.Where(weeklyIds.Contains).ToList();
            var weeklyRemoved = removed.Select(x => x.AllowanceId).Where(weeklyIds.Contains).ToList();
            // The guard who works the shift; a company-only relief has no guard to carry it.
            var workerGuardId = shift.ReliefGuardId
                ?? (RosterPayHelper.IsCompanyOnlyRelief(shift) ? null : shift.GuardId);

            if (workerGuardId.HasValue && (weeklyAdded.Count > 0 || weeklyRemoved.Count > 0))
            {
                var weekStart = StartOfWeek(shift.ShiftStart, GetFirstDayOfWeek());
                var weekEnd = weekStart.AddDays(7);
                var siblings = await _context.RosterSchedules
                    .Where(RosterConflictHelper.IsWorkedBy(workerGuardId.Value))
                    .Where(x => !x.IsDeleted && x.Id != shift.Id && x.ClientSiteId == shift.ClientSiteId &&
                                x.ShiftStart >= weekStart && x.ShiftStart < weekEnd)
                    .Select(x => new { x.Id, x.ShiftStart })
                    .ToListAsync();

                if (siblings.Count > 0)
                {
                    var siblingIds = siblings.Select(x => x.Id).ToList();
                    var weeklyChanged = weeklyAdded.Concat(weeklyRemoved).ToList();
                    var siblingRows = await _context.RosterScheduleAllowances
                        .Where(x => siblingIds.Contains(x.RosterScheduleId) && weeklyChanged.Contains(x.AllowanceId))
                        .ToListAsync();

                    _context.RosterScheduleAllowances.RemoveRange(siblingRows.Where(x => weeklyRemoved.Contains(x.AllowanceId)));

                    var weekdaySiblings = siblings.Where(x => x.ShiftStart.DayOfWeek != DayOfWeek.Saturday && x.ShiftStart.DayOfWeek != DayOfWeek.Sunday);
                    foreach (var sibling in weekdaySiblings)
                    {
                        foreach (var id in weeklyAdded)
                        {
                            if (!siblingRows.Any(x => x.RosterScheduleId == sibling.Id && x.AllowanceId == id))
                            {
                                _context.RosterScheduleAllowances.Add(new RosterScheduleAllowance { RosterScheduleId = sibling.Id, AllowanceId = id });
                            }
                        }
                    }
                }
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public JsonResult OnGetSearchPayRates(string search, int? groupId, int? id)
        {
            var query = _context.PayRates.Include(x => x.PayRateGroup).Where(x => !x.IsDeleted);

            if (id.HasValue)
            {
                query = query.Where(x => x.Id == id.Value);
            }
            else
            {
                if (!string.IsNullOrEmpty(search))
                    query = query.Where(x => x.Description.Contains(search));
                
                if (groupId.HasValue)
                    query = query.Where(x => x.PayRateGroupId == groupId);
            }

            var rates = query.Select(x => new
            {
                id = x.Id,
                text = x.Description,
                guardPayRate = x.GuardPayRate,
                groupId = x.PayRateGroupId,
                groupName = x.PayRateGroup != null ? x.PayRateGroup.Name : "No Group"
            }).ToList();

            return new JsonResult(new { results = rates });
        }

        public JsonResult OnGetSearchPayRateGroups(string search, int? siteId)
        {
            var query = _context.PayRateGroups.Where(x => !x.IsDeleted);

            if (siteId.HasValue)
            {
                // Filter by site assignment if it exists
                var assignedGroupIds = _context.PayRateGroupSites
                    .Where(x => x.ClientSiteId == siteId.Value)
                    .Select(x => x.PayRateGroupId)
                    .ToList();

                if (assignedGroupIds.Any())
                {
                    query = query.Where(x => assignedGroupIds.Contains(x.Id));
                }
            }

            var groups = query
                .Where(x => string.IsNullOrEmpty(search) || x.Name.Contains(search))
                .OrderBy(x => x.Name)
                .Select(x => new
                {
                    id = x.Id,
                    text = x.Name
                })
                .ToList();

            return new JsonResult(new { results = groups });
        }

        public async Task<JsonResult> OnGetSiteDefaultAssignment(int siteId)
        {
            var assignment = await _context.PayRateGroupSites
                .Where(x => x.ClientSiteId == siteId)
                .Include(x => x.PayRateGroup)
                .FirstOrDefaultAsync();

            if (assignment != null && assignment.PayRateGroup != null)
            {
                return new JsonResult(new { 
                    success = true, 
                    groupId = assignment.PayRateGroup.Id, 
                    groupName = assignment.PayRateGroup.Name 
                });
            }

            return new JsonResult(new { success = false });
        }

        public async Task<IActionResult> OnPostUpdateStatus(int id, int status)
        {
            var schedule = await _context.RosterSchedules.FindAsync(id);
            if (schedule != null)
            {
                // Lock Check (P9 Issue 65: linked to week STATUS, not calendar month)
                var updateLockMessage = await GetWeekStatusLockMessageAsync(schedule.ClientSiteId, schedule.ShiftStart);
                if (updateLockMessage != null)
                {
                    return new JsonResult(new { success = false, message = updateLockMessage });
                }

                schedule.Status = (RosterShiftStatus)status;
                await _context.SaveChangesAsync();

                // Real-time broadcast
                var hub = (Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Common.Models.UpdateHub>)HttpContext.RequestServices.GetService(typeof(Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Common.Models.UpdateHub>));
                if (hub != null && schedule.GuardId.HasValue)
                {
                    await hub.Clients.All.SendAsync("RefreshRoster", schedule.GuardId.Value.ToString());
                }

                var mobileHub = (Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Data.Services.MobileAppSignalRHub>)HttpContext.RequestServices.GetService(typeof(Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Data.Services.MobileAppSignalRHub>));
                if (mobileHub != null)
                {
                    await mobileHub.Clients.All.SendAsync("RefreshRoster", new { siteId = schedule.ClientSiteId });
                }
            }
            return new JsonResult(new { success = true });
        }

        public async Task<IActionResult> OnPostDeleteShift(int id)
        {
            var schedule = await _context.RosterSchedules.FindAsync(id);
            if (schedule != null)
            {
                // Lock Check (P9 Issue 65: linked to week STATUS, not calendar month)
                var deleteLockMessage = await GetWeekStatusLockMessageAsync(schedule.ClientSiteId, schedule.ShiftStart);
                if (deleteLockMessage != null)
                {
                    return new JsonResult(new { success = false, message = deleteLockMessage });
                }

                int oldStatusVal = (int)schedule.Status;
                schedule.IsDeleted = true;

                // 1. Save the actual shift deletion first
                await _context.SaveChangesAsync();

                // 2. Separately try to log the audit entry
                try
                {
                    var userIdString = HttpContext.User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.Sid)?.Value;
                    int? parsedUserId = null;
                    if (!string.IsNullOrEmpty(userIdString) && int.TryParse(userIdString, out int uid))
                    {
                        parsedUserId = uid;
                    }

                    _context.RosterScheduleAuditLogs.Add(new RosterScheduleAuditLog
                    {
                        RosterScheduleId = schedule.Id,
                        ActionTime = DateTime.Now,
                        UserId = parsedUserId,
                        ActionSource = "Web",
                        Action = "Deleted",
                        Details = "Shift was deleted by admin.",
                        IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                        Platform = Request.Headers["User-Agent"].ToString(),
                        OldStatus = oldStatusVal,
                        NewStatus = null
                    });
                    await _context.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to create roster audit log for Delete.");
                }

                var mobileHub = (Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Data.Services.MobileAppSignalRHub>)HttpContext.RequestServices.GetService(typeof(Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Data.Services.MobileAppSignalRHub>));
                if (mobileHub != null)
                {
                    await mobileHub.Clients.All.SendAsync("RefreshRoster", new { siteId = schedule.ClientSiteId });
                }
            }
            return new JsonResult(new { success = true });
        }

        public JsonResult OnGetSearchGuards(string search, int? siteId)
        {
            var providerList = _viewDataService.ProviderList;
            var query = _context.Guards.Where(x => x.IsActive);

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(x => x.Name.Contains(search) || (x.SecurityNo != null && x.SecurityNo.Contains(search)));
            }

            if (siteId.HasValue && siteId.Value > 0)
            {
                var limitDate = DateTime.Now.AddDays(-120);
                var siteGuardIds = _context.GuardLogins
                    .Where(x => x.ClientSiteId == siteId.Value && x.LoginDate >= limitDate)
                    .Select(x => x.GuardId)
                    .Distinct()
                    .ToList();

                if (siteGuardIds.Any())
                {
                    query = query.Where(x => siteGuardIds.Contains(x.Id));
                }
            }

            var guards = query
                .Select(x => new {
                    id = x.Id,
                    text = x.Name + (string.IsNullOrEmpty(x.SecurityNo) ? "" : " - " + x.SecurityNo),
                    license = x.SecurityNo ?? "N/A",
                    state = x.State ?? "N/A",
                    provider = x.Provider ?? "N/A"
                })
                .ToList()
                .Select(g =>
                {
                    var pId = providerList
                        .FirstOrDefault(p => string.Equals(p.Text, g.provider, StringComparison.OrdinalIgnoreCase))?.Value;

                    return new
                    {
                        id = g.id,
                        text = g.text,
                        license = g.license,
                        state = g.state,
                        provider = g.provider,
                        providerId = pId // Add ProviderId to response
                    };
                })
                .ToList();

            return new JsonResult(new { results = guards });
        }

        public JsonResult OnGetSearchCallsigns(string search, int? siteId)
        {
            var query = _context.IncidentReportFields
                .Where(x => x.TypeId == ReportFieldType.CallSign);

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(x => x.Name.Contains(search));
            }

            var results = query
                .Select(x => new {
                    id = x.Id,
                    text = x.Name
                })
                .ToList();

            return new JsonResult(new { results = results });
        }

        public async Task<IActionResult> OnPostDeleteGroup(int groupId)
        {
            var group = await _context.RosterGroups.FindAsync(groupId);
            if (group != null)
            {
                // Delete all associated data
                var sites = await _context.RosterGroupSites.Where(x => x.RosterGroupId == groupId).ToListAsync();
                _context.RosterGroupSites.RemoveRange(sites);

                var schedules = await _context.RosterSchedules.Where(x => x.RosterGroupId == groupId).ToListAsync();
                _context.RosterSchedules.RemoveRange(schedules);

                _context.RosterGroups.Remove(group);
                await _context.SaveChangesAsync();
                return new JsonResult(new { success = true });
            }
            return new JsonResult(new { success = false, message = "Project not found." });
        }

        public async Task<IActionResult> OnPostEditGroup(int groupId, string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return new JsonResult(new { success = false, message = "Project name is required." });
            }

            var group = await _context.RosterGroups.FindAsync(groupId);
            if (group != null)
            {
                group.Name = name;
                await _context.SaveChangesAsync();
                return new JsonResult(new { success = true });
            }
            return new JsonResult(new { success = false, message = "Project not found." });
        }

        public async Task<IActionResult> OnPostCreateGroup(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return new JsonResult(new { success = false, message = "Project name is required." });
            }

            var group = new RosterGroup
            {
                Name = name,
                IsDeleted = false
            };

            _context.RosterGroups.Add(group);
            await _context.SaveChangesAsync();

            return new JsonResult(new { success = true, id = group.Id });
        }

        public async Task<IActionResult> OnGetDownloadPdf(int? groupId, int? binderId, DateTime startDate, int weeks = 1, bool includeFinancials = false, bool includeSuppliers = false, string rateType = "guard")
        {
            byte[] pdfBytes = null;
            string fileName = "";

            if (binderId.HasValue && binderId.Value > 0)
            {
                pdfBytes = await _rosterReportGenerator.GenerateBinderRosterPdfAsync(binderId.Value, startDate, weeks, includeFinancials, includeSuppliers, rateType);
                var binderName = await _context.RosterBinders.Where(x => x.Id == binderId.Value).Select(x => x.Name).FirstOrDefaultAsync();
                fileName = $"Roster_Group_{binderName}_{startDate:yyyyMMdd}.pdf";
            }
            else if (groupId.HasValue && groupId.Value > 0)
            {
                pdfBytes = await _rosterReportGenerator.GenerateRosterPdfAsync(groupId.Value, startDate, weeks, includeFinancials, includeSuppliers, rateType);
                var groupName = await _context.RosterGroups.Where(x => x.Id == groupId.Value).Select(x => x.Name).FirstOrDefaultAsync();
                fileName = $"Roster_{groupName}_{startDate:yyyyMMdd}.pdf";
            }

            if (pdfBytes != null)
            {
                return File(pdfBytes, "application/pdf", fileName);
            }
            return NotFound();
        }

        public JsonResult OnGetSearchBinders(string search)
        {
            var binders = _context.RosterBinders
                .Where(x => !x.IsDeleted && (string.IsNullOrEmpty(search) || x.Name.Contains(search)))
                .OrderBy(x => x.Name)
                .Select(x => new { id = x.Id, text = x.Name })
                .ToList();

            return new JsonResult(new { results = binders });
        }

        public async Task<JsonResult> OnGetLoadBinderRoster(int binderId, DateTime startDate)
        {
            this.StartDate = startDate;
            this.EndDate = startDate.AddDays(6);
            PopulateWeeklyHolidays();

            var endDate = startDate.AddDays(6).AddDays(1).AddSeconds(-1);

            var binderProjects = await _context.RosterBinderProjects
                .Where(x => x.RosterBinderId == binderId)
                .Include(x => x.RosterGroup)
                .ToListAsync();

            var projectIds = binderProjects.Select(bp => bp.RosterGroupId).ToList();

            var schedules = await _context.RosterSchedules
                .Where(x => projectIds.Contains(x.RosterGroupId) && !x.IsDeleted && x.ShiftStart >= startDate && x.ShiftStart <= endDate)
                .Include(x => x.Guard)
                .Include(x => x.ReliefGuard)
                .Include(x => x.Callsign)
                .Include(x => x.PayRate)
                .ToListAsync();

            // P9 Issue 33: allowances per shift, costed separately from the shift pay
            var allowanceMap = await RosterAllowanceHelper.LoadForShiftsAsync(_context, schedules, startDate);

            var rosterData = new List<object>();

            foreach (var bp in binderProjects.OrderBy(x => x.SortOrder).ThenBy(x => x.Id))
            {
                var groupSites = await _context.RosterGroupSites
                    .Where(x => x.RosterGroupId == bp.RosterGroupId)
                    .Include(x => x.ClientSite)
                    .ThenInclude(x => x.ClientType)
                    .ToListAsync();

                // Binder Site Status Sync
                // Retrieves site-specific statuses for the binder/group view to ensure consistency with single project views.
                var groupSiteIds = groupSites.Select(gs => gs.ClientSiteId).ToList();
                var groupWeekStatuses = await _context.RosterSiteWeekStatuses
                    .Where(x => groupSiteIds.Contains(x.ClientSiteId) && x.StartDate == startDate)
                    .ToListAsync();

                var projectSites = groupSites.Select(gs => new
                {
                    siteId = gs.ClientSiteId,
                    siteName = gs.ClientSite.Name,
                    clientTypeName = gs.ClientSite.ClientType?.Name ?? "N/A",
                    // Display status indicator in Binder grid
                    status = groupWeekStatuses.FirstOrDefault(ws => ws.ClientSiteId == gs.ClientSiteId)?.Status ?? "Live",
                    projectId = bp.RosterGroupId,
                    projectName = bp.RosterGroup.Name,
                    isPublicHoliday = GetPublicHolidayFlags(gs.ClientSite.State, startDate),
                    publicHolidayReasons = GetPublicHolidayReasons(gs.ClientSite.State, startDate),
                    days = Enumerable.Range(0, 7).Select(dayOffset =>
                    {
                        var targetDate = startDate.AddDays(dayOffset);
                        // Same continuous-block ordering as the Projects grid so back-to-back
                        // shifts of one guard are not split apart by another guard. See RosterShiftSorter.
                        return RosterShiftSorter.OrderByContinuousBlocks(
                                schedules.Where(s => s.RosterGroupId == bp.RosterGroupId && s.ClientSiteId == gs.ClientSiteId && s.ShiftStart.Date == targetDate.Date))
                            .Select(s => new
                            {
                                id = s.Id,
                                guardId = s.GuardId,
                                guardName = s.GuardId.HasValue ? s.Guard.Name : (s.ProviderName ?? "Unassigned"),
                                guardLicense = s.GuardId.HasValue ? (s.Guard.SecurityNo ?? "N/A") : "External",
                                guardState = s.GuardId.HasValue ? (s.Guard.State ?? "N/A") : "N/A",
                                guardMobile = s.GuardId.HasValue ? (s.Guard.Mobile ?? "N/A") : "N/A",
                                guardProvider = !string.IsNullOrEmpty(s.ProviderName) ? s.ProviderName : (s.GuardId.HasValue ? (s.Guard.Provider ?? "N/A") : "N/A"),
                                providerName = s.ProviderName,
                                payRateId = s.PayRateId,
                                payRateName = s.PayRate != null ? s.PayRate.Description : "N/A",
                                shiftStart = s.ShiftStart.ToString("HH:mm"),
                                shiftEnd = s.ShiftEnd.ToString("HH:mm"),
                                callsignId = s.CallsignId,
                                callsignName = s.Callsign?.Name ?? "",
                                status = (int)s.Status,
                                durationHours = DateTimeHelper.CalculateDisplayDuration(s.ShiftStart, s.ShiftEnd),
                                payRate = RosterPayHelper.GetGuardPayRate(s),
                                sellRate = RosterPayHelper.GetSellRate(s),
                                reliefGuardId = s.ReliefGuardId,
                                reliefGuardName = s.ReliefGuard?.Name ?? "",
                                reliefGuardLicense = s.ReliefGuardId.HasValue ? (s.ReliefGuard.SecurityNo ?? "N/A") : "",
                                reliefProviderName = s.ReliefProviderName ?? "",
                                reliefReason = s.ReliefReason ?? "",
                                reliefReasonOther = s.ReliefReasonOther ?? "",
                                shiftType = s.ShiftType ?? "Regular",
                                adhocOffsiteText = s.AdhocOffsiteText ?? "",
                                allowances = allowanceMap[s.Id]
                            })
                            .ToList();
                    }).ToList()
                }).ToList();

                rosterData.Add(new { 
                    projectName = bp.RosterGroup.Name, 
                    projectId = bp.RosterGroupId, 
                    sites = projectSites,
                    projectStatus = projectSites.FirstOrDefault()?.status ?? "Live"
                });
            }

            return new JsonResult(new { results = rosterData });
        }

        public async Task<IActionResult> OnPostCreateBinder(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return new JsonResult(new { success = false, message = "Group name is required." });
            }

            var exists = await _context.RosterBinders.AnyAsync(x => x.Name == name.Trim() && !x.IsDeleted);
            if (exists)
            {
                return new JsonResult(new { success = false, message = "A group with this name already exists." });
            }

            var binder = new RosterBinder
            {
                Name = name.Trim(),
                IsDeleted = false
            };

            _context.RosterBinders.Add(binder);
            await _context.SaveChangesAsync();

            return new JsonResult(new { success = true, id = binder.Id });
        }

        public async Task<IActionResult> OnPostEditBinder(int binderId, string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return new JsonResult(new { success = false, message = "Group name is required." });
            }

            var exists = await _context.RosterBinders.AnyAsync(x => x.Name == name.Trim() && x.Id != binderId && !x.IsDeleted);
            if (exists)
            {
                return new JsonResult(new { success = false, message = "A group with this name already exists." });
            }

            var binder = await _context.RosterBinders.FindAsync(binderId);
            if (binder != null)
            {
                binder.Name = name.Trim();
                await _context.SaveChangesAsync();
                return new JsonResult(new { success = true });
            }
            return new JsonResult(new { success = false, message = "Group not found." });
        }

        public async Task<IActionResult> OnPostDeleteBinder(int binderId)
        {
            var binder = await _context.RosterBinders.FindAsync(binderId);
            if (binder != null)
            {
                var projects = await _context.RosterBinderProjects.Where(x => x.RosterBinderId == binderId).ToListAsync();
                _context.RosterBinderProjects.RemoveRange(projects);

                _context.RosterBinders.Remove(binder);
                await _context.SaveChangesAsync();
                return new JsonResult(new { success = true });
            }
            return new JsonResult(new { success = false, message = "Group not found." });
        }

        public async Task<IActionResult> OnPostAddProjectToBinder(int binderId, int projectId)
        {
            var projectExists = await _context.RosterGroups.AnyAsync(x => x.Id == projectId && !x.IsDeleted);
            if (!projectExists)
            {
                return new JsonResult(new { success = false, message = "Project not found or already deleted." });
            }

            var exists = await _context.RosterBinderProjects.AnyAsync(x => x.RosterBinderId == binderId && x.RosterGroupId == projectId);
            if (!exists)
            {
                var maxSortOrder = await _context.RosterBinderProjects
                    .Where(x => x.RosterBinderId == binderId)
                    .Select(x => (int?)x.SortOrder)
                    .MaxAsync() ?? 0;

                _context.RosterBinderProjects.Add(new RosterBinderProject
                {
                    RosterBinderId = binderId,
                    RosterGroupId = projectId,
                    SortOrder = maxSortOrder + 1
                });
                await _context.SaveChangesAsync();
                return new JsonResult(new { success = true });
            }
            return new JsonResult(new { success = false, message = "This project is already added to this group." });
        }

        public async Task<IActionResult> OnPostDeleteProjectFromBinder(int binderId, int projectId)
        {
            var item = await _context.RosterBinderProjects.FirstOrDefaultAsync(x => x.RosterBinderId == binderId && x.RosterGroupId == projectId);
            if (item != null)
            {
                _context.RosterBinderProjects.Remove(item);
                await _context.SaveChangesAsync();
                return new JsonResult(new { success = true });
            }
            return new JsonResult(new { success = false, message = "Project not found in group." });
        }

        public async Task<IActionResult> OnPostCheckFutureData(int groupId, DateTime startDate, string option, int weeks = 1)
        {
            try
            {
                // P9 Issue 22: the source is the whole displayed period (1, 2 or 4 weeks)
                weeks = NormaliseWeeks(weeks);
                var periodDays = 7 * weeks;
                var endDate = startDate.AddDays(periodDays);
                var hasSourceData = await _context.RosterSchedules
                    .AnyAsync(x => x.RosterGroupId == groupId && !x.IsDeleted && x.ShiftStart >= startDate && x.ShiftStart < endDate);

                // Month/Year limits are based on the month/year the FIRST TARGET week starts in,
                // not the current week's start date. Otherwise rolling over from the last week of
                // a month (or a week spanning two months, e.g. 29 Jun - 05 Jul) finds zero target
                // weeks and silently copies nothing. Must stay in sync with OnPostRolloverRoster.
                var targetStart = startDate.AddDays(periodDays);

                DateTime copyUntil;
                if (option == "NextWeek") copyUntil = targetStart.AddDays(periodDays); // next period
                else if (option == "Month") copyUntil = new DateTime(targetStart.Year, targetStart.Month, 1).AddMonths(1);
                else if (option == "Year") copyUntil = new DateTime(targetStart.Year, 12, 31).AddDays(1);
                else return new JsonResult(new { success = false, message = "Invalid option." });

                var hasData = await _context.RosterSchedules
                    .Where(x => x.RosterGroupId == groupId && !x.IsDeleted && x.ShiftStart >= targetStart && x.ShiftStart < copyUntil)
                    .AnyAsync();

                return new JsonResult(new { success = true, hasSourceData, hasData });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking future roster data");
                return new JsonResult(new { success = false, message = "An error occurred checking future data." });
            }
        }

        public async Task<IActionResult> OnPostRolloverRoster(int groupId, DateTime startDate, string option, bool eraseFuture = false, bool clearNames = false, int weeks = 1)
        {
            // P9 Issue 22: rollover copies the whole displayed period - 1 week (Weekly), 2 (Fortnight)
            // or 4 (Monthly). Target week k (counted from the end of the period) copies source week
            // k mod weeks, so the period repeats as a block. weeks = 1 is exactly the old behaviour.
            weeks = NormaliseWeeks(weeks);
            var periodDays = 7 * weeks;

            //p7-RolloverOverlapFix-start
            // Tracking for the three rollover fixes: shifts skipped because the guard was already
            // rostered, shifts queued in this run (not yet in the database), shifts created/erased so
            // they can be audit-logged, and the sites to tell open screens to refresh.
            var rolloverSkipped = new List<string>();
            var rolloverPendingShifts = new List<(int GuardId, DateTime Start, DateTime End)>();
            var rolloverCreatedShifts = new List<RosterSchedule>();
            var rolloverErasedShiftIds = new List<int>();
            var rolloverAffectedSiteIds = new HashSet<int>();
            //p7-RolloverOverlapFix-end

            try
            {
                var endDate = startDate.AddDays(periodDays);
                var sourceSchedules = await _context.RosterSchedules
                    .Where(x => x.RosterGroupId == groupId && !x.IsDeleted && x.ShiftStart >= startDate && x.ShiftStart < endDate)
                    .ToListAsync();

                var today = DateTime.Today;
                var firstDayOfCurrentMonth = new DateTime(today.Year, today.Month, 1);

                // First week that receives copies. Month/Year limits below are based on the
                // month/year THIS week starts in (not the current week's start date), so rolling
                // over from the last week of a month - or a week spanning two months, e.g.
                // 29 Jun - 05 Jul - fills the month the copy lands in instead of silently copying
                // nothing. Mid-month rollovers are unaffected (target week is in the same month).
                // Must stay in sync with OnPostCheckFutureData.
                var targetStart = startDate.AddDays(periodDays);

                DateTime copyUntil;
                if (option == "NextWeek")
                {
                    // Next period (next week / fortnight / 4 weeks)
                    copyUntil = targetStart.AddDays(periodDays);
                }
                else if (option == "Month")
                {
                    // End of the month the first target week starts in
                    copyUntil = new DateTime(targetStart.Year, targetStart.Month, 1).AddMonths(1);
                }
                else if (option == "Year")
                {
                    // End of the year the first target week starts in
                    copyUntil = new DateTime(targetStart.Year, 12, 31).AddDays(1);
                }
                else
                {
                    return new JsonResult(new { success = false, message = "Invalid option." });
                }

                var targetWeeks = new List<DateTime>();
                var currentTargetStart = targetStart;

                if (eraseFuture)
                {
                    var shiftsToDelete = await _context.RosterSchedules
                        .Where(x => x.RosterGroupId == groupId && !x.IsDeleted && x.ShiftStart >= targetStart && x.ShiftStart < copyUntil)
                        .ToListAsync();
                    
                    // Do not delete shifts that are in previous/locked months.
                    // P9 Issue 65 NOTE: this date safeguard is intentionally KEPT even though
                    // single-shift editing is now status-based. Rollover "erase future" is a bulk
                    // operation; keeping the date guard prevents it from silently wiping past
                    // weeks (e.g. already invoiced ones) in one click.
                    var firstDayOfWeek = GetFirstDayOfWeek();
                    var shiftsAllowedToDelete = shiftsToDelete.Where(x => StartOfWeek(x.ShiftStart, firstDayOfWeek).AddDays(6) >= firstDayOfCurrentMonth).ToList();
                    
                    foreach (var shift in shiftsAllowedToDelete)
                    {
                        shift.IsDeleted = true;
                        //p7-RolloverAuditFix-start
                        // Rollover used to erase shifts silently - no audit row at all, unlike
                        // OnPostDeleteShift which always logs "Deleted". That is why a shift removed
                        // by rollover had zero history and could not be traced. Log it like every
                        // other path does. Wrapped in its own try/catch below so a logging problem can
                        // never break the rollover itself.
                        rolloverErasedShiftIds.Add(shift.Id);
                        rolloverAffectedSiteIds.Add(shift.ClientSiteId);
                        //p7-RolloverAuditFix-end
                    }
                    await _context.SaveChangesAsync();

                    //p7-RolloverAuditFix-start
                    WriteRolloverAuditLogs(rolloverErasedShiftIds, "Deleted", "Shift removed by roster rollover (erase future).");
                    await _context.SaveChangesAsync();
                    //p7-RolloverAuditFix-end
                }

                while (currentTargetStart < copyUntil)
                {
                    targetWeeks.Add(currentTargetStart);
                    currentTargetStart = currentTargetStart.AddDays(7);
                }

                for (int targetIndex = 0; targetIndex < targetWeeks.Count; targetIndex++)
                {
                    var targetWeekStart = targetWeeks[targetIndex];
                    if (targetWeekStart.AddDays(6) < firstDayOfCurrentMonth) continue; // Safety check (kept date-based on purpose - see P9 Issue 65 note above)

                    // P9 Issue 22: which week of the displayed period this target week copies
                    var sourceWeekStart = startDate.AddDays(7 * (targetIndex % weeks));
                    var sourceWeekEnd = sourceWeekStart.AddDays(7);

                    foreach (var source in sourceSchedules.Where(x => x.ShiftStart >= sourceWeekStart && x.ShiftStart < sourceWeekEnd))
                    {
                        var dayOffset = (source.ShiftStart - sourceWeekStart).Days;
                        var newStart = targetWeekStart.AddDays(dayOffset).Add(source.ShiftStart.TimeOfDay);
                        var newEnd = targetWeekStart.AddDays(dayOffset).Add(source.ShiftEnd.TimeOfDay);

                        // Handle overnight shifts
                        if (source.ShiftEnd.Date > source.ShiftStart.Date)
                        {
                            var crossoverDays = (source.ShiftEnd - source.ShiftStart).Days;
                            newEnd = newStart.Add(source.ShiftEnd - source.ShiftStart);
                        }

                        // Check for duplicate or existing shift to update (for Merge support)
                        var checkGuardId = clearNames ? null : source.GuardId;
                        var checkProviderName = clearNames ? null : source.ProviderName;

                        var existingShift = await _context.RosterSchedules.FirstOrDefaultAsync(x =>
                            x.RosterGroupId == groupId &&
                            x.ClientSiteId == source.ClientSiteId &&
                            x.ShiftStart == newStart &&
                            x.GuardId == checkGuardId &&
                            x.ProviderName == checkProviderName &&
                            x.CallsignId == source.CallsignId &&
                            !x.IsDeleted);

                        if (existingShift == null)
                        {
                            //p7-RolloverOverlapFix-start
                            // The check above only spots an EXACT duplicate (same start minute). It does
                            // not spot an OVERLAP, so rollover could copy a shift on top of one the guard
                            // was already rostered for. Run the same conflict rule the Add Shift screen
                            // uses before inserting; if it clashes, skip this one shift and report it.
                            // We deliberately SKIP rather than overwrite - overwriting could silently
                            // wipe a shift a manager assigned by hand, which is worse than not copying.
                            var newReliefGuardId = clearNames ? null : source.ReliefGuardId;
                            var newReliefProviderName = clearNames ? null : source.ReliefProviderName;

                            // Same rule as OnPostAddShift: when a relief is assigned the main guard is
                            // not actually working the shift, so only the relief is checked.
                            int? guardToCheck = null;
                            if (newReliefGuardId.HasValue)
                                guardToCheck = newReliefGuardId;
                            else if (checkGuardId.HasValue && string.IsNullOrEmpty(newReliefProviderName))
                                guardToCheck = checkGuardId;

                            if (guardToCheck.HasValue)
                            {
                                // Already-saved shifts (previous weeks, or shifts added by hand)
                                var rolloverConflict = await FindConflictingShiftAsync(guardToCheck.Value, newStart, newEnd, 0);

                                // Shifts queued earlier in THIS rollover are not in the database yet,
                                // so they must be checked in memory as well.
                                var pendingConflict = rolloverPendingShifts.Any(p => p.GuardId == guardToCheck.Value &&
                                        ((newStart >= p.Start && newStart < p.End) ||
                                         (newEnd > p.Start && newEnd <= p.End) ||
                                         (newStart <= p.Start && newEnd >= p.End)));

                                if (rolloverConflict != null || pendingConflict)
                                {
                                    var clashGuard = await _context.Guards.FindAsync(guardToCheck.Value);
                                    rolloverSkipped.Add($"{clashGuard?.Name ?? "Guard"} {newStart:dd MMM} {newStart:HH:mm}-{newEnd:HH:mm} (already rostered)");
                                    continue; // do not copy this shift
                                }

                                rolloverPendingShifts.Add((guardToCheck.Value, newStart, newEnd));
                            }
                            //p7-RolloverOverlapFix-end

                            var newShift = new RosterSchedule
                            {
                                RosterGroupId = groupId,
                                ClientSiteId = source.ClientSiteId,
                                GuardId = checkGuardId,
                                ProviderName = checkProviderName,
                                ShiftStart = newStart,
                                ShiftEnd = newEnd,
                                Status = RosterShiftStatus.Pushed, // Reset status to Pushed for new shifts
                                PayRateId = source.PayRateId,
                                CallsignId = source.CallsignId,
                                ReliefGuardId = clearNames ? null : source.ReliefGuardId,
                                ReliefProviderName = clearNames ? null : source.ReliefProviderName,
                                ReliefReason = clearNames ? null : source.ReliefReason,
                                ReliefReasonOther = clearNames ? null : source.ReliefReasonOther,
                                ShiftType = source.ShiftType
                            };
                            _context.RosterSchedules.Add(newShift);
                            //p7-RolloverAuditFix-start
                            rolloverCreatedShifts.Add(newShift);   // Ids only exist after SaveChanges
                            rolloverAffectedSiteIds.Add(source.ClientSiteId);
                            //p7-RolloverAuditFix-end
                        }
                        else
                        {
                            // Update existing shift with relief details and type (Support for Preserving Relief on Merge)
                            existingShift.ShiftEnd = newEnd; // Sync end time if it changed
                            existingShift.ReliefGuardId = clearNames ? null : source.ReliefGuardId;
                            existingShift.ReliefProviderName = clearNames ? null : source.ReliefProviderName;
                            existingShift.ReliefReason = clearNames ? null : source.ReliefReason;
                            existingShift.ReliefReasonOther = clearNames ? null : source.ReliefReasonOther;
                            existingShift.ShiftType = source.ShiftType;
                        }
                    }
                }

                await _context.SaveChangesAsync();

                //p7-RolloverAuditFix-start
                // Shift Ids only exist after the save above, so the audit rows are written here.
                WriteRolloverAuditLogs(rolloverCreatedShifts.Select(x => x.Id).ToList(), "Created", "Shift created by roster rollover.");
                await _context.SaveChangesAsync();
                //p7-RolloverAuditFix-end

                //p7-RolloverRefreshFix-start
                // Rollover used to notify nobody, so anyone with a roster open kept seeing the old
                // week - including shifts rollover had just removed. Every other handler broadcasts;
                // do the same here. Same pattern as OnPostSaveProjectRosterStatus.
                try
                {
                    var rolloverHub = (Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Common.Models.UpdateHub>)HttpContext.RequestServices.GetService(typeof(Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Common.Models.UpdateHub>));
                    var rolloverMobileHub = (Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Data.Services.MobileAppSignalRHub>)HttpContext.RequestServices.GetService(typeof(Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Data.Services.MobileAppSignalRHub>));

                    foreach (var affectedSiteId in rolloverAffectedSiteIds)
                    {
                        if (rolloverHub != null)
                            await rolloverHub.Clients.All.SendAsync("UpdateRoster", new { siteId = affectedSiteId });
                        if (rolloverMobileHub != null)
                            await rolloverMobileHub.Clients.All.SendAsync("RefreshRoster", new { siteId = affectedSiteId });
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to broadcast roster refresh after rollover.");
                }
                //p7-RolloverRefreshFix-end

                //p7-RolloverOverlapFix-start
                // Tell the user what did NOT copy. Skipping quietly would look like a clean rollover
                // while shifts were missing, which is worse than the original bug.
                if (rolloverSkipped.Any())
                {
                    var skippedMessage = $"Roster operation completed. {rolloverSkipped.Count} shift(s) were NOT copied because the guard was already rostered at that time:"
                                         + Environment.NewLine + Environment.NewLine
                                         + string.Join(Environment.NewLine, rolloverSkipped.Take(20))
                                         + (rolloverSkipped.Count > 20 ? Environment.NewLine + $"...and {rolloverSkipped.Count - 20} more." : string.Empty);

                    return new JsonResult(new { success = true, message = skippedMessage, skippedCount = rolloverSkipped.Count });
                }
                //p7-RolloverOverlapFix-end

                return new JsonResult(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during Roster Rollover");
                return new JsonResult(new { success = false, message = "An error occurred during rollover." });
            }
        }

        //p7-RolloverAuditFix-start
        // Writes one audit row per shift so rollover leaves the same trail every other action leaves.
        // Failures are swallowed on purpose: a logging problem must never fail the rollover itself
        // (same approach already used by OnPostAddShift and OnPostDeleteShift).
        private void WriteRolloverAuditLogs(List<int> shiftIds, string action, string details)
        {
            if (shiftIds == null || shiftIds.Count == 0)
                return;

            try
            {
                var userIdString = HttpContext.User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.Sid)?.Value;
                int? parsedUserId = null;
                if (!string.IsNullOrEmpty(userIdString) && int.TryParse(userIdString, out int uid))
                {
                    parsedUserId = uid;
                }

                foreach (var shiftId in shiftIds)
                {
                    _context.RosterScheduleAuditLogs.Add(new RosterScheduleAuditLog
                    {
                        RosterScheduleId = shiftId,
                        ActionTime = DateTime.Now,
                        UserId = parsedUserId,
                        ActionSource = "Web",
                        Action = action,
                        Details = details,
                        IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                        Platform = Request.Headers["User-Agent"].ToString(),
                        OldStatus = null,
                        NewStatus = null
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create roster audit logs for Rollover.");
            }
        }
        //p7-RolloverAuditFix-end

        public async Task<JsonResult> OnGetGuardDailySchedule(int guardId, DateTime date)
        {
            var schedules = await _context.RosterSchedules
                .Include(x => x.ClientSite)
                .Include(x => x.Guard)
                .Include(x => x.ReliefGuard)
                .Where(x => (x.GuardId == guardId || x.ReliefGuardId == guardId) &&
                            !x.IsDeleted && x.Status != RosterShiftStatus.Cancelled &&
                            x.ShiftStart.Date <= date.Date && x.ShiftEnd.Date >= date.Date)
                .OrderBy(x => x.ShiftStart)
                .Select(x => new
                {
                    projectName = x.ClientSite != null ? x.ClientSite.Name : "Unknown",
                    date = x.ShiftStart.ToString("dd MMM yyyy"),
                    startTime = x.ShiftStart.ToString("HH:mm"),
                    endTime = x.ShiftEnd.ToString("HH:mm"),
                    isRelief = x.ReliefGuardId == guardId,
                    reliefName = x.ReliefGuardId != null ? x.ReliefGuard.Name : x.ReliefProviderName,
                    mainGuardName = x.GuardId != null ? x.Guard.Name : x.ProviderName
                })
                .ToListAsync();

            return new JsonResult(new { success = true, data = schedules });
        }

        public JsonResult OnGetSearchSites(string search)
        {
            var results = _viewDataService.GetUserClientSites(string.Empty, search);

            var select2Data = results.Select(x => new
            {
                id = x.Id,
                text = $"{x.Name} ({x.ClientType?.Name ?? "N/A"})"
            }).ToList();

            return new JsonResult(new { results = select2Data });
        }
        public async Task<JsonResult> OnGetLoadSettingsProjects()
        {
            var projects = await _context.RosterGroups
                .Where(x => !x.IsDeleted)
                .Select(x => new {
                    x.Id,
                    x.Name,
                    x.CoverFileName,
                    CoverFileDate = x.CoverFileDate.HasValue ? x.CoverFileDate.Value.ToString("dd MMM yyyy @ HH:mm") : null,
                    x.AlertEmailRecipients,
                    x.AlertOnRejectedShift,
                    x.AlertOnReliefGuard
                })
                .OrderBy(x => x.Name)
                .ToListAsync();

            return new JsonResult(projects);
        }

        public async Task<JsonResult> OnGetLoadSettingsGroups()
        {
            var groups = await _context.RosterBinders
                .Where(x => !x.IsDeleted)
                .Select(x => new {
                    x.Id,
                    x.Name,
                    x.CoverFileName,
                    x.AccessKey,
                    CoverFileDate = x.CoverFileDate.HasValue ? x.CoverFileDate.Value.ToString("dd MMM yyyy @ HH:mm") : null,
                    x.AlertEmailRecipients,
                    x.AlertOnRejectedShift,
                    x.AlertOnReliefGuard
                })
                .OrderBy(x => x.Name)
                .ToListAsync();

            return new JsonResult(groups);
        }

        public async Task<IActionResult> OnPostUploadProjectCover(int id, IFormFile file)
        {
            if (file == null || file.Length == 0) return new JsonResult(new { success = false, message = "No file uploaded." });
            if (Path.GetExtension(file.FileName).ToLower() != ".pdf") return new JsonResult(new { success = false, message = "Only PDF files are allowed." });

            var project = await _context.RosterGroups.FindAsync(id);
            if (project == null) return new JsonResult(new { success = false, message = "Project not found." });

            string uploadDir = Path.Combine(_webHostEnvironment.WebRootPath, "Uploads", "RosterCovers", "Projects");
            if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

            if (!string.IsNullOrEmpty(project.CoverFileName))
            {
                string oldPath = Path.Combine(uploadDir, project.CoverFileName);
                if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
            }

            string fileName = $"Project_{id}_{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
            string filePath = Path.Combine(uploadDir, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            project.CoverFileName = fileName;
            project.CoverFileDate = DateTime.Now;
            await _context.SaveChangesAsync();

            return new JsonResult(new { success = true });
        }

        public async Task<IActionResult> OnPostUploadGroupCover(int id, IFormFile file)
        {
            if (file == null || file.Length == 0) return new JsonResult(new { success = false, message = "No file uploaded." });
            if (Path.GetExtension(file.FileName).ToLower() != ".pdf") return new JsonResult(new { success = false, message = "Only PDF files are allowed." });

            var binder = await _context.RosterBinders.FindAsync(id);
            if (binder == null) return new JsonResult(new { success = false, message = "Group not found." });

            string uploadDir = Path.Combine(_webHostEnvironment.WebRootPath, "Uploads", "RosterCovers", "Groups");
            if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

            if (!string.IsNullOrEmpty(binder.CoverFileName))
            {
                string oldPath = Path.Combine(uploadDir, binder.CoverFileName);
                if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
            }

            string fileName = $"Group_{id}_{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
            string filePath = Path.Combine(uploadDir, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            binder.CoverFileName = fileName;
            binder.CoverFileDate = DateTime.Now;
            await _context.SaveChangesAsync();

            return new JsonResult(new { success = true });
        }

        public async Task<IActionResult> OnPostDeleteProjectCover(int id)
        {
            var project = await _context.RosterGroups.FindAsync(id);
            if (project == null) return new JsonResult(new { success = false, message = "Project not found." });

            if (!string.IsNullOrEmpty(project.CoverFileName))
            {
                string filePath = Path.Combine(_webHostEnvironment.WebRootPath, "Uploads", "RosterCovers", "Projects", project.CoverFileName);
                if (System.IO.File.Exists(filePath)) System.IO.File.Delete(filePath);
            }

            project.CoverFileName = null;
            project.CoverFileDate = null;
            await _context.SaveChangesAsync();

            return new JsonResult(new { success = true });
        }

        public async Task<IActionResult> OnPostDeleteGroupCover(int id)
        {
            var binder = await _context.RosterBinders.FindAsync(id);
            if (binder == null) return new JsonResult(new { success = false, message = "Group not found." });

            if (!string.IsNullOrEmpty(binder.CoverFileName))
            {
                string filePath = Path.Combine(_webHostEnvironment.WebRootPath, "Uploads", "RosterCovers", "Groups", binder.CoverFileName);
                if (System.IO.File.Exists(filePath)) System.IO.File.Delete(filePath);
            }

            binder.CoverFileName = null;
            binder.CoverFileDate = null;
            await _context.SaveChangesAsync();

            return new JsonResult(new { success = true });
        }

        public async Task<IActionResult> OnGetDownloadCover(string type, int id)
        {
            string fileName = "";
            string subDir = "";

            if (type == "project")
            {
                var project = await _context.RosterGroups.FindAsync(id);
                if (project == null || string.IsNullOrEmpty(project.CoverFileName)) return NotFound();
                fileName = project.CoverFileName;
                subDir = "Projects";
            }
            else
            {
                var binder = await _context.RosterBinders.FindAsync(id);
                if (binder == null || string.IsNullOrEmpty(binder.CoverFileName)) return NotFound();
                fileName = binder.CoverFileName;
                subDir = "Groups";
            }

            string filePath = Path.Combine(_webHostEnvironment.WebRootPath, "Uploads", "RosterCovers", subDir, fileName);
            if (!System.IO.File.Exists(filePath)) return NotFound();

            byte[] fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
            return File(fileBytes, "application/pdf", fileName);
        }

        public async Task<IActionResult> OnGetPreviewCover(string type, int id)
        {
            byte[] fileBytes = await _rosterReportGenerator.GeneratePreviewRosterPdfAsync(type, id);
            if (fileBytes == null) return NotFound();
            return File(fileBytes, "application/pdf");
        }

        public async Task<IActionResult> OnPostMoveBinderProject(int binderId, int projectId, string direction)
        {
            var projects = await _context.RosterBinderProjects
                .Where(x => x.RosterBinderId == binderId)
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Id)
                .ToListAsync();

            var currentIdx = projects.FindIndex(x => x.RosterGroupId == projectId);
            if (currentIdx == -1) return new JsonResult(new { success = false, message = "Project not found in group." });

            // Normalize all sort orders to their current index to ensure movement is consistent
            for (int i = 0; i < projects.Count; i++)
            {
                projects[i].SortOrder = i;
            }

            if (direction == "up" && currentIdx > 0)
            {
                projects[currentIdx].SortOrder = currentIdx - 1;
                projects[currentIdx - 1].SortOrder = currentIdx;
            }
            else if (direction == "down" && currentIdx < projects.Count - 1)
            {
                projects[currentIdx].SortOrder = currentIdx + 1;
                projects[currentIdx + 1].SortOrder = currentIdx;
            }
            else
            {
                return new JsonResult(new { success = true });
            }

            await _context.SaveChangesAsync();
            return new JsonResult(new { success = true });
        }

        public async Task<IActionResult> OnPostCycleShiftType(int id)
        {
            var schedule = await _context.RosterSchedules.FindAsync(id);
            if (schedule == null) return new JsonResult(new { success = false, message = "Shift not found." });

            // Lock Check (P9 Issue 65: linked to week STATUS, not calendar month)
            var cycleLockMessage = await GetWeekStatusLockMessageAsync(schedule.ClientSiteId, schedule.ShiftStart);
            if (cycleLockMessage != null)
            {
                return new JsonResult(new { success = false, message = cycleLockMessage });
            }

            // Cycle: Regular -> Adhoc -> RegularAccepted -> AdhocAccepted -> Declined -> Regular
            var currentType = schedule.ShiftType ?? "Regular";
            var currentStatus = schedule.Status;

            if (currentStatus == RosterShiftStatus.Cancelled)
            {
                return new JsonResult(new { success = false, message = "Cancelled shifts cannot be cycled. Use Edit to change status." });
            }
            
            var nextType = "Regular";
            var nextStatus = RosterShiftStatus.Pushed;

            if (currentType == "Regular" && currentStatus == RosterShiftStatus.Pushed)
            {
                nextType = "Adhoc";
                nextStatus = RosterShiftStatus.Pushed;
            }
            else if (currentType == "Adhoc" && currentStatus == RosterShiftStatus.Pushed)
            {
                nextType = "Regular";
                nextStatus = RosterShiftStatus.Accepted;
            }
            else if (currentType == "Regular" && currentStatus == RosterShiftStatus.Accepted)
            {
                nextType = "Adhoc";
                nextStatus = RosterShiftStatus.Accepted;
            }
            else if (currentType == "Adhoc" && currentStatus == RosterShiftStatus.Accepted)
            {
                nextType = "Regular";
                nextStatus = RosterShiftStatus.Declined;
            }
            else if (currentType == "Regular" && currentStatus == RosterShiftStatus.Declined)
            {
                nextType = "Regular";
                nextStatus = RosterShiftStatus.Missed;
            }
            else
            {
                nextType = "Regular";
                nextStatus = RosterShiftStatus.Pushed;
            }

            schedule.ShiftType = nextType;
            schedule.Status = nextStatus;

            await _context.SaveChangesAsync();

            // Queue web cancellation email if applicable
            if (nextStatus == RosterShiftStatus.Declined || nextStatus == RosterShiftStatus.Cancelled)
            {
                try
                {
                    var userName = HttpContext.User.Identity?.Name ?? "Admin";
                    bool isGuard = HttpContext.User.IsInRole("Guard");
                    string cancelledBy = isGuard ? $"Guard|{userName}" : userName;

                    await _alertEmailServices.QueueWebShiftCancellation(schedule, "Cancelled via Status Cycle", cancelledBy);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to queue web shift cancellation email from cycle.");
                }
            }
            else
            {
                try { await _alertEmailServices.RemoveFromQueue(schedule); } catch { }
            }

            // Real-time broadcast
            var hub = (Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Common.Models.UpdateHub>)HttpContext.RequestServices.GetService(typeof(Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Common.Models.UpdateHub>));
            if (hub != null && schedule.GuardId.HasValue)
            {
                await hub.Clients.All.SendAsync("RefreshRoster", schedule.GuardId.Value.ToString());
            }

            var mobileHub = (Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Data.Services.MobileAppSignalRHub>)HttpContext.RequestServices.GetService(typeof(Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Data.Services.MobileAppSignalRHub>));
            if (mobileHub != null)
            {
                await mobileHub.Clients.All.SendAsync("RefreshRoster", new { siteId = schedule.ClientSiteId });
            }

            return new JsonResult(new { success = true, shiftType = nextType, status = (int)nextStatus });
        }

        public async Task<IActionResult> OnPostSaveProjectRosterStatus(int projectId, DateTime startDate, string status)
        {
            var projectSites = await _context.RosterGroupSites
                .Where(x => x.RosterGroupId == projectId)
                .Select(x => x.ClientSiteId)
                .ToListAsync();

            if (!projectSites.Any()) return new JsonResult(new { success = false, message = "No sites found in this project." });

            foreach (var siteId in projectSites)
            {
                var statusObj = await _context.RosterSiteWeekStatuses
                    .FirstOrDefaultAsync(x => x.ClientSiteId == siteId && x.StartDate.Date == startDate.Date);

                if (statusObj == null)
                {
                    statusObj = new RosterSiteWeekStatus
                    {
                        ClientSiteId = siteId,
                        StartDate = startDate.Date,
                        Status = status,
                        UpdatedDate = DateTime.Now,
                        UpdatedBy = AuthUserHelper.GetLoggedInUserId?.ToString() ?? "System"
                    };
                    _context.RosterSiteWeekStatuses.Add(statusObj);
                }
                else
                {
                    statusObj.Status = status;
                    statusObj.UpdatedDate = DateTime.Now;
                    statusObj.UpdatedBy = AuthUserHelper.GetLoggedInUserId?.ToString() ?? "System";
                }
            }

            await _context.SaveChangesAsync();

            // Real-time broadcast
            var hub = (Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Common.Models.UpdateHub>)HttpContext.RequestServices.GetService(typeof(Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Common.Models.UpdateHub>));
            var mobileHub = (Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Data.Services.MobileAppSignalRHub>)HttpContext.RequestServices.GetService(typeof(Microsoft.AspNetCore.SignalR.IHubContext<CityWatch.Data.Services.MobileAppSignalRHub>));
            
            foreach (var siteId in projectSites)
            {
                if (hub != null)
                {
                    // For Web, passing siteId triggers a refresh if they are on that site
                    await hub.Clients.All.SendAsync("UpdateRoster", new { siteId = siteId });
                }
                if (mobileHub != null)
                {
                    await mobileHub.Clients.All.SendAsync("RefreshRoster", new { siteId = siteId });
                }
            }

            return new JsonResult(new { success = true });
        }
        public async Task<IActionResult> OnPostSaveProjectAlerts(int projectId, string alertEmailRecipients, bool alertOnRejectedShift, bool alertOnReliefGuard)
        {
            var project = await _context.RosterGroups.FirstOrDefaultAsync(b => b.Id == projectId);
            if (project == null) return new JsonResult(new { success = false, message = "Project not found." });

            project.AlertEmailRecipients = alertEmailRecipients;
            project.AlertOnRejectedShift = alertOnRejectedShift;
            project.AlertOnReliefGuard = alertOnReliefGuard;

            await _context.SaveChangesAsync();
            return new JsonResult(new { success = true });
        }

        public async Task<IActionResult> OnPostSaveGroupAlerts(int groupId, string alertEmailRecipients, bool alertOnRejectedShift, bool alertOnReliefGuard)
        {
            var group = await _context.RosterBinders.FirstOrDefaultAsync(g => g.Id == groupId);
            if (group == null) return new JsonResult(new { success = false, message = "Group not found." });

            group.AlertEmailRecipients = alertEmailRecipients;
            group.AlertOnRejectedShift = alertOnRejectedShift;
            group.AlertOnReliefGuard = alertOnReliefGuard;

            await _context.SaveChangesAsync();
            return new JsonResult(new { success = true });
        }

        private DayOfWeek GetFirstDayOfWeek()
        {
            var timesheet = _clientDataProvider.GetTimesheetDetails();
            if (timesheet != null && !string.IsNullOrEmpty(timesheet.weekName))
            {
                if (Enum.TryParse<DayOfWeek>(timesheet.weekName, true, out var parsedDay))
                {
                    return parsedDay;
                }
            }
            return DayOfWeek.Monday;
        }

        private DateTime StartOfWeek(DateTime dt, DayOfWeek startOfWeek)
        {
            int diff = (7 + (dt.DayOfWeek - startOfWeek)) % 7;
            return dt.AddDays(-1 * diff).Date;
        }

        // Returns the start date of the FIRST week that begins inside the given month.
        // If the 1st of the month falls mid-week (so its week actually starts in the previous month),
        // we step forward one week so the returned week truly belongs to this month. This keeps the
        // month-jump dropdown consistent: the landing week's month always equals the picked month.
        private DateTime FirstWeekStartOfMonth(int year, int month, DayOfWeek firstDayOfWeek)
        {
            var firstOfMonth = new DateTime(year, month, 1);
            var weekStart = StartOfWeek(firstOfMonth, firstDayOfWeek);
            if (weekStart < firstOfMonth)
            {
                weekStart = weekStart.AddDays(7);
            }
            return weekStart;
        }
    }
}

