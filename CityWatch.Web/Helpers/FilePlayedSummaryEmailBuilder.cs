using CityWatch.Data.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;

namespace CityWatch.Web.Helpers
{
    /// <summary>
    /// P1#377: lays out the daily "Sound files played" email - sites down the side, files across
    /// the top, number of plays in each cell.
    ///
    /// Built for Outlook on the desktop, which renders with Word: nested tables, widths and
    /// colours repeated as attributes, styles inline, and no images, so nothing is blocked or
    /// lost. The total sits next to the site name rather than at the far right, so it stays in
    /// view when a busy day makes the table wider than the window.
    /// </summary>
    public static class FilePlayedSummaryEmailBuilder
    {
        private const string Font = "font-family:'Segoe UI',Tahoma,Arial,sans-serif;";

        // CityWatch charcoal and orange, with neutral greys.
        private const string Charcoal = "#3A3B3D";
        private const string Orange = "#EA6326";
        private const string Ink = "#2B2C2E";
        private const string Muted = "#66696D";
        private const string Rule = "#DDDFE2";
        private const string Page = "#ECEDEF";
        private const string MeterOff = "#E4E5E8";
        private const string Played = "#FDE9DF";

        // Between columns: every cell but the site's carries it on its left.
        private const string ColumnLine = "border-left:1px solid " + Rule + ";";

        private const int SiteWidth = 230;
        private const int TotalWidth = 108;
        private const int FileWidth = 78;
        private const int MinimumWidth = 640;
        private const int MeterSegments = 10;

        private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-AU");

        public static string BuildSubject(DateTime reportDate, IReadOnlyCollection<FilePlayedRecord> plays)
        {
            var sites = plays.Select(x => x.ClientSiteId).Distinct().Count();
            var where = plays.Count == 0 ? string.Empty : $" at {Count(sites, "site")}";

            return $"Sound files played: {Count(plays.Count, "play")}{where}, {reportDate.ToString("ddd d MMM yyyy", Culture)}";
        }

        public static string BuildBody(DateTime reportDate, IReadOnlyCollection<FilePlayedRecord> plays)
        {
            var sites = plays
                .GroupBy(x => x.ClientSiteId)
                .Select(g => new
                {
                    Name = g.First().ClientSiteName,
                    Total = g.Count(),
                    Guards = g.Select(x => x.GuardName)
                        .Where(x => !string.IsNullOrWhiteSpace(x))
                        .Select(x => x.Trim())
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                        .ToList(),
                    ByFile = g.GroupBy(x => x.FileName, StringComparer.OrdinalIgnoreCase)
                        .ToDictionary(x => x.Key, x => x.Count(), StringComparer.OrdinalIgnoreCase)
                })
                .OrderByDescending(x => x.Total)
                .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var files = plays
                .GroupBy(x => x.FileName, StringComparer.OrdinalIgnoreCase)
                .Select(g => new { Name = g.Key, Total = g.Count() })
                .OrderByDescending(x => x.Total)
                .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var tableWidth = SiteWidth + TotalWidth + files.Count * FileWidth;
            var width = Math.Max(MinimumWidth, tableWidth + 48);

            var html = new StringBuilder();
            html.Append("<!DOCTYPE html><html lang=\"en-AU\"><head><meta charset=\"utf-8\">")
                .Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">")
                .Append("<title>Sound files played</title></head>")
                .Append($"<body style=\"margin:0;padding:0;background-color:{Page};\">")
                .Append($"<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" bgcolor=\"{Page}\"><tr><td align=\"left\" style=\"padding:20px;\">")
                .Append($"<table role=\"presentation\" width=\"{width}\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" bgcolor=\"#FFFFFF\" style=\"width:{width}px;background-color:#FFFFFF;\">");

            AppendHeader(html, reportDate, plays.Count, sites.Count);

            if (plays.Count == 0)
            {
                html.Append($"<tr><td style=\"{Font}padding:28px 24px 32px 24px;font-size:15px;line-height:23px;color:{Ink};\">")
                    .Append("No guard played a sound file from the mobile app at any site on this day.</td></tr>");
            }
            else
            {
                html.Append("<tr><td style=\"padding:24px;\">")
                    .Append($"<table width=\"{tableWidth}\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"width:{tableWidth}px;border-collapse:collapse;\">");

                // File names
                html.Append("<tr>")
                    .Append(HeaderCell("Site", SiteWidth, "left", true, firstColumn: true))
                    .Append(HeaderCell("Total plays", TotalWidth, "left", true));
                foreach (var file in files)
                    html.Append(HeaderCell(file.Name, FileWidth, "center", false));
                html.Append("</tr>");

                // One row per site
                var busiest = sites[0].Total;
                foreach (var site in sites)
                {
                    html.Append("<tr>")
                        .Append($"<th scope=\"row\" width=\"{SiteWidth}\" align=\"left\" valign=\"middle\" style=\"{Font}width:{SiteWidth}px;padding:10px 12px 10px 0;border-bottom:1px solid {Rule};text-align:left;font-weight:normal;\">")
                        .Append($"<span style=\"font-size:14px;line-height:19px;font-weight:600;color:{Ink};\">{Encode(site.Name)}</span>");
                    if (site.Guards.Count > 0)
                        html.Append($"<br><span style=\"font-size:12px;line-height:17px;color:{Muted};\">Played by {Encode(string.Join(", ", site.Guards))}</span>");
                    html.Append("</th>")
                        .Append($"<td width=\"{TotalWidth}\" align=\"left\" valign=\"middle\" style=\"{Font}width:{TotalWidth}px;padding:8px 12px 8px 12px;{ColumnLine}border-bottom:1px solid {Rule};\">")
                        .Append($"<span style=\"font-size:20px;line-height:24px;font-weight:600;color:{Ink};\">{site.Total}</span>")
                        .Append(Meter(site.Total, busiest))
                        .Append("</td>");

                    foreach (var file in files)
                        html.Append(CountCell(site.ByFile.TryGetValue(file.Name, out var count) ? count : 0));
                    html.Append("</tr>");
                }

                // Totals per file
                html.Append("<tr>")
                    .Append($"<th scope=\"row\" align=\"left\" style=\"{Font}padding:12px 12px 4px 0;border-top:2px solid {Charcoal};text-align:left;font-size:14px;font-weight:600;color:{Ink};\">All sites</th>")
                    .Append($"<td align=\"left\" style=\"{Font}padding:12px 12px 4px 12px;{ColumnLine}border-top:2px solid {Charcoal};font-size:20px;line-height:24px;font-weight:600;color:{Ink};\">{plays.Count}</td>");
                foreach (var file in files)
                    html.Append($"<td align=\"center\" style=\"{Font}padding:12px 0 4px 0;{ColumnLine}border-top:2px solid {Charcoal};text-align:center;font-size:15px;font-weight:600;color:{Ink};\">{file.Total}</td>");
                html.Append("</tr></table></td></tr>");
            }

            AppendFooter(html, plays.Count > 0);

            html.Append("</table></td></tr></table></body></html>");
            return html.ToString();
        }

        private static void AppendHeader(StringBuilder html, DateTime reportDate, int playCount, int siteCount)
        {
            var headline = playCount == 0
                ? "0 plays: no sound files were played"
                : $"{Count(playCount, "sound play")} at {Count(siteCount, "site")}";

            html.Append($"<tr><td bgcolor=\"{Charcoal}\" style=\"{Font}background-color:{Charcoal};border-left:8px solid {Orange};padding:22px 24px 22px 16px;\">")
                .Append($"<h1 style=\"{Font}margin:0;font-size:26px;line-height:32px;font-weight:600;color:#FFFFFF;\">{headline}</h1>")
                .Append($"<p style=\"{Font}margin:4px 0 0 0;font-size:15px;line-height:22px;color:#E2E3E5;\">{reportDate.ToString("dddd d MMMM yyyy", Culture)}</p>")
                .Append("</td></tr>");
        }

        private static void AppendFooter(StringBuilder html, bool hasPlays)
        {
            html.Append($"<tr><td style=\"{Font}padding:0 24px 24px 24px;font-size:12px;line-height:18px;color:{Muted};\">")
                .Append("<table role=\"presentation\" width=\"592\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"width:592px;\"><tr>")
                .Append($"<td style=\"{Font}font-size:12px;line-height:18px;color:{Muted};\">");

            if (hasPlays)
            {
                html.Append("One play is one press of the play button. A file left looping counts once until it is stopped. ")
                    .Append("Plays from a patrol car are listed under the site it was visiting.<br>");
            }

            html.Append("Taken from each site's daily logbook, using the site's local date. ")
                .Append("Plays made while a phone was offline are added to the logbook when it reconnects.")
                .Append("</td></tr></table></td></tr>");
        }

        private static string HeaderCell(string text, int width, string align, bool strong, bool firstColumn = false)
        {
            var padding = align == "center" ? "0 5px 10px 5px" : firstColumn ? "0 12px 10px 0" : "0 12px 10px 12px";

            return $"<th scope=\"col\" width=\"{width}\" align=\"{align}\" valign=\"bottom\" style=\"{Font}width:{width}px;padding:{padding};{(firstColumn ? string.Empty : ColumnLine)}" +
                   $"border-bottom:2px solid {Charcoal};text-align:{align};vertical-align:bottom;font-size:12px;line-height:16px;" +
                   $"font-weight:{(strong ? "600" : "normal")};color:{Ink};\">{Encode(text)}</th>";
        }

        private static string CountCell(int count)
        {
            var style = $"{Font}width:{FileWidth}px;{ColumnLine}border-bottom:1px solid {Rule};text-align:center;";

            // Left empty so the plays stand out.
            if (count == 0)
                return $"<td width=\"{FileWidth}\" align=\"center\" style=\"{style}\">&nbsp;</td>";

            return $"<td width=\"{FileWidth}\" align=\"center\" valign=\"middle\" bgcolor=\"{Played}\" style=\"{style}background-color:{Played};font-size:16px;font-weight:600;color:{Ink};\">{count}</td>";
        }

        /// <summary>
        /// A sound-level meter for the site, relative to the day's busiest one. Any play lights at
        /// least one segment.
        /// </summary>
        private static string Meter(int count, int busiest)
        {
            var lit = Math.Max(1, (int)Math.Round(count * (double)MeterSegments / busiest, MidpointRounding.AwayFromZero));

            var html = new StringBuilder("<table role=\"presentation\" aria-hidden=\"true\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\"><tr>");
            for (var i = 1; i <= MeterSegments; i++)
            {
                var colour = i <= lit ? Orange : MeterOff;
                html.Append($"<td width=\"6\" height=\"8\" bgcolor=\"{colour}\" style=\"width:6px;height:8px;font-size:1px;line-height:8px;background-color:{colour};border-right:2px solid #FFFFFF;\">&nbsp;</td>");
            }

            return html.Append("</tr></table>").ToString();
        }

        private static string Count(int number, string noun) => $"{number} {noun}{(number == 1 ? string.Empty : "s")}";

        private static string Encode(string value) => WebUtility.HtmlEncode(value ?? string.Empty);
    }
}
