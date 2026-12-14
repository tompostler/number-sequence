using FluentAssertions;
using number_sequence.Utilities;
using TcpWtf.NumberSequence.Contracts.Ledger;

namespace number_sequence.UnitTests.UtilityTests
{
    [TestClass]
    public sealed class LedgerPaymentSplitTests
    {
        private static Invoice NewInvoice(long id, string dueDate, decimal total, decimal paid = 0) => new()
        {
            Id = id,
            DueDate = DateOnly.Parse(dueDate),
            Lines = [new InvoiceLine { Quantity = 1, Price = total }],
            Payments = paid == 0 ? [] : [new InvoicePayment { Amount = paid }],
        };

        private static CustomerPayment NewPayment(decimal amount, string details = "check 1234") => new()
        {
            Amount = amount,
            PaymentDate = new DateOnly(2026, 12, 14),
            Details = details,
        };

        [TestMethod]
        public void PaysOldestDueFirstAndSkipsPaidInvoices()
        {
            // Arrange
            Invoice newest = NewInvoice(1, "2026-12-01", 100);
            Invoice paid = NewInvoice(2, "2026-09-01", 100, paid: 100);
            Invoice oldest = NewInvoice(3, "2026-10-01", 100, paid: 40);
            Invoice middle = NewInvoice(4, "2026-11-01", 100);

            // Act
            bool planned = LedgerPaymentSplit.TryPlan([newest, paid, oldest, middle], NewPayment(110), out List<CustomerPaymentSplit> splits, out string error);

            // Assert
            _ = planned.Should().BeTrue(error);
            _ = splits.Select(x => (x.Invoice.Id, x.Amount)).Should().Equal((3L, 60m), (4L, 50m));
            _ = splits.Select(x => x.Details).Should().Equal("check 1234 (split 1/2, from $110.00)", "check 1234 (split 2/2, from $110.00)");
        }

        [TestMethod]
        public void OnePaidInvoiceGetsTheDetailsAsGiven()
        {
            // Act
            bool planned = LedgerPaymentSplit.TryPlan([NewInvoice(1, "2026-10-01", 100), NewInvoice(2, "2026-11-01", 100)], NewPayment(100), out List<CustomerPaymentSplit> splits, out string error);

            // Assert
            _ = planned.Should().BeTrue(error);
            _ = splits.Should().ContainSingle().Which.Details.Should().Be("check 1234");
        }

        [TestMethod]
        public void PaymentOfTheWholeOpenBalanceIsAccepted()
        {
            // Act
            bool planned = LedgerPaymentSplit.TryPlan([NewInvoice(1, "2026-10-01", 100), NewInvoice(2, "2026-11-01", 100, paid: 25)], NewPayment(175), out List<CustomerPaymentSplit> splits, out string error);

            // Assert
            _ = planned.Should().BeTrue(error);
            _ = splits.Sum(x => x.Amount).Should().Be(175);
        }

        [TestMethod]
        public void OverpaymentIsRejected()
        {
            // Act
            bool planned = LedgerPaymentSplit.TryPlan([NewInvoice(1, "2026-10-01", 100)], NewPayment(100.01m), out List<CustomerPaymentSplit> splits, out string error);

            // Assert
            _ = planned.Should().BeFalse();
            _ = splits.Should().BeEmpty();
            _ = error.Should().Contain("$100.00");
        }

        [TestMethod]
        public void DetailsWithNoRoomForTheSplitNoteAreRejected()
        {
            // Act
            bool planned = LedgerPaymentSplit.TryPlan([NewInvoice(1, "2026-10-01", 100), NewInvoice(2, "2026-11-01", 100)], NewPayment(150, new string('x', 120)), out List<CustomerPaymentSplit> splits, out _);

            // Assert
            _ = planned.Should().BeFalse();
            _ = splits.Should().BeEmpty();
        }
    }
}
