using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using number_sequence.DataAccess;
using TcpWtf.NumberSequence.Contracts.Ledger;

namespace number_sequence.Controllers
{
    public sealed partial class LedgerController
    {
        [HttpGet("receivables")]
        public async Task<IActionResult> GetReceivablesAsync(CancellationToken cancellationToken)
        {
            using IServiceScope scope = this.serviceProvider.CreateScope();
            using NsContext nsContext = scope.ServiceProvider.GetRequiredService<NsContext>();

            // Balance is computed from the lines and payments, so every invoice is loaded and summed in memory.
            List<Invoice> invoices = await nsContext.Invoices
                .AsNoTracking()
                .AsSplitQuery()
                .Include(x => x.Business)
                .Include(x => x.Customer)
                .Include(x => x.Lines)
                .Include(x => x.Payments)
                .Where(x => x.AccountName == this.User.Identity.Name)
                .ToListAsync(cancellationToken);

            List<LedgerReceivable> receivables = invoices
                .GroupBy(x => (CustomerId: x.Customer.Id, BusinessId: x.Business.Id))
                .Select(x => new LedgerReceivable
                {
                    Customer = x.First().Customer,
                    Business = x.First().Business,
                    OpenInvoices = x
                        .Where(y => y.Balance > 0)
                        .OrderBy(y => y.DueDate)
                        .ThenBy(y => y.Id)
                        .ToList(),
                    LastPaymentDate = x
                        .SelectMany(y => y.Payments)
                        .Max(y => (DateOnly?)y.PaymentDate),
                })
                .ToList();

            // The include fills in the inverse collections on whichever invoice's customer and business instances were picked, which would put a whole invoice in each row.
            foreach (LedgerReceivable receivable in receivables)
            {
                receivable.Customer.Invoices = default;
                receivable.Business.Invoices = default;
            }

            this.logger.LogInformation($"Summed {invoices.Count} invoices into {receivables.Count} receivables.");
            return this.Ok(receivables);
        }
    }
}
