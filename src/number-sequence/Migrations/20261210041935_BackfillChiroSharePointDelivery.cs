using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace number_sequence.Migrations
{
    /// <inheritdoc />
    public partial class BackfillChiroSharePointDelivery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // From the clinic's mailbox becoming a shared mailbox, after which its automation stopped copying the
            // emailed pdfs into SharePoint, until 8.8 was committed, after which pdfs went to SharePoint directly.
            // Undelivered, they drain through RedeliverChiroRegularlyBackgroundService one an hour. Only the email
            // documents are reset: the batch rows have their own ProcessedAt and were sent, so no clinic or CC gets a
            // pdf again.
            migrationBuilder.Sql(@"
                UPDATE dbo.EmailDocuments
                SET ProcessedAt = NULL
                WHERE Kind = 'Chiro'
                    AND CreatedDate >= '2026-10-01T00:00:00-05:00'
                    AND CreatedDate < '2026-12-09T22:05:35-06:00';
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The emailed times are gone, and the rows delivered since are rightly processed.
        }
    }
}
