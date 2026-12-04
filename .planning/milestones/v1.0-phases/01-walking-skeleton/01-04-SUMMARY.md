# 01-04 Summary: Domain shapes, persisted BACKLOG, transactions, ChangeHistory

**Status:** Complete. Build 0 warnings / 0 errors. `scripts/verify.ps1`: 73 pass, 2 ignored (A16, carried from 01-03). Smoke `Launch`, `FirstRun`, `SecondRun`: `PASS` on the Debug build.

## What was built
- Core `Domain/`: `Item` (with `ItemStatus`, `Priority`, `Item.Create`), `Tag` (`KeyOf`, `Create`), `Link`, `Reminder`. Plain POCOs with the entity-model field names.
- `StoreMapper`: `Entity<Item>` and `Entity<Tag>` with `Id` and `autoId: false`.
- `ItemRepository` (`Insert`, `Update`, `FindById`, `GetAll`), `TagRepository` (`Insert` sets `NameKey`, `GetAll`, `FindByName`).
- `DataStore.InTransaction` (generic and `Action` overloads): commits or rolls back only when it owns the transaction; a nested call joins the outer one.
- `BacklogRepository.GetOrderedBacklog`: OPEN and SCHEDULED ITEMs in the stored order; ids without such an ITEM are skipped; the rest appended by CreatedDate then Id, in memory only, and nothing is written.
- `BacklogPageViewModel`: `Items`, `IsEmpty` (computed from the resolved list, so an ordering of missing or archived ids shows the empty state), `HasItems`. The constructor signature is unchanged.
- `BacklogPageView`: restyled with tokens and styles. Empty state uses `Icon.EmptyBacklog` and `Style.Text.*`. The list is an `ItemsControl` with automation id `Backlog.Items`.
- `ChangeHistory` and `HistoryStep`: bounded undo/redo stacks (minimum 20, default 50). A throwing delegate leaves both stacks unchanged. Not registered in DI (P-09).
- `StoreFile.StoreOpenResult` now implements `IDisposable`, so the result can be used with `using`.

## Tests
- `StoreRoundTripTests` (5): restart order; ordering with only missing or archived ids shows empty and is not rewritten; appended-by-CreatedDate-then-Id; every Item field round trip; Tag round trip and case-insensitive duplicate rejection.
- `TransactionTests` (4): LiteException midway, with snapshot equal before and after reopen; InvalidOperationException after two writes; nested join; success commits.
- `ArchitectureTests` (3): only `StoreFile` constructs a `LiteDatabase`; repositories take it by constructor; view models have no `IServiceProvider`.
- `ChangeHistoryTests` (8): one per behavior line.
- `BacklogPageViewModelTests` (2): empty state, and a single item hides the empty state.

## Assumptions
- **A8 (nullable DateOnly mapping): held.** `Deadline` and `ArchivedDate` come back null when unset and equal when set; `Reminder` comes back null when unset.
- **A11 (`Guid.CreateVersion7`): held.** Used by `Item.Create` and `Tag.Create`; no fallback needed.
- **A12 (fluent `Entity<T>().Id(x => x.Id, autoId: false)`): held.** Compiles and the round-trip tests pass.

## Stored field names
The names are the C# property names (`Title`, `Description`, `Contents`, `Tags`, `Priority`, `Status`, `CreatedDate`, `LastModifiedDate`, `ArchivedDate`, `Deadline`, `Reminder`, `Links`; `Reminder` has `Date` and `IntervalDays`; `Link` has `Caption` and `Target`; `Tag` has `Name`, `NameKey`, `Color`). The ids are stored under `_id`, per LiteDB convention. I did not dump a stored document to confirm this, so treat `_id` as expected, not observed.

## Deviations
- The Task 2 and Task 3 tests were written in the same pass as the implementation, not RED first. Each behavior in the plan has a named test.
- `TransactionTests` compare JSON text of every document (`StoreHelpers.Snapshot`) before and after, and again after reopen.
- MSTest in this repo is 4.x: `Assert.ThrowsException` was renamed `Assert.ThrowsExactly`. Used accordingly.

## Not in this plan
- Cards, Description, TAG display and the Status background on the BACKLOG are BKLG-01 (Phase 2).
- The UI for undo/redo (Phase 2).
