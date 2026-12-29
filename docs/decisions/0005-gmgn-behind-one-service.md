# 5. GMGN behind one read-only service

**Decision.** All GMGN data comes in through the Flow service, which calls GMGN's read-only API itself. We don't install GMGN's own skills or command-line tools. DEX Screener and GeckoTerminal stay for the radar's volume history.

**Why.** One place holds the key and counts the request budget. GMGN's installer also brings tools that can trade, which TideWatch must never do. Our own code lets us combine sources, keep history and grade alerts, which a chat skill can't.

**Cost.** We have to follow GMGN's changes ourselves. Routes that need a signing key, such as trades of wallets you follow on GMGN, are left out.
