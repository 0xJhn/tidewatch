using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TideWatch.Themes.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class DefiTheme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Themes",
                keyColumn: "Slug",
                keyValue: "space",
                column: "Keywords",
                value: new List<string> { "outer space", "spaceman", "spaceship", "alien", "aliens", "ufo", "ufos", "mars", "nasa", "spacex", "starship", "astronaut", "galaxy", "cosmic", "cosmos", "asteroid", "comet", "saturn", "area 51" });

            migrationBuilder.InsertData(
                table: "Themes",
                columns: new[] { "Slug", "Description", "Icon", "IsBuiltIn", "Keywords", "Name" },
                values: new object[] { "defi", "Exchanges, lending, perps, prediction markets and other finance apps.", "🏦", true, new List<string> { "defi", "perps", "perpetuals", "decentralized exchange", "decentralized finance", "prediction market", "prediction markets", "liquid staking", "lending protocol", "trading platform", "trading terminal", "trading app", "jupiter", "raydium", "orca", "meteora", "kamino", "hyperliquid", "debridge", "kalshi", "polymarket" }, "DeFi & trading apps" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Themes",
                keyColumn: "Slug",
                keyValue: "defi");

            migrationBuilder.UpdateData(
                table: "Themes",
                keyColumn: "Slug",
                keyValue: "space",
                column: "Keywords",
                value: new List<string> { "outer space", "spaceman", "spaceship", "alien", "aliens", "ufo", "ufos", "mars", "nasa", "spacex", "starship", "astronaut", "galaxy", "cosmic", "cosmos", "asteroid", "comet", "jupiter", "saturn", "area 51" });
        }
    }
}
