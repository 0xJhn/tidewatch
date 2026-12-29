namespace TideWatch.Themes.Domain;

/// <summary>
/// The themes a new database starts with. After that they are ordinary rows the owner can edit.
/// Words that are common in any coin's description, such as "moon" or "space", make poor keywords.
/// </summary>
public static class BuiltInThemes
{
    public static IReadOnlyList<Theme> All { get; } =
    [
        Create("ai", "AI agents", "🤖", "Artificial intelligence, chatbots and autonomous agents.",
            "ai", "ai agent", "agi", "gpt", "chatgpt", "llm", "artificial intelligence", "chatbot", "robot", "robots",
            "openai", "claude", "grok", "gemini", "deepseek", "neural", "agentic"),
        Create("animals", "Animals", "🦛", "Every animal that isn't a cat, dog or frog.",
            "animal", "animals", "hippo", "capybara", "penguin", "pengu", "squirrel", "raccoon", "monkey",
            "bear", "bull", "goat", "panda", "otter", "hamster", "duck", "fish", "whale", "shark", "wolf", "fox",
            "lion", "tiger", "bird", "owl", "sloth", "pig", "cow", "rabbit", "bunny", "horse", "unicorn"),
        Create("brainrot", "Brainrot & slang", "🧠", "TikTok trends, slang and absurd internet humour.",
            "brainrot", "skibidi", "rizz", "sigma", "gyatt", "ohio", "tiktok", "fanum", "tralalero", "tralala",
            "sahur", "bombardiro", "aura", "delulu", "bruh", "goon", "mewing", "looksmaxxing", "67"),
        Create("cat", "Cats", "🐱", "Cats of every kind.",
            "cat", "cats", "kitty", "kitten", "kittens", "meow", "neko", "popcat", "mew", "feline", "purr"),
        Create("celebrity", "Celebrities", "🌟", "Named after famous people, musicians and streamers.",
            "celebrity", "kanye", "ye", "drake", "taylor swift", "mrbeast", "ishowspeed", "kardashian", "rapper",
            "ronaldo", "messi", "andrew tate", "iggy", "snoop"),
        Create("character", "Characters", "🎭", "Cartoon, game, film and mascot characters.",
            "character", "cartoon", "mascot", "anime", "manga", "pokemon", "pikachu", "mario", "sonic", "spongebob",
            "batman", "joker", "superman", "naruto", "goku", "shrek", "simpson", "barbie", "minion", "villain"),
        Create("chinese", "Chinese memes", "🐉", "Memes from Chinese-speaking communities.",
            "chinese", "china", "beijing", "shanghai", "mandarin", "hong kong", "xi jinping", "kung fu"),
        Create("classic-memes", "Classic memes", "🗿", "Well-known memes, and copies of famous coins.",
            "wojak", "chad", "gigachad", "trollface", "troll", "npc", "harambe", "nyan", "rickroll", "bogdanoff",
            "pepega", "doomer", "bloomer", "soyjak", "coomer", "copium", "hopium", "wagmi", "ngmi"),
        // Not "dex": too many coins mention DEX Screener. "Jupiter" is Solana's biggest exchange before it is a planet.
        Create("defi", "DeFi & trading apps", "🏦", "Exchanges, lending, perps, prediction markets and other finance apps.",
            "defi", "perps", "perpetuals", "decentralized exchange", "decentralized finance", "prediction market",
            "prediction markets", "liquid staking", "lending protocol", "trading platform", "trading terminal",
            "trading app", "jupiter", "raydium", "orca", "meteora", "kamino", "hyperliquid", "debridge", "kalshi",
            "polymarket"),
        Create("degen", "Degen life", "🎰", "Gambling, going broke and trading jokes.",
            "degen", "degens", "casino", "gamble", "gambling", "rekt", "jeet", "jeets", "ponzi", "rugged",
            "leverage", "liquidated", "trenches", "bagholder", "broke", "wife changing"),
        Create("dog", "Dogs", "🐶", "Dogs, puppies and everything after Dogecoin.",
            "dog", "dogs", "doge", "dogecoin", "shib", "shiba", "inu", "puppy", "puppies", "pup", "bonk", "wif",
            "dogwifhat", "corgi", "husky", "poodle", "bulldog", "retriever", "cheems", "floki", "woof", "doggo"),
        Create("elon-musk", "Elon Musk", "🚘", "Elon Musk, his companies and his posts.",
            "elon", "musk", "elon musk", "elonmusk", "tesla", "cybertruck", "neuralink", "optimus", "xai"),
        Create("food", "Food & drink", "🍔", "Things to eat and drink.",
            "food", "burger", "pizza", "taco", "banana", "sushi", "ramen", "noodle", "chicken", "bacon", "cheese",
            "cookie", "donut", "cake", "bread", "egg", "potato", "beer", "coffee", "milk", "mcdonalds", "avocado"),
        Create("frogs", "Frogs", "🐸", "Pepe and his many relatives.",
            "frog", "frogs", "pepe", "toad", "kek", "ribbit", "brett", "apu", "feels good man"),
        Create("nft", "NFT & art", "🎨", "Coins tied to NFT collections, artists and art.",
            "nft", "nfts", "pfp", "art", "artist", "artwork", "pixel", "ordinals", "bored ape", "milady", "azuki"),
        Create("politics", "Politics", "🏛️", "Politicians, elections and governments.",
            "politics", "political", "trump", "maga", "melania", "barron", "biden", "kamala", "obama", "vance", "putin",
            "president", "election", "vote", "senate", "congress", "republican", "democrat", "tariff", "tariffs", "potus"),
        Create("space", "Space & aliens", "🛸", "Planets, astronauts and aliens.",
            "outer space", "spaceman", "spaceship", "alien", "aliens", "ufo", "ufos", "mars", "nasa", "spacex", "starship", "astronaut", "galaxy",
            "cosmic", "cosmos", "asteroid", "comet", "saturn", "area 51"),
        Create("stonks", "Stonks", "📈", "Shares, Wall Street and finance jokes.",
            "stonks", "stonk", "stock", "stocks", "wall street", "wallstreet", "wsb", "nasdaq", "gamestop", "gme",
            "amc", "hedge fund", "nvidia", "spx", "spx6900", "powell"),
        Create("x402", "x402 payments", "💳", "Projects around the x402 payment standard.",
            "x402", "http 402", "micropayment", "micropayments"),
        Create(Theme.UnsortedSlug, "Unsorted", "📦", "Tokens that fit no theme yet."),
    ];

    private static Theme Create(string slug, string name, string icon, string description, params string[] keywords) =>
        new(slug, new ThemeDetails(name, icon, description, keywords), isBuiltIn: true);
}
