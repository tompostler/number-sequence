using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using number_sequence.DataAccess;
using number_sequence.Utilities;
using TcpWtf.NumberSequence.Contracts.Ledger;

namespace number_sequence.Controllers
{
    public sealed partial class LedgerController
    {
        [HttpPost("customers/{id}/payments/preview")]
        public async Task<IActionResult> PreviewCustomerPaymentAsync(long id, [FromBody] CustomerPayment payment, CancellationToken cancellationToken)
        {
            using IServiceScope scope = this.serviceProvider.CreateScope();
            using NsContext nsContext = scope.ServiceProvider.GetRequiredService<NsContext>();

            (IActionResult error, List<CustomerPaymentSplit> splits) = await this.PlanCustomerPaymentAsync(nsContext, id, payment, cancellationToken);
            return error ?? this.Ok(splits);
        }

        [HttpPost("customers/{id}/payments")]
        public async Task<IActionResult> ApplyCustomerPaymentAsync(long id, [FromBody] CustomerPayment payment, CancellationToken cancellationToken)
        {
            string accountName = this.User.Identity.Name;

            using IServiceScope scope = this.serviceProvider.CreateScope();
            using NsContext nsContext = scope.ServiceProvider.GetRequiredService<NsContext>();

            (IActionResult error, List<CustomerPaymentSplit> splits) = await this.PlanCustomerPaymentAsync(nsContext, id, payment, cancellationToken);
            if (error != default)
            {
                return error;
            }

            foreach (CustomerPaymentSplit split in splits)
            {
                ApplyInvoicePayment(
                    split.Invoice,
                    new InvoicePayment
                    {
                        AccountName = accountName,
                        Amount = split.Amount,
                        PaymentDate = payment.PaymentDate,
                        Details = split.Details,
                    });
                split.Invoice.ModifiedDate = DateTimeOffset.UtcNow;
            }
            _ = await nsContext.SaveChangesAsync(cancellationToken);

            bool anyRetriggered = false;
            foreach (CustomerPaymentSplit split in splits)
            {
                anyRetriggered |= await this.RetriggerUnpaidInvoicePdfAsync(split.Invoice, cancellationToken);
            }
            if (anyRetriggered)
            {
                _ = await nsContext.SaveChangesAsync(cancellationToken);
            }

            this.logger.LogInformation($"Applied payment of {payment.Amount} from customer {id} to business {payment.BusinessId} across {splits.Count} invoices: {string.Join(", ", splits.Select(x => $"{x.Invoice.Id}={x.Amount}"))}.");
            return this.Ok(splits);
        }

        /// <summary>
        /// Loads the customer's invoices with the business and plans the split with <see cref="LedgerPaymentSplit"/>.
        /// The invoices are tracked, so applying can add the payments to them and save.
        /// </summary>
        private async Task<(IActionResult Error, List<CustomerPaymentSplit> Splits)> PlanCustomerPaymentAsync(NsContext nsContext, long customerId, CustomerPayment payment, CancellationToken cancellationToken)
        {
            string accountName = this.User.Identity.Name;

            if (!await nsContext.InvoiceCustomers.AnyAsync(x => x.AccountName == accountName && x.Id == customerId, cancellationToken))
            {
                return (this.NotFound($"Customer id [{customerId}] not found."), default);
            }
            if (!await nsContext.InvoiceBusinesses.AnyAsync(x => x.AccountName == accountName && x.Id == payment.BusinessId, cancellationToken))
            {
                return (this.NotFound($"Business id [{payment.BusinessId}] not found."), default);
            }

            // Balance is computed from the lines and payments, so the split picks open invoices in memory, not by PaidDate.
            List<Invoice> invoices = await nsContext.Invoices
                .AsSplitQuery()
                .Include(x => x.Business)
                .Include(x => x.Customer)
                .Include(x => x.Lines)
                .Include(x => x.Payments)
                .Where(x => x.AccountName == accountName && x.Customer.Id == customerId && x.Business.Id == payment.BusinessId)
                .ToListAsync(cancellationToken);

            return LedgerPaymentSplit.TryPlan(invoices, payment, out List<CustomerPaymentSplit> splits, out string error)
                ? (default, splits)
                : (this.BadRequest(error), default);
        }
    }
}
