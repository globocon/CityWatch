using CityWatch.Data.Models;
using CityWatch.Kpi.Helpers;
using Dropbox.Api;
using Dropbox.Api.Common;
using Dropbox.Api.Files;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace CityWatch.Kpi.Services
{
    /// <summary>Photos per day folder of one site and month.</summary>
    public class DropboxImageCounts
    {
        /// <summary>Day folder name -> number of files. A day without a folder is not listed.</summary>
        public Dictionary<string, int> Counts { get; } = new();

        /// <summary>Day folders that exist but could not be read, even after retrying.</summary>
        public HashSet<string> UnreadFolders { get; } = new();

        /// <summary>A month folder itself could not be read, so a day missing from Counts proves nothing.</summary>
        public bool MonthUnread { get; set; }

        public bool IsComplete => !MonthUnread && UnreadFolders.Count == 0;

        /// <summary>True when the count of this day is unknown, as opposed to zero.</summary>
        public bool IsUnread(string folderName) =>
            !Counts.ContainsKey(folderName) && (MonthUnread || UnreadFolders.Contains(folderName));
    }

    public interface IDropboxImageCountFastService
    {
        Task<DropboxImageCounts> GetImageCounts(ClientSiteKpiSetting clientSiteKpiSetting, DateTime reportDate);
    }

    /// <summary>
    /// The Dropbox photo count of ImportDataService.GetImageCount, for the KpiReportFast upload. Same folders,
    /// same names, same files counted. The differences are in how they are read:
    ///
    ///  - one Dropbox sign-in is reused for every site (register as singleton);
    ///  - day folders are read a few at a time, and listed once instead of twice;
    ///  - a rate limit or network failure is retried. ImportDataService swallows it, and the days not yet
    ///    read are then stored as zero photos.
    /// </summary>
    public class DropboxImageCountFastService : IDropboxImageCountFastService
    {
        private const int DayFoldersAtOnce = 5;
        private const int MaxAttempts = 5;
        private static readonly TimeSpan MaxRetryDelay = TimeSpan.FromMinutes(5);

        private readonly Settings _settings;
        private readonly ILogger<DropboxImageCountFastService> _logger;
        private readonly SemaphoreSlim _clientLock = new(1, 1);
        private DropboxClient _client;

        public DropboxImageCountFastService(IOptions<Settings> settings, ILogger<DropboxImageCountFastService> logger)
        {
            _settings = settings.Value;
            _logger = logger;
        }

        public async Task<DropboxImageCounts> GetImageCounts(ClientSiteKpiSetting clientSiteKpiSetting, DateTime reportDate)
        {
            DropboxClient client;
            try
            {
                client = await WithRetry(GetClient);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Dropbox sign-in failed; image counts of site {ClientSiteId} not read.", clientSiteKpiSetting.ClientSiteId);
                return new DropboxImageCounts { MonthUnread = true };
            }

            var counts = await CountImages(clientSiteKpiSetting, reportDate,
                path => WithRetry(() => client.Files.ListFolderAsync(path)),
                cursor => WithRetry(() => client.Files.ListFolderContinueAsync(cursor)),
                _logger);

            // Sign in again for the next site, in case the session itself was the problem.
            if (!counts.IsComplete)
                Interlocked.CompareExchange(ref _client, null, client);

            return counts;
        }

        /// <summary>
        /// The counting itself, with the two Dropbox calls passed in. They throw
        /// ApiException&lt;ListFolderError&gt; when the folder does not exist, which means no photos.
        /// </summary>
        public static async Task<DropboxImageCounts> CountImages(ClientSiteKpiSetting clientSiteKpiSetting, DateTime reportDate,
            Func<string, Task<ListFolderResult>> listFolder,
            Func<string, Task<ListFolderResult>> listFolderContinue,
            ILogger logger)
        {
            var counts = new DropboxImageCounts();
            var imagesDir = clientSiteKpiSetting.DropboxImagesDir;
            var rootFolder = imagesDir.Remove(0, 1).Split('/').First();

            // The live folder first: a day found there is not looked up in the archive.
            var siteBasePaths = new List<string> { imagesDir };
            if (rootFolder.Length > 0)
                siteBasePaths.Add(imagesDir.Replace(rootFolder, $"{rootFolder}-Archive"));

            foreach (var siteBasePath in siteBasePaths)
            {
                var monthPath = $"{siteBasePath}/FLIR - Wand Recordings - IRs - Daily Logs/{reportDate.Year}/{reportDate:yyyyMM} - {reportDate.ToString("MMMM").ToUpper()} DATA/";
                try
                {
                    await ReadMonthlyFolder(clientSiteKpiSetting, monthPath, counts, listFolder, listFolderContinue, logger);
                }
                catch (ApiException<ListFolderError>)
                {
                    // No such month folder
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Dropbox month folder {Path} could not be read.", monthPath);
                    counts.MonthUnread = true;
                    return counts;
                }
            }

            return counts;
        }

        private static async Task ReadMonthlyFolder(ClientSiteKpiSetting clientSiteKpiSetting, string monthPath, DropboxImageCounts counts,
            Func<string, Task<ListFolderResult>> listFolder,
            Func<string, Task<ListFolderResult>> listFolderContinue,
            ILogger logger)
        {
            var dayFormat = clientSiteKpiSetting.IsWeekendOnlySite ? "yyyyMMdd - ddd" : "yyyyMMdd";

            var entries = new List<Metadata>();
            var page = await listFolder(monthPath);
            entries.AddRange(page.Entries);
            while (page.HasMore)
            {
                page = await listFolderContinue(page.Cursor);
                entries.AddRange(page.Entries);
            }

            var dayFolders = entries
                .Where(e => e.IsFolder &&
                    DateTime.TryParseExact(e.Name.ToUpper(), dayFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _) &&
                    !counts.Counts.ContainsKey(e.Name) && !counts.UnreadFolders.Contains(e.Name))
                .ToList();

            var fileCounts = new ConcurrentDictionary<string, int>();
            var unread = new ConcurrentBag<string>();
            await Parallel.ForEachAsync(dayFolders, new ParallelOptions { MaxDegreeOfParallelism = DayFoldersAtOnce }, async (folder, _) =>
            {
                try
                {
                    fileCounts[folder.Name] = await CountFiles(folder.PathLower, listFolder, listFolderContinue);
                }
                catch (ApiException<ListFolderError>)
                {
                    // Folder gone since the month was listed
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Dropbox day folder {Path} could not be read.", folder.PathLower);
                    unread.Add(folder.Name);
                }
            });

            foreach (var (name, count) in fileCounts)
                counts.Counts.Add(name, count);
            counts.UnreadFolders.UnionWith(unread);
        }

        private static async Task<int> CountFiles(string dayPath,
            Func<string, Task<ListFolderResult>> listFolder,
            Func<string, Task<ListFolderResult>> listFolderContinue)
        {
            var page = await listFolder(dayPath);
            if (page.Entries.Any(e => e.IsFolder && e.Name.Equals("Daily Photos", StringComparison.OrdinalIgnoreCase)))
                page = await listFolder(dayPath + "/Daily Photos");

            var fileCount = page.Entries.Count(e => e.IsFile);
            while (page.HasMore)
            {
                page = await listFolderContinue(page.Cursor);
                fileCount += page.Entries.Count(e => e.IsFile);
            }

            return fileCount;
        }

        private async Task<DropboxClient> GetClient()
        {
            await _clientLock.WaitAsync();
            try
            {
                if (_client != null)
                    return _client;

                // Not disposed: the member client below shares its connection.
                var dbxTeam = new DropboxTeamClient(_settings.DropboxAccessToken, _settings.DropboxRefreshToken, _settings.DropboxAppKey, _settings.DropboxAppSecret, new DropboxClientConfig());
                var team = await dbxTeam.Team.MembersListAsync();
                var cwsMember = team.Members.SingleOrDefault(z => z.Profile.Email == _settings.DropboxUserEmail)
                    ?? throw new InvalidOperationException("The configured Dropbox user is not a member of the team.");

                var dbx = dbxTeam.AsMember(cwsMember.Profile.TeamMemberId);
                var account = await dbx.Users.GetCurrentAccountAsync();
                _client = dbx.WithPathRoot(new PathRoot.NamespaceId(account.RootInfo.RootNamespaceId));
                return _client;
            }
            finally
            {
                _clientLock.Release();
            }
        }

        /// <summary>Repeats a Dropbox call that failed for a passing reason, waiting as long as Dropbox asks.</summary>
        public static async Task<T> WithRetry<T>(Func<Task<T>> call, Func<TimeSpan, Task> wait = null)
        {
            wait ??= delay => Task.Delay(delay);
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    return await call();
                }
                catch (Exception ex) when (attempt < MaxAttempts && IsTransient(ex))
                {
                    var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt - 1));
                    // ErrorResponse, not RetryAfter: that one throws when Dropbox sent no details
                    if (ex is RateLimitException { ErrorResponse: not null } rateLimit && rateLimit.ErrorResponse.RetryAfter > delay.TotalSeconds)
                        delay = TimeSpan.FromSeconds(rateLimit.ErrorResponse.RetryAfter);
                    await wait(delay < MaxRetryDelay ? delay : MaxRetryDelay);
                }
            }
        }

        private static bool IsTransient(Exception ex) =>
            ex is RateLimitException or RetryException or HttpRequestException or TaskCanceledException ||
            (ex is Dropbox.Api.HttpException http && http.StatusCode >= 500);
    }
}
