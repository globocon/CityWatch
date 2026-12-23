using CityWatch.Common.Models;
using CityWatch.Common.Services;
using CityWatch.Data.Models;
using CityWatch.Data.Providers;
using CityWatch.Kpi.Helpers;
using CityWatch.Kpi.Services.FastReport;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace CityWatch.Kpi.Services
{
    public interface IReportUploadFastService
    {
        Task<bool> ProcessUpload(DateTime reportFromDate);
    }

    /// <summary>
    /// The nightly KPI report upload behind api/KpiReportFast. A copy of ReportUploadService.ProcessUpload:
    /// same sites, same PDF, same Dropbox paths and folders. Differences:
    ///
    ///  - each site is imported by ImportDataFastService in its own DI scope, so its DbContext holds that
    ///    site only instead of everything loaded since the run started;
    ///  - the PDF is drawn by the same ReportGenerator, resolved from a FastReport scope that remembers
    ///    repeated lookups (docs/FAST-REPORT-GENERATOR.md). The scope opens after the import is saved and
    ///    lives for one report, so it cannot show older data.
    ///
    /// Sites run one after the other: chart image files are named by the second and would collide.
    /// ReportUploadService is unchanged and remains the fall-back. See docs/SCHEDULER-FAST-API.md.
    /// </summary>
    public class ReportUploadFastService : IReportUploadFastService
    {
        private readonly IClientDataProvider _clientDataProvider;
        private readonly IDropboxService _dropboxUploadService;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IFastReportScopeFactory _fastReportScopeFactory;
        private readonly Settings _settings;
        private readonly ILogger<ReportUploadFastService> _logger;
        private readonly string _reportRootDir;

        public ReportUploadFastService(IWebHostEnvironment webHostEnvironment,
            IClientDataProvider clientDataProvider,
            IDropboxService dropboxUploadService,
            IServiceScopeFactory scopeFactory,
            IFastReportScopeFactory fastReportScopeFactory,
            IOptions<Settings> settings,
            ILogger<ReportUploadFastService> logger)
        {
            _clientDataProvider = clientDataProvider;
            _dropboxUploadService = dropboxUploadService;
            _scopeFactory = scopeFactory;
            _fastReportScopeFactory = fastReportScopeFactory;
            _settings = settings.Value;
            _logger = logger;
            _reportRootDir = Path.Combine(webHostEnvironment.WebRootPath, "Pdf");
        }

        public async Task<bool> ProcessUpload(DateTime reportFromDate)
        {
            var dropboxSettings = new DropboxSettings(_settings.DropboxAppKey, _settings.DropboxAppSecret, _settings.DropboxAccessToken,
                _settings.DropboxRefreshToken, _settings.DropboxUserEmail);

            var clientSiteKpiSettings = _clientDataProvider.GetClientSiteKpiSettings()
                .Where(x => !string.IsNullOrEmpty(x.DropboxImagesDir) && x.DropboxScheduleisActive)
                .ToList();
            _logger.LogInformation("KpiReportFast: {Count} sites to upload for {Month:MMM yyyy}.", clientSiteKpiSettings.Count, reportFromDate);

            foreach (var clientSiteKpiSetting in clientSiteKpiSettings)
            {
                try
                {
                    await ImportKpiData(clientSiteKpiSetting.ClientSiteId, reportFromDate);

                    var fileName = GeneratePdfReport(clientSiteKpiSetting.ClientSiteId, reportFromDate);
                    var fileToUpload = Path.Combine(_reportRootDir, "Output", fileName);
                    var dbxFilePath = $"{GetMonthFolder(clientSiteKpiSetting, reportFromDate)}x - Site KPI Telematics & Statistics/{clientSiteKpiSetting.ClientSite.Name} - Daily KPI Reports - {reportFromDate.Date:MMM yyyy}.pdf";

                    await _dropboxUploadService.Upload(dropboxSettings, fileToUpload, dbxFilePath);

                    await CreateExtraDropboxFolders(clientSiteKpiSetting, dropboxSettings, reportFromDate);
                    await CreateCustomDropboxFolders(clientSiteKpiSetting, dropboxSettings, reportFromDate);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "KpiReportFast: upload failed for site {ClientSiteId}.", clientSiteKpiSetting.ClientSiteId);
                }
            }

            _logger.LogInformation("KpiReportFast: completed for {Month:MMM yyyy}.", reportFromDate);
            return true;
        }

        private async Task ImportKpiData(int clientSiteId, DateTime reportFromDate)
        {
            using var scope = _scopeFactory.CreateScope();
            var jobId = scope.ServiceProvider.GetRequiredService<IImportJobDataProvider>().SaveKpiDataImportJob(new KpiDataImportJob()
            {
                ClientSiteId = clientSiteId,
                ReportDate = reportFromDate,
                CreatedDate = DateTime.Now,
            });
            await scope.ServiceProvider.GetRequiredService<IImportDataFastService>().Run(jobId);
        }

        private string GeneratePdfReport(int clientSiteId, DateTime reportFromDate)
        {
            using var scope = _fastReportScopeFactory.CreateReportScope();
            return scope.ServiceProvider.GetRequiredService<IReportGenerator>()
                .GeneratePdfReport(clientSiteId, reportFromDate, reportFromDate.AddMonths(1).AddDays(-1));
        }

        private static string GetMonthFolder(ClientSiteKpiSetting clientSiteKpiSetting, DateTime reportFromDate) =>
            $"{clientSiteKpiSetting.DropboxImagesDir}/FLIR - Wand Recordings - IRs - Daily Logs/{reportFromDate.Date.Year}/{reportFromDate.Date:yyyyMM} - {reportFromDate.Date.ToString("MMMM").ToUpper()} DATA/";

        private async Task CreateExtraDropboxFolders(ClientSiteKpiSetting clientSiteKpiSetting, DropboxSettings dropboxSettings, DateTime reportFromDate)
        {
            if (clientSiteKpiSetting.MonthlyClientReport == true)
                await CreateDropboxFolder(dropboxSettings, $"{GetMonthFolder(clientSiteKpiSetting, reportFromDate)}x - Monthly Client Report");
        }

        private async Task CreateCustomDropboxFolders(ClientSiteKpiSetting clientSiteKpiSetting, DropboxSettings dropboxSettings, DateTime reportFromDate)
        {
            foreach (var customFolder in _clientDataProvider.GetKpiSettingsCustomDropboxFolder(clientSiteKpiSetting.ClientSiteId).ToList())
                await CreateDropboxFolder(dropboxSettings, $"{GetMonthFolder(clientSiteKpiSetting, reportFromDate)}{customFolder.DropboxFolderName}");
        }

        private async Task CreateDropboxFolder(DropboxSettings dropboxSettings, string dbxFolder)
        {
            try
            {
                await _dropboxUploadService.CreateFolder(dropboxSettings, dbxFolder);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KpiReportFast: Dropbox folder {Folder} not created.", dbxFolder);
            }
        }
    }
}
