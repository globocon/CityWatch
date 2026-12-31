using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using CityWatch.Data.Enums;
using CityWatch.Data.Helpers;
using CityWatch.Data.Models;
using CityWatch.Data.Providers;
using CityWatch.Web.Helpers;
using CityWatch.Web.Models;
using CityWatch.Web.Services;
using ConvertApiDotNet;
using MailKit.Net.Smtp;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http.Headers;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace CityWatch.Web.Pages.Incident
{
    public class RegisterModel : PageModel
    {
        const string LAST_USED_IR_SEQ_NO_CONFIG_NAME = "LastUsedIrSn";

        private readonly IWebHostEnvironment _WebHostEnvironment;
        private readonly EmailOptions _EmailOptions;
        private readonly IViewDataService _ViewDataService;
        private readonly IClientDataProvider _clientDataProvider;
        private readonly IConfigDataProvider _configDataProvider;
        private readonly IIrDataProvider _irDataProvider;
        private readonly IAppConfigurationProvider _appConfigurationProvider;
        private readonly ILogger<RegisterModel> _logger;
        private readonly IIncidentReportGenerator _incidentReportGenerator;
        private readonly IGuardLogDataProvider _guardLogDataProvider;
        private readonly IConfiguration _configuration;
        private readonly ISiteEventLogDataProvider _SiteEventLogDataProvider;
        private readonly IUserDataProvider _userDataProvider;
        // AI Assistance on this page: grammar checking and the LLM rewrite/translation. Both are
        // interfaces so the provider behind them can change without touching the page.
        private readonly IAiService _ai;
        private readonly ILanguageToolService _languageTool;
        private readonly AiAssistanceSettings _aiSettings;
        [BindProperty]
        public IncidentRequest Report { get; set; }

        /* The guard who is raising this IR, carried in a hidden field on the form for non-admin
           users. It used to come only from Session["GuardId"] at submit time, which is empty when
           the IR is opened from the LB / KV menu (that link skips the licence prompt) and is lost
           if the session expires while a long IR is being written - the IR was then saved with
           GuardId NULL, the Insert_IncidentReports trigger skipped it, and it never reached
           ClientSiteRadioChecksActivityStatus(_History) or the Fusion report.
           Kept off IncidentRequest on purpose: that model is also the mobile app's API body. */
        [BindProperty]
        public int? IrGuardId { get; set; }

        /* True when a non-admin user reached the form without an identified guard: the page then
           opens the "Guard Access permission for Incident Report (IR)" prompt on load. */
        public bool IsIrGuardPromptRequired { get; set; }

        public bool IsNonAdminUser => !AuthUserHelper.IsAdminUserLoggedIn && !AuthUserHelper.IsAdminGlobal;

        public List<SelectListItem> ClientSites { get; set; }
        public List<SelectListItem> ClientSitesPosition { get; set; }
        public List<SelectListItem> FeedBackTemplates { get; set; }
        public List<SelectListItem> OfficerPosition { get; set; }


        public IViewDataService ViewDataService { get { return _ViewDataService; } }
        public string ClientNameTitle { get; set; }
        public RegisterModel(IWebHostEnvironment webHostEnvironment,
            IOptions<EmailOptions> emailOptions,
            IViewDataService viewDataService,
            IClientDataProvider clientDataProvider,
            IIrDataProvider irDataProvider,
            IConfigDataProvider configDataProvider,
            IAppConfigurationProvider appConfigurationProvider,
            ILogger<RegisterModel> logger,
            IIncidentReportGenerator incidentReportGenerator,
            IGuardLogDataProvider guardLogDataProvider,
            IConfiguration configuration,
            ISiteEventLogDataProvider siteEventLogDataProvider,
             IUserDataProvider userDataProvider,
             IAiService ai,
             ILanguageToolService languageTool,
             IOptions<AiAssistanceSettings> aiSettings
            )
        {
            _WebHostEnvironment = webHostEnvironment;
            _EmailOptions = emailOptions.Value;
            _ViewDataService = viewDataService;
            _clientDataProvider = clientDataProvider;
            _configDataProvider = configDataProvider;
            _irDataProvider = irDataProvider;
            _appConfigurationProvider = appConfigurationProvider;
            _logger = logger;
            _incidentReportGenerator = incidentReportGenerator;
            _guardLogDataProvider = guardLogDataProvider;
            _configuration = configuration;
            _SiteEventLogDataProvider = siteEventLogDataProvider;
            _userDataProvider = userDataProvider;
            _ai = ai;
            _languageTool = languageTool;
            _aiSettings = aiSettings.Value;
        }
        public IConfigDataProvider ConfigDataProiver { get { return _configDataProvider; } }
        public IActionResult OnGet()
        {
            HttpContext.Session.SetString("ReportReference", Guid.NewGuid().ToString());
            /* Code for Re-create the Ir from already existing one 04102023 Start*/
            HttpContext.Session.Remove("IsIrFromNotifyPage");
            string reuse = Request.Query["reuse"];
            /* Check the Query String */
            
            ////To get the Hash code 
            //string input = GenerateFormattedString();
            //string hashCode = GenerateHashCode(input);

            if (!string.IsNullOrEmpty(reuse))
            {
                var httpContext = HttpContext;
                var host = HttpContext.Request.Host.Host;
                var hostParts = host.Split('.');

                // Extract the client name
                string clientName = hostParts.Length > 1 && hostParts[0].Trim().ToLower() == "www"
                                    ? hostParts[1]
                                    : hostParts[0];
                if (!string.IsNullOrEmpty(clientName))
                {
                    if (
                        clientName.Trim().ToLower() != "www" &&
                        clientName.Trim().ToLower() != "cws-ir" &&
                        clientName.Trim().ToLower() != "test"
                        &&
                        clientName.Trim().ToLower() != "localhost"
                    )
                    {
                        int domain = _configDataProvider.GetSubDomainDetails(clientName).TypeId;
                        if (domain != 0)
                        {

                            ClientNameTitle = _configDataProvider.GetSubDomainDetails(clientName).Domain;
                        }
                        else
                        {

                            ClientNameTitle = "Citywatch Security";
                        }
                    }
                    else
                    {

                        ClientNameTitle = "Citywatch Security";
                    }
                }

                // Check if the Referer header is present in the request
                if (httpContext.Request.Headers.ContainsKey("Referer"))
                {
                    // Get the Referer URL
                    string refererUrl = httpContext.Request.Headers["Referer"].ToString();
                    /* check if url contains 'notify'*/
                    if (refererUrl.ToLower().Contains("notify"))
                    {
                        /* check session is null */
                        if (HttpContext.Session.GetString("IRReport") != null)
                        {
                            var serializedObject = HttpContext.Session.GetString("IRReport");
                            var IrPreviousObject = JsonSerializer.Deserialize<IncidentRequest>(serializedObject);
                            HttpContext.Session.SetString("IsIrFromNotifyPage", "yes");
                            Report = new IncidentRequest
                            {
                                EventType = new EventType
                                {
                                    HrRelated = IrPreviousObject.EventType.HrRelated,
                                    OhsMatters = IrPreviousObject.EventType.OhsMatters,
                                    SecurtyBreach = IrPreviousObject.EventType.SecurtyBreach,
                                    EquipmentDamage = IrPreviousObject.EventType.EquipmentDamage,
                                    Thermal = IrPreviousObject.EventType.Thermal,
                                    Emergency = IrPreviousObject.EventType.Emergency,
                                    SiteColour = IrPreviousObject.EventType.SiteColour,
                                    HealthDepart = IrPreviousObject.EventType.HealthDepart,
                                    GeneralSecurity = IrPreviousObject.EventType.GeneralSecurity,
                                    AlarmActive = IrPreviousObject.EventType.AlarmActive,
                                    AlarmDisabled = IrPreviousObject.EventType.AlarmDisabled,
                                    AuthorisedPerson = IrPreviousObject.EventType.AuthorisedPerson,
                                    Equipment = IrPreviousObject.EventType.Equipment,
                                    Other = IrPreviousObject.EventType.Other,
                                },
                                SiteColourCodeId = IrPreviousObject.SiteColourCodeId,
                                WandScannedYes3a = IrPreviousObject.WandScannedYes3a,
                                WandScannedYes3b = IrPreviousObject.WandScannedYes3b,
                                WandScannedNo = IrPreviousObject.WandScannedNo,

                                WebVersion = IrPreviousObject.WebVersion,
                                Android = IrPreviousObject.Android,
                                iOS = IrPreviousObject.iOS,

                                BodyCameraYes = IrPreviousObject.BodyCameraYes,
                                BodyCameraNo = IrPreviousObject.BodyCameraNo,
                                Officer = new Officer
                                {
                                    FirstName = IrPreviousObject.Officer.FirstName,
                                    LastName = IrPreviousObject.Officer.LastName,
                                    Gender = IrPreviousObject.Officer.Gender,
                                    Phone = IrPreviousObject.Officer.Phone,
                                    Position = IrPreviousObject.Officer.Position,
                                    Email = IrPreviousObject.Officer.Email,
                                    LicenseNumber = IrPreviousObject.Officer.LicenseNumber,
                                    LicenseState = IrPreviousObject.Officer.LicenseState,
                                    CallSign = IrPreviousObject.Officer.CallSign,
                                    GuardMonth = IrPreviousObject.Officer.GuardMonth,
                                    NotifiedBy = IrPreviousObject.Officer.NotifiedBy,
                                    Billing = IrPreviousObject.Officer.Billing,
                                },
                                IsPositionPatrolCar = IrPreviousObject.IsPositionPatrolCar,
                                DateLocation = new DateLocation
                                {
                                    IncidentDate = IrPreviousObject.DateLocation.IncidentDate,
                                    ReportDate = IrPreviousObject.DateLocation.ReportDate,
                                    ReimbursementNo = IrPreviousObject.DateLocation.ReimbursementNo,
                                    ReimbursementYes = IrPreviousObject.DateLocation.ReimbursementYes,
                                    JobNumber = IrPreviousObject.DateLocation.JobNumber,
                                    JobTime = IrPreviousObject.DateLocation.JobTime,
                                    Duration = IrPreviousObject.DateLocation.Duration,
                                    Travel = IrPreviousObject.DateLocation.Travel,
                                    PatrolExternal = IrPreviousObject.DateLocation.PatrolExternal,
                                    PatrolInternal = IrPreviousObject.DateLocation.PatrolInternal,
                                    ClientType = IrPreviousObject.DateLocation.ClientType,
                                    ClientSite = IrPreviousObject.DateLocation.ClientSite,
                                    ClientArea = IrPreviousObject.DateLocation.ClientArea,
                                    ShowIncidentLocationAddress = IrPreviousObject.DateLocation.ShowIncidentLocationAddress,
                                    ClientAddress = IrPreviousObject.DateLocation.ClientAddress,
                                    State = IrPreviousObject.DateLocation.State,
                                    ClientStatus = IrPreviousObject.DateLocation.ClientStatus,
                                    ClientSiteLiveGps = IrPreviousObject.DateLocation.ClientSiteLiveGps,
                                },
                                LinkedSerialNos = IrPreviousObject.LinkedSerialNos,
                                Feedback = IrPreviousObject.Feedback,
                                ReportedBy = IrPreviousObject.ReportedBy,
                                FeedbackType = IrPreviousObject.FeedbackType,
                                FeedbackTemplates = IrPreviousObject.FeedbackTemplates,
                                AiDec= IrPreviousObject.AiDec,


                            };

                            ClientSites = _ViewDataService.GetUserClientSites(AuthUserHelper.LoggedInUserId, IrPreviousObject.DateLocation.ClientType);
                   
                           
                            FeedBackTemplates = _ViewDataService.GetFeedbackTemplatesByType((int)IrPreviousObject.FeedbackType);
                            if (IrPreviousObject.IsPositionPatrolCar)
                                OfficerPosition = ViewDataService.GetOfficerPositions(OfficerPositionFilter.PatrolOnly);
                            else
                                OfficerPosition = ViewDataService.GetOfficerPositions(OfficerPositionFilter.NonPatrolOnly);

                        }
                        else
                        {
                            Report = new IncidentRequest
                            {
                                //HASH = hashCode,
                                Officer = new Officer
                                {

                                    Phone = "+61 4",

                                },
                            };
                            FeedBackTemplates = _ViewDataService.GetFeedbackTemplatesByType(ConfigDataProiver.GetFeedbackTypesId("General"));
                            OfficerPosition = ViewDataService.GetOfficerPositions(OfficerPositionFilter.NonPatrolOnly);
                        }

                    }
                    else
                    {   /*If it's Comming from any other page its clear session*/
                        HttpContext.Session.Remove("IRReport");
                        Report = new IncidentRequest
                        {
                            //HASH = hashCode,
                            Officer = new Officer
                            {

                                Phone = "+61 4",

                            },
                        };
                        FeedBackTemplates = _ViewDataService.GetFeedbackTemplatesByType(ConfigDataProiver.GetFeedbackTypesId("General"));
                        OfficerPosition = ViewDataService.GetOfficerPositions(OfficerPositionFilter.NonPatrolOnly);

                    }

                }
                else
                {
                    /*If it's Comming from any other page its clear session*/
                    HttpContext.Session.Remove("IRReport");
                    Report = new IncidentRequest
                    {
                        //HASH = hashCode,
                        Officer = new Officer
                        {

                            Phone = "+61 4",

                        },
                    };
                    FeedBackTemplates = _ViewDataService.GetFeedbackTemplatesByType(ConfigDataProiver.GetFeedbackTypesId("General"));
                    OfficerPosition = ViewDataService.GetOfficerPositions(OfficerPositionFilter.NonPatrolOnly);
                }

            }
            else
            {
                /*If it's Comming from any other page its clear session*/
                HttpContext.Session.Remove("IRReport");
                var host = HttpContext.Request.Host.Host;
                var hostParts = host.Split('.');

                // Extract the client name
                string clientName = hostParts.Length > 1 && hostParts[0].Trim().ToLower() == "www"
                                    ? hostParts[1]
                                    : hostParts[0];
                if (!string.IsNullOrEmpty(clientName))
                {
                    if (
                        clientName.Trim().ToLower() != "www" &&
                        clientName.Trim().ToLower() != "cws-ir" &&
                        clientName.Trim().ToLower() != "test"
                        &&
                        clientName.Trim().ToLower() != "localhost"
                    )
                    {
                        int domain = _configDataProvider.GetSubDomainDetails(clientName).TypeId;
                        if (domain != 0)
                        {

                            ClientNameTitle = _configDataProvider.GetSubDomainDetails(clientName).Domain;
                        }
                        else
                        {

                            ClientNameTitle = "Citywatch Security";
                        }
                    }
                    else
                    {

                        ClientNameTitle = "Citywatch Security";
                    }
                }
                Report = new IncidentRequest
                {
                    //HASH = hashCode,

                    Officer = new Officer
                    {

                        Phone = "+61 4",
                       
                        

                    },
                };
                FeedBackTemplates = _ViewDataService.GetFeedbackTemplatesByType(ConfigDataProiver.GetFeedbackTypesId("General"));
                OfficerPosition = ViewDataService.GetOfficerPositions(OfficerPositionFilter.NonPatrolOnly);

            }
            // to get the guard details while the guard is logging into the system-start
            if (HttpContext.Session.GetString("GuardId") != null)
            {
                var guardList = _ViewDataService.GetGuards().Where(x => x.Id == Convert.ToInt32(HttpContext.Session.GetString("GuardId")));
                foreach (var item in guardList)
                {
                    Report = new IncidentRequest
                    {
                        //HASH = hashCode,
                        Officer = new Officer
                        {

                            Phone = item.Mobile,
                            LicenseNumber = item.SecurityNo,
                            Email = item.Email,
                            Gender=item.Gender,
                            LicenseState=item.State,

                        },
                    };
                }
            }
            // to get the guard details while the guard is logging into the system-end

            /* Non-admin users: identify the guard raising this IR and keep it in the hidden
               IrGuardId field. Admins keep the old behaviour (session only, no prompt). */
            if (IsNonAdminUser)
            {
                var irGuard = ResolveIrGuardOnGet(out var fromLogbookLogin);
                IrGuardId = irGuard?.Id;
                IsIrGuardPromptRequired = irGuard == null;

                /* Opened from the LB / KV page: the guard is the one logged into that logbook, so
                   fill in their officer details as the licence prompt route already does. Only the
                   officer fields are set, so a re-used IR keeps the rest of its content. */
                if (irGuard != null && fromLogbookLogin)
                {
                    Report ??= new IncidentRequest();
                    Report.Officer ??= new Officer();
                    Report.Officer.Phone = irGuard.Mobile;
                    Report.Officer.LicenseNumber = irGuard.SecurityNo;
                    Report.Officer.Email = irGuard.Email;
                    Report.Officer.Gender = irGuard.Gender;
                    Report.Officer.LicenseState = irGuard.State;
                }
            }

            /* Remove the plate loaded((temp) ) for a user start */
            int LogId = AuthUserHelper.LoggedInUserId.GetValueOrDefault();
            var Count = _clientDataProvider.GetIncidentReportsPlatesCountWithOutPlateId(AuthUserHelper.LoggedInUserId.GetValueOrDefault());
            if (Count != 0)
            {
                if (HttpContext.Session.GetString("GuardId") != null)
                {
                    int guardId = Convert.ToInt32(HttpContext.Session.GetString("GuardId"));
                    var platesLoadedList = _clientDataProvider.GetIncidentReportsPlatesLoadedWithGuardId(AuthUserHelper.LoggedInUserId.GetValueOrDefault(), guardId);
                    if(platesLoadedList.Count!=0)
                    {
                        /*delete if a row (temp) exist  with GuardId*/
                        _clientDataProvider.RemoveIncidentReportsPlatesLoadedWithGuardId(platesLoadedList);
                    }
                    else
                    {
                        /*delete all the 0 (temp) entery for the login user */
                        _clientDataProvider.RemoveIncidentReportsPlatesLoadedWithUserId(LogId);
                    }
                }
                else
                {
                    /*delete all the 0 (temp) entery for the login user */
                    _clientDataProvider.RemoveIncidentReportsPlatesLoadedWithUserId(LogId);
                }
            }
            /* Remove the plate loaded for a user end */

                        return Page();
            /* Code for Re-create the Ir from already existing one 04102023 end*/
        }

        #region Re-create IR
        /* This function is used to bind UI like Sitelocation Map,isPositionPatrolCar.. */
        public IActionResult OnGetIrDetails()
        {
            var clientSite = new ClientSite();
            var success = false;
            var currentPage = Request.Path;
            var bodyCameraYes = false;
            var reimbursementYes = false;
            var isPositionPatrolCar = false;
            var isSiteColorChecked = false;
            var isWandScannedYes3b = false;
            if (currentPage.ToString().ToLower().Contains("register"))
            {
                if (HttpContext.Session.GetString("IRReport") != null)
                {
                    if (HttpContext.Session.GetString("IsIrFromNotifyPage") != null)
                    {
                        var serializedObject = HttpContext.Session.GetString("IRReport");
                        var IrPreviousObject = JsonSerializer.Deserialize<IncidentRequest>(serializedObject);
                        clientSite = _clientDataProvider.GetClientSitesUsingName(IrPreviousObject.DateLocation.ClientSite);
                        bodyCameraYes = IrPreviousObject.BodyCameraYes;
                        reimbursementYes = IrPreviousObject.DateLocation.ReimbursementYes;
                        isPositionPatrolCar = IrPreviousObject.IsPositionPatrolCar;
                        isSiteColorChecked = IrPreviousObject.EventType.SiteColour;
                        isWandScannedYes3b = IrPreviousObject.WandScannedYes3b;
                        success = true;
                    }
                }
            }

            return new JsonResult(new { success, clientSite, bodyCameraYes, reimbursementYes, isPositionPatrolCar, isSiteColorChecked, isWandScannedYes3b });
        }
        #endregion
        public IActionResult OnGetClientSites(string type)
        {
            return new JsonResult(_ViewDataService.GetUserClientSites(AuthUserHelper.LoggedInUserId, type));
        }
        public IActionResult OnGetClientSitesNew(string type)
        {
            return new JsonResult(_ViewDataService.GetUserClientSitesNew(AuthUserHelper.LoggedInUserId, type));
        }
        public IActionResult OnGetClientSiteByName(string name)
        {
            var clientSite = _clientDataProvider.GetClientSites(null).Single(x => x.Name == name);
            return new JsonResult(new { success = true, clientSite });
        }

        public IActionResult OnGetFeedbackTemplate(int templateId)
        {
            var text = _ViewDataService.GetFeedbackTemplateText(templateId);
            return new JsonResult(new { text });
        }

        //public IActionResult OnGetFeedbackTemplatesByType(FeedbackType type)
        //{
        //    return new JsonResult(_ViewDataService.GetFeedbackTemplatesByType((FeedbackType)type));
        //}
        /// <summary>
        /// 
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        /// 

        //To get feedback template by selecting the type-start
        public IActionResult OnGetFeedbackTemplatesByType(int type)
        {

            return new JsonResult(_ViewDataService.GetFeedbackTemplatesByType(type));
        }
        //To get feedback template by selecting the type-end


        public IActionResult OnGetOfficerPositions(OfficerPositionFilter filter)
        {
            return new JsonResult(_ViewDataService.GetOfficerPositions((OfficerPositionFilter)filter));
        }
        public IActionResult OnGetLogbookData(string logbook)
        {
            return new JsonResult(_ViewDataService.GetLoogbookdata(logbook));
        }

        public JsonResult OnPostSubmit()
        {
            if (Report == null)
                throw new ArgumentNullException("Incident Report");

            ValidateOfficerPositionAndCallSign();

            if (!ModelState.IsValid)
            {
                return new JsonResult(new
                {
                    success = false,
                    errors = ModelState
                    .Where(x => x.Value.Errors.Count > 0)
                    .Select(x => new
                    {
                        PropertyName = x.Key,
                        ErrorList = x.Value.Errors.Select(y => y.ErrorMessage).ToArray()
                    })
                    .AsEnumerable()
                });
            }

            if (!ResolveIrGuardOnSubmit())
            {
                return new JsonResult(new
                {
                    success = false,
                    guardRequired = true,
                    errors = new[]
                    {
                        new
                        {
                            PropertyName = nameof(IrGuardId),
                            ErrorList = new[] { "The guard raising this IR could not be identified. Please enter your Security License No in the Guard Access permission prompt." }
                        }
                    }
                });
            }

            ProcessIrSubmit();

            return new JsonResult(new { success = true });
        }

        /// <summary>
        /// The guard for a new IR form (non-admin users).
        /// Opened from the Daily Log / Key Vehicle Log page: the menu link there skips the licence
        /// prompt, so the guard is the one logged into that logbook (Session["GuardLoginId"]).
        /// Otherwise: the guard validated by the "Guard Access permission for Incident Report (IR)"
        /// prompt (Session["GuardId"]). Null when neither applies - the page then prompts.
        /// </summary>
        private Data.Models.Guard ResolveIrGuardOnGet(out bool fromLogbookLogin)
        {
            fromLogbookLogin = false;

            if (IsOpenedFromLogbookPage())
            {
                var guardLoginId = HttpContext.Session.GetInt32("GuardLoginId");
                if (guardLoginId.HasValue)
                {
                    var logbookGuard = GetActiveGuard(_guardLogDataProvider.GetGuardLogins(guardLoginId.Value)
                        .Select(x => (int?)x.GuardId)
                        .FirstOrDefault());
                    if (logbookGuard != null)
                    {
                        fromLogbookLogin = true;
                        return logbookGuard;
                    }
                }
            }

            return GetPromptValidatedGuard();
        }

        /* hr.cs OnPostGuardDetailsForRCLogin stores Session["GuardId"] before it checks the guard
           is active and allowed to raise IRs, so a refused prompt still leaves an id behind. Only
           a guard who would have passed that prompt is accepted here. */
        private Data.Models.Guard GetPromptValidatedGuard()
        {
            var guard = GetActiveGuard(GetSessionGuardId());
            return guard != null && guard.IsLB_KV_IR ? guard : null;
        }

        private bool IsOpenedFromLogbookPage()
        {
            var referer = Request.Headers["Referer"].ToString();
            if (string.IsNullOrEmpty(referer) || !Uri.TryCreate(referer, UriKind.Absolute, out var refererUri))
                return false;

            var path = refererUri.AbsolutePath;
            return path.StartsWith("/Guard/DailyLog", StringComparison.OrdinalIgnoreCase) ||
                   path.StartsWith("/Guard/KeyVehicleLog", StringComparison.OrdinalIgnoreCase);
        }

        private int? GetSessionGuardId()
        {
            return int.TryParse(HttpContext.Session.GetString("GuardId"), out var guardId) && guardId > 0
                ? guardId
                : null;
        }

        private Data.Models.Guard GetActiveGuard(int? guardId)
        {
            if (!guardId.HasValue || guardId.Value <= 0)
                return null;

            var guard = _clientDataProvider.GetGuradName(guardId.Value);
            return guard != null && guard.IsActive ? guard : null;
        }

        /// <summary>
        /// Settles IrGuardId before the IR is saved. Non-admin users must have an identified,
        /// active guard: the hidden field first (it survives a session that expired while the IR
        /// was being written), then the session. Admin users keep the old behaviour - the session
        /// guard if there is one, otherwise none - and are never refused.
        /// </summary>
        private bool ResolveIrGuardOnSubmit()
        {
            if (!IsNonAdminUser)
            {
                IrGuardId = GetSessionGuardId();
                return true;
            }

            var guard = GetActiveGuard(IrGuardId) ?? GetPromptValidatedGuard();
            IrGuardId = guard?.Id;
            return guard != null;
        }

        /// <summary>
        /// Position is required on every incident report, and once the report is for a Patrol
        /// Car the callsign is required too.
        ///
        /// Written out here rather than as [Required] on Officer because that type is also the
        /// body the mobile app posts to GuardSecurityNumberController, which is an
        /// [ApiController]: a model error there becomes an automatic 400 that the app cannot
        /// explain to the guard. The same two rules are applied in that controller in code, so
        /// both routes refuse the same reports for the same stated reason.
        ///
        /// The keys match the asp-validation-for spans on the page, so each message lands
        /// against its own field as well as in the validation summary.
        /// </summary>
        private void ValidateOfficerPositionAndCallSign()
        {
            var position = Report.Officer?.Position;

            if (string.IsNullOrWhiteSpace(position))
                ModelState.AddModelError("Report.Officer.Position", "Please select \"position\"");

            if (IsPatrolCarReport(position) && string.IsNullOrWhiteSpace(Report.Officer?.CallSign))
                ModelState.AddModelError("Report.Officer.CallSign",
                    "Please select \"your callsign\" - it is required for a Patrol Car");
        }

        /// <summary>
        /// Whether this report is a Patrol Car one. Decided from the chosen position's own
        /// IsPatrolCar flag first, because that is the same flag the page filters the Patrol Car
        /// list by and it cannot drift: the "Patrol Car" switch only reloads that list, and
        /// replacing a select's options raises no change event, so Report.IsPositionPatrolCar is
        /// left holding whatever it held before. It is still honoured as a fallback.
        /// </summary>
        private bool IsPatrolCarReport(string position)
        {
            if (!string.IsNullOrWhiteSpace(position) &&
                _configDataProvider.GetPositions().Any(z => z.IsPatrolCar &&
                    string.Equals(z.Name, position, StringComparison.OrdinalIgnoreCase)))
                return true;

            return Report.IsPositionPatrolCar || Request.Form["positionfilter"].Count > 0;
        }

        public async Task<JsonResult> OnPostUpload()
        {
            var success = false;
            var files = Request.Form.Files;
            if (files.Count == 1)
            {
                var file = files[0];
                if (file.Length > 0)
                {
                    try
                    {
                        var uploadFileName = Path.GetFileName(file.FileName);
                        string reportReference = HttpContext.Session.GetString("ReportReference");
                        var folderPath = Path.Combine(_WebHostEnvironment.WebRootPath, "Uploads", reportReference);
                        if (!Directory.Exists(folderPath))
                            Directory.CreateDirectory(folderPath);
                        using (var stream = System.IO.File.Create(Path.Combine(folderPath, uploadFileName)))
                        {
                            await file.CopyToAsync(stream);
                        }
                        // p1-102 add photos with heic extension-start
                        if (Path.GetExtension(file.FileName).Equals(".heic", StringComparison.OrdinalIgnoreCase))
                        {
                            var newuploadheic = Path.Combine(folderPath, Path.GetFileNameWithoutExtension(file.FileName) + ".jpg");

                            await ConvertHeicToJpgAsync(Path.Combine(folderPath, uploadFileName), folderPath);
                            //using (MagickImage image = new MagickImage(Path.Combine(folderPath, file.FileName)))
                            //{
                            //    // Save the image as JPEG
                            //    image.Format = MagickFormat.Jpg;
                            //    image.Write(newuploadheic);



                            //}
                            uploadFileName = Path.GetFileName(newuploadheic);
                            var fileToDelete = Path.Combine(folderPath, file.FileName);
                            if (System.IO.File.Exists(fileToDelete))
                                System.IO.File.Delete(fileToDelete);
                        }
                        // p1-102 add photos with heic extension-end
                        success = true;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error during file upload: {FileName}", file.FileName);
                    }
                }
            }

            return new JsonResult(new { attachmentId = Request.Form["attach_id"], success });
        }
        //public JsonResult OnPostUpload()
        //{
        //    var success = false;
        //    var files = Request.Form.Files;
        //    if (files.Count == 1)
        //    {
        //        var file = files[0];
        //        if (file.Length > 0)
        //        {
        //            try
        //            {
        //                var uploadFileName = Path.GetFileName(file.FileName);
        //                string reportReference = HttpContext.Session.GetString("ReportReference");
        //                var folderPath = Path.Combine(_WebHostEnvironment.WebRootPath, "Uploads", reportReference);
        //                if (!Directory.Exists(folderPath))
        //                    Directory.CreateDirectory(folderPath);
        //                using (var stream = System.IO.File.Create(Path.Combine(folderPath, uploadFileName)))
        //                {
        //                    file.CopyTo(stream);
        //                }
        //                // p1-102 add photos with heic extension-start
        //                //if (Path.GetExtension(file.FileName) == ".heic" || Path.GetExtension(file.FileName) == ".HEIC")
        //                //{
        //                //    var newuploadheic = Path.Combine(folderPath, Path.GetFileNameWithoutExtension(file.FileName) + ".jpg");


        //                //    using (MagickImage image = new MagickImage(Path.Combine(folderPath, file.FileName)))
        //                //    {
        //                //        // Save the image as JPEG
        //                //        image.Format = MagickFormat.Jpg;
        //                //        image.Write(newuploadheic);



        //                //    }
        //                //    uploadFileName = Path.GetFileName(newuploadheic);
        //                //    var fileToDelete = Path.Combine(folderPath, file.FileName);
        //                //    if (System.IO.File.Exists(fileToDelete))
        //                //        System.IO.File.Delete(fileToDelete);
        //                //}
        //                // p1-102 add photos with heic extension-end
        //                success = true;
        //            }
        //            catch (Exception)
        //            {

        //            }
        //        }
        //    }

        //    return new JsonResult(new { attachmentId = Request.Form["attach_id"], success });
        //}

        private bool SendEmail(string fileName)
        {
            var fromAddress = _EmailOptions.FromAddress.Split('|');
           
            //To get the Default Email start
            var ToAddreddAppset = _EmailOptions.ToAddress.Split('|');
            var toAddressData = _clientDataProvider.GetDefaultEmailAddress() + '|' + ToAddreddAppset[1];
            var toAddress = toAddressData.Split('|');
            var ToAddressFirststr = _clientDataProvider.GetDefaultEmailAddress();
            if (ToAddressFirststr == null)
            {
                toAddress = _EmailOptions.ToAddress.Split('|');
            }

            //To get the Default Email stop

            //var ccAddress = _EmailOptions.CcAddress.Split('|');
            List<IncidentReportField> incidentReportFields = _configDataProvider.GetReportFieldsByType(ReportFieldType.Reimburse);
            string emailAddress = null;
            foreach (var incidentReportField in incidentReportFields)
            {
                emailAddress = incidentReportField.Name;

            }
            var ccAddress = emailAddress.Split(',');     
            var subject = _EmailOptions.Subject;
            var messageHtml = _EmailOptions.Message;

            // Remove unwanted legacy sentences
            messageHtml = messageHtml.Replace("<br><br>Sites with access to the cloud file server will also have a copy stored in the relevant folder.", "");
            messageHtml = messageHtml.Replace("<br><br>Any concerns, please contact your relevant Citywatch Security Account Manager, or email <a href='mailto:control@citywatchsecurity.com.au'>control@citywatchsecurity.com.au</a>", "");

            string incidentTime = (Report.DateLocation.IncidentDate ?? Report.DateLocation.ReportDate).ToString("HH:mm");
            string summaryNotes = Report.Feedback;
            if (!string.IsNullOrEmpty(summaryNotes))
            {
                var lines = summaryNotes.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
                summaryNotes = string.Join("<br/>", lines);
            }

            string summaryHtml = $@"
<br/><br/>
<p>*** SUMMARY ***</p>
<br/>
<table style='border-collapse: collapse; width: 100%;'>
    <tr><td style='width: 150px; vertical-align: top;'>Client Site:</td><td style='vertical-align: top;'>{Report.DateLocation.ClientSite}</td></tr>
    <tr><td style='vertical-align: top;'>Time of Incident:</td><td style='vertical-align: top;'>{incidentTime} hrs</td></tr>
    <tr><td style='vertical-align: top;'>Notes:</td><td style='vertical-align: top;'>{summaryNotes}</td></tr>
</table>
<br/>
<p>**** END OF NOTES ***</p>
<br/>";

            messageHtml += summaryHtml;

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(fromAddress[1], fromAddress[0]));
            foreach (var address in GetToEmailAddressList(toAddress))
                message.To.Add(address);

            if (Report.DateLocation.ReimbursementYes)
            {
                foreach (var address in ccAddress)                 
                message.Cc.Add(new MimeKit.MailboxAddress(String.Empty,address));
            }
            ///* Mail Id added Bcc globoconsoftware for checking Ir Mail not getting Issue Start(date 13,09,2023) */
            //message.Bcc.Add(new MailboxAddress("globoconsoftware", "globoconsoftware@gmail.com"));
            ///* Mail Id added Bcc globoconsoftware end */
            var clientSite = _clientDataProvider.GetClientSites(null).SingleOrDefault(x => x.Name == Report.DateLocation.ClientSite && x.ClientType.Name == Report.DateLocation.ClientType);

            if (clientSite != null && !string.IsNullOrEmpty(clientSite.Emails))
            {
                foreach (var email in clientSite.Emails.Split(","))
                {
                    if (CommonHelper.IsValidEmail(email))
                        message.Cc.Add(new MailboxAddress(string.Empty, email.Trim()));
                }
            }
            
            // Add CC from Position if not already added
            var clientSitePosition = _clientDataProvider?.GetClientSitePosition(Report?.Officer?.Position);
            if (clientSitePosition != null && !string.IsNullOrWhiteSpace(clientSitePosition.EmailTo))
            {
                foreach (var email in clientSitePosition.EmailTo.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var trimmedEmail = email.Trim();
                    if (CommonHelper.IsValidEmail(trimmedEmail))
                    {
                        bool existsInTo = message.To.Mailboxes.Any(m => string.Equals(m.Address, trimmedEmail, StringComparison.OrdinalIgnoreCase));
                        bool existsInCc = message.Cc.Mailboxes.Any(m => string.Equals(m.Address, trimmedEmail, StringComparison.OrdinalIgnoreCase));
                        if (!existsInTo && !existsInCc)
                        {
                            message.Cc.Add(new MailboxAddress(string.Empty, trimmedEmail));
                        }
                    }
                }
            }

            message.Subject = $"{subject} - {Report.DateLocation.ClientType} - {Report.DateLocation.ClientSite}";

            var builder = new BodyBuilder()
            {
                HtmlBody = messageHtml
            };
            builder.Attachments.Add(fileName);
            message.Body = builder.ToMessageBody();

            using (var client = new SmtpClient())
            {
                client.Connect(_EmailOptions.SmtpServer, _EmailOptions.SmtpPort, MailKit.Security.SecureSocketOptions.None);
                if (!string.IsNullOrEmpty(_EmailOptions.SmtpUserName) &&
                    !string.IsNullOrEmpty(_EmailOptions.SmtpPassword))
                    client.Authenticate(_EmailOptions.SmtpUserName, _EmailOptions.SmtpPassword);
                client.Send(message);
                client.Disconnect(true);
            }

            return true;
        }



        private bool SendEmailWithAzureBlob(string fileName)
        {
            var fromAddress = _EmailOptions.FromAddress.Split('|');
            var ToAddreddAppset = _EmailOptions.ToAddress.Split('|');

            //var toAddressData = _clientDataProvider.GetDefaultEmailAddress() + '|' + ToAddreddAppset[1];

            var toAddressData = string.Empty;
            var thirpartyemail = getClientEmailId();
            var messageHtml = string.Empty; ;
            if (thirpartyemail != string.Empty)
            {
                toAddressData = thirpartyemail + '|' + ToAddreddAppset[1];
                var host = HttpContext.Request.Host.Host;
                var hostParts = host.Split('.');

                // Extract the client name
                string clientName = hostParts.Length > 1 && hostParts[0].Trim().ToLower() == "www"
                ? hostParts[1]
                : hostParts[0];
                var domain = _configDataProvider.GetSubDomainDetails(clientName);
                if(domain != null)
                {

                    string messageHtmlnew = _EmailOptions.Message;
                    string wordToReplace = "Citywatch Security";
                    string replacementWord = CapitalizeFirstLetter(domain.Domain);

                    // Regex to split into sentences based on punctuation (., !, ?)
                    string[] sentences = Regex.Split(messageHtmlnew, @"(?<=[.!?])\s+");

                    for (int i = 0; i < sentences.Length; i++)
                    {
                        // Replace whole word only (case-insensitive)
                        sentences[i] = Regex.Replace(
                            sentences[i],
                            $@"\b{Regex.Escape(wordToReplace)}\b",
                            replacementWord,
                            RegexOptions.IgnoreCase);
                    }

                    messageHtmlnew = string.Join(" ", sentences);
                    wordToReplace = "control@citywatchsecurity.com.au";
                    replacementWord =  thirpartyemail ;
                    sentences = Regex.Split(messageHtmlnew, @"(?<=[.!?])\s+");

                    for (int i = 0; i < sentences.Length; i++)
                    {
                        // Replace whole word only (case-insensitive)
                        sentences[i] = Regex.Replace(
                            sentences[i],
                            $@"\b{Regex.Escape(wordToReplace)}\b",
                            replacementWord,
                            RegexOptions.IgnoreCase);
                    }
                    messageHtmlnew = string.Join(" ", sentences);
                    messageHtml = messageHtmlnew;
                }
            }
            else
            {
                toAddressData = _clientDataProvider.GetDefaultEmailAddress() + '|' + ToAddreddAppset[1];
                messageHtml = _EmailOptions.Message;
            }
            

            var toAddress = toAddressData.Split('|');

            //var toAddress = _EmailOptions.ToAddress.Split('|');
            // var ccAddress = _EmailOptions.CcAddress.Split('|');
            List<IncidentReportField> incidentReportFields = _configDataProvider.GetReportFieldsByType(ReportFieldType.Reimburse);
            string emailAddress = null;
            foreach (var incidentReportField in incidentReportFields)
            {
                emailAddress = incidentReportField.Name;
                                                                 
            }
            string[] ccAddress = new string[] { };
            if (!string.IsNullOrEmpty(emailAddress))
            {
                ccAddress = emailAddress.Split(',');
            }
            var subject = _EmailOptions.Subject;
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(fromAddress[1], fromAddress[0]));
            foreach (var address in GetToEmailAddressList(toAddress))
                message.To.Add(address);
            if (Report.DateLocation.ReimbursementYes)
            {
                foreach (var address in ccAddress)
                    message.Cc.Add(new MimeKit.MailboxAddress(String.Empty, address));
            }

            /* Mail Id added Bcc globoconsoftware for checking Ir Mail not getting Issue Start(date 13,09,2023) */
            message.Bcc.Add(new MailboxAddress("globoconsoftware", "globoconsoftware@gmail.com"));
            // message.Bcc.Add(new MailboxAddress("globoconsoftware", "jishakallani@gmail.com"));
            /* Mail Id added Bcc globoconsoftware end */

            // Remove unwanted legacy sentences
            messageHtml = messageHtml.Replace("<br><br>Sites with access to the cloud file server will also have a copy stored in the relevant folder.", "");
            messageHtml = messageHtml.Replace("<br><br>Any concerns, please contact your relevant Citywatch Security Account Manager, or email <a href='mailto:control@citywatchsecurity.com.au'>control@citywatchsecurity.com.au</a>", "");

            string incidentTime = (Report.DateLocation.IncidentDate ?? Report.DateLocation.ReportDate).ToString("HH:mm");
            string summaryNotes = Report.Feedback;
            if (!string.IsNullOrEmpty(summaryNotes))
            {
                var lines = summaryNotes.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
                summaryNotes = string.Join("<br/>", lines);
            }

            string summaryHtml = $@"
<br/><br/>
<p>*** SUMMARY ***</p>
<br/>
<table style='border-collapse: collapse; width: 100%;'>
    <tr><td style='width: 150px; vertical-align: top;'>Client Site:</td><td style='vertical-align: top;'>{Report.DateLocation.ClientSite}</td></tr>
    <tr><td style='vertical-align: top;'>Time of Incident:</td><td style='vertical-align: top;'>{incidentTime} hrs</td></tr>
    <tr><td style='vertical-align: top;'>Notes:</td><td style='vertical-align: top;'>{summaryNotes}</td></tr>
</table>
<br/>
<p>**** END OF NOTES ***</p>
<br/>";

            messageHtml += summaryHtml;

            var clientSite = _clientDataProvider.GetClientSites(null).SingleOrDefault(x => x.Name == Report.DateLocation.ClientSite && x.ClientType.Name == Report.DateLocation.ClientType);

            if (clientSite != null && !string.IsNullOrEmpty(clientSite.Emails))
            {
                foreach (var email in clientSite.Emails.Split(","))
                {
                    if (CommonHelper.IsValidEmail(email))
                        message.Cc.Add(new MailboxAddress(string.Empty, email.Trim()));
                }
            }
            
            // Add CC from Position if not already added
            var clientSitePosition = _clientDataProvider?.GetClientSitePosition(Report?.Officer?.Position);
            if (clientSitePosition != null && !string.IsNullOrWhiteSpace(clientSitePosition.EmailTo))
            {
                foreach (var email in clientSitePosition.EmailTo.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var trimmedEmail = email.Trim();
                    if (CommonHelper.IsValidEmail(trimmedEmail))
                    {
                        bool existsInTo = message.To.Mailboxes.Any(m => string.Equals(m.Address, trimmedEmail, StringComparison.OrdinalIgnoreCase));
                        bool existsInCc = message.Cc.Mailboxes.Any(m => string.Equals(m.Address, trimmedEmail, StringComparison.OrdinalIgnoreCase));
                        if (!existsInTo && !existsInCc)
                        {
                            message.Cc.Add(new MailboxAddress(string.Empty, trimmedEmail));
                        }
                    }
                }
            }
            if (Report.SiteColourCodeId != 0  && Report.SiteColourCodeId!=null) {
                string colorcodes = _ViewDataService.GetFeedbackTemplatesByTypeByColor(3,Convert.ToInt32(Report.SiteColourCodeId));
                //for DESCRIBING color codes-start
                //if(colorcodes.Contains("Code ORANGE"))
                // { 
                //         Report.SiteColourCode = "Code ORANGE Event";
                // }
                //else if(colorcodes.Contains("Code BLUE"))
                // {
                //     Report.SiteColourCode = "Code BLUE Event";
                // }
                // else if (colorcodes.Contains("Code PINK"))
                // {
                //     Report.SiteColourCode = "Code PINK Event";
                // }
                // else if (colorcodes.Contains("Code PURPLE"))
                // {
                //     Report.SiteColourCode = "Code PURPLE Event";
                // }
                // else if (colorcodes.Contains("Code BLACK"))
                // {
                //     Report.SiteColourCode = "Code BLACK Event";
                // }
                // else if (colorcodes.Contains("Code YELLOW"))
                // {
                //     Report.SiteColourCode = "Code YELLOW Event";
                // }
                // else if (colorcodes.Contains("Code BROWN"))
                // {
                //     Report.SiteColourCode = "Code BROWN Event";
                // }
                // else if (colorcodes.Contains("Code GREY"))
                // {
                //     Report.SiteColourCode = "Code GREY Event";
                // }
                //else if(colorcodes.Contains("SEARCH - CODE GREY BOC"))
                // {
                //     Report.SiteColourCode = "Code GREY Event";
                // }

                // else if (colorcodes.Contains("Code RED"))
                // {
                //     Report.SiteColourCode = "Code RED Event";
                // }

                // else
                //{
                    Report.SiteColourCode = colorcodes;
                //}
                //for DESCRIBING color codes - end

               // Report.SiteColourCode = colorcodes;
               //message.Subject = $"{subject} - {Report.DateLocation.ClientType} - {Report.DateLocation.ClientSite}" + " " +  colorcodes;
               message.Subject = "Incident Report -" + " *** " + Report.SiteColourCode.ToUpper() + " *** - "+ Report.DateLocation.ClientType + " - " + Report.DateLocation.ClientSite;
            }
            else
            {
                message.Subject = $"{subject} - {Report.DateLocation.ClientType} - {Report.DateLocation.ClientSite}";
            }
            /* azure blob Implementation download link add to mail body 25-9-2023* Start*/
            var azureStorageConnectionString = _configuration.GetSection("AzureStorage").Get<List<string>>();
            if (azureStorageConnectionString.Count > 0)
            {
                if (azureStorageConnectionString[0] != null)
                {
                    string connectionString = azureStorageConnectionString[0];
                    string blobName = Path.GetFileName(fileName);
                    string containerName = "irfiles";
                    BlobServiceClient blobServiceClient = new BlobServiceClient(connectionString);
                    BlobContainerClient containerClient = blobServiceClient.GetBlobContainerClient(containerName);
                    containerClient.CreateIfNotExists();
                    /* The container Structure like irfiles/20230925*/
                    BlobClient blobClient = containerClient.GetBlobClient(new string(blobName.Take(8).ToArray()) + "/" + blobName);
                    using FileStream fs = System.IO.File.OpenRead(fileName);
                    var blobHttpHeader = new BlobHttpHeaders { ContentType = "application/pdf" };
                    /*Commented for local testing ,uncomment when go on live*/
                    blobClient.Upload(fs, new BlobUploadOptions { HttpHeaders = blobHttpHeader });
                    fs.Close();
                    //messageHtml = messageHtml + "<p>Where PDF attachment is greater than 12 MB, it may not appear due to your organisation email limits. In this situation simply " +
                    //"<a href=\" https://c4istorage1.blob.core.windows.net/irfiles/" + (new string(blobName.Take(8).ToArray()) + "/" + blobName) + "\" target=\"_blank\">" +
                    //"click here</a> to download the Incident Report, which are unlimited in size.</p>";
                    //messageHtml = messageHtml + "<p>File name : " + blobName + "</p>";

                    string encodedBlobName = Uri.EscapeDataString(blobName);
                    string folder = new string(blobName.Take(8).ToArray());
                    messageHtml += "<p>Where PDF attachment is greater than 12 MB, it may not appear due to your organisation email limits. In this situation simply " +
                        "<a href=\"https://c4istorage1.blob.core.windows.net/irfiles/"
                        + folder + "/" + encodedBlobName + "\" target=\"_blank\">" +
                        "click here</a> to download the Incident Report, which are unlimited in size.</p>";

                    messageHtml += "<p>File name : " + blobName + "</p>";
                }

            }
            /* azure blob Implementation 25-9-2023* End*/

            var builder = new BodyBuilder()
            {
                HtmlBody = messageHtml
            };
            /* Add attachment (IR PDF) to mail if Size <=12 MB , the link to download always add to  mail body Start*/
            FileInfo fileInfo = new FileInfo(fileName);
            var fileSizeInMB = (fileInfo.Length) / 1048576d;
            if (fileSizeInMB <= 12) // You can change this limit as needed
            {
                builder.Attachments.Add(fileName);

            }
            /* Add attachment to mail if Size <=12 MB end*/



            message.Body = builder.ToMessageBody();
            using (var client = new SmtpClient())
            {
                client.Connect(_EmailOptions.SmtpServer, _EmailOptions.SmtpPort, MailKit.Security.SecureSocketOptions.None);
                if (!string.IsNullOrEmpty(_EmailOptions.SmtpUserName) &&
                    !string.IsNullOrEmpty(_EmailOptions.SmtpPassword))
                    client.Authenticate(_EmailOptions.SmtpUserName, _EmailOptions.SmtpPassword);
                client.Send(message);
                client.Disconnect(true);
            }

            return true;
        }



        public static string CapitalizeFirstLetter(string input)
        {
            if (string.IsNullOrEmpty(input))
                return input;

            return char.ToUpper(input[0]) + input.Substring(1);
        }



        private bool AzureBlobUploadIrUploadWithOutMail(string fileName)
        {

            var status = true;
            try
            {
                /* azure blob Implementation download link add to mail body 25-9-2023* Start*/
                var azureStorageConnectionString = _configuration.GetSection("AzureStorage").Get<List<string>>();
                if (azureStorageConnectionString.Count > 0)
                {
                    if (azureStorageConnectionString[0] != null)
                    {
                        string connectionString = azureStorageConnectionString[0];
                        string blobName = Path.GetFileName(fileName);
                        string containerName = "irfiles";
                        BlobServiceClient blobServiceClient = new BlobServiceClient(connectionString);
                        BlobContainerClient containerClient = blobServiceClient.GetBlobContainerClient(containerName);
                        containerClient.CreateIfNotExists();
                        /* The container Structure like irfiles/20230925*/
                        BlobClient blobClient = containerClient.GetBlobClient(new string(blobName.Take(8).ToArray()) + "/" + blobName);
                        using FileStream fs = System.IO.File.OpenRead(fileName);
                        var blobHttpHeader = new BlobHttpHeaders { ContentType = "application/pdf" };
                        /*Commented for local testing ,uncomment when go on live*/
                        blobClient.Upload(fs, new BlobUploadOptions { HttpHeaders = blobHttpHeader });
                        fs.Close();
                    }

                }
                /* azure blob Implementation 25-9-2023* End*/

                

            }
            catch (Exception ex)
            {
                status = false;

            }

            return status;
        }





        private List<MailboxAddress> GetToEmailAddressList(string[] toAddress)
        {
            var emailAddressList = new List<MailboxAddress>();
            emailAddressList.Add(new MailboxAddress(toAddress[1], toAddress[0]));
            var fields = _configDataProvider.GetReportFields().ToList();

            void AddIfValid(string emailAddresses)
            {
                if (!string.IsNullOrWhiteSpace(emailAddresses))
                {
                    foreach (var email in emailAddresses.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        var trimmedEmail = email.Trim();
                        if (!string.IsNullOrWhiteSpace(trimmedEmail))
                        {
                            emailAddressList.Add(new MailboxAddress(string.Empty, trimmedEmail));
                        }
                    }
                }
            }

            /* Position email comes from IncidentReportPositions (Settings > C4i Fields > Position), added as Cc in the send methods.
               The old Position rows in IncidentReportFields are not shown anywhere in Settings, so they are no longer used. */
            AddIfValid(GetFieldEmailAddress(fields, ReportFieldType.NotifiedBy, Report.Officer.NotifiedBy));
            AddIfValid(GetFieldEmailAddress(fields, ReportFieldType.CallSign, Report.Officer.CallSign));
            AddIfValid(GetFieldEmailAddress(fields, ReportFieldType.ClientArea, Report.DateLocation.ClientArea));

            return emailAddressList;
        }

        private static string GetFieldEmailAddress(List<IncidentReportField> fields, ReportFieldType type, string fieldValue)
        {
            if (string.IsNullOrWhiteSpace(fieldValue)) return null;
            return fields.FirstOrDefault(x => x.TypeId == type && string.Equals(x.Name?.Trim(), fieldValue.Trim(), StringComparison.OrdinalIgnoreCase))?.EmailTo;
        }

        private string GetNextIrSequenceNumber()
        {
            var lastSequenceNumber = 0;
            var configuration = _appConfigurationProvider.GetConfigurationByName(LAST_USED_IR_SEQ_NO_CONFIG_NAME);
            if (configuration != null)
            {
                lastSequenceNumber = int.Parse(configuration.Value);
                lastSequenceNumber++;
                configuration.Value = lastSequenceNumber.ToString();
                _appConfigurationProvider.SaveConfiguration(configuration);
            }
            return lastSequenceNumber.ToString().PadLeft(5, '0');
        }

        private string GetIrSerialNumber(IncidentRequest incidentRequest)
        {
            if (incidentRequest.PatrolType == PatrolType.Alarm)
            {
                var incidentReports = _irDataProvider.GetIncidentReportsByJobNumber(incidentRequest.DateLocation.JobNumber);
                if (incidentReports.Any())
                {
                    var numberSuffix = GetJobNumberSuffix(incidentReports.Count - 1);
                    return $"{incidentRequest.OccurrenceNo}-{numberSuffix}";
                }

                return incidentRequest.OccurrenceNo;
            }

            return GetNextIrSequenceNumber();
        }

        private string GetJobNumberSuffix(int index)
        {
            const string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            var value = "";

            if (index >= letters.Length)
                value += letters[index / letters.Length - 1];
            value += letters[index % letters.Length];

            return value;
        }

        private int GetLogBookId(int clientSiteId, int EventDateTimeUtcOffsetMinute)
        {
            int logBookId;

            var localDateTime = DateTimeHelper.GetCurrentLocalTimeFromUtcMinute(EventDateTimeUtcOffsetMinute);      
            var logBook = _clientDataProvider.GetClientSiteLogBook(clientSiteId, LogBookType.DailyGuardLog, localDateTime.Date);
            if (logBook == null)
            {
                logBookId = _clientDataProvider.SaveClientSiteLogBook(new ClientSiteLogBook()
                {
                    ClientSiteId = clientSiteId,
                    Type = LogBookType.DailyGuardLog,
                    Date = localDateTime.Date,
                });
            }
            else
            {
                logBookId = logBook.Id;
            }

            return logBookId;
        }

        private void CreateGuardLogEntry(IncidentReport report)
        {
            // p6#73 timezone bug - Added by binoy 24-01-2024
            var logBookId = GetLogBookId(report.ClientSiteId.Value,(int)report.CreatedOnDateTimeUtcOffsetMinute);
            //var localDateTime = DateTimeHelper.GetCurrentLocalTimeFromUtcMinute((int)report.CreatedOnDateTimeUtcOffsetMinute);
            var guardLog = new GuardLog()
            {
                ClientSiteLogBookId = logBookId,
                EventDateTime = DateTime.Now,
                Notes = Path.GetFileNameWithoutExtension(report.FileName),
                IsSystemEntry = true,
                IrEntryType = report.IsEventFireOrAlarm ? IrEntryType.Alarm : IrEntryType.Normal,
                EventDateTimeLocal = report.CreatedOnDateTimeLocal,
                EventDateTimeLocalWithOffset = report.CreatedOnDateTimeLocalWithOffset,
                EventDateTimeZone = report.CreatedOnDateTimeZone,
                EventDateTimeZoneShort = report.CreatedOnDateTimeZoneShort,
                EventDateTimeUtcOffsetMinute = report.CreatedOnDateTimeUtcOffsetMinute,
                IsIRReportTypeEntry=true
            };
            _guardLogDataProvider.SaveGuardLog(guardLog);
        }
        //To Save the Position Of IR in to logbook start
        private void CreatePositionGuardLogEntry(IncidentReport report)
        {
            // p6#73 timezone bug - Added by binoy 24-01-2024
            var logBookId = GetLogBookId(report.ClientSitePositionId.Value, (int)report.CreatedOnDateTimeUtcOffsetMinute);
            //var localDateTime = DateTimeHelper.GetCurrentLocalTimeFromUtcMinute((int)report.CreatedOnDateTimeUtcOffsetMinute);
            var guardLog = new GuardLog()
            {
                ClientSiteLogBookId = logBookId,
                EventDateTime = DateTime.Now,
                Notes = Path.GetFileNameWithoutExtension(report.FileName),
                IsSystemEntry = true,
                IrEntryType = report.IsEventFireOrAlarm ? IrEntryType.Alarm : IrEntryType.Normal,
                EventDateTimeLocal = report.CreatedOnDateTimeLocal,
                EventDateTimeLocalWithOffset = report.CreatedOnDateTimeLocalWithOffset,
                EventDateTimeZone = report.CreatedOnDateTimeZone,
                EventDateTimeZoneShort = report.CreatedOnDateTimeZoneShort,
                EventDateTimeUtcOffsetMinute = report.CreatedOnDateTimeUtcOffsetMinute,
                IsIRReportTypeEntry = true
            };
            _guardLogDataProvider.SaveGuardLog(guardLog);
        }
        //To Save the Position Of IR in to logbook stop
        //To Save IR in control room start
        private void CreateControlRoomLogEntry(IncidentReport report)
        {
            var RadioCheckDetails = _guardLogDataProvider.GetRadiocheckLogbookDetails();
            // p6#73 timezone bug - Added by binoy 24-01-2024
            var logBookId = GetLogBookId(RadioCheckDetails.ClientSiteId, (int)report.CreatedOnDateTimeUtcOffsetMinute);
            //var localDateTime = DateTimeHelper.GetCurrentLocalTimeFromUtcMinute((int)report.CreatedOnDateTimeUtcOffsetMinute);

            var StampRcLogbook = _guardLogDataProvider.IsRClogbookStampRequired(report.NotifiedBy);

            if (report.ColourCode!=null || report.IsPatrol==true || StampRcLogbook)
            {

                if (report.ColourCode == null)
                {
                    var guardLog = new GuardLog()
                    {
                        ClientSiteLogBookId = logBookId,
                        EventDateTime = DateTime.Now,
                        Notes = Path.GetFileNameWithoutExtension(report.FileName),
                        IsSystemEntry = true,
                        IrEntryType = report.IsEventFireOrAlarm ? IrEntryType.Alarm : IrEntryType.Normal,
                        EventDateTimeLocal = report.CreatedOnDateTimeLocal,
                        EventDateTimeLocalWithOffset = report.CreatedOnDateTimeLocalWithOffset,
                        EventDateTimeZone = report.CreatedOnDateTimeZone,
                        EventDateTimeZoneShort = report.CreatedOnDateTimeZoneShort,
                        EventDateTimeUtcOffsetMinute = report.CreatedOnDateTimeUtcOffsetMinute,
                        IsIRReportTypeEntry = true,
                        RcLogbookStamp = StampRcLogbook
                    };
                    _guardLogDataProvider.SaveGuardLog(guardLog);
                }
                else
                {
                    var feedbackTypes = _configDataProvider.GetFeedbackTypes().Where(x => x.Name == "Colour Codes").Select(x => x.Id).FirstOrDefault();
                    var feedbackTemplatesEnabledColourCodes = _configDataProvider.GetFeedbackTemplates().Where(x => x.Type == feedbackTypes && x.SendtoRC==true);

                    var CheckSttaus = feedbackTemplatesEnabledColourCodes.Where(x => x.Id == report.ColourCode).FirstOrDefault();
                    if(CheckSttaus!=null)
                    {
                        if(CheckSttaus.Id!=0)
                        {

                            var guardLog = new GuardLog()
                            {
                                ClientSiteLogBookId = logBookId,
                                EventDateTime = DateTime.Now,
                                Notes = Path.GetFileNameWithoutExtension(report.FileName),
                                IsSystemEntry = true,
                                IrEntryType = report.IsEventFireOrAlarm ? IrEntryType.Alarm : IrEntryType.Normal,
                                EventDateTimeLocal = report.CreatedOnDateTimeLocal,
                                EventDateTimeLocalWithOffset = report.CreatedOnDateTimeLocalWithOffset,
                                EventDateTimeZone = report.CreatedOnDateTimeZone,
                                EventDateTimeZoneShort = report.CreatedOnDateTimeZoneShort,
                                EventDateTimeUtcOffsetMinute = report.CreatedOnDateTimeUtcOffsetMinute,
                                IsIRReportTypeEntry = true,
                                RcLogbookStamp = StampRcLogbook
                            };
                            _guardLogDataProvider.SaveGuardLog(guardLog);

                        }

                    }
                }

               
            }
           
        }
        //To Save IR in control room stop

        //To Generate Hash Code start
        private string GenerateHashCode(string input)
        {
            using (SHA256 sha256Hash = SHA256.Create())
            {
                byte[] bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(input));
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }
        private string GenerateFormattedString()
        {
            string[] segments = new string[5];
            Random random = new Random();

            for (int i = 0; i < segments.Length; i++)
            {
                switch (i)
                {
                    case 0:
                        segments[i] = GenerateRandomAlphanumeric(5, random);
                        break;
                    case 1:
                        segments[i] = GenerateRandomAlphanumeric(8, random);
                        break;
                    case 2:
                        segments[i] = GenerateRandomAlphanumeric(7, random);
                        break;
                    case 3:
                        segments[i] = "fjfjfjjfl9999";
                        break;
                    case 4:
                        segments[i] = "3456";
                        break;
                }
            }

            return string.Join("-", segments);
        }

        private string GenerateRandomAlphanumeric(int length, Random random)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
            return new string(Enumerable.Repeat(chars, length)
                .Select(s => s[random.Next(s.Length)]).ToArray());
        }

        //To Generate Hash Code stop
        private void ProcessIrSubmit()
        {
            var fileName = string.Empty;
            var processResult = new SortedDictionary<int, IrProcessFailure>();
            var reportGenerated = false;

            string input = GenerateFormattedString();
            string hashCode = GenerateHashCode(input);
            
            var remoteIpAddress = Request.HttpContext.Connection.RemoteIpAddress.ToString();

            // TODO: Remove session dependency on attachments
            Report.ReportReference = HttpContext.Session.GetString("ReportReference");
            if (string.IsNullOrEmpty(Report.ReportReference))
                processResult.Add(9000, new IrProcessFailure("Session timeout due to user inactivity. Failed to attach files", string.Empty));

            try
            {
                Report.HASH = hashCode;
                Report.IP = remoteIpAddress;
                Report.SerialNumber = GetIrSerialNumber(Report);
            }
            catch (Exception ex)
            {
                processResult.Add(9001, new IrProcessFailure($"Failed to get serial numbers. {ex.Message}", ex.StackTrace));
            }
            var clientType = _clientDataProvider.GetClientTypes().SingleOrDefault(z => z.Name == Report.DateLocation.ClientType);
            var clientSite = _clientDataProvider.GetClientSites(clientType.Id).SingleOrDefault(x => x.Name == Report.DateLocation.ClientSite);
            var PSPFName = _clientDataProvider.GetPSPF().SingleOrDefault(z => z.Name == Report.PSPFName);

            // Bill To is only filled client-side when the site is picked from the dropdown;
            // fall back to the site's configured Billing so the IR (PDF + IR Statistics) is never blank.
            if (Report.Officer != null && string.IsNullOrWhiteSpace(Report.Officer.Billing) && !string.IsNullOrWhiteSpace(clientSite?.Billing))
                Report.Officer.Billing = clientSite.Billing;

            var clientSitePosition = _clientDataProvider.GetClientSitePosition(Report.Officer.Position);
            //To get the clientType oF position stop
            // var clientSite = _clientDataProvider.GetClientSites(null).SingleOrDefault(x => x.Name == Report.DateLocation.ClientSite);
            try
            {
                /* Store the value of the Irresquest Object to seesion for create the Ir from the session start */
                HttpContext.Session.SetString("IRReport", JsonSerializer.Serialize(Report));
                /* Store the value of the Irresquest Object to seesion for create the Ir from the session end */
                var templateFilename = CheckIfTheUrlIsAThirdPartyUrl();
                fileName = _incidentReportGenerator.GeneratePdf(Report, clientSite, templateFilename);
                reportGenerated = true;
                TempData["ReportFileName"] = fileName;
                // TODO: Remove - debug log of GPS issue
                _logger.LogError($"IR GPS LOG | SN: {Report.SerialNumber} | 3b: {Report.WandScannedYes3b} | Show Inc Loc: {Report.DateLocation.ShowIncidentLocationAddress} | Gps: {Report.DateLocation.ClientSiteLiveGps} | Gps Deg: {Report.DateLocation.ClientSiteLiveGpsInDegrees}");
            }
            catch (Exception ex)
            {
                processResult.Add(9002, new IrProcessFailure($"Failed to generate Pdf report. {ex.Message}", ex.StackTrace));
            }

            var report = new IncidentReport()
            {
               
                FileName = fileName,
                CreatedOn = DateTime.UtcNow,
                ClientSiteId = clientSite?.Id,
                ReportDateTime = Report.DateLocation.ReportDate,
                IncidentDateTime = Report.DateLocation.IncidentDate,
                JobNumber = Report.DateLocation.JobNumber,
                JobTime = Report.DateLocation.JobTime,
                CallSign = Report.Officer.CallSign,
                NotifiedBy = Report.Officer.NotifiedBy,
                Billing = Report.Officer.Billing,
                IsEventFireOrAlarm = Report.EventType.AlarmActive || Report.EventType.AlarmDisabled || Report.EventType.Emergency,
                OccurNo = Report.OccurrenceNo,
                ActionTaken = Report.Feedback,
                IsPatrol = Report.IsPositionPatrolCar,
                Position = Report.Officer.Position,
                ClientArea = Report.DateLocation.ClientArea,
                SerialNo = Report.SerialNumber,
                ColourCode = Report.SiteColourCodeId,
                IsPlateLoaded = Report.PlateLoadedYes,
                PlateId = 0,
                VehicleRego = null,
                LogId = AuthUserHelper.LoggedInUserId.GetValueOrDefault(),
                IncidentReportEventTypes = Report.IrEventTypes.Select(z => new IncidentReportEventType() { EventType = z }).ToList(),
                PSPFId = PSPFName.Id,
                CreatedOnDateTimeLocal = Report.ReportCreatedLocalTimeZone.CreatedOnDateTimeLocal, // Task p6#73_TimeZone issue -- added by Binoy -- Start
                CreatedOnDateTimeLocalWithOffset = Report.ReportCreatedLocalTimeZone.CreatedOnDateTimeLocalWithOffset,
                CreatedOnDateTimeZone = Report.ReportCreatedLocalTimeZone.CreatedOnDateTimeZone,
                CreatedOnDateTimeZoneShort = Report.ReportCreatedLocalTimeZone.CreatedOnDateTimeZoneShort,
                CreatedOnDateTimeUtcOffsetMinute = Report.ReportCreatedLocalTimeZone.CreatedOnDateTimeUtcOffsetMinute, // Task p6#73_TimeZone issue -- added by Binoy -- End
                HASH=hashCode,
                ClientSitePositionId= clientSitePosition?.ClientsiteId//To get the Client Site Position 

            };
            /* Settled by ResolveIrGuardOnSubmit: the hidden field for non-admin users, the session
               for admins. A non-zero GuardId is what lets the Insert_IncidentReports trigger add
               the IR to ClientSiteRadioChecksActivityStatus (and so to its _History / Fusion). */
            if (IrGuardId.HasValue && IrGuardId.Value > 0)
            {
                report.GuardId = IrGuardId.Value;
            }

            if (!reportGenerated)
            {
                try
                {
                    string jsonString = JsonSerializer.Serialize(report);
                    _logger.LogInformation(jsonString);
                }
                catch (Exception ex)
                {
                    _logger.LogError("IR object serialization failed. " + ex.StackTrace);
                }
            }
            else
            {
                try
                {
                    _irDataProvider.SaveReport(report);


                    var ClientSiteRadioChecksActivityDetails = _guardLogDataProvider.GetClientSiteRadioChecksActivityDetails().Where(x => x.GuardId == report.GuardId && x.ClientSiteId == report.ClientSiteId && x.GuardLoginTime != null);
                    foreach (var ClientSiteRadioChecksActivity in ClientSiteRadioChecksActivityDetails)
                    {
                        ClientSiteRadioChecksActivity.NotificationCreatedTime = DateTime.Now;
                        _guardLogDataProvider.UpdateRadioChecklistEntry(ClientSiteRadioChecksActivity);
                    }


                    //for adding showing the IR information if an IR is created-start
                    //if (HttpContext.Session.GetString("GuardId") != null)
                    //{
                    //    var clientsiteRadioCheck = new ClientSiteRadioChecksActivityStatus()
                    //    {
                    //        ClientSiteId = Convert.ToInt32(report.ClientSiteId),
                    //        GuardId = Convert.ToInt32(HttpContext.Session.GetString("GuardId")),
                    //        LastIRCreatedTime = DateTime.Now,
                    //        IRId = report.Id,
                    //        ActivityType = "IR"
                    //    };
                    //    _guardLogDataProvider.SaveRadioChecklistEntry(clientsiteRadioCheck);
                    //}

                    //for adding showing the IR information if an IR is created-end
                    HttpContext.Session.Remove("GuardId");
                    if (report.IsPlateLoaded == true)
                    {
                        var incidentreportid = _clientDataProvider.GetMaxIncidentReportId(AuthUserHelper.LoggedInUserId.GetValueOrDefault());
                        var incidentreportsplateid = _clientDataProvider.GetIncidentDetailsKvlReport(AuthUserHelper.LoggedInUserId.GetValueOrDefault());
                        for (int i = 0; i < incidentreportsplateid.Count; i++)
                        {
                            _irDataProvider.UpdateReport(incidentreportid, Convert.ToInt32(incidentreportsplateid[i].Id));
                        }

                    }
                }
                catch (Exception ex)
                {
                    processResult.Add(9003, new IrProcessFailure($"Failed to save IR details. {ex.Message}", ex.StackTrace));
                }

                try
                {
                    if (report.ClientSiteId.HasValue)
                        CreateGuardLogEntry(report);
                    CreateControlRoomLogEntry(report);//To Save in the control room
                    /* Some positions are linked to client site 0 (no nominated logbook). HasValue alone
                       let those through: saving a logbook for site 0 broke the ClientSites foreign key,
                       and the failed ClientSiteLogBook stayed tracked on the DbContext, so the next
                       SaveChanges (the "IR Generated" site event log) failed with it. */
                    if (report.ClientSitePositionId.HasValue && report.ClientSitePositionId.Value > 0)
                    {
                        CreatePositionGuardLogEntry(report);
                    }


                }
                catch (Exception ex)
                {
                    processResult.Add(9013, new IrProcessFailure($"Failed to save logbook entry. {ex.Message}", ex.StackTrace));
                }

                try
                {
                    if (!Convert.ToBoolean(Request.Form["Report.DisableEmail"]))
                    {
                        SendEmailWithAzureBlob(Path.Combine(_WebHostEnvironment.WebRootPath, "Pdf", "Output", fileName));

                        /* Save log for duress button enable Start 02032024 dileep*/
                        var guradDetailsName = "Admin";
                        var guardId=0;
                        if (report.GuardId.HasValue && report.GuardId.Value > 0)
                        {
                            var GuradDetails = _clientDataProvider.GetGuradName(report.GuardId.Value);
                            guradDetailsName = GuradDetails.Name;
                            guardId= GuradDetails.Id;
                        }
                        _SiteEventLogDataProvider.SaveSiteEventLogData(
                            new SiteEventLog()
                            {
                                GuardId = guardId,
                                SiteId = report.ClientSiteId,
                                GuardName = guradDetailsName,
                                SiteName = _guardLogDataProvider.GetClientSites(report.ClientSiteId).FirstOrDefault().Name,
                                ProjectName = "ClientPortal",
                                ActivityType = "IR Generated",
                                Module = "Incident",
                                SubModule = "Register",
                                GoogleMapCoordinates = "",
                                IPAddress = Request.HttpContext.Connection.RemoteIpAddress.ToString(),
                                ToAddress = string.Empty,
                                ToMessage = string.Empty,
                                EventTime = DateTime.Now,
                                EventLocalTime = DateTime.Now,
                                EventStatus = "IR Generated"
                            }
                         ); 
                        /* Save log for duress button enable end*/
                    }
                    else
                    {
                        /* Store in Azure blobwithout mail send 06/032024 dileep*/
                        AzureBlobUploadIrUploadWithOutMail(Path.Combine(_WebHostEnvironment.WebRootPath, "Pdf", "Output", fileName));

                        /* Save log for duress button enable Start 02032024 dileep*/
                        var guradDetailsName = "Admin";
                        var guardId = 0;
                        if (report.GuardId.HasValue && report.GuardId.Value > 0)
                        {
                            var GuradDetails = _clientDataProvider.GetGuradName(report.GuardId.Value);
                            guradDetailsName = GuradDetails.Name;
                            guardId = GuradDetails.Id;
                        }
                        _SiteEventLogDataProvider.SaveSiteEventLogData(
                            new SiteEventLog()
                            {
                                GuardId = guardId,
                                SiteId = report.ClientSiteId,
                                GuardName = guradDetailsName,
                                SiteName = _guardLogDataProvider.GetClientSites(report.ClientSiteId).FirstOrDefault().Name,
                                ProjectName = "ClientPortal",
                                ActivityType = "IR Generated",
                                Module = "Incident",
                                SubModule = "Register",
                                GoogleMapCoordinates = "",
                                IPAddress = Request.HttpContext.Connection.RemoteIpAddress.ToString(),
                                ToAddress = string.Empty,
                                ToMessage = string.Empty,
                                EventTime = DateTime.Now,
                                EventLocalTime = DateTime.Now,
                                EventStatus = "IR Generated without email"
                            }
                         );
                        /* Save log for duress button enable end*/
                    }
                }
                catch (Exception ex)
                {
                    processResult.Add(9004, new IrProcessFailure($"Failed to send email. {ex.Message}", ex.StackTrace));
                }
            }

            TempData["ReportGenerated"] = reportGenerated;
            if (processResult.Count > 0)
            {
                TempData["Error"] = string.Join(Environment.NewLine, processResult.Select(z => $"{z.Key} - {z.Value.ErrorMessage}"));
                _logger.LogError(string.Join(Environment.NewLine, processResult.Select(z => z.Value.StackTrace)));
            }


            try
            {
                var folderPath = Path.Combine(_WebHostEnvironment.WebRootPath, "Uploads", Report.ReportReference);
                if (Directory.Exists(folderPath))
                    Directory.Delete(folderPath, true);

                var filePath = Path.Combine(_WebHostEnvironment.WebRootPath, "Pdf", "Output", fileName);
                if (System.IO.File.Exists(filePath))
                {
                    var dropBoxFolderPath = Path.Combine(_WebHostEnvironment.WebRootPath, "Pdf", "ToDropbox");
                    if (!Directory.Exists(dropBoxFolderPath))
                        Directory.CreateDirectory(dropBoxFolderPath);
                    System.IO.File.Move(filePath, Path.Combine(dropBoxFolderPath, fileName), true);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.StackTrace);
            }
        }
        public JsonResult OnPostPlateLoaded(Data.Models.IncidentReportsPlatesLoaded report)
        {
            var status = true;
            var message = "Success";
            try
            {
                report.LogId = AuthUserHelper.LoggedInUserId.GetValueOrDefault();

                if (HttpContext.Session.GetString("GuardId") != null)
                {
                    report.GuardId = Convert.ToInt32(HttpContext.Session.GetString("GuardId"));
                }

                _clientDataProvider.SavePlateLoaded(report);
            }
            catch (Exception ex)
            {
                status = false;
                message = "Error " + ex.Message;
            }

            return new JsonResult(new { status = status, message = message });
        }
        public IActionResult OnGetPlatesLoaded()
        {
            return new JsonResult(_configDataProvider.GetPlatesLoaded(AuthUserHelper.LoggedInUserId.GetValueOrDefault()));
        }
        public JsonResult OnPostDeletePlateLoaded(Data.Models.IncidentReportsPlatesLoaded report)
        {
            var status = true;
            var message = "Success";
            try
            {
                report.LogId = AuthUserHelper.LoggedInUserId.GetValueOrDefault();
                _clientDataProvider.DeletePlateLoaded(report);
            }
            catch (Exception ex)
            {
                status = false;
                message = "Error " + ex.Message;
            }

            return new JsonResult(new { status = status, message = message });
        }
        public JsonResult OnPostDeleteFullPlateLoaded(Data.Models.IncidentReportsPlatesLoaded report, int Count)
        {
            var status = true;
            var message = "Success";
            try
            {
                report.LogId = AuthUserHelper.LoggedInUserId.GetValueOrDefault();
                _clientDataProvider.DeleteFullPlateLoaded(report, Count);
            }
            catch (Exception ex)
            {
                status = false;
                message = "Error " + ex.Message;
            }

            return new JsonResult(new { status = status, message = message });
        }
        public JsonResult OnGetPlateLoaded(int TruckConfig)
        {


            var TruckConfigText = _clientDataProvider.GetKeyVehicleLogFieldsByTruckId(TruckConfig);





            return new JsonResult(new { TruckConfigText });
        }
        public JsonResult OnGetIfPlateExists(int PlateId, string TruckNo)
        {

            int LogId = AuthUserHelper.LoggedInUserId.GetValueOrDefault();

            var Count = _clientDataProvider.GetIncidentReportsPlatesCount(PlateId, TruckNo, AuthUserHelper.LoggedInUserId.GetValueOrDefault());



            return new JsonResult(new { Count });
        }
        public JsonResult OnGetFeedbackTypesId(string filter)
        {


            var TruckConfigText = _configDataProvider.GetFeedbackTypesId(filter);





            return new JsonResult(new { TruckConfigText });
        }
        public IActionResult OnGetClientAreas(string Id)
        {
            IncidentReportField ir = new IncidentReportField();
            ir.ClientSiteIds = _clientDataProvider.GetClientSites(null).Where(x => x.Name == Id).FirstOrDefault().Id.ToString();
            return new JsonResult(_ViewDataService.GetClientAreas(ir));
        }


        public async Task<string> ConvertHeicToJpgAsync(string heicFilePath, string outputDirectory)
        {
            try
            {
                var secretkey = string.Empty;
                var companydetail = _userDataProvider.GetCompanyDetails().SingleOrDefault(x => x.Id == 1);
                if (companydetail != null)
                {
                    secretkey = companydetail.ApiSecretkey;
                }
                // Initialize ConvertAPI with your API secret key
                var convertApi = new ConvertApi(secretkey);

                // Check if the HEIC file exists
                if (!System.IO.File.Exists(heicFilePath))
                {
                    throw new FileNotFoundException("The specified HEIC file does not exist.");
                }

                // Convert HEIC to JPG
                var conversionResult = await convertApi.ConvertAsync("heic", "jpg", new ConvertApiFileParam(heicFilePath));

                // Ensure the output directory exists
                if (!Directory.Exists(outputDirectory))
                {
                    Directory.CreateDirectory(outputDirectory);
                }

                // Path to save the converted JPG file
                //string jpgFilePath = Path.Combine(outputDirectory, $"{Path.GetFileNameWithoutExtension(heicFilePath)}.jpg");

                // Save the converted JPG file
                await conversionResult.SaveFilesAsync(outputDirectory);

                Console.WriteLine($"Conversion successful! JPG saved at: {outputDirectory}");
                return outputDirectory;  // Return the path to the converted file
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error during conversion: {ex.Message}");
                throw;  // Rethrow the exception for further handling if needed
            }
        }


        //retur templete 
        public string CheckIfTheUrlIsAThirdPartyUrl()
        {
            string defaultValue = _userDataProvider.GetThirdPartyDomainOrTemplateDetails()
                                                  .FirstOrDefault(x => x.SubDomainId == 0)
                                                  ?.FileName ?? string.Empty;

            var host = HttpContext.Request.Host.Host;
            var hostParts = host.Split('.');

            // Extract the client name
            string clientName = hostParts.Length > 1 && hostParts[0].Trim().ToLower() == "www"
                                ? hostParts[1]
                                : hostParts[0];

            if (!string.IsNullOrEmpty(clientName))
            {
                // Exclude reserved keywords
                 var reservedKeywords = new HashSet<string> { "www", "cws-ir", "test", "localhost" };
               // var reservedKeywords = new HashSet<string> { "www", "cws-ir", "test" };
                if (!reservedKeywords.Contains(clientName.Trim().ToLower()))
                {
                    var domain = _configDataProvider.GetSubDomainDetails(clientName);
                    if (domain != null)
                    {
                        var subDomainIrTemplate = _userDataProvider.GetThirdPartyDomainOrTemplateDetails()
                                                                   .FirstOrDefault(x => x.SubDomainId == domain.Id);

                        if (subDomainIrTemplate != null)
                        {
                            defaultValue = subDomainIrTemplate.FileName;
                        }
                    }
                }
            }

            return defaultValue;
        }



        public string getClientEmailId ()
        {
            string defaultValue = string.Empty;

            var host = HttpContext.Request.Host.Host;
            var hostParts = host.Split('.');

            // Extract the client name
            string clientName = hostParts.Length > 1 && hostParts[0].Trim().ToLower() == "www"
                                ? hostParts[1]
                                : hostParts[0];

            if (!string.IsNullOrEmpty(clientName))
            {
                // Exclude reserved keywords
                var reservedKeywords = new HashSet<string> { "www", "cws-ir", "test", "localhost" };
                //var reservedKeywords = new HashSet<string> { "www", "cws-ir", "test" };
                if (!reservedKeywords.Contains(clientName.Trim().ToLower()))
                {
                    var domain = _configDataProvider.GetSubDomainDetails(clientName);
                    if (domain != null)
                    {
                        var subDomainIrTemplate = _userDataProvider.GetThirdPartyDomainOrTemplateDetails()
                                                                   .FirstOrDefault(x => x.SubDomainId == domain.Id);

                        if (subDomainIrTemplate != null)
                        {
                            defaultValue = subDomainIrTemplate.DefaultEmail;
                        }
                    }
                }
            }

            return defaultValue;
        }

        /* ---------------- AI Assistance ----------------
           One entry point per operation, all Razor Page handlers rather than API controllers: this
           folder is covered by AuthorizeFolder("/Incident") in Program.cs, whereas everything under
           CityWatch.Web/API is deliberately anonymous for external schedulers. Putting the AI
           endpoints there would have let anyone spend the provider budget.

           The browser never calls LanguageTool or the LLM directly, so no provider credential
           reaches the page and validation, logging and rate limiting stay server-side. */

        /// <summary>Target languages for the Language Converter. Served so the list is not hard-coded in JavaScript.</summary>
        public JsonResult OnGetAiLanguages()
        {
            return new JsonResult(new
            {
                success = true,
                languages = _aiSettings.TargetLanguages
                    .Select(z => new { code = z.Code, name = z.Name })
                    .ToList(),
                maxTextLength = _aiSettings.MaxTextLength
            });
        }

        /// <summary>Grammar, spelling and style check. Returns suggestions; changes nothing.</summary>
        public async Task<JsonResult> OnPostAiGrammarCheck([FromForm] AiTextRequest request)
        {
            var text = request?.Text;
            var validationError = ValidateAiText(text);
            if (validationError != null)
                return new JsonResult(new { success = false, message = validationError });

            _logger.LogInformation("AI operation started: grammar check ({Length} characters).", text.Trim().Length);

            try
            {
                var result = await _languageTool.CheckAsync(text.Trim(), HttpContext.RequestAborted);
                _logger.LogInformation("AI operation completed: grammar check found {Count} suggestion(s).", result.Matches.Count);
                return new JsonResult(new { success = true, result });
            }
            catch (LanguageToolUnavailableException)
            {
                // Already logged with the provider detail by the service; the guard gets plain words.
                return new JsonResult(new { success = false, message = GrammarUnavailableMessage });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AI operation failed: grammar check.");
                return new JsonResult(new { success = false, message = GrammarUnavailableMessage });
            }
        }

        /// <summary>Professional rewrite of the incident text. Returns a result for the guard to review.</summary>
        public async Task<JsonResult> OnPostAiImproveIncident([FromForm] AiTextRequest request)
        {
            var text = request?.Text;
            var validationError = ValidateAiText(text);
            if (validationError != null)
                return new JsonResult(new { success = false, message = validationError });

            _logger.LogInformation("AI operation started: incident rewrite ({Length} characters).", text.Trim().Length);

            try
            {
                var resultText = await _ai.ImproveIncidentReportAsync(text.Trim(), HttpContext.RequestAborted);
                _logger.LogInformation("AI operation completed: incident rewrite.");

                return new JsonResult(new
                {
                    success = true,
                    result = new AiTextResult { OriginalText = text.Trim(), ResultText = resultText }
                });
            }
            catch (AiServiceUnavailableException)
            {
                return new JsonResult(new { success = false, message = AiUnavailableMessage });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AI operation failed: incident rewrite.");
                return new JsonResult(new { success = false, message = AiUnavailableMessage });
            }
        }

        /// <summary>Converts the incident text to another language or regional English variant.</summary>
        public async Task<JsonResult> OnPostAiTranslate([FromForm] AiTranslationRequest request)
        {
            var text = request?.Text;
            var validationError = ValidateAiText(text);
            if (validationError != null)
                return new JsonResult(new { success = false, message = validationError });

            // The target must be one this server offers - the posted value is never trusted.
            var target = _aiSettings.TargetLanguages
                .FirstOrDefault(z => string.Equals(z.Code, request.TargetLanguage, StringComparison.OrdinalIgnoreCase));

            if (target == null)
                return new JsonResult(new { success = false, message = "The selected language is not supported." });

            _logger.LogInformation("AI operation started: translation to {Target} ({Length} characters).",
                target.Code, text.Trim().Length);

            try
            {
                var resultText = await _ai.TranslateAsync(text.Trim(), target.Name, HttpContext.RequestAborted);
                _logger.LogInformation("AI operation completed: translation to {Target}.", target.Code);

                return new JsonResult(new
                {
                    success = true,
                    result = new AiTextResult { OriginalText = text.Trim(), ResultText = resultText }
                });
            }
            catch (AiServiceUnavailableException)
            {
                return new JsonResult(new { success = false, message = AiUnavailableMessage });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AI operation failed: translation request to {Target}.", target.Code);
                return new JsonResult(new { success = false, message = AiUnavailableMessage });
            }
        }

        // Wording fixed here so every failure path says the same thing to the guard.
        private const string GrammarUnavailableMessage = "Grammar checking is temporarily unavailable. Please try again.";
        private const string AiUnavailableMessage = "AI assistance is temporarily unavailable. Please try again.";
        internal const string EmptyTextMessage = "Text field requires content for AI to scan";

        /// <summary>
        /// Server-side validation, not a mirror of the JavaScript check: the handlers are reachable
        /// without the page. Returns null when the text is acceptable.
        /// </summary>
        private string ValidateAiText(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return EmptyTextMessage;

            if (text.Trim().Length > _aiSettings.MaxTextLength)
                return $"The text is too long for AI assistance. Please keep it under {_aiSettings.MaxTextLength:N0} characters.";

            return null;
        }
    }
}
