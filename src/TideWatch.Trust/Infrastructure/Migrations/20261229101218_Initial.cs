using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TideWatch.Trust.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Tokens",
                columns: table => new
                {
                    TokenAddress = table.Column<string>(type: "text", nullable: false),
                    Market_TakenAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Market_PoolAddress = table.Column<string>(type: "text", nullable: true),
                    Market_VolumeH1 = table.Column<decimal>(type: "numeric", nullable: true),
                    Market_LiquidityUsd = table.Column<decimal>(type: "numeric", nullable: true),
                    Market_BuysH1 = table.Column<int>(type: "integer", nullable: true),
                    Market_SellsH1 = table.Column<int>(type: "integer", nullable: true),
                    Market_PriceChangeH1 = table.Column<decimal>(type: "numeric", nullable: true),
                    Traders_TradesH1 = table.Column<int>(type: "integer", nullable: true),
                    Traders_UniqueTradersH1 = table.Column<int>(type: "integer", nullable: true),
                    Traders_CheckedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Insiders_LinkedWallets = table.Column<int>(type: "integer", nullable: true),
                    Insiders_TotalHolders = table.Column<int>(type: "integer", nullable: true),
                    Insiders_CheckedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Suspicion = table.Column<string>(type: "text", nullable: false),
                    Flags = table.Column<string>(type: "text", nullable: false),
                    TotalWeight = table.Column<int>(type: "integer", nullable: false),
                    ScoredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    PublishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tokens", x => x.TokenAddress);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Tokens");
        }
    }
}
