using TcpWtf.NumberSequence.Contracts.Ledger;

namespace TcpWtf.NumberSequence.Client
{
    public sealed partial class LedgerOperations
    {
        /// <summary>
        /// Create a new statement.
        /// </summary>
        public async Task<Statement> CreateStatementAsync(Statement statement, CancellationToken cancellationToken = default)
        {
            HttpResponseMessage response = await this.nsTcpWtfClient.SendRequestAsync(
                () => new HttpRequestMessage(
                    HttpMethod.Post,
                    "ledger/statements")
                {
                    Content = statement.ToJsonContent()
                },
                cancellationToken);
            return await response.Content.ReadJsonAsAsync<Statement>(cancellationToken);
        }

        /// <summary>
        /// Get an existing statement.
        /// </summary>
        public async Task<Statement> GetStatementAsync(long id, CancellationToken cancellationToken = default)
        {
            HttpResponseMessage response = await this.nsTcpWtfClient.SendRequestAsync(
                () => new HttpRequestMessage(
                    HttpMethod.Get,
                    $"ledger/statements/{id}"),
                cancellationToken);
            return await response.Content.ReadJsonAsAsync<Statement>(cancellationToken);
        }

        /// <summary>
        /// Get a page of existing statements, newest first.
        /// </summary>
        public async Task<List<Statement>> GetStatementsAsync(int skip, int take, CancellationToken cancellationToken = default)
        {
            HttpResponseMessage response = await this.nsTcpWtfClient.SendRequestAsync(
                () => new HttpRequestMessage(
                    HttpMethod.Get,
                    $"ledger/statements?skip={skip}&take={take}"),
                cancellationToken);
            return await response.Content.ReadJsonAsAsync<List<Statement>>(cancellationToken);
        }

        /// <summary>
        /// Get one customer's statements, newest first.
        /// </summary>
        public async Task<List<Statement>> GetCustomerStatementsAsync(long customerId, int skip = 0, int take = 10, CancellationToken cancellationToken = default)
        {
            HttpResponseMessage response = await this.nsTcpWtfClient.SendRequestAsync(
                () => new HttpRequestMessage(
                    HttpMethod.Get,
                    $"ledger/statements?customerId={customerId}&skip={skip}&take={take}"),
                cancellationToken);
            return await response.Content.ReadJsonAsAsync<List<Statement>>(cancellationToken);
        }

        /// <summary>
        /// Update an existing statement for processing.
        /// </summary>
        public async Task<Statement> UpdateStatementForProcessAsync(long id, CancellationToken cancellationToken = default)
        {
            HttpResponseMessage response = await this.nsTcpWtfClient.SendRequestAsync(
                () => new HttpRequestMessage(
                    HttpMethod.Put,
                    $"ledger/statements/{id}/process"),
                cancellationToken);
            return await response.Content.ReadJsonAsAsync<Statement>(cancellationToken);
        }
    }
}
