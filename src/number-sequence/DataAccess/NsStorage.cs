using Azure.Storage.Blobs;
using Microsoft.Extensions.Options;
using number_sequence.Models;
using number_sequence.Services.Libraries;

namespace number_sequence.DataAccess
{
    public sealed class NsStorage
    {
        /// <summary>
        /// Constants
        /// </summary>
        public static class C
        {
            /// <summary>
            /// Container names
            /// </summary>
            public static class CN
            {
                public const string Library = "library";
                public const string Pdf = "pdf";
            }

            /// <summary>
            /// Pdf template names
            /// </summary>
            public static class PT
            {
                public const string ChiroCanine = "chiro-canine";
                public const string ChiroEquine = "chiro-equine";
                public const string ChiroFeline = "chiro-feline";
            }
        }

        private readonly BlobServiceClient blobServiceClient;

        public NsStorage(
            IOptions<Options.Storage> options)
        {
            this.blobServiceClient = new BlobServiceClient(options.Value.ConnectionString);
        }

        public BlobClient GetBlobClient(EmailDocument record)
        {
            BlobContainerClient blobContainerClient = this.blobServiceClient.GetBlobContainerClient(C.CN.Pdf);
            return blobContainerClient.GetBlobClient($"{PdfYear(record.CreatedDate)}/{EnsureEndsWithPdf(record.AttachmentName ?? record.Id)}");
        }

        public BlobClient GetBlobClient(ChiroEmailBatch record)
        {
            BlobContainerClient blobContainerClient = this.blobServiceClient.GetBlobContainerClient(C.CN.Pdf);
            return blobContainerClient.GetBlobClient($"{PdfYear(record.CreatedDate)}/{EnsureEndsWithPdf(record.AttachmentName)}");
        }

        /// <summary>
        /// Every later read finds the pdf by the stored <c>CreatedDate</c>'s year, so the upload has to use that same value.
        /// An unset one used to fall back to now, and the db default set at save could land in the next year, leaving the pdf in a folder nothing looks in.
        /// </summary>
        private static int PdfYear(DateTimeOffset createdDate)
            => createdDate == default
                ? throw new InvalidOperationException("CreatedDate must be set before the pdf's blob path is built, because the stored value decides the year folder.")
                : createdDate.Year;

        public async Task<BlobClient> GetLibraryCoverBlobClientAsync(long itemId, bool thumbnail, CancellationToken cancellationToken)
        {
            BlobContainerClient blobContainerClient = this.blobServiceClient.GetBlobContainerClient(C.CN.Library);
            return blobContainerClient.GetBlobClient($"covers/{(thumbnail ? "thumbnails/" : string.Empty)}{itemId}{LibraryCovers.FileExtension}");
        }

        private static string EnsureEndsWithPdf(string input) => input.EndsWith(".pdf") ? input : input + ".pdf";
    }
}
