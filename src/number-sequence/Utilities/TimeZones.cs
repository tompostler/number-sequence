namespace number_sequence.Utilities
{
    /// <summary>
    /// The viewer's zone for anything the server formats or draws, such as a chart or the pdf status lists. See docs/local-times.md.
    /// </summary>
    public static class TimeZones
    {
        /// <summary>
        /// Set by the layout's head script to the browser's IANA zone, or UTC when the menu says so.
        /// The script spells the name itself, so a rename here has to be made there too.
        /// </summary>
        public const string CookieName = "ns-tz";

        /// <summary>
        /// The zone from <see cref="CookieName"/>, or null for UTC when it is missing or not a zone this server knows.
        /// </summary>
        public static string FromCookie(HttpRequest request)
        {
            string timeZone = request.Cookies[CookieName];
            return TryResolve(timeZone, out _) ? timeZone : null;
        }

        /// <summary>
        /// Resolve an IANA or Windows zone id, with null or blank meaning UTC.
        /// </summary>
        public static bool TryResolve(string timeZone, out TimeZoneInfo zone)
        {
            if (string.IsNullOrWhiteSpace(timeZone))
            {
                zone = TimeZoneInfo.Utc;
                return true;
            }

            return TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out zone);
        }

        /// <summary>
        /// A time's offset as <c>UTC-06:00</c>, for a label on a server-drawn chart.
        /// .NET has no zone abbreviations, and a full name such as "Central Standard Time" more than doubles the label.
        /// </summary>
        public static string OffsetLabel(DateTimeOffset time)
            => $"UTC{(time.Offset < TimeSpan.Zero ? "-" : "+")}{time.Offset:hh\\:mm}";
    }
}
