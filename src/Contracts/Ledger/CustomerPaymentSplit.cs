namespace TcpWtf.NumberSequence.Contracts.Ledger
{
    /// <summary>
    /// The part of a <see cref="CustomerPayment"/> that goes to one invoice.
    /// </summary>
    public sealed class CustomerPaymentSplit
    {
        /// <summary>
        /// The invoice paid toward.
        /// In a preview, it is as it stands before the payment; once applied, it includes the payment.
        /// </summary>
        public Invoice Invoice { get; set; }

        /// <summary>
        /// The amount applied to <see cref="Invoice"/>.
        /// </summary>
        public decimal Amount { get; set; }

        /// <summary>
        /// The details of the invoice's payment, including the split note when the payment is split.
        /// </summary>
        public string Details { get; set; }
    }
}
