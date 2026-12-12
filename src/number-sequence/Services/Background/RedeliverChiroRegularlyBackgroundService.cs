using Microsoft.ApplicationInsights;
using Microsoft.EntityFrameworkCore;
using number_sequence.DataAccess;
using number_sequence.Models;
using number_sequence.Utilities;

namespace number_sequence.Services.Background
{
    /// <summary>
    /// Delivery is the second activity of the chiro orchestration, so once the pdf is generated, <see cref="ReprocessChiroRegularlyBackgroundService"/> never looks at the record again.
    /// A delivery that fails every attempt in the orchestration's retry window would otherwise sit undelivered forever.
    /// This delivers one such document each hour, so a backlog drains gradually instead of all at once.
    /// The one is picked at random rather than oldest first, so a document that fails every time costs an occasional hour instead of blocking everything behind it.
    /// </summary>
    public sealed class RedeliverChiroRegularlyBackgroundService : SqlSynchronizedBackgroundService
    {
        private readonly ChiroSharePoint chiroSharePoint;

        public RedeliverChiroRegularlyBackgroundService(
            ChiroSharePoint chiroSharePoint,
            IServiceProvider serviceProvider,
            Sentinals sentinals,
            ILogger<RedeliverChiroRegularlyBackgroundService> logger,
            TelemetryClient telemetryClient)
            : base(serviceProvider, sentinals, logger, telemetryClient)
        {
            this.chiroSharePoint = chiroSharePoint;
        }

        // Temporarily every 2 minutes to drain the October backfill; revert to an hour once it is caught up.
        protected override TimeSpan? Interval => TimeSpan.FromMinutes(2);

        protected override async Task ExecuteOnceAsync(CancellationToken cancellationToken)
        {
            using IServiceScope scope = this.serviceProvider.CreateScope();
            using NsContext nsContext = scope.ServiceProvider.GetRequiredService<NsContext>();

            // Long enough that the original orchestration's own retries (~20 minutes, see DefaultExponentialRetryOptions) have definitely finished one way or the other.
            DateTimeOffset oneHourAgo = DateTimeOffset.UtcNow.AddHours(-1);

            IQueryable<EmailDocument> undelivered = nsContext.EmailDocuments
                .Where(x =>
                    x.Kind == EmailDocumentKind.Chiro
                    && x.ProcessedAt == null
                    && x.CreatedDate < oneHourAgo);
            int undeliveredCount = await undelivered.CountAsync(cancellationToken);
            EmailDocument emailDocument = await undelivered
                .OrderBy(x => Guid.NewGuid())
                .FirstOrDefaultAsync(cancellationToken);
            if (emailDocument == default)
            {
                this.logger.LogInformation("No chiro documents to redeliver.");
                return;
            }

            this.logger.LogInformation($"Redelivering {emailDocument.Id}, one of {undeliveredCount} undelivered chiro documents.");
            await this.chiroSharePoint.UploadAsync(emailDocument, cancellationToken);
            emailDocument.ProcessedAt = DateTimeOffset.UtcNow;
            _ = await nsContext.SaveChangesAsync(cancellationToken);
        }
    }
}
