using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using number_sequence.Filters;
using TcpWtf.NumberSequence.Client;
using TcpWtf.NumberSequence.Contracts.Ledger;

namespace number_sequence.Pages.UI.Ledger.Statements
{
    [RequiresToken]
    public sealed class IndexModel : PageModel
    {
        private const int Take = 20;
        private readonly NsTcpWtfClient nsClient;

        public IndexModel(NsTcpWtfClient nsClient)
        {
            this.nsClient = nsClient;
        }

        [FromQuery]
        public int Skip { get; set; } = 0;

        public List<Statement> Statements { get; private set; }
        public bool HasMore { get; private set; }

        public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
        {
            this.Skip = Math.Max(0, this.Skip);
            this.Statements = await this.nsClient.Ledger.GetStatementsAsync(this.Skip, Take + 1, cancellationToken);
            this.HasMore = this.Statements.Count > Take;
            if (this.HasMore)
            {
                this.Statements.RemoveAt(Take);
            }

            return this.Page();
        }
    }
}
