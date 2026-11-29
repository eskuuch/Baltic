using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BalticShore.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddReportClientSyncId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "client_sync_id",
                table: "pollution_reports",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_pollution_reports_client_sync_id",
                table: "pollution_reports",
                column: "client_sync_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_pollution_reports_client_sync_id",
                table: "pollution_reports");

            migrationBuilder.DropColumn(
                name: "client_sync_id",
                table: "pollution_reports");
        }
    }
}
