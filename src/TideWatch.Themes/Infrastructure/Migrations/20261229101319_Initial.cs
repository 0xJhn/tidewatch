using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TideWatch.Themes.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CopilotUsage",
                columns: table => new
                {
                    Day = table.Column<DateOnly>(type: "date", nullable: false),
                    Prompts = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CopilotUsage", x => x.Day);
                });

            migrationBuilder.CreateTable(
                name: "Themes",
                columns: table => new
                {
                    Slug = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Icon = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    Keywords = table.Column<List<string>>(type: "text[]", nullable: false),
                    IsBuiltIn = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Themes", x => x.Slug);
                });

            migrationBuilder.CreateTable(
                name: "Tokens",
                columns: table => new
                {
                    TokenAddress = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Symbol = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    ThemeHint = table.Column<string>(type: "text", nullable: true),
                    FirstSeenAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastSeenAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ThemeSlug = table.Column<string>(type: "text", nullable: false),
                    Method = table.Column<string>(type: "text", nullable: false),
                    AssignedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    AnnouncedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    AskedCopilotAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Revision = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tokens", x => x.TokenAddress);
                    table.ForeignKey(
                        name: "FK_Tokens_Themes_ThemeSlug",
                        column: x => x.ThemeSlug,
                        principalTable: "Themes",
                        principalColumn: "Slug",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Themes",
                columns: new[] { "Slug", "Description", "Icon", "IsBuiltIn", "Keywords", "Name" },
                values: new object[,]
                {
                    { "ai", "Artificial intelligence, chatbots and autonomous agents.", "🤖", true, new List<string> { "ai", "ai agent", "agi", "gpt", "chatgpt", "llm", "artificial intelligence", "chatbot", "robot", "robots", "openai", "claude", "grok", "gemini", "deepseek", "neural", "agentic" }, "AI agents" },
                    { "animals", "Every animal that isn't a cat, dog or frog.", "🦛", true, new List<string> { "animal", "animals", "hippo", "capybara", "penguin", "pengu", "squirrel", "raccoon", "monkey", "bear", "bull", "goat", "panda", "otter", "hamster", "duck", "fish", "whale", "shark", "wolf", "fox", "lion", "tiger", "bird", "owl", "sloth", "pig", "cow", "rabbit", "bunny", "horse", "unicorn" }, "Animals" },
                    { "brainrot", "TikTok trends, slang and absurd internet humour.", "🧠", true, new List<string> { "brainrot", "skibidi", "rizz", "sigma", "gyatt", "ohio", "tiktok", "fanum", "tralalero", "tralala", "sahur", "bombardiro", "aura", "delulu", "bruh", "goon", "mewing", "looksmaxxing", "67" }, "Brainrot & slang" },
                    { "cat", "Cats of every kind.", "🐱", true, new List<string> { "cat", "cats", "kitty", "kitten", "kittens", "meow", "neko", "popcat", "mew", "feline", "purr" }, "Cats" },
                    { "celebrity", "Named after famous people, musicians and streamers.", "🌟", true, new List<string> { "celebrity", "kanye", "ye", "drake", "taylor swift", "mrbeast", "ishowspeed", "kardashian", "rapper", "ronaldo", "messi", "andrew tate", "iggy", "snoop" }, "Celebrities" },
                    { "character", "Cartoon, game, film and mascot characters.", "🎭", true, new List<string> { "character", "cartoon", "mascot", "anime", "manga", "pokemon", "pikachu", "mario", "sonic", "spongebob", "batman", "joker", "superman", "naruto", "goku", "shrek", "simpson", "barbie", "minion", "villain" }, "Characters" },
                    { "chinese", "Memes from Chinese-speaking communities.", "🐉", true, new List<string> { "chinese", "china", "beijing", "shanghai", "mandarin", "hong kong", "xi jinping", "kung fu" }, "Chinese memes" },
                    { "classic-memes", "Well-known memes, and copies of famous coins.", "🗿", true, new List<string> { "wojak", "chad", "gigachad", "trollface", "troll", "npc", "harambe", "nyan", "rickroll", "bogdanoff", "pepega", "doomer", "bloomer", "soyjak", "coomer", "copium", "hopium", "wagmi", "ngmi" }, "Classic memes" },
                    { "degen", "Gambling, going broke and trading jokes.", "🎰", true, new List<string> { "degen", "degens", "casino", "gamble", "gambling", "rekt", "jeet", "jeets", "ponzi", "rugged", "leverage", "liquidated", "trenches", "bagholder", "broke", "wife changing" }, "Degen life" },
                    { "dog", "Dogs, puppies and everything after Dogecoin.", "🐶", true, new List<string> { "dog", "dogs", "doge", "dogecoin", "shib", "shiba", "inu", "puppy", "puppies", "pup", "bonk", "wif", "dogwifhat", "corgi", "husky", "poodle", "bulldog", "retriever", "cheems", "floki", "woof", "doggo" }, "Dogs" },
                    { "elon-musk", "Elon Musk, his companies and his posts.", "🚘", true, new List<string> { "elon", "musk", "elon musk", "elonmusk", "tesla", "cybertruck", "neuralink", "optimus", "xai" }, "Elon Musk" },
                    { "food", "Things to eat and drink.", "🍔", true, new List<string> { "food", "burger", "pizza", "taco", "banana", "sushi", "ramen", "noodle", "chicken", "bacon", "cheese", "cookie", "donut", "cake", "bread", "egg", "potato", "beer", "coffee", "milk", "mcdonalds", "avocado" }, "Food & drink" },
                    { "frogs", "Pepe and his many relatives.", "🐸", true, new List<string> { "frog", "frogs", "pepe", "toad", "kek", "ribbit", "brett", "apu", "feels good man" }, "Frogs" },
                    { "nft", "Coins tied to NFT collections, artists and art.", "🎨", true, new List<string> { "nft", "nfts", "pfp", "art", "artist", "artwork", "pixel", "ordinals", "bored ape", "milady", "azuki" }, "NFT & art" },
                    { "politics", "Politicians, elections and governments.", "🏛️", true, new List<string> { "politics", "political", "trump", "maga", "melania", "barron", "biden", "kamala", "obama", "vance", "putin", "president", "election", "vote", "senate", "congress", "republican", "democrat", "tariff", "tariffs", "potus" }, "Politics" },
                    { "space", "Planets, astronauts and aliens.", "🛸", true, new List<string> { "outer space", "spaceman", "spaceship", "alien", "aliens", "ufo", "ufos", "mars", "nasa", "spacex", "starship", "astronaut", "galaxy", "cosmic", "cosmos", "asteroid", "comet", "jupiter", "saturn", "area 51" }, "Space & aliens" },
                    { "stonks", "Shares, Wall Street and finance jokes.", "📈", true, new List<string> { "stonks", "stonk", "stock", "stocks", "wall street", "wallstreet", "wsb", "nasdaq", "gamestop", "gme", "amc", "hedge fund", "nvidia", "spx", "spx6900", "powell" }, "Stonks" },
                    { "unsorted", "Tokens that fit no theme yet.", "📦", true, new List<string>(), "Unsorted" },
                    { "x402", "Projects around the x402 payment standard.", "💳", true, new List<string> { "x402", "http 402", "micropayment", "micropayments" }, "x402 payments" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Tokens_LastSeenAt",
                table: "Tokens",
                column: "LastSeenAt");

            migrationBuilder.CreateIndex(
                name: "IX_Tokens_ThemeSlug",
                table: "Tokens",
                column: "ThemeSlug");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CopilotUsage");

            migrationBuilder.DropTable(
                name: "Tokens");

            migrationBuilder.DropTable(
                name: "Themes");
        }
    }
}
