using TcpWtf.NumberSequence.Contracts;

namespace TcpWtf.NumberSequence.Client
{
    /// <summary>
    /// Get status about the pdf background services.
    /// </summary>
    public sealed class PdfStatusOperations
    {
        private readonly NsTcpWtfClient nsTcpWtfClient;

        internal PdfStatusOperations(NsTcpWtfClient nsTcpWtfClient)
        {
            this.nsTcpWtfClient = nsTcpWtfClient;
        }

        /// <summary>
        /// Get the current status, with times in <paramref name="timeZone"/> (an IANA or Windows zone id; null for UTC); filtered server-side.
        /// </summary>
        public async Task<PdfStatus> GetAsync(
            string timeZone = null,
            int takeAmount = 20,
            int daysLookback = 30,
            CancellationToken cancellationToken = default)
        {
            HttpResponseMessage response = await this.nsTcpWtfClient.SendRequestAsync(
                () => new HttpRequestMessage(
                    HttpMethod.Get,
                    $"pdfstatus?{nameof(takeAmount)}={takeAmount}&{nameof(daysLookback)}={daysLookback}{TimeZoneQuery(timeZone)}"),
                cancellationToken);
            return await response.Content.ReadJsonAsAsync<PdfStatus>(cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Get a PNG stacked bar chart of chiro forms per day in <paramref name="timeZone"/> (an IANA or Windows zone id; null for UTC), each day segmented by <paramref name="groupBy"/>, over the given lookback window.
        /// Returns null if there are no records in that window.
        /// </summary>
        public async Task<byte[]> GetChartAsync(
            string timeZone = null,
            int daysLookback = 30,
            int width = 2560,
            int height = 1440,
            ChiroChartGrouping groupBy = ChiroChartGrouping.Clinic,
            CancellationToken cancellationToken = default)
        {
            HttpResponseMessage response = await this.nsTcpWtfClient.SendRequestAsync(
                () => new HttpRequestMessage(
                    HttpMethod.Get,
                    $"pdfstatus/chart?{nameof(daysLookback)}={daysLookback}&{nameof(width)}={width}&{nameof(height)}={height}&{nameof(groupBy)}={groupBy}{TimeZoneQuery(timeZone)}"),
                cancellationToken);

            if (response.StatusCode == System.Net.HttpStatusCode.NoContent)
            {
                return null;
            }

            return await response.Content.ReadAsByteArrayAsync(cancellationToken);
        }

        private static string TimeZoneQuery(string timeZone)
            => string.IsNullOrWhiteSpace(timeZone) ? string.Empty : $"&{nameof(timeZone)}={Uri.EscapeDataString(timeZone)}";
    }
}
