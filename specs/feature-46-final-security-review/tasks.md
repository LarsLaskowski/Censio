# Tasks: Final security review and Sonar quality gate before 1.0

Plan: [plan.md](plan.md)

| # | Group | Task | Files | Criteria | Depends on | Owner | Done |
| - | ----- | ---- | ----- | -------- | ---------- | ----- | ---- |
| 1 | PM | Review table R1–R13 with R2b and R11b, findings F1–F3 (plan, *Verified facts*); Security confirms it in step 3 | `specs/feature-46-final-security-review/plan.md` | AC1, AC2, AC3, AC10 | — | Lead | [x] |
| 2 | G1 | No new API: no skeleton, no tests first (plan, *Signatures*, *Tests per criterion*) | — | AC7 | 1 | Dev | [ ] |
| 3 | G1 | Split `AccumulateGoodAsync` and `AccumulateFiguresAsync` into private row methods | `src/Censio.Server.Data/HistoryStore.cs` | AC7 | 2 | Dev | [ ] |
| 4 | G1 | Split `OnModelCreating` into four private configure methods; the model stays unchanged | `src/Censio.Server.Data/CensioDbContext.cs` | AC7, AC10 | 2 | Dev | [ ] |
| 5 | G1 | Split `CensioTheme.Create` into palette (and typography) methods | `src/Censio.Server/CensioTheme.cs` | AC7 | 2 | Dev | [ ] |
| 6 | G1 | Move the item handling of `RunSessionAsync` into `PublishRead` | `src/Censio.Companion.Core/PipeConnection.cs` | AC7 | 2 | Dev | [ ] |
| 7 | G1 | Move the icon part of `CreateIconColumn` into `CreateIcon` and the looks of `Draw` into four draw methods, statements unchanged | `src/Censio.Companion/DiagnosticsWindow.xaml.cs`, `src/Censio.Companion/TrayIconImages.cs` | AC7 | 2 | Dev | [ ] |
| 8 | G1 | Coverage pass on the changed lines (tests only for uncovered lines) | `tests/Censio.Server.Data.Tests/`, `tests/Censio.Server.Tests/`, `tests/Censio.Companion.Core.Tests/` | AC7 | 3–7 | Tester | [ ] |
| 9 | G1 | Image check: build, inspect user, layers and `/config`, quote the output | — (no file) | AC4 | 3–7 | Dev | [ ] |
| 10 | G1 | Dependency check at the head: vulnerable packages and base digests, quote the output | — (no file) | AC5 | 3–7 | Dev | [ ] |
| 11 | G1 | `SECURITY.md` *Scope*: items F1, F2 and F3 (F3 verbatim from plan *Security notes*, finding 1) | `SECURITY.md` | AC8, AC9 | 3–7 | Dev | [ ] |
| 12 | G1 | Fix what the *Sonar gate* reports on the draft pull request (step 11); note a Sonar-only rule for `.squad/stack.md` (spec E7) | files the gate names | AC6 | 11 | Dev | [ ] |
