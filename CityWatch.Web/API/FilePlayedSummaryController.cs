using CityWatch.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Globalization;
using System.Threading.Tasks;

namespace CityWatch.Web.API
{
    /// <summary>
    /// P1#377: the daily "Sound files played" email, for the Windows scheduler to call through
    /// Scheduler/Invoke-FilePlayedDailySummary.ps1.
    /// </summary>
    /// <remarks>
    /// Anonymous, like the log dump actions on SiteLogNewController and for the same reason: the
    /// caller is a scheduler, not a signed-in user. It can only mail the configured address, and
    /// returns counts rather than site or guard names.
    /// </remarks>
    [Route("api/[controller]")]
    [ApiController]
    public class FilePlayedSummaryController : ControllerBase
    {
        private readonly IFilePlayedSummaryService _filePlayedSummaryService;

        public FilePlayedSummaryController(IFilePlayedSummaryService filePlayedSummaryService)
        {
            _filePlayedSummaryService = filePlayedSummaryService;
        }

        /// <param name="date">yyyy-MM-dd, to resend an earlier day. Left out, yesterday is sent.</param>
        [HttpGet("[action]")]
        public async Task<IActionResult> Send([FromQuery] string date = null)
        {
            var reportDate = _filePlayedSummaryService.GetDefaultReportDate();

            if (!string.IsNullOrWhiteSpace(date))
            {
                // Exact format only: 04-12-2026 would otherwise be read as either 4 December or 12 April.
                if (!DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var requested))
                    return BadRequest(new { success = false, message = "date must be in the form yyyy-MM-dd." });

                if (requested > reportDate)
                    return BadRequest(new { success = false, message = "date must be a day that has finished." });

                reportDate = requested;
            }

            try
            {
                var result = await _filePlayedSummaryService.SendAsync(reportDate);
                return Ok(new { success = true, result.ReportDate, result.Plays, result.Sites, result.Files });
            }
            catch (Exception)
            {
                // Already logged, with detail, by the service.
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { success = false, message = "The summary was not sent. See SchedulerTaskErrors for the reason." });
            }
        }
    }
}
