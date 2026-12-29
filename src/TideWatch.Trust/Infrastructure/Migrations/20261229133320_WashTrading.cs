using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TideWatch.Trust.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class WashTrading : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "Wash_CheckedAt",
                table: "Tokens",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Wash_IsWashTraded",
                table: "Tokens",
                type: "boolean",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Wash_CheckedAt",
                table: "Tokens");

            migrationBuilder.DropColumn(
                name: "Wash_IsWashTraded",
                table: "Tokens");
        }
    }
}
