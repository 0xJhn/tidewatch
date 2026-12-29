# 2. Every service keeps its own copy of the events

**Decision.** There is no shared contracts library. Services match events by name and test against the JSON files in `/contracts`.

**Why.** A shared library makes services deploy together, and Microsoft's microservices guidance advises against one.

**Price.** A little repetition. The contract tests catch copies that drift apart.
