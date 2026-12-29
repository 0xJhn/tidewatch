using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TideWatch.Flow.Infrastructure.Storage.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Alerts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    At = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CoinAddress = table.Column<string>(type: "text", nullable: false),
                    Symbol = table.Column<string>(type: "text", nullable: false),
                    LogoUrl = table.Column<string>(type: "text", nullable: true),
                    State = table.Column<string>(type: "text", nullable: false),
                    Reason = table.Column<string>(type: "text", nullable: false),
                    PriceUsd = table.Column<decimal>(type: "numeric", nullable: false),
                    MarketCapUsd = table.Column<decimal>(type: "numeric", nullable: true),
                    ControlAddress = table.Column<string>(type: "text", nullable: true),
                    Outcomes = table.Column<string>(type: "text", nullable: false),
                    NextGradeAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Alerts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Themes",
                columns: table => new
                {
                    CoinAddress = table.Column<string>(type: "text", nullable: false),
                    Slug = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Icon = table.Column<string>(type: "text", nullable: true),
                    AssignedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Themes", x => x.CoinAddress);
                });

            migrationBuilder.CreateTable(
                name: "Traders",
                columns: table => new
                {
                    Wallet = table.Column<string>(type: "text", nullable: false),
                    Kind = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: true),
                    XHandle = table.Column<string>(type: "text", nullable: true),
                    AvatarUrl = table.Column<string>(type: "text", nullable: true),
                    LastTradeAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Stats_ProfitUsd = table.Column<decimal>(type: "numeric", nullable: true),
                    Stats_ProfitShare = table.Column<decimal>(type: "numeric", nullable: true),
                    Stats_WinRate = table.Column<decimal>(type: "numeric", nullable: true),
                    Stats_Coins = table.Column<int>(type: "integer", nullable: true),
                    Stats_BigWins = table.Column<int>(type: "integer", nullable: true),
                    Stats_BigLosses = table.Column<int>(type: "integer", nullable: true),
                    Stats_Buys = table.Column<int>(type: "integer", nullable: true),
                    Stats_Sells = table.Column<int>(type: "integer", nullable: true),
                    Stats_HoldSeconds = table.Column<int>(type: "integer", nullable: true),
                    Stats_CheckedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    AskedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Traders", x => x.Wallet);
                });

            migrationBuilder.CreateTable(
                name: "Trades",
                columns: table => new
                {
                    Id = table.Column<string>(type: "text", nullable: false),
                    At = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Wallet = table.Column<string>(type: "text", nullable: false),
                    Kind = table.Column<string>(type: "text", nullable: false),
                    Side = table.Column<string>(type: "text", nullable: false),
                    CoinAddress = table.Column<string>(type: "text", nullable: false),
                    Symbol = table.Column<string>(type: "text", nullable: false),
                    LogoUrl = table.Column<string>(type: "text", nullable: true),
                    AmountUsd = table.Column<decimal>(type: "numeric", nullable: false),
                    PriceUsd = table.Column<decimal>(type: "numeric", nullable: false),
                    MarketCapUsd = table.Column<decimal>(type: "numeric", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Trades", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Alerts_At",
                table: "Alerts",
                column: "At");

            migrationBuilder.CreateIndex(
                name: "IX_Alerts_NextGradeAt",
                table: "Alerts",
                column: "NextGradeAt");

            migrationBuilder.CreateIndex(
                name: "IX_Traders_LastTradeAt",
                table: "Traders",
                column: "LastTradeAt");

            migrationBuilder.CreateIndex(
                name: "IX_Trades_At",
                table: "Trades",
                column: "At");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Alerts");

            migrationBuilder.DropTable(
                name: "Themes");

            migrationBuilder.DropTable(
                name: "Traders");

            migrationBuilder.DropTable(
                name: "Trades");
        }
    }
}
