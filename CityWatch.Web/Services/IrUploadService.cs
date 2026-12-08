using CityWatch.Common.Models;
using CityWatch.Common.Services;
using CityWatch.Data.Models;
using CityWatch.Data.Providers;
using CityWatch.Web.Helpers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CityWatch.Web.Services
{
    public interface IIrUploadService
    {
        Task Process();
    }

    public class IrUploadService : IIrUploadService
    {
        private readonly IIrDataProvider _irDataProvider;
        private readonly IClientDataProvider _clientDataProvider;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly ILogger<IrUploadService> _logger;
        private readonly Settings _settings;
        private readonly IConfigDataProvider _configDataProvider;
        private readonly IDropboxService _dropboxService;
        private readonly string _ReportRootDir;
        private readonly IEnumerable<IncidentReportPosition> _incidentReportPositions;
        private readonly IEnumerable<ClientSiteKpiSetting> _clientSiteKpiSettings;

        public IrUploadService(IIrDataProvider irDataProvider,
            IWebHostEnvironment webHostEnvironment,
            IClientDataProvider clientDataProvider,
            ILogger<IrUploadService> logger,
            IOptions<Settings> settings,
            IDropboxService dropboxService,
            IConfigDataProvider configDataProvider)
        {
            _irDataProvider = irDataProvider;
            _clientDataProvider = clientDataProvider;
            _webHostEnvironment = webHostEnvironment;
            _logger = logger;
            _settings = settings.Value;
            _dropboxService = dropboxService;
            _configDataProvider = configDataProvider;

            _ReportRootDir = Path.Combine(_webHostEnvironment.WebRootPath, "Pdf");
            _incidentReportPositions = _configDataProvider.GetPositions().Where(z => z.IsPatrolCar);
            _clientSiteKpiSettings = _clientDataProvider.GetClientSiteKpiSettings();
        }

        // Only one upload run at a time. The scheduled call can arrive while a slow run is
        // still going; overlapping runs upload the same files twice and fight over moving them.
        private static readonly SemaphoreSlim _runLock = new(1, 1);

        private enum UploadOutcome { Uploaded, Failed, NotSent }

        public async Task Process()
        {
            /* Update client site expiring to expire automatically Start*/
            await UpdateExpirySites();
            /* Update client site expiring to expire automatically end*/

            if (!await _runLock.WaitAsync(0))
            {
                _clientDataProvider.SaveSiteLogUploadHistory(new SiteLogUploadHistory { LogDeatils = "IR Report Upload skipped: the previous run is still in progress." });
                return;
            }

            try
            {
                await UploadPendingReports();
            }
            finally
            {
                _runLock.Release();
            }
        }

        private async Task UploadPendingReports()
        {
            var irsToProcess = _irDataProvider.GetIncidentReports(DateTime.Now.AddDays(-7), DateTime.Today)
                                    .Where(i => !i.DbxUploaded && i.ClientSiteId.HasValue)
                                    .ToList();

            if (!irsToProcess.Any())
                return;

            _clientDataProvider.SaveSiteLogUploadHistory(new SiteLogUploadHistory { LogDeatils = $"IR Report Upload Started. Records to process: {irsToProcess.Count}" });

            var started = DateTime.Now;
            int uploaded = 0, failed = 0, notSent = 0;

            foreach (var incidentReport in irsToProcess)
            {
                if (string.IsNullOrEmpty(incidentReport.FileName) || incidentReport.FileName.Length < 8 || !DateTime.TryParseExact(incidentReport.FileName.Substring(0, 8), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime irDate))
                {
                    notSent++;
                    continue;
                }

                try
                {
                    switch (await ProcessIncidentReportUpload(incidentReport, irDate))
                    {
                        case UploadOutcome.Uploaded: uploaded++; break;
                        case UploadOutcome.Failed: failed++; break;
                        default: notSent++; break;
                    }
                }
                catch (Exception ex)
                {
                    failed++;
                    _logger.LogError("FATAL Error processing IR {0}: {1}", incidentReport.FileName, ex.Message);
                    _clientDataProvider.SaveSiteLogUploadHistory(new SiteLogUploadHistory { LogDeatils = "FATAL Error processing IR " + incidentReport.FileName + ": " + ex.Message });
                }
            }

            var minutes = (DateTime.Now - started).TotalMinutes;
            _clientDataProvider.SaveSiteLogUploadHistory(new SiteLogUploadHistory
            {
                LogDeatils = $"IR Report Upload Ended. Uploaded: {uploaded}, Failed: {failed}, Not sent (no Dropbox folder or schedule off): {notSent}. Took {minutes:0.0} min."
            });
        }

        private async Task<UploadOutcome> ProcessIncidentReportUpload(IncidentReport incidentReport, DateTime irDate)
        {
            var monthFolder = $"{irDate.Year}/{irDate:yyyyMM} - {irDate.ToString("MMMM").ToUpper()} DATA/{incidentReport.FileName}";

            var positionDbxBasePath = incidentReport.IsPatrol
                ? _incidentReportPositions.SingleOrDefault(z => z.Name == incidentReport.Position)?.DropboxDir
                : null;
            var sendToPatrol = !string.IsNullOrEmpty(positionDbxBasePath);

            var kpiSetting = _clientSiteKpiSettings.SingleOrDefault(z => z.ClientSiteId == incidentReport.ClientSiteId);
            var siteDbxBasePath = kpiSetting?.DropboxImagesDir;
            var siteHasNoFolder = string.IsNullOrEmpty(siteDbxBasePath);
            var sendToSite = !siteHasNoFolder && kpiSetting.DropboxScheduleisActive;

            if (!sendToPatrol && !sendToSite)
                return UploadOutcome.NotSent;

            var dropboxSettings = new DropboxSettings(_settings.DropboxAppKey, _settings.DropboxAppSecret, _settings.DropboxAccessToken,
                                                        _settings.DropboxRefreshToken, _settings.DropboxUserEmail);
            var fileToUpload = Path.Combine(_ReportRootDir, "ToDropbox", incidentReport.FileName);

            var patrolUploaded = false;
            if (sendToPatrol)
            {
                try
                {
                    patrolUploaded = await _dropboxService.Upload(dropboxSettings, fileToUpload, $"{positionDbxBasePath}/{monthFolder}");
                    if (!patrolUploaded)
                        _clientDataProvider.SaveSiteLogUploadHistory(new SiteLogUploadHistory { LogDeatils = "IR Patrol Upload Error for " + incidentReport.FileName + ": Dropbox user not found in the team." });
                }
                catch (Exception ex)
                {
                    _logger.LogError("Error uploading IR {0} to patrols folder, Message : {1}", incidentReport.FileName, ex.Message);
                    _clientDataProvider.SaveSiteLogUploadHistory(new SiteLogUploadHistory { LogDeatils = "IR Patrol Upload Error for " + incidentReport.FileName + ": " + ex.Message });
                }
            }

            var siteUploaded = false;
            if (sendToSite)
            {
                try
                {
                    siteUploaded = await _dropboxService.Upload(dropboxSettings, fileToUpload, $"{siteDbxBasePath}/FLIR - Wand Recordings - IRs - Daily Logs/{monthFolder}");
                    if (!siteUploaded)
                        _clientDataProvider.SaveSiteLogUploadHistory(new SiteLogUploadHistory { LogDeatils = "IR Client Site Upload Error for " + incidentReport.FileName + ": Dropbox user not found in the team." });
                }
                catch (Exception ex)
                {
                    _logger.LogError("Error uploading IR {0} to client site folder , Message : {1}", incidentReport.FileName, ex.Message);
                    _clientDataProvider.SaveSiteLogUploadHistory(new SiteLogUploadHistory { LogDeatils = "IR Client Site Upload Error for " + incidentReport.FileName + ": " + ex.Message });
                }
            }

            // Done when every folder it should go to has it. A patrol IR for a site with no Dropbox
            // folder is done once it is in the patrol folder; before, it was re-sent every run for 7 days.
            // A site whose Dropbox schedule is off keeps the IR pending so it goes up when switched back on.
            var siteDone = sendToSite ? siteUploaded : siteHasNoFolder;
            var patrolDone = !sendToPatrol || patrolUploaded;

            if (siteDone && patrolDone)
            {
                _irDataProvider.MarkAsUploaded(incidentReport.Id);

                // Archive only once the site folder has it. A patrol IR for a site with no Dropbox
                // folder is marked uploaded but its file stays in ToDropbox.
                if (sendToSite)
                    File.Move(fileToUpload, Path.Combine(_ReportRootDir, "Archive", incidentReport.FileName), true);

                return UploadOutcome.Uploaded;
            }

            if ((sendToPatrol && !patrolUploaded) || (sendToSite && !siteUploaded))
                return UploadOutcome.Failed;

            // Patrol copy sent, site copy waits for its schedule to be switched on.
            return UploadOutcome.NotSent;
        }



        private async Task UpdateExpirySites()
        {
             _irDataProvider.UpdateTheSiteExpiringToExpired();

        }
    }
}
