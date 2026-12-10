using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Options;
using number_sequence.Models;
using number_sequence.Utilities;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace number_sequence.DataAccess
{
    /// <summary>
    /// Delivers a chiro pdf to the clinic's SharePoint through a Logic App in the clinic's tenant.
    /// See docs/chiro-pdf-delivery.md for why it is a Logic App and what the Logic App does with the payload.
    /// </summary>
    public sealed class ChiroSharePoint
    {
        private readonly NsStorage nsStorage;
        private readonly IHttpClientFactory httpClientFactory;
        private readonly Options.Email emailOptions;
        private readonly ILogger<ChiroSharePoint> logger;

        public ChiroSharePoint(
            NsStorage nsStorage,
            IHttpClientFactory httpClientFactory,
            IOptions<Options.Email> emailOptions,
            ILogger<ChiroSharePoint> logger)
        {
            this.nsStorage = nsStorage;
            this.httpClientFactory = httpClientFactory;
            this.emailOptions = emailOptions.Value;
            this.logger = logger;
        }

        /// <summary>
        /// Uploads the document's pdf. The caller marks the document processed, since it owns the context it was read from.
        /// </summary>
        public async Task UploadAsync(EmailDocument emailDocument, CancellationToken cancellationToken)
        {
            // The uri carries the Logic App's signature, so it is never logged.
            if (!Uri.TryCreate(this.emailOptions.ChiroSharePointUri, UriKind.Absolute, out Uri uri))
            {
                throw new InvalidOperationException($"{nameof(Options.Email.ChiroSharePointUri)} is not configured with an absolute uri.");
            }

            string folder = ChiroOrchestrationNaming.Species(emailDocument.Id).Species.ToString().ToLowerInvariant();
            if (!string.IsNullOrEmpty(this.emailOptions.LocalDevToOverride))
            {
                // nslocal is a copy of prod, so local runs must never write into the clinic's real folders.
                folder = $"localdev/{folder}";
            }

            BlobClient pdfBlobClient = this.nsStorage.GetBlobClient(emailDocument);
            BlobDownloadResult pdf = await pdfBlobClient.DownloadContentAsync(cancellationToken);
            Payload payload = new()
            {
                Folder = folder,
                Name = Path.GetFileName(pdfBlobClient.Name),
                ContentBytes = Convert.ToBase64String(pdf.Content),
            };
            this.logger.LogInformation($"Uploading {emailDocument.Id} as {payload.Folder}/{payload.Name} ({pdf.Content.ToMemory().Length} bytes).");

            Stopwatch sw = Stopwatch.StartNew();
            using HttpClient httpClient = this.httpClientFactory.CreateClient();
            using HttpResponseMessage response = await httpClient.PostAsync(
                uri,
                new StringContent(JsonSerializer.Serialize(payload, RelaxedJson.Options), Encoding.UTF8, "application/json"),
                cancellationToken);
            this.logger.LogInformation($"Response after {sw.ElapsedMilliseconds}ms: {response.StatusCode} {await response.Content.ReadAsStringAsync(cancellationToken)}");
            LogicAppResponse.EnsureCompleted(response);
        }

        /// <summary>
        /// The Logic App's trigger schema reads these exact names, so they are pinned rather than left to the serializer's casing.
        /// </summary>
        private sealed class Payload
        {
            [JsonPropertyName("folder")]
            public string Folder { get; set; }

            [JsonPropertyName("name")]
            public string Name { get; set; }

            [JsonPropertyName("contentBytes")]
            public string ContentBytes { get; set; }
        }
    }
}
