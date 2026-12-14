using System.ComponentModel.DataAnnotations;

namespace TcpWtf.NumberSequence.Contracts.Ledger
{
    /// <summary>
    /// One payment from a customer to a business, split across that customer's open invoices with that business, oldest due first.
    /// Each invoice it touches gets its own <see cref="InvoicePayment"/>.
    /// </summary>
    public sealed class CustomerPayment
    {
        /// <summary>
        /// The business being paid. Only invoices from this business are paid toward.
        /// </summary>
        [Required]
        public long BusinessId { get; set; }

        /// <summary>
        /// The amount of the payment. May not be more than the customer's open balance with the business.
        /// </summary>
        [Required]
        public decimal Amount { get; set; }

        /// <summary>
        /// The date the payment was received.
        /// </summary>
        [Required]
        public DateOnly PaymentDate { get; set; }

        /// <summary>
        /// Additional payment information, if desired (e.g. payment method, reference number).
        /// When the payment is split, each invoice's payment has a note like "(split 1/3, from $100.00)" added, which has to fit in <see cref="InvoicePayment.Details"/> too.
        /// </summary>
        [MaxLength(128)]
        public string Details { get; set; }
    }
}
