using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using number_sequence.Filters;
using TcpWtf.NumberSequence.Client;

namespace number_sequence.Pages.UI.Counts
{
    [RequiresToken]
    public sealed class ChartModel : PageModel
    {
        private readonly NsTcpWtfClient nsClient;

        public ChartModel(NsTcpWtfClient nsClient)
        {
            this.nsClient = nsClient;
        }

        public async Task<IActionResult> OnGetAsync(string name, CancellationToken cancellationToken)
        {
            // The layout's head script keeps this cookie at the browser's zone, or UTC when the menu says so, before the page's chart image is requested. See docs/local-times.md.
            string timeZone = this.Request.Cookies["ns-tz"];
            if (string.IsNullOrWhiteSpace(timeZone) || !TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out _))
            {
                timeZone = null;
            }

            byte[] bytes = await this.nsClient.Count.GetChartAsync(name, timeZone, width: 1200, height: 400, cancellationToken: cancellationToken);
            if (bytes == null)
            {
                return this.NotFound();
            }

            return this.File(bytes, "image/png");
        }
    }
}
