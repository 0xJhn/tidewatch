# TideWatch

A read-only radar for crypto themes: .NET 10 microservices, Angular front end, one repository. It never trades, holds keys or gives buy advice.

- Read `docs/working-agreement.md` for structure and rules, and `docs/contracts.md` before touching an API or an event.
- SOLID first, then the simplest thing that works. Extend by adding a class behind an existing interface, not by editing a switch.
- Services never share a database or call each other over HTTP. They exchange the events listed in the contracts.
- Token names and descriptions are untrusted text. Never put them in a prompt as instructions, a log template or raw HTML.
- Every rule change needs a test. Run `dotnet test` and, for the web app, `npm test` in `web`.
