namespace TcpWtf.NumberSequence.Contracts.Ledger
{
    /// <summary>
    /// What one customer owes one business, for every customer and business pair that has an invoice.
    /// It is per business because a <see cref="CustomerPayment"/> is applied per business.
    /// </summary>
    public sealed class LedgerReceivable
    {
        /// <summary>
        /// See <see cref="Ledger.Customer"/>.
        /// </summary>
        public Customer Customer { get; set; }

        /// <summary>
        /// See <see cref="Ledger.Business"/>.
        /// </summary>
        public Business Business { get; set; }

        /// <summary>
        /// The invoices with a balance, oldest due first.
        /// </summary>
        public List<Invoice> OpenInvoices { get; set; }

        /// <summary>
        /// The date of the most recent payment on any of the pair's invoices, open or paid.
        /// </summary>
        public DateOnly? LastPaymentDate { get; set; }

        /// <summary>
        /// The total balance of <see cref="OpenInvoices"/>.
        /// </summary>
        public decimal OpenBalance => this.OpenInvoices?.Sum(x => x.Balance) ?? 0;

        /// <summary>
        /// The due date of the oldest open invoice.
        /// </summary>
        public DateOnly? OldestDueDate => this.OpenInvoices?.Min(x => (DateOnly?)x.DueDate);

        /// <summary>
        /// The balance of the open invoices due before <paramref name="today"/>.
        /// Today is the caller's, not the server's, because the server's clock is UTC.
        /// </summary>
        public decimal OverdueBalance(DateOnly today) => this.OpenInvoices?.Where(x => x.DueDate < today).Sum(x => x.Balance) ?? 0;
    }
}
