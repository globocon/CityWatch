using CityWatch.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using System;

namespace CityWatch.Web.API
{
    /// <summary>
    /// Performance copy of SiteLogNewController's two daily uploads. Point the Windows scheduler at
    /// these INSTEAD OF api/SiteLogNew/Upload and api/SiteLogNew/UploadSecondRun, never as well as:
    /// both send the same emails. To fall back, point it at the old URLs again.
    /// See docs/SCHEDULER-FAST-API.md.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    public class SiteLogFastController : ControllerBase
    {
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly ISiteLogUploadFastService _siteLogUploadService;

        public SiteLogFastController(IWebHostEnvironment webHostEnvironment,
            ISiteLogUploadFastService siteLogUploadService)
        {
            _webHostEnvironment = webHostEnvironment;
            _siteLogUploadService = siteLogUploadService;
        }

        [Route("[action]", Name = "UploadLogsFast")]
        public JsonResult Upload()
        {
            if (_webHostEnvironment.IsDevelopment())
                throw new NotSupportedException("Dropbox upload not supported in development environment");

            _siteLogUploadService.ProcessDailyGuardLogs();

            return new JsonResult(true);
        }

        [Route("[action]", Name = "UploadLogsSecondRunFast")]
        public JsonResult UploadSecondRun()
        {
            if (_webHostEnvironment.IsDevelopment())
                throw new NotSupportedException("Dropbox upload not supported in development environment");

            _siteLogUploadService.ProcessDailyGuardLogsSecondRun();

            return new JsonResult(true);
        }
    }
}
