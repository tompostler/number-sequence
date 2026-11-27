using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using number_sequence.DataAccess;
using number_sequence.Utilities;
using TcpWtf.NumberSequence.Client;

namespace number_sequence.Pages.UI.DaysSince
{
    public sealed class DetailModel : PageModel
    {
        private readonly NsContext nsContext;
        private readonly NsTcpWtfClient nsClient;

        public DetailModel(NsContext nsContext, NsTcpWtfClient nsClient)
        {
            this.nsContext = nsContext;
            this.nsClient = nsClient;
        }

        public TcpWtf.NumberSequence.Contracts.DaysSince DaysSince { get; private set; }
        public int DayCount { get; private set; }

        /// <summary>The viewer's day, which the counts are taken from.</summary>
        public DateOnly Today { get; private set; }
        public bool IsOwner { get; private set; }
        public string ErrorMessage { get; private set; }

        public async Task<IActionResult> OnGetAsync(string id, CancellationToken cancellationToken)
        {
            if (!await this.LoadAsync(id, cancellationToken))
            {
                return this.NotFound();
            }

            // The owner's view carries the edit controls and has to show a change as soon as the post redirects back here.
            if (!this.IsOwner)
            {
                this.Response.Headers.CacheControl = "public, max-age=3600";
            }
            return this.Page();
        }

        public async Task<IActionResult> OnPostDeleteEventAsync(string id, long eventId, CancellationToken cancellationToken)
        {
            try
            {
                _ = await this.nsClient.DaysSince.DeleteEventAsync(id, eventId, cancellationToken);
            }
            catch (NsTcpWtfClientException ex)
            {
                this.ErrorMessage = ex.Message;
                return await this.LoadAsync(id, cancellationToken) ? this.Page() : this.NotFound();
            }

            return this.Redirect($"/ui/days-since/{id.ToLowerInvariant()}");
        }

        public async Task<IActionResult> OnPostDeleteAsync(string id, CancellationToken cancellationToken)
        {
            try
            {
                await this.nsClient.DaysSince.DeleteAsync(id, cancellationToken);
            }
            catch (NsTcpWtfClientException ex)
            {
                this.ErrorMessage = ex.Message;
                return await this.LoadAsync(id, cancellationToken) ? this.Page() : this.NotFound();
            }

            return this.Redirect("/ui/days-since");
        }

        private async Task<bool> LoadAsync(string id, CancellationToken cancellationToken)
        {
            id = id.ToLowerInvariant();
            this.DaysSince = await this.nsContext.DaysSinces
                .Include(x => x.Events)
                .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

            if (this.DaysSince == default)
            {
                return false;
            }

            this.DaysSince.Value = string.Join(' ', this.DaysSince.ValueLine1, this.DaysSince.ValueLine2, this.DaysSince.ValueLine3, this.DaysSince.ValueLine4).TrimEnd();
            this.Today = TimeZones.Today(this.Request);
            this.DayCount = this.Today.DayNumber - this.DaysSince.LastOccurrence.DayNumber;
            this.IsOwner = this.User.Identity?.IsAuthenticated == true && this.DaysSince.AccountName == this.User.Identity.Name;
            return true;
        }
    }
}
