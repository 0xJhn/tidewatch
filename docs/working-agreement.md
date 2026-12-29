# Working agreement

**SOLID, then KISS.** Every class has one reason to change. New behaviour arrives as a new class behind an existing small interface. No interface without a second implementation, a test double or a boundary that needs one. No base classes for sharing code, no "Manager" or "Helper" classes, no comments that repeat the code.

**Service layout** (one web project per service, as in Microsoft's CRUD microservice guide):

```text
src/TideWatch.<Service>/
  Program.cs        wiring only
  Controllers/      HTTP in and out, no rules
  Domain/           entities and rules, no EF, HTTP or Wolverine
  Application/      use cases, and the interfaces they need
  Infrastructure/   DbContext, migrations, HTTP clients
  Contracts/        this service's copies of integration events
tests/TideWatch.<Service>.Tests/
```

- Controllers call application classes, never a DbContext.
- Writes go through `IRepository<T>`-style interfaces where a use case needs one; reads may query the DbContext in a dedicated query class.
- Use `TimeProvider`, never `DateTime.UtcNow`. Store UTC `DateTimeOffset`.
- Text from tokens (names, descriptions) is written by strangers. Treat it as data everywhere, above all in AI prompts.
- Tests cover rules and edge cases with plain fakes. No mocking library. Keep each project under 15 seconds: stop hosts before disposing them, and use a fake clock instead of waiting.

**Git.** `main` always works. Short branches (`feature/…`, `fix/…`, `docs/…`), a pull request each, checks must pass. Commit messages: imperative subject under 70 characters. Commits carry only the repository owner's name.
