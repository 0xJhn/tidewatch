# 3. CQRS only in Radar

**Decision.** Radar separates writing (events in, snapshots out) from reading (rankings, rewind, report card). The other services stay simple.

**Why.** Only Radar has reads that look nothing like its writes. Elsewhere the split would add classes without solving a problem.
