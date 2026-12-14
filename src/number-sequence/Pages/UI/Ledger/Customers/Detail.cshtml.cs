using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using number_sequence.Filters;
using number_sequence.Utilities;
using TcpWtf.NumberSequence.Client;
using TcpWtf.NumberSequence.Contracts.Ledger;

namespace number_sequence.Pages.UI.Ledger.Customers
{
    [RequiresToken]
    public sealed class DetailModel : PageModel
    {
        private const int InvoiceTake = 20;
        private const int StatementTake = 10;

        private readonly NsTcpWtfClient nsClient;

        public DetailModel(NsTcpWtfClient nsClient)
        {
            this.nsClient = nsClient;
        }

        public Customer Customer { get; private set; }

        public DateOnly Today { get; private set; }

        /// <summary>
        /// What the customer owes each business, for the businesses where something is open, ordered by business name.
        /// </summary>
        public List<LedgerReceivable> Outstanding { get; private set; }

        public List<Invoice> Invoices { get; private set; }

        [BindProperty(SupportsGet = true)]
        public int InvoiceSkip { get; set; }

        public bool HasMoreInvoices { get; private set; }

        public List<Statement> Statements { get; private set; }

        public bool HasMoreStatements { get; private set; }

        public async Task<IActionResult> OnGetAsync(long id, CancellationToken cancellationToken)
        {
            try
            {
                this.Customer = await this.nsClient.Ledger.GetCustomerAsync(id, cancellationToken);
            }
            catch (NsTcpWtfClientException)
            {
                return this.NotFound();
            }

            this.Today = TimeZones.Today(this.Request);
            this.InvoiceSkip = Math.Max(0, this.InvoiceSkip);

            this.Outstanding = (await this.nsClient.Ledger.GetReceivablesAsync(cancellationToken))
                .Where(x => x.Customer.Id == id && x.OpenBalance > 0)
                .OrderBy(x => x.Business.Name)
                .ToList();

            this.Invoices = await this.nsClient.Ledger.GetCustomerInvoicesAsync(id, this.InvoiceSkip, InvoiceTake + 1, cancellationToken);
            this.HasMoreInvoices = this.Invoices.Count > InvoiceTake;
            if (this.HasMoreInvoices)
            {
                this.Invoices.RemoveAt(InvoiceTake);
            }

            this.Statements = await this.nsClient.Ledger.GetCustomerStatementsAsync(id, 0, StatementTake + 1, cancellationToken);
            this.HasMoreStatements = this.Statements.Count > StatementTake;
            if (this.HasMoreStatements)
            {
                this.Statements.RemoveAt(StatementTake);
            }

            return this.Page();
        }

        public int PreviousInvoiceSkip => Math.Max(0, this.InvoiceSkip - InvoiceTake);
        public int NextInvoiceSkip => this.InvoiceSkip + InvoiceTake;
    }
}
