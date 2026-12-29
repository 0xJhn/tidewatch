---
applyTo: "**/*.cs"
---
- File-scoped namespaces, primary constructors, records for data, `sealed` by default.
- `Domain` has no EF, HTTP or Wolverine references. Controllers never use a DbContext.
- Use `TimeProvider`, pass `CancellationToken`, and return problem details for errors.
- Package versions go in `Directory.Packages.props` only.
