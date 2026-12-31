using CityWatch.Kpi.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;

namespace CityWatch.Kpi.API
{
    /// <summary>
    /// Performance copy of KpiReportController.Upload. Point the Windows scheduler at this INSTEAD OF
    /// api/KpiReport/Upload. To fall back, point it at the old URL again. See docs/SCHEDULER-FAST-API.md.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    public class KpiReportFastController : ControllerBase
    {
        private readonly ILogger<KpiReportFastController> _logger;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly IReportUploadFastService _reportUploadService;

        public KpiReportFastController(ILogger<KpiReportFastController> logger,
            IWebHostEnvironment webHostEnvironment,
            IReportUploadFastService reportUploadService)
        {
            _logger = logger;
            _webHostEnvironment = webHostEnvironment;
            _reportUploadService = reportUploadService;
        }

        [Route("[action]", Name = "UploadFast")]
        [HttpGet]
        public async Task<bool> Upload()
        {
            if (_webHostEnvironment.IsDevelopment())
                throw new NotSupportedException("Dropbox upload not supported in development environment");

            var success = false;

            try
            {
                var reportFromDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                success = await _reportUploadService.ProcessUpload(reportFromDate);

                if (DateTime.Today.Day == 1)
                {
                    success = await _reportUploadService.ProcessUpload(reportFromDate.AddMonths(-1));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KpiReportFast upload failed.");
            }

            return success;
        }
    }
}
