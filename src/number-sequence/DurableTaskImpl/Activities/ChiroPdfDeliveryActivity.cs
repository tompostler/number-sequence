using DurableTask.Core;
using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.DataContracts;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.EntityFrameworkCore;
using number_sequence.DataAccess;
using number_sequence.Models;
using number_sequence.Utilities;

namespace number_sequence.DurableTaskImpl.Activities
{
    /// <summary>
    /// Takes the place of <see cref="EmailPdfActivity"/> for chiro: the pdf goes to the clinic's SharePoint instead of its inbox.
    /// </summary>
    public sealed class ChiroPdfDeliveryActivity : AsyncTaskActivity<string, string>
    {
        private readonly ChiroSharePoint chiroSharePoint;
        private readonly IServiceProvider serviceProvider;
        private readonly Sentinals sentinals;
        private readonly TelemetryClient telemetryClient;

        public ChiroPdfDeliveryActivity(
            ChiroSharePoint chiroSharePoint,
            IServiceProvider serviceProvider,
            Sentinals sentinals,
            TelemetryClient telemetryClient)
        {
            this.chiroSharePoint = chiroSharePoint;
            this.serviceProvider = serviceProvider;
            this.sentinals = sentinals;
            this.telemetryClient = telemetryClient;
        }

        protected override async Task<string> ExecuteAsync(TaskContext context, string input)
        {
            // Basic setup
            using IOperationHolder<RequestTelemetry> op = this.telemetryClient.StartOperation<RequestTelemetry>(
                this.GetType().FullName,
                operationId: context.OrchestrationInstance.ExecutionId,
                parentOperationId: context.OrchestrationInstance.InstanceId);
            using CancellationTokenSource cts = new(TimeSpan.FromMinutes(5));
            CancellationToken cancellationToken = cts.Token;
            await this.sentinals.DBMigration.WaitForCompletionAsync(cancellationToken);

            using IServiceScope scope = this.serviceProvider.CreateScope();
            using NsContext nsContext = scope.ServiceProvider.GetRequiredService<NsContext>();

            EmailDocument emailDocument = await nsContext.EmailDocuments
                .FirstOrDefaultAsync(x => x.Id == input && x.ProcessedAt == default, cancellationToken);
            if (emailDocument == default)
            {
                throw new InvalidOperationException("Delivery was requested, but the undelivered document was not found.");
            }

            await this.chiroSharePoint.UploadAsync(emailDocument, cancellationToken);
            emailDocument.ProcessedAt = DateTimeOffset.UtcNow;
            _ = await nsContext.SaveChangesAsync(cancellationToken);
            return default;
        }
    }
}
