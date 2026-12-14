using TcpWtf.NumberSequence.Client;
using Unlimitedinf.Utilities;
using Unlimitedinf.Utilities.Extensions;

namespace TcpWtf.NumberSequence.Tool.Commands
{
    internal static partial class LedgerCommand
    {
        private static async Task HandleCustomerApplyPaymentAsync(long customerId, bool raw, Stamp stamp, Verbosity verbosity)
        {
            NsTcpWtfClient client = new(new Logger<NsTcpWtfClient>(verbosity), TokenProvider.GetAsync, stamp);

            List<Contracts.Ledger.Business> businesses = await client.Ledger.GetBusinessesAsync();
            Console.WriteLine("Invoice businesses:");
            Output.WriteTable(
                businesses,
                nameof(Contracts.Ledger.Business.Id),
                nameof(Contracts.Ledger.Business.Name));
            long businessId = Input.GetLong("Business.Id", canDefault: false);

            Contracts.Ledger.CustomerPayment payment = new()
            {
                BusinessId = businessId,
                Amount = Input.GetDecimal(nameof(Contracts.Ledger.CustomerPayment.Amount)),
                PaymentDate = Input.GetDateOnly(nameof(Contracts.Ledger.CustomerPayment.PaymentDate)),
                Details = Input.GetString(nameof(Contracts.Ledger.CustomerPayment.Details)),
            };

            List<Contracts.Ledger.CustomerPaymentSplit> splits = await client.Ledger.PreviewCustomerPaymentAsync(customerId, payment);
            Console.WriteLine("Payment split, oldest due first:");
            PrintPaymentSplits(splits);
            if (!Input.GetBool($"Apply this payment across {splits.Count} invoices"))
            {
                return;
            }

            splits = await client.Ledger.ApplyCustomerPaymentAsync(customerId, payment);
            if (raw)
            {
                Console.WriteLine(splits.ToJsonString(indented: true));
            }
            else
            {
                PrintInvoices(splits.Select(x => x.Invoice).ToArray());
            }
        }

        private static void PrintPaymentSplits(List<Contracts.Ledger.CustomerPaymentSplit> splits)
        {
            Output.WriteTable(
                splits.Select(x => new
                {
                    x.Invoice.Id,
                    x.Invoice.Title,
                    x.Invoice.DueDate,
                    x.Invoice.Balance,
                    x.Amount,
                    x.Details,
                }),
                nameof(Contracts.Ledger.Invoice.Id),
                nameof(Contracts.Ledger.Invoice.Title),
                nameof(Contracts.Ledger.Invoice.DueDate),
                nameof(Contracts.Ledger.Invoice.Balance),
                nameof(Contracts.Ledger.CustomerPaymentSplit.Amount),
                nameof(Contracts.Ledger.CustomerPaymentSplit.Details));
        }
    }
}
