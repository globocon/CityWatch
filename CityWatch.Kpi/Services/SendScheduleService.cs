using CityWatch.Common.Helpers;
using CityWatch.Data.Enums;
using CityWatch.Data.Helpers;
using CityWatch.Data.Models;
using CityWatch.Data.Providers;
using CityWatch.Data.Services;
using CityWatch.Kpi.API;
using CityWatch.Kpi.Helpers;
using CityWatch.Kpi.Models;
using Dropbox.Api;
using Dropbox.Api.Common;
using Dropbox.Api.Files;
using Dropbox.Api.Users;
using MailKit.Net.Smtp;
using MailKit.Search;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;


namespace CityWatch.Kpi.Services
{
    public interface ISendScheduleService
    {
        //Kpi Send
        Task<string> ProcessSchedule(KpiSendSchedule schedule, DateTime reportStartDate, bool ignoreRecipients, bool upload);
        byte[] ProcessDownload(KpiSendSchedule schedule, DateTime reportStartDate, bool ignoreRecipients, bool upload);

        /// <summary>
        /// Emails an already-generated monthly report. Exposes the same private SendEmail that
        /// <see cref="ProcessSchedule"/> uses, so the progress-reporting run path in
        /// <c>FastReportService</c> sends a byte-identical message rather than a second copy of
        /// the recipient and attachment logic.
        /// </summary>
        void SendScheduleEmail(string reportFilePath, KpiSendSchedule schedule, DateTime reportDate, bool ignoreRecipients);

        //Kpi TimeSheet
        Task<string> ProcessTimeSheetSchedule(KpiSendTimesheetSchedules schedule, DateTime reportStartDate, bool ignoreRecipients, bool upload);
        byte[] ProcessDownloadTimeSheet(KpiSendTimesheetSchedules schedule, DateTime reportStartDate, bool ignoreRecipients, bool upload);

        //Kpi KV
        Task<string> ProcessKVSchedule(KpiSendKVSchedules schedule, DateTime reportStartDate, bool ignoreRecipients, bool upload);
        byte[] ProcessDownloadKVSchedule(KpiSendKVSchedules schedule, DateTime reportStartDate, bool ignoreRecipients, bool upload);

        //Kpi Custom Wand
        Task<(string, List<string>)> ProcessCustomWandSchedule(KpiSendCustomWandSchedules schedule, DateTime reportStartDate, bool ignoreRecipients,
            bool upload, bool isAutoRunFromScheduler, bool cleanUpFiles, bool sendMail);
    }

    public class SendScheduleService : ISendScheduleService
    {
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly EmailOptions _emailOptions;
        private readonly IImportJobDataProvider _importJobDataProvider;
        private readonly IImportDataService _importDataService;
        private readonly IReportGenerator _kpiReportGenerator;
        private readonly IKpiSchedulesDataProvider _kpiSchedulesDataProvider;
        private readonly IViewDataService _viewDataService;
        public readonly IPatrolDataReportService _patrolDataReportService;
        private readonly IClientDataProvider _clientDataProvider;
        private readonly ILogger<SendScheduleService> _logger;
        private readonly Settings _settings;
        private readonly ITimesheetGenerator _kpiTimesheetReportGenerator;
        private readonly IKeyVehicleGenerator _kpiKVReportGenerator;
        public readonly IWandStrikeReportDataService _wandStrikeReportDataService;
        public readonly ICustomWandExcelReportGenerator _customWandExcelReportGenerator;

        public SendScheduleService(IWebHostEnvironment webHostEnvironment,
            IOptions<EmailOptions> emailOptions,
            IImportJobDataProvider importJobDataProvider,
            IImportDataService importDataService,
            IReportGenerator kpiReportGenerator,
            IKpiSchedulesDataProvider kpiSchedulesDataProvider,
            IPatrolDataReportService patrolDataReportService,
            IViewDataService viewDataService,
            IClientDataProvider clientDataProvider,
            ILogger<SendScheduleService> logger,
            IOptions<Settings> settings,
            ITimesheetGenerator kpiTimesheetReportGenerator,
            IKeyVehicleGenerator kpiKVReportGenerator,
            IWandStrikeReportDataService wandStrikeReportDataService,
            ICustomWandExcelReportGenerator customWandExcelReportGenerator)
        {
            _webHostEnvironment = webHostEnvironment;
            _emailOptions = emailOptions.Value;
            _importJobDataProvider = importJobDataProvider;
            _importDataService = importDataService;
            _kpiReportGenerator = kpiReportGenerator;
            _kpiSchedulesDataProvider = kpiSchedulesDataProvider;
            _viewDataService = viewDataService;
            _patrolDataReportService = patrolDataReportService;
            _clientDataProvider = clientDataProvider;
            _logger = logger;
            _settings = settings.Value;
            _kpiTimesheetReportGenerator = kpiTimesheetReportGenerator;
            _kpiKVReportGenerator = kpiKVReportGenerator;
            _wandStrikeReportDataService = wandStrikeReportDataService;
            _customWandExcelReportGenerator = customWandExcelReportGenerator;
        }

        public async Task<string> ProcessSchedule(KpiSendSchedule schedule, DateTime reportStartDate, bool ignoreRecipients, bool upload)
        {
            var statusLog = new StringBuilder();
            try
            {
                statusLog.AppendFormat("Schedule {0} - Starting. ", schedule.Id);
                var siteIds = schedule.KpiSendScheduleClientSites.Select(z => z.ClientSiteId);
                var reportEndDate = reportStartDate.AddMonths(1).AddDays(-1);

                var siteReportFileNames = new List<string>();
                foreach (var siteId in siteIds)
                {
                    // Import Job
                    var serviceLog = new KpiDataImportJob()
                    {
                        ClientSiteId = siteId,
                        ReportDate = reportStartDate,
                        CreatedDate = DateTime.Now,
                    };
                    var jobId = _importJobDataProvider.SaveKpiDataImportJob(serviceLog);
                    await _importDataService.Run(jobId);

                    // Create Pdf Report
                    var fileName = _kpiReportGenerator.GeneratePdfReport(siteId, reportStartDate, reportEndDate, schedule.IsHrTimerPaused);
                    if (string.IsNullOrEmpty(fileName))
                    {
                        statusLog.AppendFormat("Site {0} - Error creating pdf. ", siteId);
                        continue;
                    }

                    siteReportFileNames.Add(Path.Combine(_webHostEnvironment.WebRootPath, "Pdf", "Output", fileName));
                    statusLog.AppendFormat("Site {0} - Completed. ", siteId);
                }

                if (siteReportFileNames.Any())
                {
                    schedule.ProjectName = GetSchduleIdentifier(schedule);

                    // Create summary page
                    var summaryFileName = CreateSummaryReport(schedule, reportStartDate, reportEndDate);

                    // Combine reports to a single pdf                    
                    var reportFileName = $"{FileNameHelper.GetSanitizedFileNamePart(schedule.ProjectName)} - Daily KPI Reports - {reportStartDate:MMM} {reportStartDate.Year}.pdf";
                    reportFileName = Path.Combine(_webHostEnvironment.WebRootPath, "Pdf", "Output", reportFileName);
                    PdfHelper.CombinePdfReports(reportFileName, siteReportFileNames, summaryFileName);

                    // Send Email
                    SendEmail(reportFileName, schedule, reportStartDate, ignoreRecipients);

                    if (upload)
                    {
                        schedule.NextRunOn = KpiSendScheduleRunOnCalculator.GetNextRunOn(schedule);
                        _kpiSchedulesDataProvider.SaveSendSchedule(schedule);

                        if (!_webHostEnvironment.IsDevelopment())
                            UploadReport(reportFileName, schedule, reportStartDate);
                    }

                    // Cleanup files
                    foreach (var fileName in siteReportFileNames)
                    {
                        if (File.Exists(fileName))
                            File.Delete(fileName);
                    }

                    if (File.Exists(reportFileName))
                        File.Delete(reportFileName);

                    if (File.Exists(summaryFileName))
                        File.Delete(summaryFileName);
                }

                statusLog.AppendFormat("Schedule {0} - Completed. ", schedule.Id);
            }
            catch (Exception ex)
            {
                statusLog.AppendFormat("Schedule {0} - Exception - {1}", schedule.Id, ex.Message);
            }

            return statusLog.ToString();
        }

        public async Task<string> ProcessTimeSheetSchedule(KpiSendTimesheetSchedules schedule, DateTime reportStartDate, bool ignoreRecipients, bool upload)
        {
            var statusLog = new StringBuilder();
            try
            {
                statusLog.AppendFormat("Schedule {0} - Starting. ", schedule.Id);
                var siteIds = schedule.KpiSendTimesheetClientSites.Select(z => z.ClientSiteId).ToArray();
                var reportEndDate = reportStartDate.AddMonths(1).AddDays(-1);

                var siteReportFileNames = new List<string>();

                string StartDate = reportStartDate.ToString("MM/dd/yyyy");
                string EndDate = "";
                if (reportEndDate != null)
                {
                    EndDate = reportEndDate.ToString("MM/dd/yyyy");
                }
                // Create Pdf Report
                var fileName = "";
                var clientSiteDetails = _clientDataProvider.GetGuardDetailsAllTimesheetList(siteIds, reportStartDate, reportEndDate);
                if (clientSiteDetails != null)
                {
                    int[] guardIds = clientSiteDetails.Select(x => x.GuardId).ToArray();
                    fileName = _kpiTimesheetReportGenerator.GeneratePdfTimesheetReportList(reportStartDate, reportEndDate, guardIds);


                }

                else
                {
                    int GuardID = 0;
                    fileName = _kpiTimesheetReportGenerator.GeneratePdfTimesheetReport(reportStartDate, reportEndDate, GuardID);
                }

                if (string.IsNullOrEmpty(fileName))
                {
                    statusLog.AppendFormat("Site {0} - Error creating pdf. ", siteIds);
                    //continue;
                }

                siteReportFileNames.Add(Path.Combine(_webHostEnvironment.WebRootPath, "Pdf", "Output", fileName));
                statusLog.AppendFormat("Site {0} - Completed. ", siteIds);



                if (siteReportFileNames.Any())
                {
                    schedule.ProjectName = GetSchduleIdentifierTimesheet(schedule);

                    // Create summary page
                    var summaryFileName = CreateSummaryReportTimesheet(schedule, reportStartDate, reportEndDate);

                    // Combine reports to a single pdf                    
                    var reportFileName = $"{FileNameHelper.GetSanitizedFileNamePart(schedule.ProjectName)} - Daily TimeSheet Reports - {reportStartDate:MMM} {reportStartDate.Year}.pdf";
                    reportFileName = Path.Combine(_webHostEnvironment.WebRootPath, "Pdf", "Output", reportFileName);
                    PdfHelper.CombinePdfReportsTimesheet(reportFileName, siteReportFileNames, summaryFileName);

                    // Send Email
                    SendEmailTimesheet(reportFileName, schedule, reportStartDate, ignoreRecipients);

                    if (upload)
                    {
                        schedule.NextRunOn = KpiTimesheetScheduleRunOnCalculator.GetNextRunOn(schedule);
                        _kpiSchedulesDataProvider.SaveTimesheetSchedule(schedule);

                        if (!_webHostEnvironment.IsDevelopment())
                            UploadReportTime(reportFileName, schedule, reportStartDate);
                    }

                    // Cleanup files
                    foreach (var fileName1 in siteReportFileNames)
                    {
                        if (File.Exists(fileName1))
                            File.Delete(fileName1);
                    }

                    if (File.Exists(reportFileName))
                        File.Delete(reportFileName);

                    if (File.Exists(summaryFileName))
                        File.Delete(summaryFileName);
                }

                statusLog.AppendFormat("Schedule {0} - Completed. ", schedule.Id);
            }
            catch (Exception ex)
            {
                statusLog.AppendFormat("Schedule {0} - Exception - {1}", schedule.Id, ex.Message);
            }

            return statusLog.ToString();
        }

        private bool UploadReport(string reportFileName, KpiSendSchedule schedule, DateTime reportDate)
        {
            var clientSiteIds = schedule.KpiSendScheduleClientSites.Select(z => z.ClientSiteId).ToArray();
            var ClientSiteKpiSettings = _clientDataProvider.GetClientSiteKpiSetting(clientSiteIds);

            var success = false;
            foreach (var settings in ClientSiteKpiSettings)
            {
                //This is active only upload new folder 27112024
                if (settings.DropboxScheduleisActive)
                {
                    if (settings != null && !string.IsNullOrEmpty(settings.DropboxImagesDir))
                    {
                        try
                        {
                            var dbxFilePath = $"{settings.DropboxImagesDir}/FLIR - Wand Recordings - IRs - Daily Logs/{reportDate.Date.Year}/{reportDate.Date:yyyyMM} - {reportDate.Date.ToString("MMMM").ToUpper()} DATA/x - Site KPI Telematics & Statistics/" + Path.GetFileName(reportFileName);
                            success = Task.Run(() => UploadDailyLogToDropbox(reportFileName, dbxFilePath)).Result;
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError($"KPI Report Upload | Failed | Schedule Id: {schedule.Id} Client Site Id: {settings.ClientSiteId}. Error: {ex.Message}");
                            _logger.LogError(ex.StackTrace);
                        }
                    }
                }
            }

            return success;
        }
        private bool UploadReportTime(string reportFileName, KpiSendTimesheetSchedules schedule, DateTime reportDate)
        {
            var clientSiteIds = schedule.KpiSendTimesheetClientSites.Select(z => z.ClientSiteId).ToArray();
            var ClientSiteKpiSettings = _clientDataProvider.GetClientSiteKpiSetting(clientSiteIds);

            var success = false;
            foreach (var settings in ClientSiteKpiSettings)
            {
                if (settings.DropboxScheduleisActive)
                {
                    if (settings != null && !string.IsNullOrEmpty(settings.DropboxImagesDir))
                    {
                        try
                        {
                            var dbxFilePath = $"{settings.DropboxImagesDir}/FLIR - Wand Recordings - IRs - Daily Logs/{reportDate.Date.Year}/{reportDate.Date:yyyyMM} - {reportDate.Date.ToString("MMMM").ToUpper()} DATA/x - Site KPI Telematics & Statistics/" + Path.GetFileName(reportFileName);
                            success = Task.Run(() => UploadDailyLogToDropbox(reportFileName, dbxFilePath)).Result;
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError($"KPI Report Upload | Failed | Schedule Id: {schedule.Id} Client Site Id: {settings.ClientSiteId}. Error: {ex.Message}");
                            _logger.LogError(ex.StackTrace);
                        }
                    }

                }
            }

            return success;
        }
        private async Task<bool> UploadDailyLogToDropbox(string fileToUpload, string dbxFilePath)
        {
            using var dbxTeam = new DropboxTeamClient(_settings.DropboxAccessToken, _settings.DropboxRefreshToken, _settings.DropboxAppKey, _settings.DropboxAppSecret, new DropboxClientConfig());
            var team = dbxTeam.Team.MembersListAsync().Result;
            if (team.Members.Count > 0)
            {
                var cwsMember = team.Members.SingleOrDefault(z => z.Profile.Email == _settings.DropboxUserEmail);
                if (cwsMember != null)
                {
                    var dbx = dbxTeam.AsMember(cwsMember.Profile.TeamMemberId);
                    var account = await dbx.Users.GetCurrentAccountAsync();
                    var nsId = new PathRoot.NamespaceId(account.RootInfo.RootNamespaceId);

                    await ChunkUpload(dbx, nsId, fileToUpload, dbxFilePath);
                }
            }
            return true;
        }

        private async Task<bool> ChunkUpload(DropboxClient client, PathRoot.NamespaceId nsId, string srcFilePath, string destFilePath)
        {
            int chunkSize = 128 * 1024;       // Chunk size is 128KB.
            if (new FileInfo(srcFilePath).Length < chunkSize)
                chunkSize = 16 * 1024;

            using var stream = new MemoryStream(File.ReadAllBytes(srcFilePath));
            int numChunks = (int)Math.Ceiling((double)stream.Length / chunkSize);

            byte[] buffer = new byte[chunkSize];
            string sessionId = null;
            try
            {
                for (var index = 0; index < numChunks; index++)
                {
                    var byteRead = stream.Read(buffer, 0, chunkSize);

                    using var memStream = new MemoryStream(buffer, 0, byteRead);
                    if (index == 0)
                    {
                        var result = await client.WithPathRoot(nsId).Files.UploadSessionStartAsync(body: memStream);
                        sessionId = result.SessionId;
                    }
                    else
                    {
                        var cursor = new UploadSessionCursor(sessionId, (ulong)(chunkSize * index));

                        if (index == numChunks - 1)
                            await client.WithPathRoot(nsId).Files.UploadSessionFinishAsync(cursor, new CommitInfo(destFilePath, mode: WriteMode.Overwrite.Instance), body: memStream);
                        else
                            await client.WithPathRoot(nsId).Files.UploadSessionAppendV2Async(cursor, body: memStream);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"KPI Report Upload | Failed | Src File: {srcFilePath} Dest File: {destFilePath}. Error: {ex.Message}");
                throw;
            }

            return true;
        }

        public void SendScheduleEmail(string reportFilePath, KpiSendSchedule schedule, DateTime reportDate, bool ignoreRecipients)
        {
            SendEmail(reportFilePath, schedule, reportDate, ignoreRecipients);
        }

        /// <summary>
        /// Parses <c>Email:TestModeRedirectTo</c>. Empty when the setting is absent or blank,
        /// which is the live configuration.
        /// </summary>
        public static IReadOnlyList<string> GetTestModeRedirectAddresses(EmailOptions emailOptions)
        {
            /* P1#375: the parsing moved to EmailRecipientHelper so Web's alert mails read the
               same setting the same way. Same semantics as before, plus semicolons and
               de-duplication. Kept as a method here because callers refer to it by this name. */
            return EmailRecipientHelper.GetTestModeRedirectAddresses(emailOptions);
        }

        /// <summary>
        /// Test-mode safety valve: when <c>Email:TestModeRedirectTo</c> is set, throws away
        /// every recipient the caller assembled and replaces them with the configured test
        /// addresses, so nothing can reach a client while a change is being verified.
        ///
        /// Deliberately blunt - it clears To, CC *and* BCC, including the standing
        /// globoconsoftware BCC - because a partial redirect is worse than none: it reads as
        /// safe while still delivering. Clearing rather than filtering also means a recipient
        /// added here in future is covered without anyone remembering to update this method.
        ///
        /// To go back to live sending, set the value to "" in appsettings.json and restart.
        /// </summary>
        private void ApplyTestModeRedirect(MimeMessage message)
        {
            var redirectTo = GetTestModeRedirectAddresses(_emailOptions);
            if (redirectTo.Count == 0)
                return;

            var suppressed = message.To.Count + message.Cc.Count + message.Bcc.Count;

            message.To.Clear();
            message.Cc.Clear();
            message.Bcc.Clear();

            foreach (var address in redirectTo)
                message.To.Add(new MailboxAddress(string.Empty, address));

            message.Subject = "[TEST] " + message.Subject;

            _logger.LogWarning(
                "Email TEST MODE is active: '{Subject}' redirected to {Redirect}. {Count} real recipient(s) suppressed. " +
                "Clear Email:TestModeRedirectTo in appsettings.json to resume live sending.",
                message.Subject, string.Join(", ", redirectTo), suppressed);
        }

        private void SendEmail(string fileName, KpiSendSchedule schedule, DateTime reportDate, bool ignoreRecipients)
        {
            var fromAddress = _emailOptions.FromAddress.Split('|');
            //To get the Default Email start Old Code
            //var ToAddreddAppset = _emailOptions.ToAddress.Split('|');
            //var toAddressData = _clientDataProvider.GetDefaultEmailAddress() + '|'+ ToAddreddAppset[1];
            //var toAddress = toAddressData.Split('|');
            //var ToAddressFirststr = _clientDataProvider.GetDefaultEmailAddress();
            //if (ToAddressFirststr==null)
            //{
            //    toAddress = _emailOptions.ToAddress.Split('|');
            //}

            //To get the Default Email stop end Old Code



            var subject = _emailOptions.Subject;
            var messageHtml = _emailOptions.Message;
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(fromAddress[1], fromAddress[0]));
            /*Default to adresss for kpi Schedule Start*/
            var Emails = _clientDataProvider.GetKPIScheduleDeafultMailbox().ToList();
            var emailAddresses = string.Join(",", Emails.Select(email => email.KPIMail));
            if (emailAddresses != null && emailAddresses != "")
            {
                var toAddressNew = emailAddresses.Split(',');
                foreach (var address in GetToEmailAddressList(toAddressNew))
                    message.To.Add(address);
            }
            /*Default to adresss for kpi Schedule end*/
            /* Mail Id added Bcc globoconsoftware for checking KPI Mail not getting Issue Start(date 17,01,2024) */

            message.Bcc.Add(new MailboxAddress("globoconsoftware", "globoconsoftware@gmail.com"));
            // message.Bcc.Add(new MailboxAddress("globoconsoftware2", "jishakallani@gmail.com"));
            /* Mail Id added Bcc globoconsoftware end */
            if (!ignoreRecipients)
            {
                if (!string.IsNullOrEmpty(schedule.EmailTo))
                {
                    foreach (var email in schedule.EmailTo.Split(","))
                    {
                        if (CommonHelper.IsValidEmail(email))
                            message.Cc.Add(new MailboxAddress(string.Empty, email.Trim()));
                    }
                }

                if (!string.IsNullOrEmpty(schedule.EmailBcc))
                {
                    foreach (var email in schedule.EmailBcc.Split(","))
                    {
                        if (CommonHelper.IsValidEmail(email))
                            message.Bcc.Add(new MailboxAddress(string.Empty, email.Trim()));
                    }
                }
            }
            message.Subject = $"{subject} - {schedule.ProjectName} - {reportDate:MMM yyyy}";

            // Applied last, after every recipient rule above has run, so nothing can slip
            // past it. No-op unless Email:TestModeRedirectTo is set.
            ApplyTestModeRedirect(message);

            var builder = new BodyBuilder()
            {
                HtmlBody = messageHtml
            };
            builder.Attachments.Add(fileName);
            message.Body = builder.ToMessageBody();

            using (var client = new SmtpClient())
            {
                client.Connect(_emailOptions.SmtpServer, _emailOptions.SmtpPort, MailKit.Security.SecureSocketOptions.None);
                if (!string.IsNullOrEmpty(_emailOptions.SmtpUserName) &&
                    !string.IsNullOrEmpty(_emailOptions.SmtpPassword))
                    client.Authenticate(_emailOptions.SmtpUserName, _emailOptions.SmtpPassword);
                client.Send(message);
                client.Disconnect(true);
            }
        }

        private void SendEmailTimesheet(string fileName, KpiSendTimesheetSchedules schedule, DateTime reportDate, bool ignoreRecipients)
        {
            var fromAddress = _emailOptions.FromAddress.Split('|');


            var subject = "Monthly TimeSheet Report";
            var messageHtml = "Dear Citywatch Security Client; <br><br>Please find attached Timesheet Records.</a>";
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(fromAddress[1], fromAddress[0]));
            /*Default to adresss for kpi Schedule Start*/
            //var Emails = _clientDataProvider.GetKPIScheduleDeafultMailbox().ToList();
            //var emailAddresses = string.Join(",", Emails.Select(email => email.TimesheetsMail));
            //if (emailAddresses != null && emailAddresses != "")
            //{
            //    var toAddressNew = emailAddresses.Split(',');
            //    foreach (var address in GetToEmailAddressList(toAddressNew))
            //        message.From.Add(address);
            //}
            /*Default to adresss for kpi Schedule end*/
            /* Mail Id added Bcc globoconsoftware for checking KPI Mail not getting Issue Start(date 17,01,2024) */

            message.Bcc.Add(new MailboxAddress("globoconsoftware", "globoconsoftware@gmail.com"));
            // message.Bcc.Add(new MailboxAddress("globoconsoftware2", "jishakallani@gmail.com"));
            /* Mail Id added Bcc globoconsoftware end */
            if (!ignoreRecipients)
            {
                if (!string.IsNullOrEmpty(schedule.EmailTo))
                {
                    foreach (var email in schedule.EmailTo.Split(","))
                    {
                        if (CommonHelper.IsValidEmail(email))
                            message.Cc.Add(new MailboxAddress(string.Empty, email.Trim()));
                    }
                }

                if (!string.IsNullOrEmpty(schedule.EmailBcc))
                {
                    foreach (var email in schedule.EmailBcc.Split(","))
                    {
                        if (CommonHelper.IsValidEmail(email))
                            message.Bcc.Add(new MailboxAddress(string.Empty, email.Trim()));
                    }
                }
            }
            message.Subject = $"{subject} - {schedule.ProjectName} - {reportDate:MMM yyyy}";

            // Applied last, after every recipient rule above has run, so nothing can slip
            // past it. No-op unless Email:TestModeRedirectTo is set.
            ApplyTestModeRedirect(message);

            var builder = new BodyBuilder()
            {
                HtmlBody = messageHtml
            };
            builder.Attachments.Add(fileName);
            message.Body = builder.ToMessageBody();

            using (var client = new SmtpClient())
            {
                client.Connect(_emailOptions.SmtpServer, _emailOptions.SmtpPort, MailKit.Security.SecureSocketOptions.None);
                if (!string.IsNullOrEmpty(_emailOptions.SmtpUserName) &&
                    !string.IsNullOrEmpty(_emailOptions.SmtpPassword))
                    client.Authenticate(_emailOptions.SmtpUserName, _emailOptions.SmtpPassword);
                client.Send(message);
                client.Disconnect(true);
            }
        }

        private void SendEmailCustomWand(List<string> fileNames, KpiSendCustomWandSchedules schedule, DateTime reportDate, bool ignoreRecipients)
        {
            var fromAddress = _emailOptions.FromAddress.Split('|');


            var subject = "Custom Wand Report";
            var messageHtml = "Dear Citywatch Security Client; <br><br>Please find attached Custom Wand Records.</a>";
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(fromAddress[1], fromAddress[0]));
            message.Bcc.Add(new MailboxAddress("globoconsoftware", "globoconsoftware@gmail.com"));
            /* Mail Id added Bcc globoconsoftware end */
            if (!ignoreRecipients)
            {
                if (!string.IsNullOrEmpty(schedule.EmailTo))
                {
                    foreach (var email in schedule.EmailTo.Split(","))
                    {
                        if (CommonHelper.IsValidEmail(email))
                            message.Cc.Add(new MailboxAddress(string.Empty, email.Trim()));
                    }
                }

                if (!string.IsNullOrEmpty(schedule.EmailBcc))
                {
                    foreach (var email in schedule.EmailBcc.Split(","))
                    {
                        if (CommonHelper.IsValidEmail(email))
                            message.Bcc.Add(new MailboxAddress(string.Empty, email.Trim()));
                    }
                }
            }
            message.Subject = $"{subject} - {schedule.ProjectName} - {reportDate:MMM yyyy}";

            // Applied last, after every recipient rule above has run, so nothing can slip
            // past it. No-op unless Email:TestModeRedirectTo is set.
            ApplyTestModeRedirect(message);

            var builder = new BodyBuilder()
            {
                HtmlBody = messageHtml
            };

            if (fileNames.Any() && fileNames.Count > 0)
            {
                foreach (var fileName in fileNames)
                {
                    builder.Attachments.Add(fileName);
                }
            }

            message.Body = builder.ToMessageBody();

            using (var client = new SmtpClient())
            {
                client.Connect(_emailOptions.SmtpServer, _emailOptions.SmtpPort, MailKit.Security.SecureSocketOptions.None);
                if (!string.IsNullOrEmpty(_emailOptions.SmtpUserName) &&
                    !string.IsNullOrEmpty(_emailOptions.SmtpPassword))
                    client.Authenticate(_emailOptions.SmtpUserName, _emailOptions.SmtpPassword);
                client.Send(message);
                client.Disconnect(true);
            }
        }
        private List<MailboxAddress> GetToEmailAddressList(string[] toAddress)
        {
            var emailAddressList = new List<MailboxAddress>();
            foreach (var item in toAddress)
            {
                emailAddressList.Add(new MailboxAddress(string.Empty, item));
            }
            return emailAddressList;
        }

        private string GetSchduleIdentifier(KpiSendSchedule schedule)
        {
            if (!string.IsNullOrEmpty(schedule.ProjectName))
                return schedule.ProjectName;

            if (schedule.KpiSendScheduleClientSites.Count == 1)
                return schedule.KpiSendScheduleClientSites.Single().ClientSite.Name;

            return string.Join(", ", schedule.KpiSendScheduleClientSites.Select(z => z.ClientSite.ClientType.Name).Distinct());
        }

        private string CreateSummaryReport(KpiSendSchedule schedule, DateTime reportStartDate, DateTime reportEndDate)
        {
            var coverSheetType = schedule.CoverSheetType;
            if (reportStartDate.Month != DateTime.Today.Month)
                coverSheetType = CoverSheetType.Monthly;

            ISummaryReportGenerator summaryReportGenerator = coverSheetType == CoverSheetType.Weekly ?
                new WeeklySummaryReportGenerator(_webHostEnvironment, _viewDataService, _patrolDataReportService, _kpiSchedulesDataProvider) :
                new MonthlySummaryReportGenerator(_webHostEnvironment, _viewDataService, _patrolDataReportService, _kpiSchedulesDataProvider);
            var summaryReportFromDate = coverSheetType == CoverSheetType.Weekly ? DateTime.Today.AddDays(-6) : reportStartDate;
            var summaryReportToDate = coverSheetType == CoverSheetType.Weekly ? DateTime.Today : reportEndDate;
            var summaryFileName = summaryReportGenerator.GeneratePdfReport(schedule, summaryReportFromDate, summaryReportToDate);
            summaryFileName = Path.Combine(_webHostEnvironment.WebRootPath, "Pdf", "Output", summaryFileName);
            return summaryFileName;
        }
        private string GetSchduleIdentifierTimesheet(KpiSendTimesheetSchedules schedule)
        {
            if (!string.IsNullOrEmpty(schedule.ProjectName))
                return schedule.ProjectName;

            if (schedule.KpiSendTimesheetClientSites.Count == 1)
                return schedule.KpiSendTimesheetClientSites.Single().ClientSite.Name;

            return string.Join(", ", schedule.KpiSendTimesheetClientSites.Select(z => z.ClientSite.ClientType.Name).Distinct());
        }

        private string CreateSummaryReportTimesheetNew(KpiSendTimesheetSchedules schedule, DateTime reportStartDate, DateTime reportEndDate, string FileName)
        {
            var summaryFileName = FileName;
            summaryFileName = Path.Combine(_webHostEnvironment.WebRootPath, "Pdf", "Output", summaryFileName);
            return summaryFileName;
        }
        private string CreateSummaryReportTimesheet(KpiSendTimesheetSchedules schedule, DateTime reportStartDate, DateTime reportEndDate)
        {

            var coverSheetType = CoverSheetType.Monthly;
            if (reportStartDate.Month != DateTime.Today.Month)
                coverSheetType = CoverSheetType.Monthly;

            ISummaryReportGenerator summaryReportGenerator = coverSheetType == CoverSheetType.Weekly ?
                new WeeklySummaryReportGenerator(_webHostEnvironment, _viewDataService, _patrolDataReportService, _kpiSchedulesDataProvider) :
                new MonthlySummaryReportGenerator(_webHostEnvironment, _viewDataService, _patrolDataReportService, _kpiSchedulesDataProvider);
            var summaryReportFromDate = coverSheetType == CoverSheetType.Weekly ? DateTime.Today.AddDays(-6) : reportStartDate;
            var summaryReportToDate = coverSheetType == CoverSheetType.Weekly ? DateTime.Today : reportEndDate;
            string StartDate = reportStartDate.ToString("MM/dd/yyyy");
            string EndDate = reportEndDate.ToString("MM/dd/yyyy");
            int[] ClientsiteIds = schedule.KpiSendTimesheetClientSites.Select(x => x.ClientSiteId).ToArray();

            var clientSiteDetails = _clientDataProvider.GetGuardDetailsAllTimesheetList(ClientsiteIds, reportStartDate, reportEndDate);
            var summaryFileName = "";
            if (clientSiteDetails != null)
            {
                int[] guardIds = clientSiteDetails.Select(x => x.GuardId).ToArray();
                summaryFileName = _kpiTimesheetReportGenerator.GeneratePdfTimesheetReportList(reportStartDate, reportEndDate, guardIds);


            }
            else
            {
                var GuardId = 0;
                summaryFileName = _kpiTimesheetReportGenerator.GeneratePdfTimesheetReport(reportStartDate, reportEndDate, GuardId);
                //fileName = $"{DateTime.Now.ToString("yyyyMMdd")} - Time Sheet -_{new Random().Next()}.pdf";
            }


            summaryFileName = Path.Combine(_webHostEnvironment.WebRootPath, "Pdf", "Output", summaryFileName);
            return summaryFileName;
        }
        public byte[] ProcessDownload(KpiSendSchedule schedule, DateTime reportStartDate, bool ignoreRecipients, bool upload)
        {
            var statusLog = new StringBuilder();
            byte[] fileBytes = null;
            try
            {
                statusLog.AppendFormat("Schedule {0} - Starting. ", schedule.Id);
                var siteIds = schedule.KpiSendScheduleClientSites.Select(z => z.ClientSiteId);
                var reportEndDate = reportStartDate.AddMonths(1).AddDays(-1);

                var siteReportFileNames = new List<string>();
                foreach (var siteId in siteIds)
                {
                    // Import Job
                    var serviceLog = new KpiDataImportJob()
                    {
                        ClientSiteId = siteId,
                        ReportDate = reportStartDate,
                        CreatedDate = DateTime.Now,
                    };
                    var jobId = _importJobDataProvider.SaveKpiDataImportJob(serviceLog);
                    //await _importDataService.Run(jobId);

                    // Create Pdf Report
                    var IsDownselect = schedule.IsCriticalDocumentDownselect;
                    int CriticalDocumentID = Convert.ToInt32(schedule.CriticalGroupNameID);
                    var fileName = _kpiReportGenerator.GeneratePdfReport(siteId, reportStartDate, reportEndDate, schedule.IsHrTimerPaused, IsDownselect, CriticalDocumentID);
                    if (string.IsNullOrEmpty(fileName))
                    {
                        statusLog.AppendFormat("Site {0} - Error creating pdf. ", siteId);
                        continue;
                    }

                    siteReportFileNames.Add(Path.Combine(_webHostEnvironment.WebRootPath, "Pdf", "Output", fileName));
                    statusLog.AppendFormat("Site {0} - Completed. ", siteId);
                }

                if (siteReportFileNames.Any())
                {
                    schedule.ProjectName = GetSchduleIdentifier(schedule);

                    // Create summary page
                    var summaryFileName = CreateSummaryReport(schedule, reportStartDate, reportEndDate);

                    // Combine reports to a single pdf                    
                    var reportFileName = $"{FileNameHelper.GetSanitizedFileNamePart(schedule.ProjectName)} - Daily KPI Reports - {reportStartDate:MMM} {reportStartDate.Year}.pdf";
                    reportFileName = Path.Combine(_webHostEnvironment.WebRootPath, "Pdf", "Output", reportFileName);
                    PdfHelper.CombinePdfReports(reportFileName, siteReportFileNames, summaryFileName);


                    // Send Email
                    //SendEmail(reportFileName, schedule, reportStartDate, ignoreRecipients);



                    if (upload)
                    {
                        schedule.NextRunOn = KpiSendScheduleRunOnCalculator.GetNextRunOn(schedule);
                        _kpiSchedulesDataProvider.SaveSendSchedule(schedule);

                        if (!_webHostEnvironment.IsDevelopment())
                            UploadReport(reportFileName, schedule, reportStartDate);
                    }

                    fileBytes = System.IO.File.ReadAllBytes(reportFileName);
                    //// Cleanup files
                    foreach (var fileName in siteReportFileNames)
                    {
                        if (File.Exists(fileName))
                            File.Delete(fileName);
                    }

                    if (File.Exists(reportFileName))
                        File.Delete(reportFileName);

                    if (File.Exists(summaryFileName))
                        File.Delete(summaryFileName);
                }

                statusLog.AppendFormat("Schedule {0} - Completed. ", schedule.Id);
            }
            catch (Exception ex)
            {
                statusLog.AppendFormat("Schedule {0} - Exception - {1}", schedule.Id, ex.Message);
            }

            return fileBytes;
        }

        public byte[] ProcessDownloadTimeSheet(KpiSendTimesheetSchedules schedule, DateTime reportStartDate, bool ignoreRecipients, bool upload)
        {
            var statusLog = new StringBuilder();
            byte[] fileBytes = null;
            try
            {
                statusLog.AppendFormat("Schedule {0} - Starting. ", schedule.Id);
                int[] siteIds = schedule.KpiSendTimesheetClientSites.Select(z => z.ClientSiteId).ToArray();
                var reportEndDate = reportStartDate.AddMonths(1).AddDays(-1);

                var siteReportFileNames = new List<string>();

                string StartDate = reportStartDate.ToString("MM/dd/yyyy");
                string EndDate = "";
                if (reportEndDate != null)
                {
                    EndDate = reportEndDate.ToString("MM/dd/yyyy");
                }
                var fileName = "";
                // Create Pdf Report
                //DateTime reportEndDate = DateTime.ParseExact("your_input_here", "MM/dd/yyyy", CultureInfo.InvariantCulture);
                var clientSiteDetails = _clientDataProvider.GetGuardDetailsAllTimesheetList(siteIds, reportStartDate, reportEndDate);

                if (clientSiteDetails != null)
                {
                    int[] guardIds = clientSiteDetails.Select(x => x.GuardId).ToArray();
                    fileName = _kpiTimesheetReportGenerator.GeneratePdfTimesheetReportList(reportStartDate, reportEndDate, guardIds);


                }
                else
                {
                    var GuardId = 0;
                    fileName = _kpiTimesheetReportGenerator.GeneratePdfTimesheetReport(reportStartDate, reportEndDate, GuardId);
                    //fileName = $"{DateTime.Now.ToString("yyyyMMdd")} - Time Sheet -_{new Random().Next()}.pdf";
                }

                if (string.IsNullOrEmpty(fileName))
                {
                    statusLog.AppendFormat("Site {0} - Error creating pdf. ", siteIds);
                    //continue;
                }

                siteReportFileNames.Add(Path.Combine(_webHostEnvironment.WebRootPath, "Pdf", "Output", fileName));
                statusLog.AppendFormat("Site {0} - Completed. ", siteIds);


                if (siteReportFileNames.Any())
                {
                    schedule.ProjectName = GetSchduleIdentifierTimesheet(schedule);

                    // Create summary page
                    var summaryFileName = CreateSummaryReportTimesheetNew(schedule, reportStartDate, reportEndDate, fileName);

                    // Combine reports to a single pdf                    
                    var reportFileName = $"{FileNameHelper.GetSanitizedFileNamePart(schedule.ProjectName)} - Daily TimeSheet Reports - {reportStartDate:MMM} {reportStartDate.Year}.pdf";
                    reportFileName = Path.Combine(_webHostEnvironment.WebRootPath, "Pdf", "Output", reportFileName);
                    PdfHelper.CombinePdfReportsTimesheet(reportFileName, siteReportFileNames, summaryFileName);





                    if (upload)
                    {
                        schedule.NextRunOn = KpiTimesheetScheduleRunOnCalculator.GetNextRunOn(schedule);
                        // _kpiSchedulesDataProvider.SaveSendSchedule(schedule);

                        if (!_webHostEnvironment.IsDevelopment())
                            UploadReportTime(reportFileName, schedule, reportStartDate);
                    }

                    fileBytes = System.IO.File.ReadAllBytes(reportFileName);
                    //// Cleanup files
                    foreach (var fileName1 in siteReportFileNames)
                    {
                        if (File.Exists(fileName1))
                            File.Delete(fileName1);
                    }

                    if (File.Exists(reportFileName))
                        File.Delete(reportFileName);

                    if (File.Exists(summaryFileName))
                        File.Delete(summaryFileName);
                }

                statusLog.AppendFormat("Schedule {0} - Completed. ", schedule.Id);
            }
            catch (Exception ex)
            {
                statusLog.AppendFormat("Schedule {0} - Exception - {1}", schedule.Id, ex.Message);
            }

            return fileBytes;
        }
        public async Task<string> ProcessKVSchedule(KpiSendKVSchedules schedule, DateTime reportStartDate, bool ignoreRecipients, bool upload)
        {
            var statusLog = new StringBuilder();
            try
            {
                statusLog.AppendFormat("Schedule {0} - Starting. ", schedule.Id);
                var siteIds = schedule.KpiSendKVClientSites.Select(z => z.ClientSiteId).ToArray();
                var reportEndDate = reportStartDate.AddMonths(1).AddDays(-1);

                var siteReportFileNames = new List<string>();

                string StartDate = reportStartDate.ToString("MM/dd/yyyy");
                string EndDate = "";
                if (reportEndDate != null)
                {
                    EndDate = reportEndDate.ToString("MM/dd/yyyy");
                }
                // _auditLogViewDataService.GetKeyVehicleLogsWithPOI(keyVehicleLogAuditLogRequest);

                // Create Pdf Report
                var fileName = "";
                //if (schedule.KpiSendKVClientSites.Count()>0)
                //{
                //    var clientsiteids = schedule.KpiSendKVClientSites
                //  .Select(x => x.ClientSiteId)
                //  .ToArray();
                //    fileName = _kpiKVReportGenerator.GeneratePdfKeyVehicleReportList(reportStartDate, reportEndDate, schedule);
                //}
                if (schedule.KpiSendKVClientSites.Count <= 0)
                {
                    return string.Empty;
                }
                var clientsiteids = schedule.KpiSendKVClientSites
                  .Select(x => x.ClientSiteId)
                  .ToArray();
                var clientSiteKpiSettings = _clientDataProvider.GetClientSiteKpiSetting(clientsiteids).ToList();
                if (!clientSiteKpiSettings.Any())
                {
                    return string.Empty;
                }
                foreach (var clientSiteKpiSetting in clientSiteKpiSettings)
                {

                    fileName = _kpiKVReportGenerator.GeneratePdfReportWithClientSiteIds(clientSiteKpiSetting.ClientSiteId, schedule, reportStartDate, reportEndDate);

                    // fileName = _kpiTimesheetReportGenerator.GeneratePdfTimesheetReport(reportStartDate, reportEndDate, _kpiKVReportGenerator);


                    if (string.IsNullOrEmpty(fileName))
                    {
                        statusLog.AppendFormat("Site {0} - Error creating pdf. ", siteIds);
                        //continue;
                    }
                    if (upload)
                    {
                        schedule.NextRunOn = KpiKVScheduleRunOnCalculator.GetNextRunOn(schedule);
                        _kpiSchedulesDataProvider.SaveKVSchedule(schedule);

                        if (!_webHostEnvironment.IsDevelopment())
                            UploadReportKV(fileName, schedule, reportStartDate);
                    }
                    var reportFileName = Path.Combine(_webHostEnvironment.WebRootPath, "Pdf", "Output", fileName);
                    SendEmailKV(reportFileName, schedule, reportStartDate, ignoreRecipients);

                    siteReportFileNames.Add(Path.Combine(_webHostEnvironment.WebRootPath, "Pdf", "Output", fileName));
                }
                statusLog.AppendFormat("Site {0} - Completed. ", siteIds);




                statusLog.AppendFormat("Schedule {0} - Completed. ", schedule.Id);
            }
            catch (Exception ex)
            {
                statusLog.AppendFormat("Schedule {0} - Exception - {1}", schedule.Id, ex.Message);
            }

            return statusLog.ToString();
        }
        private void SendEmailKV(string fileName, KpiSendKVSchedules schedule, DateTime reportDate, bool ignoreRecipients)
        {
            var fromAddress = _emailOptions.FromAddress.Split('|');


            var subject = "Monthly KeyVehicle Report";
            var messageHtml = "Dear Citywatch Security Client; <br><br>Please find attached KeyVehicle Records.</a>";
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(fromAddress[1], fromAddress[0]));
            /*Default to adresss for kpi Schedule Start*/
            //var Emails = _clientDataProvider.GetKPIScheduleDeafultMailbox().ToList();
            //var emailAddresses = string.Join(",", Emails.Select(email => email.TimesheetsMail));
            //if (emailAddresses != null && emailAddresses != "")
            //{
            //    var toAddressNew = emailAddresses.Split(',');
            //    foreach (var address in GetToEmailAddressList(toAddressNew))
            //        message.From.Add(address);
            //}
            /*Default to adresss for kpi Schedule end*/
            /* Mail Id added Bcc globoconsoftware for checking KPI Mail not getting Issue Start(date 17,01,2024) */

            message.Bcc.Add(new MailboxAddress("globoconsoftware", "globoconsoftware@gmail.com"));
            // message.Bcc.Add(new MailboxAddress("globoconsoftware2", "jishakallani@gmail.com"));
            /* Mail Id added Bcc globoconsoftware end */
            if (!ignoreRecipients)
            {
                if (!string.IsNullOrEmpty(schedule.EmailTo))
                {
                    foreach (var email in schedule.EmailTo.Split(","))
                    {
                        if (CommonHelper.IsValidEmail(email))
                            message.Cc.Add(new MailboxAddress(string.Empty, email.Trim()));
                    }
                }

                if (!string.IsNullOrEmpty(schedule.EmailBcc))
                {
                    foreach (var email in schedule.EmailBcc.Split(","))
                    {
                        if (CommonHelper.IsValidEmail(email))
                            message.Bcc.Add(new MailboxAddress(string.Empty, email.Trim()));
                    }
                }
            }
            message.Subject = $"{subject} - {schedule.ProjectName} - {reportDate:MMM yyyy}";

            // Applied last, after every recipient rule above has run, so nothing can slip
            // past it. No-op unless Email:TestModeRedirectTo is set.
            ApplyTestModeRedirect(message);

            var builder = new BodyBuilder()
            {
                HtmlBody = messageHtml
            };
            builder.Attachments.Add(fileName);
            message.Body = builder.ToMessageBody();

            using (var client = new SmtpClient())
            {
                client.Connect(_emailOptions.SmtpServer, _emailOptions.SmtpPort, MailKit.Security.SecureSocketOptions.None);
                if (!string.IsNullOrEmpty(_emailOptions.SmtpUserName) &&
                    !string.IsNullOrEmpty(_emailOptions.SmtpPassword))
                    client.Authenticate(_emailOptions.SmtpUserName, _emailOptions.SmtpPassword);
                client.Send(message);
                client.Disconnect(true);
            }
        }

        public byte[] ProcessDownloadKVSchedule(KpiSendKVSchedules schedule, DateTime reportStartDate, bool ignoreRecipients, bool upload)
        {

            var statusLog = new StringBuilder();
            byte[] fileBytes = null;
            try
            {
                statusLog.AppendFormat("Schedule {0} - Starting. ", schedule.Id);
                int[] siteIds = schedule.KpiSendKVClientSites.Select(z => z.ClientSiteId).ToArray();
                var reportEndDate = reportStartDate.AddMonths(1).AddDays(-1);

                var siteReportFileNames = new List<string>();

                string StartDate = reportStartDate.ToString("MM/dd/yyyy");
                string EndDate = "";
                if (reportEndDate != null)
                {
                    EndDate = reportEndDate.ToString("MM/dd/yyyy");
                }
                var fileName = "";
                // Create Pdf Report
                //DateTime reportEndDate = DateTime.ParseExact("your_input_here", "MM/dd/yyyy", CultureInfo.InvariantCulture);
                var clientsiteids = schedule.KpiSendKVClientSites
                  .Select(x => x.ClientSiteId)
                  .ToArray();
                var clientSiteKpiSettings = _clientDataProvider.GetClientSiteKpiSetting(clientsiteids).ToList();


                fileName = _kpiKVReportGenerator.GeneratePdfReport(clientSiteKpiSettings, schedule, reportStartDate, reportEndDate);
                if (string.IsNullOrEmpty(fileName))
                {
                    statusLog.AppendFormat("Site {0} - Error creating pdf. ", siteIds);
                    //continue;
                }

                siteReportFileNames.Add(Path.Combine(_webHostEnvironment.WebRootPath, "Pdf", "Output", fileName));
                statusLog.AppendFormat("Site {0} - Completed. ", siteIds);


                if (siteReportFileNames.Any())
                {
                    //schedule.ProjectName = GetSchduleIdentifierTimesheet(schedule);

                    // Create summary page
                    //var summaryFileName = CreateSummaryReportTimesheetNew(schedule, reportStartDate, reportEndDate, fileName);

                    // Combine reports to a single pdf                    
                    //var reportFileName = $"{FileNameHelper.GetSanitizedFileNamePart(schedule.ProjectName)} - Daily KV Reports - {reportStartDate:MMM} {reportStartDate.Year}.pdf";
                    var reportFileName = Path.Combine(_webHostEnvironment.WebRootPath, "Pdf", "Output", fileName);
                    //PdfHelper.CombinePdfReportsTimesheet(reportFileName, siteReportFileNames, summaryFileName);

                    //PdfHelper.CombinePdfReportsTimesheet(reportFileName, siteReportFileNames,null);



                    if (upload)
                    {
                        schedule.NextRunOn = KpiKVScheduleRunOnCalculator.GetNextRunOn(schedule);
                        // _kpiSchedulesDataProvider.SaveSendSchedule(schedule);

                        if (!_webHostEnvironment.IsDevelopment())
                            UploadReportKV(reportFileName, schedule, reportStartDate);
                    }

                    fileBytes = System.IO.File.ReadAllBytes(reportFileName);
                    //// Cleanup files
                    //foreach (var fileName1 in siteReportFileNames)
                    //{
                    //    if (File.Exists(fileName1))
                    //        File.Delete(fileName1);
                    //}

                    //if (File.Exists(reportFileName))
                    //    File.Delete(reportFileName);

                    //if (File.Exists(summaryFileName))
                    //    File.Delete(summaryFileName);
                }

                statusLog.AppendFormat("Schedule {0} - Completed. ", schedule.Id);
            }
            catch (Exception ex)
            {
                statusLog.AppendFormat("Schedule {0} - Exception - {1}", schedule.Id, ex.Message);
            }

            return fileBytes;
        }
        private bool UploadReportKV(string reportFileName, KpiSendKVSchedules schedule, DateTime reportDate)
        {
            var clientSiteIds = schedule.KpiSendKVClientSites.Select(z => z.ClientSiteId).ToArray();
            var ClientSiteKpiSettings = _clientDataProvider.GetClientSiteKpiSetting(clientSiteIds);

            var success = false;
            foreach (var settings in ClientSiteKpiSettings)
            {
                if (settings.DropboxScheduleisActive)
                {
                    if (settings != null && !string.IsNullOrEmpty(settings.DropboxImagesDir))
                    {
                        try
                        {
                            var dbxFilePath = $"{settings.DropboxImagesDir}/FLIR - Wand Recordings - IRs - Key Vehicle Logs/{reportDate.Date.Year}/{reportDate.Date:yyyyMM} - {reportDate.Date.ToString("MMMM").ToUpper()} DATA/x - Site KPI Telematics & Statistics/" + Path.GetFileName(reportFileName);
                            success = Task.Run(() => UploadDailyLogToDropbox(reportFileName, dbxFilePath)).Result;
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError($"KPI Report Upload | Failed | Schedule Id: {schedule.Id} Client Site Id: {settings.ClientSiteId}. Error: {ex.Message}");
                            _logger.LogError(ex.StackTrace);
                        }
                    }

                }
            }

            return success;
        }


        //Custom Wand Start
        public async Task<(string, List<string>)> ProcessCustomWandSchedule(KpiSendCustomWandSchedules schedule, DateTime reportStartDate, bool ignoreRecipients,
            bool upload, bool isAutoRunFromScheduler, bool cleanUpFiles, bool sendMail)
        {
            var statusLog = new StringBuilder();
            var siteReportFileNames = new List<string>();

            try
            {
                statusLog.AppendLine($"Schedule {schedule.Id} - Starting. Run Type: {(isAutoRunFromScheduler ? "Auto Scheduler" : "Manual")}.");
                var siteIds = schedule.KpiSendCustomWandClientSites.Select(z => z.ClientSiteId).ToArray();
                DateTime reportEndDate = DateTime.Today;
                string filePath = Path.Combine(_webHostEnvironment.WebRootPath, "Excel", "Output");

                if (schedule.Frequency == SendSchdeuleFrequency.Daily)
                {
                    if (!isAutoRunFromScheduler)
                    {
                        // Report the Mon-Sun week containing the picked date. If that week
                        // has not finished yet, stop at yesterday (today's data is incomplete).
                        int diff = (7 + (reportStartDate.DayOfWeek - DayOfWeek.Monday)) % 7;
                        DateTime startOfWeek = reportStartDate.AddDays(-1 * diff).Date;
                        DateTime endOfWeek = startOfWeek.AddDays(6);
                        DateTime yesterday = DateTime.Today.AddDays(-1);
                        reportStartDate = startOfWeek;
                        reportEndDate = endOfWeek < yesterday ? endOfWeek : yesterday;
                        // Current week picked on its Monday: nothing finished yet, so report Monday alone.
                        if (reportEndDate < reportStartDate)
                            reportEndDate = reportStartDate;
                    }
                    else
                    {
                        // Send yesterday's scan data in report
                        //reportStartDate = DateTime.Today.AddDays(-1);
                        //reportEndDate = reportStartDate; // DateTime.Today;

                        // Send Monday to till yesterday's scan data in report
                        reportEndDate = reportStartDate = DateTime.Today.AddDays(-1);
                        //Find Monday of the week
                        int diff = (7 + (reportStartDate.DayOfWeek - DayOfWeek.Monday)) % 7;
                        DateTime startOfWeek = reportStartDate.AddDays(-1 * diff).Date;
                        reportStartDate = startOfWeek;

                    }
                }

                if (schedule.Frequency == SendSchdeuleFrequency.Weekly)
                {
                    if (!isAutoRunFromScheduler)
                    {

                        // Assuming week starts on Monday
                        int diff = (7 + (reportStartDate.DayOfWeek - DayOfWeek.Monday)) % 7;

                        DateTime startOfWeek = reportStartDate.AddDays(-1 * diff).Date;
                        DateTime endOfWeek = startOfWeek.AddDays(6);
                        reportStartDate = startOfWeek;
                        reportEndDate = endOfWeek;

                    }
                    else
                    {
                        //Send Previous week scan data in report
                        // Assuming week starts on Monday
                        int diff = (7 + (reportStartDate.DayOfWeek - DayOfWeek.Monday)) % 7;

                        // Monday of the current week
                        DateTime currentWeekMonday = reportStartDate.AddDays(-diff).Date;

                        // Previous week's Monday and Sunday
                        reportStartDate = currentWeekMonday.AddDays(-7);
                        reportEndDate = currentWeekMonday.AddDays(-1);
                    }
                }
                if (schedule.Frequency == SendSchdeuleFrequency.Monthly)
                {
                    if (!isAutoRunFromScheduler)
                    {
                        reportEndDate = reportStartDate;
                        reportStartDate = new DateTime(reportStartDate.Year, reportStartDate.Month, 1);
                    }
                    else
                    {
                        //Send current month scan data in report
                        reportStartDate = new DateTime(reportStartDate.Year, reportStartDate.Month, 1);
                        reportEndDate = reportStartDate.AddMonths(1).AddDays(-1); // Last date of the month
                    }
                }

                string StartDate = reportStartDate.ToString("MM-dd-yyyy");
                string EndDate = reportEndDate.ToString("MM-dd-yyyy");
                statusLog.AppendLine($"Generating Report from {reportStartDate.ToString("dd-MMM-yyyy")} To {reportEndDate.ToString("dd-MMM-yyyy")}.");
                WandStrikeAuditLogRequest wandStrikeAuditLogRequest = new WandStrikeAuditLogRequest()
                {
                    LogFromDate = reportStartDate,
                    LogToDate = reportEndDate,
                    IspatrolCarToggleOn = false,
                    ClientSiteId = schedule.KpiSendCustomWandClientSites != null ? string.Join(",", schedule.KpiSendCustomWandClientSites.Select(x => x.ClientSiteId)) : string.Empty
                };


                //Check and create folder if not exists
                try
                {
                    if (!Directory.Exists(filePath))
                    {
                        statusLog.AppendLine($"Root directory {filePath} does not exists.");
                        Directory.CreateDirectory(filePath);
                    }
                }
                catch (Exception)
                {
                    statusLog.AppendLine($"Error creating report root directory {filePath}.");
                }


                //Create Excel Reports
                if (schedule.CustomWandReportType == CustomWandReportType.MonSun)
                {
                    wandStrikeAuditLogRequest.IncludeAllTagsInStrike = true;
                    var wandStrikeAuditLogViewModel = _wandStrikeReportDataService.GetWandStrikeAuditLogIncludingSmartWandStrikeAndAllTags(wandStrikeAuditLogRequest)
                                                        .OrderBy(x => x.clientSiteSmartWandTagsHitLog.LoggedInClientSite.Name)
                                                        .ThenByDescending(x => x.clientSiteSmartWandTagsHitLog.LabelDescription)
                                                        .ThenByDescending(x => x.clientSiteSmartWandTagsHitLog.HitLocalDateTime)
                                                        .ToList();
                    try
                    {
                        string MonToSunExcel = _customWandExcelReportGenerator.GenerateMonToSunExcel(wandStrikeAuditLogViewModel, StartDate, EndDate, filePath);

                        if (string.IsNullOrEmpty(MonToSunExcel))
                        {
                            statusLog.AppendLine($"Site {string.Join(",", siteIds)} - Error Creating MonToSun Wand Excel Report (CustomWandReportType.MonSun).");
                        }
                        else
                        {
                            statusLog.AppendLine($"Site {string.Join(",", siteIds)} -  MonToSun Wand Excel Report Generated (CustomWandReportType.MonSun).");
                            siteReportFileNames.Add(Path.Combine(filePath, MonToSunExcel));
                        }
                    }
                    catch (Exception ex)
                    {
                        statusLog.AppendLine($"Site {string.Join(",", siteIds)} - Error Creating MonToSun Wand Excel Report (CustomWandReportType.MonSun). Error:- {ex.ToString()}");
                    }
                }

                if (schedule.CustomWandReportType == CustomWandReportType.ClientSite)
                {
                    wandStrikeAuditLogRequest.IncludeAllTagsInStrike = false;
                    var wandStrikeAuditLogViewModel = _wandStrikeReportDataService.GetWandStrikeAuditLogIncludingSmartWandStrike(wandStrikeAuditLogRequest)
                                                        .OrderBy(x => x.clientSiteSmartWandTagsHitLog.LoggedInClientSite.Name)
                                                        .ThenBy(x => x.clientSiteSmartWandTagsHitLog.HitLocalDateTime)
                                                        .ToList();

                    try
                    {
                        string SiteExcel = _customWandExcelReportGenerator.GenerateSiteExcel(wandStrikeAuditLogViewModel, StartDate, EndDate, filePath);

                        if (string.IsNullOrEmpty(SiteExcel))
                        {
                            statusLog.AppendLine($"Site {string.Join(",", siteIds)} - Error Creating Site Wand Excel Report (CustomWandReportType.ClientSite).");
                        }
                        else
                        {
                            statusLog.AppendLine($"Site {string.Join(",", siteIds)} -  Site Wand Excel Report Generated (CustomWandReportType.ClientSite).");
                            siteReportFileNames.Add(Path.Combine(filePath, SiteExcel));
                        }
                    }
                    catch (Exception ex)
                    {
                        statusLog.AppendLine($"Site {string.Join(",", siteIds)} - Error Creating Site Wand Excel Report (CustomWandReportType.ClientSite). Error:- {ex.ToString()}");

                    }
                }

                if (schedule.CustomWandReportType == CustomWandReportType.All)
                {
                    wandStrikeAuditLogRequest.IncludeAllTagsInStrike = true;
                    var wandStrikeAuditLogViewModelWithAllTagsInStrike = _wandStrikeReportDataService.GetWandStrikeAuditLogIncludingSmartWandStrikeAndAllTags(wandStrikeAuditLogRequest)
                                                                            .OrderBy(x => x.clientSiteSmartWandTagsHitLog.LoggedInClientSite.Name)
                                                                            .ThenByDescending(x => x.clientSiteSmartWandTagsHitLog.LabelDescription)
                                                                            .ThenByDescending(x => x.clientSiteSmartWandTagsHitLog.HitLocalDateTime)
                                                                            .ToList();

                    wandStrikeAuditLogRequest.IncludeAllTagsInStrike = false;
                    var wandStrikeAuditLogViewModelWithOnlyStrikeTags = _wandStrikeReportDataService.GetWandStrikeAuditLogIncludingSmartWandStrike(wandStrikeAuditLogRequest)
                                                                            .OrderBy(x => x.clientSiteSmartWandTagsHitLog.LoggedInClientSite.Name)
                                                                            .ThenBy(x => x.clientSiteSmartWandTagsHitLog.HitLocalDateTime)
                                                                            .ToList();

                    try
                    {
                        string excelBytesIncludingAllTagsInStrike = _customWandExcelReportGenerator.GenerateMonToSunExcel(wandStrikeAuditLogViewModelWithAllTagsInStrike, StartDate, EndDate, filePath);

                        if (string.IsNullOrEmpty(excelBytesIncludingAllTagsInStrike))
                        {
                            statusLog.AppendLine($"Site {string.Join(",", siteIds)} - Error Creating MonToSun Wand Excel Report (CustomWandReportType.All).");
                        }
                        else
                        {
                            statusLog.AppendLine($"Site {string.Join(",", siteIds)} -  MonToSun Wand Excel Report Generated (CustomWandReportType.All).");
                            siteReportFileNames.Add(Path.Combine(filePath, excelBytesIncludingAllTagsInStrike));
                        }
                    }
                    catch (Exception ex)
                    {
                        statusLog.AppendLine($"Site {string.Join(",", siteIds)} - Error Creating MonToSun Wand Excel Report (CustomWandReportType.All). Error:- {ex.ToString()}");
                    }

                    try
                    {
                        string excelBytesExcludingAllTagsInStrike = _customWandExcelReportGenerator.GenerateSiteExcel(wandStrikeAuditLogViewModelWithOnlyStrikeTags, StartDate, EndDate, filePath);

                        if (string.IsNullOrEmpty(excelBytesExcludingAllTagsInStrike))
                        {
                            statusLog.AppendLine($"Site {string.Join(",", siteIds)} - Error Creating Site Wand Excel Report (CustomWandReportType.All).");
                        }
                        else
                        {
                            statusLog.AppendLine($"Site {string.Join(",", siteIds)} -  Site Wand Excel Report Generated (CustomWandReportType.All).");
                            siteReportFileNames.Add(Path.Combine(filePath, excelBytesExcludingAllTagsInStrike));
                        }
                    }
                    catch (Exception ex)
                    {
                        statusLog.AppendLine($"Site {string.Join(",", siteIds)} - Error Creating Site Wand Excel Report (CustomWandReportType.All). Error:- {ex.ToString()}");

                    }
                }

                statusLog.AppendLine($"Site {string.Join(",", siteIds)} - Completed.");

                if (siteReportFileNames.Any())
                {
                    schedule.ProjectName = GetSchduleIdentifierCustomWand(schedule);

                    // Send Email
                    if (sendMail)
                    {
                        statusLog.AppendLine($"Sending Mail");
                        SendEmailCustomWand(siteReportFileNames, schedule, reportStartDate, ignoreRecipients);
                        statusLog.AppendLine($"Send Mail Success");
                    }

                    if (upload)
                    {
                        schedule.NextRunOn = KpiCustomWandScheduleRunOnCalculator.GetNextRunOn(schedule);
                        _kpiSchedulesDataProvider.SaveCustomWandSchedule(schedule);

                        //if (!_webHostEnvironment.IsDevelopment())
                        //    UploadReportCustomWand(reportFileName, schedule, reportStartDate); // -- refer UploadReportTime
                    }

                    // Cleanup files
                    if (cleanUpFiles)
                    {
                        foreach (var fileName1 in siteReportFileNames)
                        {
                            statusLog.AppendLine($"Cleanup file {fileName1}");
                            if (File.Exists(fileName1))
                                File.Delete(fileName1);
                        }
                    }
                }

                statusLog.AppendLine($"Schedule {schedule.Id} - Completed.");
            }
            catch (Exception ex)
            {
                statusLog.AppendLine($"Schedule {schedule.Id} - Exception - {ex.ToString()}");
            }

            return (statusLog.ToString(), siteReportFileNames);
        }

        private string GetSchduleIdentifierCustomWand(KpiSendCustomWandSchedules schedule)
        {
            if (!string.IsNullOrEmpty(schedule.ProjectName))
                return schedule.ProjectName;

            if (schedule.KpiSendCustomWandClientSites.Count == 1)
                return schedule.KpiSendCustomWandClientSites.Single().ClientSite.Name;

            return string.Join(", ", schedule.KpiSendCustomWandClientSites.Select(z => z.ClientSite.ClientType.Name).Distinct());
        }

        //Custom Wand End

    }
}
