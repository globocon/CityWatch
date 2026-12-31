using System;

namespace CityWatch.Data.Helpers
{
    public class EmailOptions
    {
        public const string Email = "Email";
        public string SmtpServer { get; set; }
        public int SmtpPort { get; set; }
        public string SmtpUserName { get; set; }
        public string SmtpPassword { get; set; }
        public string FromAddress { get; set; }
        public string ToAddress { get; set; }
        public string CcAddress { get; set; }
        public string Subject { get; set; }
        public string Message { get; set; }

        /// <summary>
        /// Test-mode safety valve for the monthly KPI send.
        ///
        /// When this holds one or more addresses (comma separated), every recipient of the
        /// monthly KPI email - To, CC, BCC, the schedule's own recipients and the standing
        /// BCC alike - is discarded and the message goes only to the addresses listed here,
        /// with "[TEST]" prefixed to the subject.
        ///
        /// Set it to "" (or remove the key) to go back to live sending. Nothing else needs
        /// to change. It is deliberately opt-in: an absent key means normal behaviour, so
        /// production cannot start redirecting by accident.
        /// </summary>
        public string TestModeRedirectTo { get; set; }

        /// <summary>
        /// P1#375: who receives the "Potential Wand Strike Manipulation" flag. One or more
        /// addresses, comma or semicolon separated.
        ///
        /// Left blank or absent, the flag goes to <see cref="ToAddress"/> - the IR desk - so
        /// an environment that has not been told otherwise still behaves sensibly.
        ///
        /// <see cref="TestModeRedirectTo"/> still overrides this, as it overrides every other
        /// recipient: while it is set, nothing reaches these addresses.
        /// </summary>
        public string WandStrikeAlertToAddress { get; set; }

        /// <summary>
        /// P1#377: who receives the daily "Sound files played" summary. One or more addresses,
        /// comma or semicolon separated. Blank or absent, it goes to <see cref="ToAddress"/>.
        /// <see cref="TestModeRedirectTo"/> overrides it, as it does every other recipient.
        /// </summary>
        public string FilePlayedSummaryToAddress { get; set; }

        /// <summary>
        /// P1#377: true also counts the app's videos (strobe lights, security sign) in the daily
        /// summary. Off by default: the report is about sounds.
        /// </summary>
        public bool FilePlayedSummaryIncludeVideos { get; set; }
    }

    public class GoogleMapSettings
    {
        public string ApiKey { get; set; }
        public string GpsImageZoom { get; set; }
        public string GpsImageSize { get; set; }
    }
}
