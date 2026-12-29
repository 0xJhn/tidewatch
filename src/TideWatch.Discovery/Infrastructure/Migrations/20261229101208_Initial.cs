using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TideWatch.Discovery.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Snapshots",
                columns: table => new
                {
                    TokenAddress = table.Column<string>(type: "text", nullable: false),
                    TakenAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    PoolAddress = table.Column<string>(type: "text", nullable: true),
                    PriceUsd = table.Column<decimal>(type: "numeric", nullable: false),
                    LiquidityUsd = table.Column<decimal>(type: "numeric", nullable: true),
                    MarketCapUsd = table.Column<decimal>(type: "numeric", nullable: true),
                    VolumeH1 = table.Column<decimal>(type: "numeric", nullable: false),
                    VolumeH24 = table.Column<decimal>(type: "numeric", nullable: false),
                    BuysH1 = table.Column<int>(type: "integer", nullable: false),
                    SellsH1 = table.Column<int>(type: "integer", nullable: false),
                    PriceChangeH1 = table.Column<decimal>(type: "numeric", nullable: true),
                    PriceChangeH24 = table.Column<decimal>(type: "numeric", nullable: true),
                    PairCreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Snapshots", x => new { x.TokenAddress, x.TakenAt });
                });

            migrationBuilder.CreateTable(
                name: "Tokens",
                columns: table => new
                {
                    Address = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Symbol = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    ImageUrl = table.Column<string>(type: "text", nullable: true),
                    Url = table.Column<string>(type: "text", nullable: false),
                    ThemeHint = table.Column<string>(type: "text", nullable: true),
                    PairCreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    FirstSeenAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastSeenAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    VolumeH24 = table.Column<decimal>(type: "numeric", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tokens", x => x.Address);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Snapshots_TakenAt",
                table: "Snapshots",
                column: "TakenAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Snapshots");

            migrationBuilder.DropTable(
                name: "Tokens");
        }
    }
}
