using Azure.Storage.Blobs.Models;
using Azure.Storage.Blobs;
using CityWatch.Common.Models;
using CityWatch.Common.Services;
using CityWatch.Data.Enums;
using CityWatch.Data.Helpers;
using CityWatch.Data.Models;
using CityWatch.Data.Providers;
using CityWatch.Web.Helpers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CityWatch.Web.Services
{
    /// <summary>
    /// The daily site log dump behind api/SiteLogFast. A copy of SiteLogUploadService's
    /// ProcessDailyGuardLogsNew / ProcessDailyGuardLogsSecondRunNew: same sites, same PDFs, same Dropbox
    /// paths, same emails, same history rows. Only the time spent differs:
    ///
    ///  - the PDFs come from the Fast generators, which no longer load the whole ClientSiteLogBooks table
    ///    (into this request's DbContext, once per PDF) to find one row;
    ///  - history rows are written through their own short-lived DbContext. On the shared one every insert
    ///    first re-checked every row the reports had loaded, 1.5s or more each, 700-800 times a run.
    ///
    /// SiteLogUploadService is unchanged and remains the fall-back. See docs/SCHEDULER-FAST-API.md.
    /// </summary>
    public interface ISiteLogUploadFastService
    {
        /// <summary>Yesterday's logs; sent log books are marked as uploaded.</summary>
        void ProcessDailyGuardLogs();

        /// <summary>Today's logs so far; nothing is marked as uploaded.</summary>
        void ProcessDailyGuardLogsSecondRun();
    }

    public class SiteLogUploadFastService : ISiteLogUploadFastService
    {
        private readonly IClientDataProvider _clientDataProvider;
        private readonly EmailOptions _emailOptions;
        private readonly IGuardLogReportFastGenerator _guardLogReportGenerator;
        private readonly IKeyVehicleLogReportFastGenerator _keyVehicleLogReportGenerator;
        private readonly ILogger<SiteLogUploadFastService> _logger;
        private readonly Settings _settings;
        private readonly string _reportRootDir;
        private readonly IDropboxService _dropboxUploadService;
        private readonly IConfiguration _configuration;
        private readonly IServiceScopeFactory _scopeFactory;

        public SiteLogUploadFastService(IClientDataProvider clientDataProvider,
            IGuardLogReportFastGenerator guardLogReportGenerator,
            IKeyVehicleLogReportFastGenerator keyVehicleLogReportGenerator,
            IDropboxService dropboxService,
            IOptions<EmailOptions> emailOptions,
            IWebHostEnvironment webHostEnvironment,
            ILogger<SiteLogUploadFastService> logger,
            IOptions<Settings> settings,
            IConfiguration configuration,
            IServiceScopeFactory scopeFactory)
        {
            _clientDataProvider = clientDataProvider;
            _guardLogReportGenerator = guardLogReportGenerator;
            _keyVehicleLogReportGenerator = keyVehicleLogReportGenerator;
            _dropboxUploadService = dropboxService;
            _emailOptions = emailOptions.Value;
            _logger = logger;
            _settings = settings.Value;
            _reportRootDir = Path.Combine(webHostEnvironment.WebRootPath, "Pdf");
            _configuration = configuration;
            _scopeFactory = scopeFactory;
        }

        private void SaveHistory(SiteLogUploadHistory history)
        {
            using var scope = _scopeFactory.CreateScope();
            scope.ServiceProvider.GetRequiredService<IClientDataProvider>().SaveSiteLogUploadHistory(history);
        }

        public void ProcessDailyGuardLogs()
        {

            SaveHistory(new SiteLogUploadHistory { LogDeatils = "---Scheduler Start (Fast)---" });
            // Retrieve and filter the log books to upload only once.
            // Reverted back to -1 to fix the daily guard log scheduling issue
            var yesterday = DateTime.Now.AddDays(-1).Date;
            var siteLogBooksToUpload = _clientDataProvider.GetClientSiteLogBooksForDailyLogBookGeneration(yesterday);

            // Check if there are any logs to process to avoid unnecessary operations.
            if (!siteLogBooksToUpload.Any())
                return;

            // Cache the report directory path.
            var outputDirectory = Path.Combine(_reportRootDir, "Output");

            var _guardLogs = siteLogBooksToUpload.Where(x => x.ClientSite.UploadGuardLog && x.Type == LogBookType.DailyGuardLog).ToList();
            var _keyVechileLogs = siteLogBooksToUpload.Where(x => x.ClientSite.UploadKVLog && x.Type == LogBookType.VehicleAndKeyLog).ToList();
            var _smartWandDailyGuardLogs = siteLogBooksToUpload.Where(x => x.ClientSite.UploadSWLog && x.Type == LogBookType.DailyGuardLog).ToList(); // Since Smartwand logs are in guard logs
            var _fusionLogs = siteLogBooksToUpload.Where(x => x.ClientSite.UploadFusionLog && (x.Type == LogBookType.DailyGuardLog || x.Type == LogBookType.VehicleAndKeyLog)).DistinctBy(x => x.ClientSiteId).ToList();

            var _totalLogBooksToProcess = _fusionLogs.Count + _guardLogs.Count + _keyVechileLogs.Count  + _smartWandDailyGuardLogs.Count;

            SaveHistory(new SiteLogUploadHistory { LogDeatils = "Number of logbook to upload " + _totalLogBooksToProcess.ToString() });


            //************ Guard LogBook Start ***********

            foreach (var siteLogBook in _guardLogs)
            {
                try
                {
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "----- Start Guard Logbook" + siteLogBook.ClientSite.Name + "----" });

                    string logFileName = GetLogFilePath(siteLogBook, siteLogBook.Type, PcarEntryFilterHelper.GetScheduleFilter(siteLogBook.ClientSite, null));
                    if (string.IsNullOrEmpty(logFileName))
                        continue;
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "GuardlogBook :" + siteLogBook.ClientSite.Name + "LogBookId" + siteLogBook.Id });
                    var fileToUpload = Path.Combine(outputDirectory, logFileName);
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "File to upload Site : " + siteLogBook.ClientSite.Name + "File" + fileToUpload });
                    var uploaded = ProcessDailyGuardLogUploadNew(siteLogBook, fileToUpload);
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "Upload Status for Site : " + siteLogBook.ClientSite.Name + "Dropboxupload Status " + uploaded.ToString() });
                    // Process the log upload.


                    // Send email if there is a valid email address.
                    if (!string.IsNullOrEmpty(fileToUpload) && siteLogBook != null)
                    {
                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "Upload Status for Site : " + siteLogBook.ClientSite.Name + "---Mail send Start--" });
                        if (!string.IsNullOrEmpty(siteLogBook.ClientSite.GuardLogEmailTo))
                            SendEmail(fileToUpload, siteLogBook);

                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "Upload Status for Site : " + siteLogBook.ClientSite.Name + "---Mail send finish--" });

                    }

                    // Mark the log book as uploaded.
                    _clientDataProvider.MarkClientSiteLogBookAsUploaded(siteLogBook.Id, logFileName);



                    // Delete the file after processing.
                    if (File.Exists(fileToUpload))
                        File.Delete(fileToUpload);

                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "-----Guard Logbook upload end " + siteLogBook.ClientSite.Name + "----" });

                }
                catch (Exception ex)
                {
                    try
                    {
                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "Error Message : " + siteLogBook.ClientSite.Name + "---message--" + ex.Message });
                        _logger.LogError($"Daily Guard Log Upload | Failed | Log Book Id: {siteLogBook.Id}. Error: {ex.Message}");
                    }
                    catch
                    {

                    }
                }

            }

            //************ Guard LogBook End ***********


            //************ Key & Vechile LogBook Start ***********
            foreach (var siteLogBook in _keyVechileLogs)
            {
                try
                {
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "----- Start Key & Vechile Logbook" + siteLogBook.ClientSite.Name + "----" });

                    string logFileName = GetLogFilePath(siteLogBook, siteLogBook.Type);
                    if (string.IsNullOrEmpty(logFileName))
                        continue;
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "KeyVechilelogBook :" + siteLogBook.ClientSite.Name + "LogBookId" + siteLogBook.Id });
                    var fileToUpload = Path.Combine(outputDirectory, logFileName);
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "File to upload Site : " + siteLogBook.ClientSite.Name + "File" + fileToUpload });
                    var uploaded = ProcessDailyGuardLogUploadNew(siteLogBook, fileToUpload);
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "Upload Status for Site : " + siteLogBook.ClientSite.Name + "Dropboxupload Status " + uploaded.ToString() });
                    // Process the log upload.


                    // Send email if there is a valid email address.
                    if (!string.IsNullOrEmpty(fileToUpload) && siteLogBook != null)
                    {
                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "Upload Status for Site : " + siteLogBook.ClientSite.Name + "---Mail send Start--" });
                        if (!string.IsNullOrEmpty(siteLogBook.ClientSite.GuardLogEmailTo))
                            SendEmail(fileToUpload, siteLogBook);

                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "Upload Status for Site : " + siteLogBook.ClientSite.Name + "---Mail send finish--" });

                    }

                    // Mark the log book as uploaded.
                    _clientDataProvider.MarkClientSiteLogBookAsUploaded(siteLogBook.Id, logFileName);



                    // Delete the file after processing.
                    if (File.Exists(fileToUpload))
                        File.Delete(fileToUpload);

                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "-----Key & Vechile Logbook upload end " + siteLogBook.ClientSite.Name + "----" });

                }
                catch (Exception ex)
                {
                    try
                    {
                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "Error Message : " + siteLogBook.ClientSite.Name + "---message--" + ex.Message });
                        _logger.LogError($"Key & Vechile Log Upload | Failed | Log Book Id: {siteLogBook.Id}. Error: {ex.Message}");
                    }
                    catch
                    {

                    }
                }

            }

            //************ Key & Vechile LogBook End ***********


            //************ Smart Wand LogBook Start ***********
            foreach (var siteLogBook in _smartWandDailyGuardLogs)
            {
                try
                {
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "----- Start Smart Wand Log" + siteLogBook.ClientSite.Name + "----" });

                    var _smartWandLogs = siteLogBooksToUpload.Where(x => x.ClientSite.UploadSWLog && x.Type == LogBookType.SmartWandLog && x.Date == siteLogBook.Date).FirstOrDefault();
                    if(_smartWandLogs == null)
                    {
                        //Create logbook if not exists
                        var newSWClientSiteLogBook = new ClientSiteLogBook()
                        {
                            ClientSiteId = siteLogBook.ClientSiteId,
                            Type = LogBookType.SmartWandLog,
                            Date = siteLogBook.Date,
                            DbxUploaded = false
                        };
                        var newSWLogBookId = _clientDataProvider.SaveClientSiteLogBook(newSWClientSiteLogBook);
                        _smartWandLogs = _clientDataProvider.GetClientSiteLogBook(siteLogBook.ClientSiteId, LogBookType.SmartWandLog, siteLogBook.Date);
                    }
                    //siteLogBook.Type = LogBookType.SmartWandLog;
                    string logFileName = GetLogFilePath(siteLogBook, LogBookType.SmartWandLog, PcarEntryFilterHelper.GetScheduleFilter(siteLogBook.ClientSite, null));
                    if (string.IsNullOrEmpty(logFileName))
                        continue;
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "logBooksmartwand :" + siteLogBook.ClientSite.Name + " LogBookId:" + siteLogBook.Id + " SmartWandLogBookId:" + _smartWandLogs.Id });

                    var fileToUpload = Path.Combine(outputDirectory, logFileName);
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "File to upload Site : " + siteLogBook.ClientSite.Name + "File" + fileToUpload });
                    var uploaded = ProcessDailyGuardLogUploadNew(siteLogBook, fileToUpload);
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "Upload Status for Site : " + siteLogBook.ClientSite.Name + "Dropboxupload Status " + uploaded.ToString() });
                    // Process the log upload.


                    // Send email if there is a valid email address.
                    if (!string.IsNullOrEmpty(fileToUpload) && siteLogBook != null)
                    {
                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "Upload Status for Site : " + siteLogBook.ClientSite.Name + "---Mail send Start--" });
                        if (!string.IsNullOrEmpty(siteLogBook.ClientSite.GuardLogEmailTo))
                            SendEmail(fileToUpload, siteLogBook);

                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "Upload Status for Site : " + siteLogBook.ClientSite.Name + "---Mail send finish--" });

                    }

                    // Mark the log book as uploaded.
                    _clientDataProvider.MarkClientSiteLogBookAsUploaded(_smartWandLogs.Id, logFileName);



                    //Delete the file after processing.
                    if (File.Exists(fileToUpload))
                        File.Delete(fileToUpload);


                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "-----Smart Wand upload end " + siteLogBook.ClientSite.Name + "----" });



                }
                catch (Exception ex)
                {
                    try
                    {
                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "Error Message : " + siteLogBook.ClientSite.Name + "---message--" + ex.Message });
                        _logger.LogError($"Fusion Log Upload | Failed | Log Book Id: {siteLogBook.Id}. Error: {ex.Message}");
                    }
                    catch
                    {

                    }
                }

            }

            //************ Smart Wand LogBook End ***********


            //************ Fusion LogBook Start ***********
            foreach (var siteLogBook in _fusionLogs)
            {
                try
                {
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "----- Start fusion" + siteLogBook.ClientSite.Name + "----" });
                    var _fusionLogbook = siteLogBooksToUpload.Where(x => x.ClientSite.UploadFusionLog && x.Type == LogBookType.FusionLog && x.Date == siteLogBook.Date).FirstOrDefault();
                    if (_fusionLogbook == null)
                    {
                        //Create logbook if not exists
                        var newFusionClientSiteLogBook = new ClientSiteLogBook()
                        {
                            ClientSiteId = siteLogBook.ClientSiteId,
                            Type = LogBookType.FusionLog,
                            Date = siteLogBook.Date,
                            DbxUploaded = false
                        };
                        var newfusionLogBookId = _clientDataProvider.SaveClientSiteLogBook(newFusionClientSiteLogBook);
                        _fusionLogbook = _clientDataProvider.GetClientSiteLogBook(siteLogBook.ClientSiteId, LogBookType.FusionLog, siteLogBook.Date);
                    }

                    string logFileName = GetLogFilePath(siteLogBook, LogBookType.FusionLog, PcarEntryFilterHelper.GetScheduleFilter(siteLogBook.ClientSite, null));
                    if (string.IsNullOrEmpty(logFileName))
                        continue;
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "logBookfusion :" + siteLogBook.ClientSite.Name + "LogBookId" + siteLogBook.Id + " FusionLogBookId:" + _fusionLogbook.Id });

                    var fileToUpload = Path.Combine(outputDirectory, logFileName);
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "File to upload Site : " + siteLogBook.ClientSite.Name + "File" + fileToUpload });
                    var uploaded = ProcessDailyGuardLogUploadNew(siteLogBook, fileToUpload);
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "Upload Status for Site : " + siteLogBook.ClientSite.Name + "Dropboxupload Status " + uploaded.ToString() });
                    // Process the log upload.


                    // Send email if there is a valid email address.
                    if (!string.IsNullOrEmpty(fileToUpload) && siteLogBook != null)
                    {
                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "Upload Status for Site : " + siteLogBook.ClientSite.Name + "---Mail send Start--" });
                        if (!string.IsNullOrEmpty(siteLogBook.ClientSite.GuardLogEmailTo))
                            SendEmail(fileToUpload, siteLogBook);

                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "Upload Status for Site : " + siteLogBook.ClientSite.Name + "---Mail send finish--" });

                    }

                    // Mark the log book as uploaded.
                    _clientDataProvider.MarkClientSiteLogBookAsUploaded(_fusionLogbook.Id, logFileName);



                    //Delete the file after processing.
                    if (File.Exists(fileToUpload))
                        File.Delete(fileToUpload);


                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "-----Fusion upload end " + siteLogBook.ClientSite.Name + "----" });



                }
                catch (Exception ex)
                {
                    try
                    {
                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "Error Message : " + siteLogBook.ClientSite.Name + "---message--" + ex.Message });
                        _logger.LogError($"Fusion Log Upload | Failed | Log Book Id: {siteLogBook.Id}. Error: {ex.Message}");
                    }
                    catch
                    {

                    }
                }

            }

            //************ Fusion LogBook End ***********

            ProcessDailyPcarLogs(siteLogBooksToUpload, outputDirectory, markAsUploaded: true);

            SaveHistory(new SiteLogUploadHistory { LogDeatils = "---Scheduler end (Fast)---" });
        }

        public void ProcessDailyGuardLogsSecondRun()
        {

            SaveHistory(new SiteLogUploadHistory { LogDeatils = "---Scheduler Start Second run (Fast)---" });
            // Retrieve and filter the log books to upload only once.
            var today = DateTime.Now.Date;
            var siteLogBooksToUpload = _clientDataProvider.GetClientSiteLogBooksForDailyLogBookGeneration(today);
            // Check if there are any logs to process to avoid unnecessary operations.
            if (!siteLogBooksToUpload.Any())
                return;

            // Cache the report directory path.
            var outputDirectory = Path.Combine(_reportRootDir, "Output");

            var _guardLogs = siteLogBooksToUpload.Where(x => x.ClientSite.UploadGuardLog && x.Type == LogBookType.DailyGuardLog).ToList();
            var _keyVechileLogs = siteLogBooksToUpload.Where(x => x.ClientSite.UploadKVLog && x.Type == LogBookType.VehicleAndKeyLog).ToList();
            var _smartWandDailyGuardLogs = siteLogBooksToUpload.Where(x => x.ClientSite.UploadSWLog && x.Type == LogBookType.DailyGuardLog).ToList(); // Since Smartwand logs are in guard logs
            var _fusionLogs = siteLogBooksToUpload.Where(x => x.ClientSite.UploadFusionLog && (x.Type == LogBookType.DailyGuardLog || x.Type == LogBookType.VehicleAndKeyLog)).DistinctBy(x => x.ClientSiteId).ToList();

            var _totalLogBooksToProcess = _fusionLogs.Count + _guardLogs.Count + _keyVechileLogs.Count + _smartWandDailyGuardLogs.Count;


            SaveHistory(new SiteLogUploadHistory { LogDeatils = "Number of logbook to upload " + _totalLogBooksToProcess.ToString() });
            
            //************ Guard LogBook Start ***********

            foreach (var siteLogBook in _guardLogs)
            {
                try
                {
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "----- Start Guard Logbook" + siteLogBook.ClientSite.Name + "----" });

                    string logFileName = GetLogFilePath(siteLogBook, siteLogBook.Type, PcarEntryFilterHelper.GetScheduleFilter(siteLogBook.ClientSite, null));
                    if (string.IsNullOrEmpty(logFileName))
                        continue;
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "GuardlogBook :" + siteLogBook.ClientSite.Name + "LogBookId" + siteLogBook.Id });
                    var fileToUpload = Path.Combine(outputDirectory, logFileName);
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "File to upload Site : " + siteLogBook.ClientSite.Name + "File" + fileToUpload });
                    var uploaded = ProcessDailyGuardLogUploadNew(siteLogBook, fileToUpload);
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "Upload Status for Site : " + siteLogBook.ClientSite.Name + "Dropboxupload Status " + uploaded.ToString() });
                    // Process the log upload.


                    // Send email if there is a valid email address.
                    if (!string.IsNullOrEmpty(fileToUpload) && siteLogBook != null)
                    {
                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "Upload Status for Site : " + siteLogBook.ClientSite.Name + "---Mail send Start--" });
                        if (!string.IsNullOrEmpty(siteLogBook.ClientSite.GuardLogEmailTo))
                            SendEmail(fileToUpload, siteLogBook);

                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "Upload Status for Site : " + siteLogBook.ClientSite.Name + "---Mail send finish--" });

                    }

                    // Mark the log book as uploaded.
                    //_clientDataProvider.MarkClientSiteLogBookAsUploaded(siteLogBook.Id, logFileName);



                    // Delete the file after processing.
                    if (File.Exists(fileToUpload))
                        File.Delete(fileToUpload);

                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "-----Guard Logbook upload end " + siteLogBook.ClientSite.Name + "----" });

                }
                catch (Exception ex)
                {
                    try
                    {
                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "Error Message : " + siteLogBook.ClientSite.Name + "---message--" + ex.Message });
                        _logger.LogError($"Daily Guard Log Upload | Failed | Log Book Id: {siteLogBook.Id}. Error: {ex.Message}");
                    }
                    catch
                    {

                    }
                }

            }

            //************ Guard LogBook End ***********


            //************ Key & Vechile LogBook Start ***********
            foreach (var siteLogBook in _keyVechileLogs)
            {
                try
                {
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "----- Start Key & Vechile Logbook" + siteLogBook.ClientSite.Name + "----" });

                    string logFileName = GetLogFilePath(siteLogBook, siteLogBook.Type);
                    if (string.IsNullOrEmpty(logFileName))
                        continue;
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "KeyVechilelogBook :" + siteLogBook.ClientSite.Name + "LogBookId" + siteLogBook.Id });
                    var fileToUpload = Path.Combine(outputDirectory, logFileName);
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "File to upload Site : " + siteLogBook.ClientSite.Name + "File" + fileToUpload });
                    var uploaded = ProcessDailyGuardLogUploadNew(siteLogBook, fileToUpload);
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "Upload Status for Site : " + siteLogBook.ClientSite.Name + "Dropboxupload Status " + uploaded.ToString() });
                    // Process the log upload.


                    // Send email if there is a valid email address.
                    if (!string.IsNullOrEmpty(fileToUpload) && siteLogBook != null)
                    {
                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "Upload Status for Site : " + siteLogBook.ClientSite.Name + "---Mail send Start--" });
                        if (!string.IsNullOrEmpty(siteLogBook.ClientSite.GuardLogEmailTo))
                            SendEmail(fileToUpload, siteLogBook);

                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "Upload Status for Site : " + siteLogBook.ClientSite.Name + "---Mail send finish--" });

                    }

                    // Mark the log book as uploaded.
                    //_clientDataProvider.MarkClientSiteLogBookAsUploaded(siteLogBook.Id, logFileName);



                    // Delete the file after processing.
                    if (File.Exists(fileToUpload))
                        File.Delete(fileToUpload);

                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "-----Key & Vechile Logbook upload end " + siteLogBook.ClientSite.Name + "----" });

                }
                catch (Exception ex)
                {
                    try
                    {
                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "Error Message : " + siteLogBook.ClientSite.Name + "---message--" + ex.Message });
                        _logger.LogError($"Key & Vechile Log Upload | Failed | Log Book Id: {siteLogBook.Id}. Error: {ex.Message}");
                    }
                    catch
                    {

                    }
                }

            }

            //************ Key & Vechile LogBook End ***********


            //************ Smart Wand LogBook Start ***********
            foreach (var siteLogBook in _smartWandDailyGuardLogs)
            {
                try
                {
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "----- Start Smart Wand Log" + siteLogBook.ClientSite.Name + "----" });

                    var _smartWandLogs = siteLogBooksToUpload.Where(x => x.ClientSite.UploadSWLog && x.Type == LogBookType.SmartWandLog && x.Date == siteLogBook.Date).FirstOrDefault();
                    if (_smartWandLogs == null)
                    {
                        //Create logbook if not exists
                        var newSWClientSiteLogBook = new ClientSiteLogBook()
                        {
                            ClientSiteId = siteLogBook.ClientSiteId,
                            Type = LogBookType.SmartWandLog,
                            Date = siteLogBook.Date,
                            DbxUploaded = false
                        };
                        var newSWLogBookId = _clientDataProvider.SaveClientSiteLogBook(newSWClientSiteLogBook);
                        _smartWandLogs = _clientDataProvider.GetClientSiteLogBook(siteLogBook.ClientSiteId, LogBookType.SmartWandLog, siteLogBook.Date);
                    }
                    //siteLogBook.Type = LogBookType.SmartWandLog;
                    string logFileName = GetLogFilePath(siteLogBook, LogBookType.SmartWandLog, PcarEntryFilterHelper.GetScheduleFilter(siteLogBook.ClientSite, null));
                    if (string.IsNullOrEmpty(logFileName))
                        continue;
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "logBooksmartwand :" + siteLogBook.ClientSite.Name + " LogBookId:" + siteLogBook.Id + " SmartWandLogBookId:" + _smartWandLogs.Id });

                    var fileToUpload = Path.Combine(outputDirectory, logFileName);
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "File to upload Site : " + siteLogBook.ClientSite.Name + "File" + fileToUpload });
                    var uploaded = ProcessDailyGuardLogUploadNew(siteLogBook, fileToUpload);
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "Upload Status for Site : " + siteLogBook.ClientSite.Name + "Dropboxupload Status " + uploaded.ToString() });
                    // Process the log upload.


                    // Send email if there is a valid email address.
                    if (!string.IsNullOrEmpty(fileToUpload) && siteLogBook != null)
                    {
                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "Upload Status for Site : " + siteLogBook.ClientSite.Name + "---Mail send Start--" });
                        if (!string.IsNullOrEmpty(siteLogBook.ClientSite.GuardLogEmailTo))
                            SendEmail(fileToUpload, siteLogBook);

                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "Upload Status for Site : " + siteLogBook.ClientSite.Name + "---Mail send finish--" });

                    }

                    // Mark the log book as uploaded.
                    //_clientDataProvider.MarkClientSiteLogBookAsUploaded(_smartWandLogs.Id, logFileName);



                    //Delete the file after processing.
                    if (File.Exists(fileToUpload))
                        File.Delete(fileToUpload);


                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "-----Smart Wand upload end " + siteLogBook.ClientSite.Name + "----" });



                }
                catch (Exception ex)
                {
                    try
                    {
                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "Error Message : " + siteLogBook.ClientSite.Name + "---message--" + ex.Message });
                        _logger.LogError($"Fusion Log Upload | Failed | Log Book Id: {siteLogBook.Id}. Error: {ex.Message}");
                    }
                    catch
                    {

                    }
                }

            }

            //************ Smart Wand LogBook End ***********


            //************ Fusion LogBook Start ***********
            foreach (var siteLogBook in _fusionLogs)
            {
                try
                {
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "----- Start fusion" + siteLogBook.ClientSite.Name + "----" });
                    var _fusionLogbook = siteLogBooksToUpload.Where(x => x.ClientSite.UploadFusionLog && x.Type == LogBookType.FusionLog && x.Date == siteLogBook.Date).FirstOrDefault();
                    if (_fusionLogbook == null)
                    {
                        //Create logbook if not exists
                        var newFusionClientSiteLogBook = new ClientSiteLogBook()
                        {
                            ClientSiteId = siteLogBook.ClientSiteId,
                            Type = LogBookType.FusionLog,
                            Date = siteLogBook.Date,
                            DbxUploaded = false
                        };
                        var newfusionLogBookId = _clientDataProvider.SaveClientSiteLogBook(newFusionClientSiteLogBook);
                        _fusionLogbook = _clientDataProvider.GetClientSiteLogBook(siteLogBook.ClientSiteId, LogBookType.FusionLog, siteLogBook.Date);
                    }

                    string logFileName = GetLogFilePath(siteLogBook, LogBookType.FusionLog, PcarEntryFilterHelper.GetScheduleFilter(siteLogBook.ClientSite, null));
                    if (string.IsNullOrEmpty(logFileName))
                        continue;
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "logBookfusion :" + siteLogBook.ClientSite.Name + "LogBookId" + siteLogBook.Id + " FusionLogBookId:" + _fusionLogbook.Id });

                    var fileToUpload = Path.Combine(outputDirectory, logFileName);
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "File to upload Site : " + siteLogBook.ClientSite.Name + "File" + fileToUpload });
                    var uploaded = ProcessDailyGuardLogUploadNew(siteLogBook, fileToUpload);
                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "Upload Status for Site : " + siteLogBook.ClientSite.Name + "Dropboxupload Status " + uploaded.ToString() });
                    // Process the log upload.


                    // Send email if there is a valid email address.
                    if (!string.IsNullOrEmpty(fileToUpload) && siteLogBook != null)
                    {
                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "Upload Status for Site : " + siteLogBook.ClientSite.Name + "---Mail send Start--" });
                        if (!string.IsNullOrEmpty(siteLogBook.ClientSite.GuardLogEmailTo))
                            SendEmail(fileToUpload, siteLogBook);

                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "Upload Status for Site : " + siteLogBook.ClientSite.Name + "---Mail send finish--" });

                    }

                    // Mark the log book as uploaded.
                    //_clientDataProvider.MarkClientSiteLogBookAsUploaded(_fusionLogbook.Id, logFileName);



                    //Delete the file after processing.
                    if (File.Exists(fileToUpload))
                        File.Delete(fileToUpload);


                    SaveHistory(new SiteLogUploadHistory { LogDeatils = "-----Fusion upload end " + siteLogBook.ClientSite.Name + "----" });



                }
                catch (Exception ex)
                {
                    try
                    {
                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "Error Message : " + siteLogBook.ClientSite.Name + "---message--" + ex.Message });
                        _logger.LogError($"Fusion Log Upload | Failed | Log Book Id: {siteLogBook.Id}. Error: {ex.Message}");
                    }
                    catch
                    {

                    }
                }

            }

            //************ Fusion LogBook End ***********

            // Same-day re-send, so like every loop above it marks nothing.
            ProcessDailyPcarLogs(siteLogBooksToUpload, outputDirectory, markAsUploaded: false);

            SaveHistory(new SiteLogUploadHistory { LogDeatils = "---Scheduler end second run (Fast) ---" });
        }

        private static readonly (LogBookType ReportType, Func<ClientSite, bool> IsEnabled)[] DailyPcarSelections =
        {
            (LogBookType.PcarGuardLog, site => site.UploadPcarGuardLog),
            (LogBookType.PcarSmartWandLog, site => site.UploadPcarSWLog),
            (LogBookType.PcarFusionLog, site => site.UploadPcarFusionLog)
        };

        private void ProcessDailyPcarLogs(List<ClientSiteLogBook> siteLogBooksToUpload, string outputDirectory, bool markAsUploaded)
        {
            foreach (var (reportType, isEnabled) in DailyPcarSelections)
            {
                /* All three are built from the guard log book - PCAR entries live in the guard log.
                   Fusion, as in the normal daily run, falls back to the key and vehicle log book on a
                   day the site has no guard log. */
                var sourceLogBooks = siteLogBooksToUpload
                    .Where(x => isEnabled(x.ClientSite) &&
                                (x.Type == LogBookType.DailyGuardLog ||
                                 (reportType == LogBookType.PcarFusionLog && x.Type == LogBookType.VehicleAndKeyLog)))
                    .OrderBy(x => x.Type)
                    .DistinctBy(x => x.ClientSiteId)
                    .ToList();

                foreach (var siteLogBook in sourceLogBooks)
                {
                    try
                    {
                        SaveHistory(new SiteLogUploadHistory { LogDeatils = $"----- Start {reportType.ToDisplayName()} {siteLogBook.ClientSite.Name}----" });

                        var pcarLogBook = siteLogBooksToUpload.FirstOrDefault(x => x.ClientSiteId == siteLogBook.ClientSiteId && x.Type == reportType && x.Date == siteLogBook.Date)
                                          ?? _clientDataProvider.GetClientSiteLogBook(siteLogBook.ClientSiteId, reportType, siteLogBook.Date);
                        if (markAsUploaded && pcarLogBook != null && pcarLogBook.DbxUploaded)
                        {
                            SaveHistory(new SiteLogUploadHistory { LogDeatils = $"{reportType.ToDisplayName()} : {siteLogBook.ClientSite.Name} already sent, skipped" });
                            continue;
                        }

                        string logFileName = GetLogFilePath(siteLogBook, reportType, PcarEntryFilter.OnlyPcar);
                        if (string.IsNullOrEmpty(logFileName))
                        {
                            SaveHistory(new SiteLogUploadHistory { LogDeatils = $"{reportType.ToDisplayName()} : {siteLogBook.ClientSite.Name} no PCAR entries, nothing sent" });
                            continue;
                        }

                        var fileToUpload = Path.Combine(outputDirectory, logFileName);
                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "File to upload Site : " + siteLogBook.ClientSite.Name + "File" + fileToUpload });
                        var uploaded = ProcessDailyGuardLogUploadNew(siteLogBook, fileToUpload);
                        SaveHistory(new SiteLogUploadHistory { LogDeatils = "Upload Status for Site : " + siteLogBook.ClientSite.Name + "Dropboxupload Status " + uploaded.ToString() });

                        if (!string.IsNullOrEmpty(siteLogBook.ClientSite.GuardLogEmailTo))
                            SendEmail(fileToUpload, siteLogBook, reportType.ToDisplayName());

                        if (markAsUploaded)
                        {
                            if (pcarLogBook == null)
                            {
                                _clientDataProvider.SaveClientSiteLogBook(new ClientSiteLogBook
                                {
                                    ClientSiteId = siteLogBook.ClientSiteId,
                                    Type = reportType,
                                    Date = siteLogBook.Date,
                                    DbxUploaded = false
                                });
                                pcarLogBook = _clientDataProvider.GetClientSiteLogBook(siteLogBook.ClientSiteId, reportType, siteLogBook.Date);
                            }

                            if (pcarLogBook != null)
                                _clientDataProvider.MarkClientSiteLogBookAsUploaded(pcarLogBook.Id, logFileName);
                        }

                        if (File.Exists(fileToUpload))
                            File.Delete(fileToUpload);

                        SaveHistory(new SiteLogUploadHistory { LogDeatils = $"-----{reportType.ToDisplayName()} upload end {siteLogBook.ClientSite.Name}----" });
                    }
                    catch (Exception ex)
                    {
                        try
                        {
                            SaveHistory(new SiteLogUploadHistory { LogDeatils = "Error Message : " + siteLogBook.ClientSite.Name + "---message--" + ex.Message });
                            _logger.LogError($"{reportType.ToDisplayName()} Upload | Failed | Log Book Id: {siteLogBook.Id}. Error: {ex.Message}");
                        }
                        catch
                        {
                        }
                    }
                }
            }
        }

        private string GetLogFilePath(ClientSiteLogBook logBook, LogBookType logbooktype, PcarEntryFilter pcarFilter = PcarEntryFilter.All)
        {
            string fileName = string.Empty;

            /* PCAR filtering goes through the generator's filtered overloads; without it the calls
               below are made exactly as they always have been. A PCAR report type is its base report
               with the patrol car entries only. */
            if (PcarEntryFilterHelper.IsPcarReportType(logbooktype))
            {
                logbooktype = PcarEntryFilterHelper.GetBaseReportType(logbooktype);
                pcarFilter = PcarEntryFilter.OnlyPcar;
            }

            if (pcarFilter != PcarEntryFilter.All)
            {
                if (logbooktype == LogBookType.DailyGuardLog)
                    return _guardLogReportGenerator.GeneratePdfReport(logBook.Id, null, pcarFilter);

                if (logbooktype == LogBookType.SmartWandLog)
                    return _guardLogReportGenerator.GeneratePdfReportSmartWand(logBook.Id, pcarFilter);

                if (logbooktype == LogBookType.FusionLog)
                    return _guardLogReportGenerator.GeneratePdfReportFusion(logBook.Id, pcarFilter);
            }

            if (logbooktype == LogBookType.DailyGuardLog)
                return _guardLogReportGenerator.GeneratePdfReport(logBook.Id, null);

            if (logbooktype == LogBookType.VehicleAndKeyLog)
                return _keyVehicleLogReportGenerator.GeneratePdfReport(logBook.Id);

            if (logbooktype == LogBookType.SmartWandLog)
                return _guardLogReportGenerator.GeneratePdfReportSmartWand(logBook.Id);

            if (logbooktype == LogBookType.FusionLog)
                return _guardLogReportGenerator.GeneratePdfReportFusion(logBook.Id);
            return fileName;
        }

        private void SendEmail(string fileName, ClientSiteLogBook siteLogBook, string subjectOverride = null)
        {
            //return;

            try
            {
                bool bigSize = false;
                FileInfo fileInfo = new FileInfo(fileName);
                var fileSizeInMB = (fileInfo.Length) / 1048576d; // bytes to MB
                if (fileSizeInMB > 12)
                    bigSize = true;

                // Common email details
                var fromAddress = _emailOptions.FromAddress.Split('|');
                var subject = subjectOverride ?? siteLogBook.Type.ToDisplayName();
                var messageHtml = $"Dear Citywatch Security Client;<br><br>";
                if (!bigSize)
                {
                    messageHtml += $"Please find attached {subject.ToLower()}.";
                }

                // If large, upload to Azure and add link instead of attachment
                if (bigSize)
                {
                    var azureStorageConnectionString = _configuration.GetSection("AzureStorage").Get<List<string>>();
                    if (azureStorageConnectionString.Count > 0 && azureStorageConnectionString[0] != null)
                    {
                        string connectionString = azureStorageConnectionString[0];
                        string blobName = Path.GetFileName(fileName);
                        string containerName = "irfiles";

                        BlobServiceClient blobServiceClient = new BlobServiceClient(connectionString);
                        BlobContainerClient containerClient = blobServiceClient.GetBlobContainerClient(containerName);
                        containerClient.CreateIfNotExists();

                        // Folder structure: irfiles/yyyyMMdd
                        string blobPath = DateTime.UtcNow.ToString("yyyyMMdd") + "/" + blobName;
                        BlobClient blobClient = containerClient.GetBlobClient(blobPath);

                        using (FileStream fs = File.OpenRead(fileName))
                        {
                            var blobHttpHeader = new BlobHttpHeaders { ContentType = "application/pdf" };
                            blobClient.Upload(fs, new BlobUploadOptions { HttpHeaders = blobHttpHeader });
                        }

                        messageHtml += "<p>Where PDF attachment is greater than 12 MB, it may not appear due to your organisation email limits. " +
                                       "In this situation simply " +
                                       $"<a href=\"https://c4istorage1.blob.core.windows.net/{containerName}/{blobPath}\" target=\"_blank\">" +
                                       "click here</a> to download the Site log Report.</p>" +
                                       $"<p>File name: {blobName}</p>";
                    }
                }


                // Build email
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(fromAddress[1], fromAddress[0]));
                foreach (var email in siteLogBook.ClientSite.GuardLogEmailTo.Split(","))
                {
                    if (CommonHelper.IsValidEmail(email))
                        message.To.Add(new MailboxAddress(string.Empty, email.Trim()));
                }
                message.Bcc.Add(new MailboxAddress("globoconsoftware", "globoconsoftware@gmail.com"));
                message.Subject = $"{subject} - {siteLogBook.ClientSite.Name} - {siteLogBook.Date:yyyyMMdd}";

                var builder = new BodyBuilder() { HtmlBody = messageHtml };
                if (!bigSize)
                {
                    builder.Attachments.Add(fileName); // Only attach if small
                }
                message.Body = builder.ToMessageBody();

                using var client = new MailKit.Net.Smtp.SmtpClient();
                client.Connect(_emailOptions.SmtpServer, _emailOptions.SmtpPort, MailKit.Security.SecureSocketOptions.None);
                if (!string.IsNullOrEmpty(_emailOptions.SmtpUserName) && !string.IsNullOrEmpty(_emailOptions.SmtpPassword))
                    client.Authenticate(_emailOptions.SmtpUserName, _emailOptions.SmtpPassword);

                SaveHistory(new SiteLogUploadHistory
                {
                    LogDeatils = $"logBook : {siteLogBook.ClientSite.Name} mail to address {message.To}"
                });

                client.Send(message);
                client.Disconnect(true);
            }
            catch (Exception ex)
            {
                SaveHistory(new SiteLogUploadHistory
                {
                    LogDeatils = $"logBook : {siteLogBook.ClientSite.Name} Mail Issue {ex.Message}"
                });
                _logger.LogError($"Daily Guard Log Email | Failed | Log Book Id: {siteLogBook.Id}. Error: {ex.Message}");
            }
        }

        private bool ProcessDailyGuardLogUploadNew(ClientSiteLogBook clientSiteLogBook, string fileToUpload)
        {

            //return true;

            var dropboxSettings = new DropboxSettings(_settings.DropboxAppKey, _settings.DropboxAppSecret, _settings.DropboxAccessToken,
                _settings.DropboxRefreshToken, _settings.DropboxUserEmail);

            var clientSiteKpiSettings = _clientDataProvider.GetClientSiteKpiSetting(clientSiteLogBook.ClientSiteId);
            //if (clientSiteKpiSettings == null)
            //    throw new ArgumentException($"ClientSiteKpiSettings missing for Client Site Id: {clientSiteLogBook.ClientSiteId}");

            var siteBasePath = clientSiteKpiSettings.DropboxImagesDir;
            //if (string.IsNullOrEmpty(siteBasePath))
            //    throw new ArgumentException($"SiteBasePath missing for Client Site Id: {clientSiteLogBook.ClientSiteId}");

            //if (!File.Exists(fileToUpload))
            //    throw new ArgumentException($"File not found: {fileToUpload} for IR id: {clientSiteLogBook.Id}");
            //27/11/2024
            if (!clientSiteKpiSettings.DropboxScheduleisActive)
            {
                throw new ArgumentException($"DropboxScheduleisActive: not enabled");
            }
            try
            {
                if (clientSiteKpiSettings != null && (!string.IsNullOrEmpty(siteBasePath)) && File.Exists(fileToUpload))
                {
                    var dayPathFormat = clientSiteKpiSettings.IsWeekendOnlySite ? "yyyyMMdd - ddd" : "yyyyMMdd";
                    var dbxFilePath = $"{siteBasePath}/FLIR - Wand Recordings - IRs - Daily Logs/{clientSiteLogBook.Date.Year}/{clientSiteLogBook.Date:yyyyMM} - {clientSiteLogBook.Date.ToString("MMMM").ToUpper()} DATA/{clientSiteLogBook.Date.ToString(dayPathFormat).ToUpper()}/" + Path.GetFileName(fileToUpload);
                    return Task.Run(() => _dropboxUploadService.Upload(dropboxSettings, fileToUpload, dbxFilePath)).Result;
                }
                else
                {
                    return false;
                }
            }
            catch (Exception ex)
            {
                SaveHistory(new SiteLogUploadHistory { LogDeatils = "ClientSite: " + clientSiteLogBook.ClientSite.Name + " Dropbox Fileupload Error:" + ex.Message });
                _logger.LogError(ex.StackTrace);
                return false;
            }
        }
    }
}
