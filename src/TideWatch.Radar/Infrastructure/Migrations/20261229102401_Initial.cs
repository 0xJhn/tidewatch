using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TideWatch.Radar.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Moments",
                columns: table => new
                {
                    At = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    KeepUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    TokensTracked = table.Column<int>(type: "integer", nullable: false),
                    RawVolumeH1 = table.Column<double>(type: "double precision", nullable: false),
                    TrustedVolumeH1 = table.Column<double>(type: "double precision", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Moments", x => x.At);
                });

            migrationBuilder.CreateTable(
                name: "Signals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    At = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ThemeSlug = table.Column<string>(type: "text", nullable: false),
                    ThemeName = table.Column<string>(type: "text", nullable: false),
                    Icon = table.Column<string>(type: "text", nullable: true),
                    From = table.Column<string>(type: "text", nullable: false),
                    To = table.Column<string>(type: "text", nullable: false),
                    Reason = table.Column<string>(type: "text", nullable: false),
                    Prices = table.Column<string>(type: "text", nullable: false),
                    LeaderPrices = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Signals", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Tokens",
                columns: table => new
                {
                    Address = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Symbol = table.Column<string>(type: "text", nullable: false),
                    ImageUrl = table.Column<string>(type: "text", nullable: true),
                    Url = table.Column<string>(type: "text", nullable: false),
                    FirstPairCreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ProfileAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    PriceUsd = table.Column<double>(type: "double precision", nullable: false),
                    LiquidityUsd = table.Column<double>(type: "double precision", nullable: true),
                    MarketCapUsd = table.Column<double>(type: "double precision", nullable: true),
                    VolumeH1 = table.Column<double>(type: "double precision", nullable: false),
                    VolumeH24 = table.Column<double>(type: "double precision", nullable: false),
                    PriceChangeH1 = table.Column<double>(type: "double precision", nullable: true),
                    PriceChangeH24 = table.Column<double>(type: "double precision", nullable: true),
                    MarketPairCreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    MarketAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ThemeSlug = table.Column<string>(type: "text", nullable: true),
                    ThemeName = table.Column<string>(type: "text", nullable: true),
                    ThemeIcon = table.Column<string>(type: "text", nullable: true),
                    ThemeAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Suspicion = table.Column<string>(type: "text", nullable: false),
                    TrustedShare = table.Column<double>(type: "double precision", nullable: false),
                    Flags = table.Column<string>(type: "text", nullable: false),
                    TrustAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tokens", x => x.Address);
                });

            migrationBuilder.CreateTable(
                name: "ThemeSnapshots",
                columns: table => new
                {
                    At = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Slug = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Icon = table.Column<string>(type: "text", nullable: true),
                    Stage = table.Column<string>(type: "text", nullable: false),
                    Reason = table.Column<string>(type: "text", nullable: false),
                    SettledStage = table.Column<string>(type: "text", nullable: false),
                    TrackedSince = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    TokenCount = table.Column<int>(type: "integer", nullable: false),
                    NewTokensH24 = table.Column<int>(type: "integer", nullable: false),
                    TokensRising = table.Column<int>(type: "integer", nullable: false),
                    RawVolumeH1 = table.Column<double>(type: "double precision", nullable: false),
                    TrustedVolumeH1 = table.Column<double>(type: "double precision", nullable: false),
                    NormalVolumeH1 = table.Column<double>(type: "double precision", nullable: false),
                    Growth = table.Column<double>(type: "double precision", nullable: true),
                    TopTokenShare = table.Column<double>(type: "double precision", nullable: false),
                    MedianPriceChangeH1 = table.Column<double>(type: "double precision", nullable: false),
                    TopTokens = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThemeSnapshots", x => new { x.At, x.Slug });
                    table.ForeignKey(
                        name: "FK_ThemeSnapshots_Moments_At",
                        column: x => x.At,
                        principalTable: "Moments",
                        principalColumn: "At",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SignalOutcome",
                columns: table => new
                {
                    HorizonHours = table.Column<int>(type: "integer", nullable: false),
                    SignalId = table.Column<Guid>(type: "uuid", nullable: false),
                    DueAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ClosedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    MedianPriceChange = table.Column<double>(type: "double precision", nullable: true),
                    LeaderMedianPriceChange = table.Column<double>(type: "double precision", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SignalOutcome", x => new { x.SignalId, x.HorizonHours });
                    table.ForeignKey(
                        name: "FK_SignalOutcome_Signals_SignalId",
                        column: x => x.SignalId,
                        principalTable: "Signals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Moments_KeepUntil",
                table: "Moments",
                column: "KeepUntil");

            migrationBuilder.CreateIndex(
                name: "IX_SignalOutcome_ClosedAt_DueAt",
                table: "SignalOutcome",
                columns: new[] { "ClosedAt", "DueAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Signals_At",
                table: "Signals",
                column: "At");

            migrationBuilder.CreateIndex(
                name: "IX_ThemeSnapshots_Slug_At",
                table: "ThemeSnapshots",
                columns: new[] { "Slug", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_Tokens_MarketAt",
                table: "Tokens",
                column: "MarketAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SignalOutcome");

            migrationBuilder.DropTable(
                name: "ThemeSnapshots");

            migrationBuilder.DropTable(
                name: "Tokens");

            migrationBuilder.DropTable(
                name: "Signals");

            migrationBuilder.DropTable(
                name: "Moments");
        }
    }
}
