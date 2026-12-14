using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using number_sequence.Filters;
using number_sequence.Utilities;
using TcpWtf.NumberSequence.Client;
using TcpWtf.NumberSequence.Contracts.Ledger;

namespace number_sequence.Pages.UI.Ledger.Receivables
{
    [RequiresToken]
    public sealed class IndexModel : PageModel
    {
        private readonly NsTcpWtfClient nsClient;

        public IndexModel(NsTcpWtfClient nsClient)
        {
            this.nsClient = nsClient;
        }

        /// <summary>
        /// A customer and what they owe each business that has invoiced them, ordered by business name.
        /// </summary>
        public sealed record CustomerGroup(Customer Customer, List<LedgerReceivable> Receivables);

        public List<CustomerGroup> Groups { get; private set; }

        public DateOnly Today { get; private set; }

        /// <summary>
        /// Whether rows with nothing open are shown; they are hidden by default, because there is nothing to follow up on them.
        /// </summary>
        public bool ShowPaidUp { get; private set; }

        /// <summary>
        /// Whether the account has any receivable at all, shown or not, so the page can tell "no invoices" from "nothing outstanding".
        /// </summary>
        public bool AnyReceivables { get; private set; }

        public decimal TotalOutstanding { get; private set; }
        public decimal TotalOverdue { get; private set; }

        public async Task<IActionResult> OnGetAsync([FromQuery] bool all, CancellationToken cancellationToken)
        {
            this.Today = TimeZones.Today(this.Request);
            this.ShowPaidUp = all;

            List<LedgerReceivable> receivables = await this.nsClient.Ledger.GetReceivablesAsync(cancellationToken);
            this.AnyReceivables = receivables.Count > 0;
            this.TotalOutstanding = receivables.Sum(x => x.OpenBalance);
            this.TotalOverdue = receivables.Sum(x => x.OverdueBalance(this.Today));

            // Customers who owe the most overdue come first, so the ones to follow up with are at the top.
            this.Groups = receivables
                .Where(x => this.ShowPaidUp || x.OpenBalance > 0)
                .GroupBy(x => x.Customer.Id)
                .Select(x => new CustomerGroup(x.First().Customer, x.OrderBy(y => y.Business.Name).ToList()))
                .OrderByDescending(x => x.Receivables.Sum(y => y.OverdueBalance(this.Today)))
                .ThenByDescending(x => x.Receivables.Sum(y => y.OpenBalance))
                .ThenBy(x => x.Customer.Name)
                .ToList();
            return this.Page();
        }
    }
}
