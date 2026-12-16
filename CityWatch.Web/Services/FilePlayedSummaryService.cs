using CityWatch.Data.Helpers;
using CityWatch.Data.Models;
using CityWatch.Data.Providers;
using CityWatch.Web.Helpers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace CityWatch.Web.Services
{
    public interface IFilePlayedSummaryService
    {
        /// <summary>The day a run with no date covers: yesterday, by Melbourne/Sydney time.</summary>
        DateTime GetDefaultReportDate();

        /// <summary>
        /// Emails the summary for one day. Sent even when nothing was played, so that silence means
        /// the task did not run. Throws when it cannot be sent, after recording why in
        /// SchedulerTaskErrors.
        /// </summary>
        Task<FilePlayedSummaryResult> SendAsync(DateTime reportDate);
    }

    /// <summary>What a run sent. Counts only: the endpoint that returns it is anonymous.</summary>
    public record FilePlayedSummaryResult(string ReportDate, int Plays, int Sites, int Files);

    public class FilePlayedSummaryService : IFilePlayedSummaryService
    {
        public const string TaskName = "File Played Daily Summary";

        private readonly IFilePlayedDataProvider _filePlayedDataProvider;
        private readonly IClientDataProvider _clientDataProvider;
        private readonly IAlertEmailServices _alertEmailServices;
        private readonly EmailOptions _emailOptions;
        private readonly ILogger<FilePlayedSummaryService> _logger;

        public FilePlayedSummaryService(IFilePlayedDataProvider filePlayedDataProvider,
            IClientDataProvider clientDataProvider,
            IAlertEmailServices alertEmailServices,
            IOptions<EmailOptions> emailOptions,
            ILogger<FilePlayedSummaryService> logger)
        {
            _filePlayedDataProvider = filePlayedDataProvider;
            _clientDataProvider = clientDataProvider;
            _alertEmailServices = alertEmailServices;
            _emailOptions = emailOptions.Value;
            _logger = logger;
        }

        public DateTime GetDefaultReportDate()
        {
            // Not the server's own date: the server's clock need not be on Australian time.
            return SiteTimeZoneHelper.UtcToSiteLocal(DateTime.UtcNow, SiteTimeZoneHelper.Resolve(null)).Date.AddDays(-1);
        }

        public async Task<FilePlayedSummaryResult> SendAsync(DateTime reportDate)
        {
            reportDate = reportDate.Date;

            try
            {
                var plays = _filePlayedDataProvider.GetFilesPlayed(reportDate, _emailOptions.FilePlayedSummaryIncludeVideos);

                var sent = await _alertEmailServices.SendFilePlayedSummaryMail(
                    FilePlayedSummaryEmailBuilder.BuildSubject(reportDate, plays),
                    FilePlayedSummaryEmailBuilder.BuildBody(reportDate, plays));

                if (!sent)
                    throw new InvalidOperationException("No recipient: set Email:FilePlayedSummaryToAddress or Email:ToAddress.");

                return new FilePlayedSummaryResult(
                    reportDate.ToString("yyyy-MM-dd"),
                    plays.Count,
                    plays.Select(x => x.ClientSiteId).Distinct().Count(),
                    plays.Select(x => x.FileName).Distinct(StringComparer.OrdinalIgnoreCase).Count());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{TaskName} failed for {ReportDate:yyyy-MM-dd}", TaskName, reportDate);

                _clientDataProvider.SaveSchedulerTaskError(new SchedulerTaskError
                {
                    TaskName = TaskName,
                    PeriodStartDate = reportDate,
                    PeriodEndDate = reportDate,
                    ErrorMessage = ex.Message.Length <= 4000 ? ex.Message : ex.Message.Substring(0, 4000),
                    ErrorDetails = ex.ToString()
                });

                throw;
            }
        }
    }
}
