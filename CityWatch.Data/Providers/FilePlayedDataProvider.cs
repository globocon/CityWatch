using CityWatch.Data.Enums;
using CityWatch.Data.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CityWatch.Data.Providers
{
    public interface IFilePlayedDataProvider
    {
        /// <summary>
        /// Every file played from the mobile app on one logbook day, one record per play.
        /// </summary>
        /// <param name="logBookDate">The business day - ClientSiteLogBook.Date, so each site's own local day.</param>
        /// <param name="includeVideos">
        /// False leaves out the strobe-light style videos, which the app logs with the same wording
        /// as a sound.
        /// </param>
        List<FilePlayedRecord> GetFilesPlayed(DateTime logBookDate, bool includeVideos);
    }

    public class FilePlayedDataProvider : IFilePlayedDataProvider
    {
        /// <summary>
        /// How the mobile app words the entry (BuildPlayedFileActivity in Audio.xaml.cs and
        /// MultiMedia.xaml.cs). The wording is the only thing that marks these rows, so a change
        /// there has to be matched here.
        /// </summary>
        public const string PlayedFilePrefix = "Played file ";

        // DuressAppField.TypeId, as used by the mobile app's own file lists.
        private const int SoundFileType = 1;
        private const int VideoFileType = 3;

        private readonly CityWatchDbContext _context;

        public FilePlayedDataProvider(CityWatchDbContext context)
        {
            _context = context;
        }

        public List<FilePlayedRecord> GetFilesPlayed(DateTime logBookDate, bool includeVideos)
        {
            var date = logBookDate.Date;

            /* A play made from a patrol car while at a client site is written twice: once in the
               car's logbook and once in the site's, joined by a GuardLogsLinked row (GuardLogId =
               the site's copy, LinkedGuardLogId = the car's original). Only originals are read
               here, so one play counts once. */
            var plays = (from log in _context.GuardLogs.AsNoTracking()
                         join book in _context.ClientSiteLogBooks on log.ClientSiteLogBookId equals book.Id
                         join site in _context.ClientSites on book.ClientSiteId equals site.Id
                         join login in _context.GuardLogins on log.GuardLoginId equals (int?)login.Id into logins
                         from login in logins.DefaultIfEmpty()
                         where book.Date == date
                            && book.Type == LogBookType.DailyGuardLog
                            && log.IsSystemEntry
                            && log.Notes.StartsWith(PlayedFilePrefix)
                            && !_context.GuardLogsLinked.Any(link => link.GuardLogId == log.Id
                                    && _context.GuardLogs.Any(original => original.Id == link.LinkedGuardLogId))
                         orderby log.Id
                         select new FilePlayedRecord
                         {
                             GuardLogId = log.Id,
                             ClientSiteId = site.Id,
                             ClientSiteName = site.Name,
                             FileName = log.Notes,
                             GuardName = login == null ? null : login.Guard.Name
                         }).ToList();

            if (plays.Count == 0)
                return plays;

            foreach (var play in plays)
                play.FileName = play.FileName.Substring(PlayedFilePrefix.Length).Trim();

            if (!includeVideos)
            {
                var videoNames = GetVideoNames();
                plays.RemoveAll(x => videoNames.Contains(x.FileName));
            }

            AttributeToVisitedSite(plays);

            return plays;
        }

        /// <summary>
        /// Names that belong to a video and to no sound. A file since deleted from settings is in
        /// neither list and is kept, so a play is never dropped just because the file has gone.
        /// </summary>
        private HashSet<string> GetVideoNames()
        {
            var files = _context.DuressAppField.AsNoTracking()
                .Where(x => x.TypeId == SoundFileType || x.TypeId == VideoFileType)
                .Select(x => new { x.TypeId, x.Label, x.Name })
                .ToList();

            // The app logs the label, or the file name when there is no label.
            HashSet<string> NamesOf(int type) => files
                .Where(x => x.TypeId == type)
                .SelectMany(x => new[] { x.Label, x.Name })
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var videoNames = NamesOf(VideoFileType);
            videoNames.ExceptWith(NamesOf(SoundFileType));
            return videoNames;
        }

        /// <summary>
        /// Moves a patrol car's play to the site the car was at, which is where it was heard.
        /// </summary>
        private void AttributeToVisitedSite(List<FilePlayedRecord> plays)
        {
            var ids = plays.Select(x => x.GuardLogId).ToList();

            var visitedSites = (from link in _context.GuardLogsLinked.AsNoTracking()
                                join copy in _context.GuardLogs on link.GuardLogId equals copy.Id
                                join book in _context.ClientSiteLogBooks on copy.ClientSiteLogBookId equals book.Id
                                join site in _context.ClientSites on book.ClientSiteId equals site.Id
                                where ids.Contains(link.LinkedGuardLogId)
                                select new { link.LinkedGuardLogId, site.Id, site.Name })
                               .ToList()
                               .ToLookup(x => x.LinkedGuardLogId);

            foreach (var play in plays)
            {
                var visited = visitedSites[play.GuardLogId].FirstOrDefault();
                if (visited == null)
                    continue;

                play.ClientSiteId = visited.Id;
                play.ClientSiteName = visited.Name;
            }
        }
    }
}
