using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using number_sequence.Filters;
using number_sequence.Utilities;
using TcpWtf.NumberSequence.Client;
using TcpWtf.NumberSequence.Contracts.Ledger;

namespace number_sequence.Pages.UI.Ledger.Customers
{
    [RequiresToken]
    public sealed class ApplyPaymentModel : PageModel
    {
        private readonly NsTcpWtfClient nsClient;

        public ApplyPaymentModel(NsTcpWtfClient nsClient)
        {
            this.nsClient = nsClient;
        }

        public Customer Customer { get; private set; }
        public List<Business> Businesses { get; private set; }

        [BindProperty]
        public CustomerPayment Payment { get; set; }

        /// <summary>
        /// The preview of <see cref="Payment"/>, or null before one is asked for.
        /// </summary>
        public List<CustomerPaymentSplit> Splits { get; private set; }

        public string ErrorMessage { get; private set; }

        /// <param name="businessId">Pre-selects the business, as the customer list's link for one business row does.</param>
        public async Task<IActionResult> OnGetAsync(long id, [FromQuery] long? businessId, CancellationToken cancellationToken)
        {
            if (!await this.LoadAsync(id, cancellationToken))
            {
                return this.NotFound();
            }

            this.Payment = new CustomerPayment
            {
                BusinessId = businessId ?? (this.Businesses.Count == 1 ? this.Businesses[0].Id : default),
                PaymentDate = TimeZones.Today(this.Request),
            };
            return this.Page();
        }

        public async Task<IActionResult> OnPostPreviewAsync(long id, CancellationToken cancellationToken)
        {
            if (!await this.LoadAsync(id, cancellationToken))
            {
                return this.NotFound();
            }
            if (!this.ModelState.IsValid)
            {
                return this.Page();
            }

            try
            {
                this.Splits = await this.nsClient.Ledger.PreviewCustomerPaymentAsync(id, this.Payment, cancellationToken);
            }
            catch (NsTcpWtfClientException ex)
            {
                this.ErrorMessage = ex.Message;
            }

            return this.Page();
        }

        public async Task<IActionResult> OnPostApplyAsync(long id, CancellationToken cancellationToken)
        {
            if (!this.ModelState.IsValid)
            {
                _ = await this.LoadAsync(id, cancellationToken);
                return this.Page();
            }

            try
            {
                _ = await this.nsClient.Ledger.ApplyCustomerPaymentAsync(id, this.Payment, cancellationToken);
            }
            catch (NsTcpWtfClientException ex)
            {
                this.ErrorMessage = ex.Message;
                _ = await this.LoadAsync(id, cancellationToken);
                return this.Page();
            }

            return this.Redirect("/ui/ledger/invoices");
        }

        private async Task<bool> LoadAsync(long id, CancellationToken cancellationToken)
        {
            try
            {
                this.Customer = await this.nsClient.Ledger.GetCustomerAsync(id, cancellationToken);
                this.Businesses = await this.nsClient.Ledger.GetBusinessesAsync(cancellationToken);
                return true;
            }
            catch (NsTcpWtfClientException)
            {
                return false;
            }
        }
    }
}
