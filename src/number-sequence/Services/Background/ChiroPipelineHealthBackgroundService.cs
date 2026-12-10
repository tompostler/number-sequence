using Cronos;
using Microsoft.ApplicationInsights;
using Microsoft.EntityFrameworkCore;
using number_sequence.DataAccess;
using number_sequence.Models;
using number_sequence.Utilities;

namespace number_sequence.Services.Background
{
    /// <summary>
    /// The reprocess, redelivery and batch services all retry, but none of them says when retrying isn't working.
    /// Once a day, this posts to pobot if any chiro work is stuck past the point its retries should have handled it, and stays quiet otherwise.
    /// See docs/chiro-pipeline-alerts.md.
    /// </summary>
    public sealed class ChiroPipelineHealthBackgroundService : SqlSynchronizedBackgroundService
    {
        private readonly Pobot pobot;

        public ChiroPipelineHealthBackgroundService(
            Pobot pobot,
            IServiceProvider serviceProvider,
            Sentinals sentinals,
            ILogger<ChiroPipelineHealthBackgroundService> logger,
            TelemetryClient telemetryClient)
            : base(serviceProvider, sentinals, logger, telemetryClient)
        {
            this.pobot = pobot;
        }

        protected override List<CronExpression> Crons =>
        [
            // Every day at 8 AM
            CronExpression.Parse("0 8 * * *"),
        ];

        protected override async Task ExecuteOnceAsync(CancellationToken cancellationToken)
        {
            using IServiceScope scope = this.serviceProvider.CreateScope();
            using NsContext nsContext = scope.ServiceProvider.GetRequiredService<NsContext>();

            DateTimeOffset now = DateTimeOffset.UtcNow;
            List<string> problems = [];

            // Anything that isn't improving on its own makes the whole post red; a backlog that is draining alone leaves it orange.
            bool stuck = false;

            // Reprocessing picks up a record an hour after it was recorded and retries hourly, so three hours is a couple of failed attempts.
            IQueryable<ChiroRecord> records = nsContext.ChiroRecords
                .Where(x => x.ProcessedAt == null && x.RecordedAt < now.AddHours(-3));
            int recordCount = await records.CountAsync(cancellationToken);
            if (recordCount > 0)
            {
                DateTimeOffset oldest = await records.MinAsync(x => x.RecordedAt, cancellationToken);
                problems.Add($"{recordCount} chiro records without a pdf, oldest recorded {Central(oldest)}.");
                stuck = true;
            }

            // Redelivery takes one document an hour, so a day is long enough to mean a document keeps failing or a backlog is draining.
            IQueryable<EmailDocument> documents = nsContext.EmailDocuments
                .Where(x => x.Kind == EmailDocumentKind.Chiro && x.ProcessedAt == null && x.CreatedDate < now.AddDays(-1));
            int documentCount = await documents.CountAsync(cancellationToken);
            if (documentCount > 0)
            {
                DateTimeOffset oldest = await documents.MinAsync(x => x.CreatedDate, cancellationToken);

                // A document delivered more than an hour after it was created can only have come from redelivery, since the orchestration's own retries are done in about 20 minutes.
                // Any in the last day means the backlog is draining rather than stuck.
                int redeliveredCount = await nsContext.EmailDocuments
                    .Where(x =>
                        x.Kind == EmailDocumentKind.Chiro
                        && x.ProcessedAt >= now.AddDays(-1)
                        && x.ProcessedAt > x.CreatedDate.AddHours(1))
                    .CountAsync(cancellationToken);
                problems.Add($"{documentCount} chiro pdfs not delivered to SharePoint, oldest created {Central(oldest)}; {redeliveredCount} redelivered in the last day.");
                stuck |= redeliveredCount == 0;
            }

            // A batch row created before the last scheduled send should have gone out in it. The hour is for the send itself to finish.
            DateTimeOffset? lastSend = ChiroBatchSendBackgroundService.Schedule
                .GetOccurrences(now.AddDays(-32), now.AddHours(-1), CentralUSTimeZone)
                .Select(x => (DateTimeOffset?)x)
                .LastOrDefault();
            if (lastSend.HasValue)
            {
                IQueryable<ChiroEmailBatch> batches = nsContext.ChiroEmailBatches
                    .Where(x => x.ProcessedAt == null && x.CreatedDate < lastSend.Value);
                int batchCount = await batches.CountAsync(cancellationToken);
                if (batchCount > 0)
                {
                    DateTimeOffset oldest = await batches.MinAsync(x => x.CreatedDate, cancellationToken);
                    problems.Add($"{batchCount} chiro batch rows missed the {Central(lastSend.Value)} send, oldest created {Central(oldest)}.");
                    stuck = true;
                }
            }

            if (problems.Count == 0)
            {
                this.logger.LogInformation("Nothing in the chiro pipeline is stuck.");
                return;
            }

            problems.Add("https://ns.tcp.wtf/ui/pdf-status");
            // Neither title may read like a failure ("failed", "unsuccessful"), so po's own title matching can't override the color's meaning.
            await this.pobot.PostAsync(
                stuck ? "Chiro pipeline has stuck work" : "Chiro pipeline is catching up",
                string.Join('\n', problems),
                stuck ? Pobot.Red : Pobot.Orange,
                cancellationToken);
        }

        private static string Central(DateTimeOffset value) => $"{TimeZoneInfo.ConvertTime(value, CentralUSTimeZone):yyyy-MM-dd HH:mm} Central";
    }
}
