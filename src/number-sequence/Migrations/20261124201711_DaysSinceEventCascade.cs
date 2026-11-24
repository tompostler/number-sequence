using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace number_sequence.Migrations
{
    /// <inheritdoc />
    public partial class DaysSinceEventCascade : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DaysSinceEvent_DaysSinces_DaysSinceId",
                table: "DaysSinceEvent");

            // Rows orphaned by the optional key, from events dropped through the full-object PUT. Nothing can reach them,
            // and they would block the column from going non-null. Down can't bring them back.
            migrationBuilder.Sql("DELETE FROM DaysSinceEvent WHERE DaysSinceId IS NULL");

            migrationBuilder.AlterColumn<string>(
                name: "DaysSinceId",
                table: "DaysSinceEvent",
                type: "nvarchar(36)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(36)",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_DaysSinceEvent_DaysSinces_DaysSinceId",
                table: "DaysSinceEvent",
                column: "DaysSinceId",
                principalTable: "DaysSinces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DaysSinceEvent_DaysSinces_DaysSinceId",
                table: "DaysSinceEvent");

            migrationBuilder.AlterColumn<string>(
                name: "DaysSinceId",
                table: "DaysSinceEvent",
                type: "nvarchar(36)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(36)");

            migrationBuilder.AddForeignKey(
                name: "FK_DaysSinceEvent_DaysSinces_DaysSinceId",
                table: "DaysSinceEvent",
                column: "DaysSinceId",
                principalTable: "DaysSinces",
                principalColumn: "Id");
        }
    }
}
