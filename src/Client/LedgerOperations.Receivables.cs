using TcpWtf.NumberSequence.Contracts.Ledger;

namespace TcpWtf.NumberSequence.Client
{
    public sealed partial class LedgerOperations
    {
        /// <summary>
        /// Get what each customer owes each business, for every pair that has an invoice.
        /// </summary>
        public async Task<List<LedgerReceivable>> GetReceivablesAsync(CancellationToken cancellationToken = default)
        {
            HttpResponseMessage response = await this.nsTcpWtfClient.SendRequestAsync(
                () => new HttpRequestMessage(
                    HttpMethod.Get,
                    "ledger/receivables"),
                cancellationToken);
            return await response.Content.ReadJsonAsAsync<List<LedgerReceivable>>(cancellationToken);
        }
    }
}
