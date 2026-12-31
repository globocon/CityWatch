namespace CityWatch.Data.Models
{
    /// <summary>
    /// P1#377: one "Played file ..." logbook entry, resolved to names. Not a table - the mobile
    /// app already writes these to the site's daily logbook, so this is a projection of GuardLogs.
    /// </summary>
    public class FilePlayedRecord
    {
        public int GuardLogId { get; set; }
        public int ClientSiteId { get; set; }
        public string ClientSiteName { get; set; }

        /// <summary>The label the guard saw in the app, e.g. "Dog Barking".</summary>
        public string FileName { get; set; }

        public string GuardName { get; set; }
    }
}
