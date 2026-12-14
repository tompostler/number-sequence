using System.Globalization;
using TcpWtf.NumberSequence.Contracts.Ledger;

namespace number_sequence.Utilities
{
    /// <summary>
    /// Splits a <see cref="CustomerPayment"/> across invoices, oldest due first.
    /// Preview and apply both go through this, so a preview always shows what applying would do.
    /// </summary>
    public static class LedgerPaymentSplit
    {
        /// <summary>
        /// Plans the split across <paramref name="invoices"/>, which are already narrowed to the customer and business.
        /// Invoices with no balance are skipped, so a paid invoice is never paid toward.
        /// </summary>
        /// <returns>Whether the payment fits; when it doesn't, <paramref name="error"/> says why and nothing is split.</returns>
        public static bool TryPlan(IEnumerable<Invoice> invoices, CustomerPayment payment, out List<CustomerPaymentSplit> splits, out string error)
        {
            splits = [];
            error = default;

            if (payment.Amount <= 0)
            {
                error = "The payment amount must be more than zero.";
                return false;
            }

            List<Invoice> openInvoices = invoices
                .Where(x => x.Balance > 0)
                .OrderBy(x => x.DueDate)
                .ThenBy(x => x.Id)
                .ToList();

            decimal openBalance = openInvoices.Sum(x => x.Balance);
            if (payment.Amount > openBalance)
            {
                error = $"The payment of {FormatAmount(payment.Amount)} is more than the open balance of {FormatAmount(openBalance)} across {openInvoices.Count} invoices.";
                return false;
            }

            List<CustomerPaymentSplit> planned = [];
            decimal remaining = payment.Amount;
            foreach (Invoice invoice in openInvoices)
            {
                if (remaining <= 0)
                {
                    break;
                }

                decimal amount = Math.Min(remaining, invoice.Balance);
                planned.Add(new CustomerPaymentSplit { Invoice = invoice, Amount = amount });
                remaining -= amount;
            }

            for (int i = 0; i < planned.Count; i++)
            {
                planned[i].Details = planned.Count == 1
                    ? payment.Details
                    : $"{payment.Details} (split {i + 1}/{planned.Count}, from {FormatAmount(payment.Amount)})".TrimStart();
                if (planned[i].Details?.Length > MaxDetailsLength)
                {
                    error = $"The details are too long to fit the split note; shorten them by {planned[i].Details.Length - MaxDetailsLength} characters.";
                    return false;
                }
            }

            splits = planned;
            return true;
        }

        /// <summary>
        /// The <c>MaxLength</c> of <see cref="InvoicePayment.Details"/>.
        /// </summary>
        private const int MaxDetailsLength = 128;

        private static string FormatAmount(decimal amount) => "$" + amount.ToString("N2", CultureInfo.InvariantCulture);
    }
}
