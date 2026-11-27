using Microsoft.AspNetCore.Html;
using System.Globalization;

namespace number_sequence.Extensions
{
    public static class DateTimeOffsetExtensions
    {
        /// <summary>
        /// A <c>&lt;time&gt;</c> element showing the time in UTC, which the layout's script rewrites into the browser's local zone unless the viewer picked UTC in the menu.
        /// It carries no zone name, so put <see cref="TimeZoneLabel"/> in the column header or the <c>&lt;dt&gt;</c>, or after the time only where there is neither.
        /// See docs/local-times.md.
        /// </summary>
        public static IHtmlContent ToTimeDisplay(this DateTimeOffset @this)
        {
            DateTimeOffset utc = @this.ToUniversalTime();
            return new HtmlString($"<time datetime=\"{utc.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)}\" data-ns-time>{utc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}</time>");
        }

        /// <summary>
        /// Like <see cref="ToTimeDisplay"/>, but showing only the date, so a list that has room for a day still flips at local midnight rather than UTC's.
        /// A day's zone rarely matters to the reader, so it needs no <see cref="TimeZoneLabel"/>; the full UTC time is in the hover title.
        /// </summary>
        public static IHtmlContent ToDateDisplay(this DateTimeOffset @this)
        {
            DateTimeOffset utc = @this.ToUniversalTime();
            return new HtmlString($"<time datetime=\"{utc.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)}\" data-ns-time data-ns-date>{utc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}</time>");
        }

        /// <summary>
        /// The zone name for times rendered by <see cref="ToTimeDisplay"/>, which the layout's script fills in to match them.
        /// </summary>
        public static IHtmlContent TimeZoneLabel { get; } = new HtmlString("<span data-ns-time-zone>UTC</span>");
    }
}
