using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace number_sequence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveOrphanLedgerEmailDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Ledger email documents that never sent and never will, each since regenerated and sent under a later row.
            // 0007-01 and 0008-01 are from the few minutes on 2026-03-14 when the statement activity wrote the bare friendly
            // id instead of the instance id (fixed in e1150b7), so EmailPdfActivity never found them. Without invoice or
            // statement in the id, AddEmailDocumentKind classified them as Chiro, which put them in front of the redeliver
            // service (which throws on an id with no template segment) and the stuck-work alert.
            // 0085-35_invoice is from 2026-08-20, and why it stalled is past the log retention.
            // Their pdf blobs are left in storage.
            migrationBuilder.Sql(@"
                DELETE FROM dbo.EmailDocuments
                WHERE ProcessedAt IS NULL
                    AND Id IN ('0007-01', '0008-01', '0085-35_invoice');
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The rows were orphans, and their contents are gone.
        }
    }
}
