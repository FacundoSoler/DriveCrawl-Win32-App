# Decisions

A log of the important choices made for DriveCrawl, and why they were made.

**How to maintain it:**
- Add each new decision at the bottom with the next number.
- Keep each entry short: the decision, the reason, and the alternatives that were considered.
- If a decision came from a write-up, add a **Reference:** line linking to it: an artifact, a design page, or a PR. Mark private links as "(private)".
- Never rewrite or delete an old entry. When a decision changes, add a new entry that says `Supersedes D-NNN`, and change the old entry's status to `Superseded by D-NNN`.

---

## D-001 · Shared agent instructions live in AGENTS.md
**Date:** 2026-11-25 · **Status:** Accepted
**Decision:** AGENTS.md is the single source of truth for every coding agent. CLAUDE.md starts with `@AGENTS.md` and holds only Claude Code–specific notes.
**Why:**
- One file serves Claude, Copilot, Codex and others.
- The import is required: the parent `D:\DEV PROJECTS\CLAUDE.md` would otherwise stop Claude Code from loading AGENTS.md.

## D-002 · Unit tests use xUnit v3
**Date:** 2026-11-25 · **Status:** Accepted
**Decision:** The test stack is:
- xUnit v3 on Microsoft.Testing.Platform
- Xunit.StaFact for WPF tests
- Shouldly for assertions
- NSubstitute for mocks

**Why:** xUnit is the most widely used .NET test framework, and StaFact handles the WPF STA-thread requirement.
**Alternatives:** MSTest 4, NUnit 4, TUnit.

## D-003 · Only minimal changes to production code for testability
**Date:** 2026-11-25 · **Status:** Accepted
**Decision:** Production code gets only small, behaviour-preserving changes to make it testable:
- `InternalsVisibleTo` for the test project
- injected connection strings
- `IUserDialogs` instead of direct MessageBox calls
- extracted pure logic

There are no broad interface layers or rewrites.
**Why:** this gets coverage with a reviewable diff. Larger refactors happen deliberately, one feature at a time.

## D-004 · Tests pin current behaviour, even where it looks like a bug
**Date:** 2026-11-25 · **Status:** Accepted
**Decision:** Tests assert what the code does today. Suspected bugs are tagged `Behaviour=SuspectedBug` and fixed later in their own changes, with the test updated in the same commit.
**Why:** the suite stays green, and every behaviour change becomes an explicit, reviewable decision.

## D-005 · Database schema is versioned SQL scripts, not EF Core
**Date:** 2026-11-25 · **Status:** Accepted
**Decision:**
- The schema ships as embedded `Data/Migrations/NNNN_*.sql` scripts.
- The scripts are applied at startup and tracked with `PRAGMA user_version`.
- They contain schema only, never seed or personal data.

**Why:**
- The app is small and already uses Dapper on Microsoft.Data.Sqlite.
- Plain SQL adds no heavy dependency.
- An existing database is adopted cleanly, without a migrations-history table.

**Alternatives:** EF Core migrations. Reconsider if the Files and Tags tables grow into a real media index.

## D-006 · The user chooses where the library database lives
**Date:** 2026-11-25 · **Status:** Accepted
**Decision:**
- On first run the user chooses where the library is kept. The default is `<exe folder>\Database\`; the alternative is `%LocalAppData%\DriveCrawl\`.
- The choice is stored in `%LocalAppData%\DriveCrawl\settings.json`.
- The location can be changed later from the status-bar Library button.

**Why:**
- A hidden AppData folder is obscure for users.
- The exe folder is visible and portable, but read-only under Program Files. Offering both keeps the location transparent and still works when installed.

## D-007 · Search Locations are managed in a dedicated dialog
**Date:** 2026-11-25 · **Status:** Accepted
**Decision:** Build Option 1 now, a dedicated "Search Locations" dialog for adding, editing and removing locations. Move to Option 3, a Settings drawer, when more settings arrive.
**Why:**
- The dialog is the lowest-risk, quickest build, at about 1.5–2.5 days.
- It follows the existing Library-location dialog pattern.
- Batched Save/Cancel makes mistakes reversible.
- A drawer is the better long-term home once there are several settings, and the dialog's contents can move into it.

**Alternatives:** inline editing in the Drive Paths popup (fiddly WPF popup behaviour, cramped, easy to mis-click); Settings drawer now (more work before it's needed).
**Reference:** [options page](https://claude.ai/artifact/NP578UccjN1E23LmBLypPA) (private).

## D-008 · Git workflow: feature branches, maintainer merges
**Date:** 2026-11-25 · **Status:** Superseded by D-010
**Decision:** Agents work on `feature/<name>` branches and push them. The maintainer opens and merges PRs manually. PR descriptions are a few bullets of core changes; the detail lives in the commits.
**Why:** the maintainer keeps control of what reaches `main`.

## D-009 · Search Locations dialog safeguards
**Date:** 2026-11-25 · **Status:** Accepted
**Decision:** The Search Locations dialog (D-007) ships with three extras:
- It blocks folders that overlap an existing location (one inside another).
- The Drive Paths popup gets a "Manage locations…" link.
- The dialog opens automatically when there are no locations yet.

**Why:**
- Overlapping locations make each file look like its own duplicate, so "Delete selected" could permanently remove the only copy.
- The link and the automatic first-run opening make the feature easy to find, and give new users a guided first step.

## D-010 · Agents open PRs; merged branches delete themselves
**Date:** 2026-11-25 · **Status:** Accepted · Supersedes D-008
**Decision:**
- Agents branch from the latest `main`, push, and open the PR themselves (`gh pr create`) with a short description.
- The maintainer reviews and merges; agents never merge.
- GitHub's "Automatically delete head branches" is on, and `fetch.prune` is on locally, so merged branches disappear.

**Why:** with several branches active it was hard to see what needed attention. Now the Pull requests tab is the single to-do list, and merged work cleans itself up.

## D-011 · Agents clean up their own merged local branches
**Date:** 2026-11-25 · **Status:** Accepted
**Decision:**
- At the start of each task, the agent deletes the local branches it created once they're merged.
- A branch counts as merged when its GitHub branch is gone and `origin/main` contains it.
- The agent never deletes the maintainer's current branch or branches it didn't create.

**Why:** GitHub's auto-delete (D-010) only removes the remote branch. Git never deletes local branches, and branches from agent worktrees pile up in the maintainer's repo.

## D-012 · Local-only features live on `local/*` branches
**Date:** 2026-11-26 · **Status:** Accepted · Exception to D-010
**Decision:**
- A feature the maintainer wants only on their own machine goes on a `local/<name>` branch. It has no upstream, is never pushed and gets no PR.
- An unversioned `.git/hooks/pre-push` hook refuses any push of a `local/*` branch.
- Agents build these branches in a worktree, then detach the worktree from the branch before finishing. The maintainer can then switch their normal folder to the branch and test it right away.

**Why:**
- `branch.<name>.pushRemote = no_push` only stops a plain `git push`. Tools that name the remote, such as GitHub Desktop's "Publish branch", get past it. The hook blocks every path.
- Git checks a branch out in only one folder. An agent that left the branch checked out in its worktree blocked the maintainer from testing it, and its locked session couldn't fix that from the main folder.

## D-013 · Agents free every finished branch, not only `local/*`
**Date:** 2026-11-29 · **Status:** Accepted · Extends D-012
**Decision:**
- Before reporting, an agent detaches its worktree (`git switch --detach`) from every branch it hands back, including pushed `feature/`, `fix/` and `docs/` branches.

**Why:** D-012 only covered `local/*`. An agent left `feature/date-modified-column` checked out in its worktree, so the maintainer's switch silently failed and the app ran the old code.

## D-014 · Minimal changes; the maintainer decides on architecture
**Date:** 2026-12-01 · **Status:** Accepted
**Decision:**
- Code follows SOLID, DRY and general Clean Code practice.
- "No code is the best code": first look for a solution without code, then make the smallest change that works.
- No over-engineering and no code for future problems, except architectural choices already known to pay off in the medium to long term.
- Agents always consult the maintainer before an architectural change or a new pattern.
- Every bug fix ships with tests covering the bug and its edge cases, in the same commit.

**Why:** a compact, simple codebase is easier to maintain. Architecture shapes everything after it, so it stays the maintainer's call. The rules came from comparing this repo with the maintainer's epec-consumos-hub CLAUDE.md. Only the stack-independent rules were adopted. That repo's Conventional Commits and "errors always propagate" rules were not adopted.

## D-015 · Design patterns: use them, propose new ones, the maintainer decides
**Date:** 2026-12-05 · **Status:** Accepted · Extends D-014
**Decision:**
- Code and reviews apply DRY, SOLID and design patterns where they fit, following the patterns already in the code.
- An agent proposes a design pattern the code doesn't use yet, or an architectural change, only when it solves a real problem in the code at hand. When it does, the agent mentions it even if it's outside the task.
- It is not a checklist step for every session, commit or review.
- The agent never implements it without the maintainer's answer.

**Why:** D-014 said to ask before a new pattern but not when to raise one, so an agent could stay quiet about a real opportunity. Proposing on every task would be noise, so proposals are limited to real needs. The maintainer keeps the decision.

## D-016 · The library defaults to the user profile, with a backup before every migration
**Date:** 2026-12-05 · **Status:** Accepted · Supersedes D-006's default
**Decision:**
- The first-run default is `%LocalAppData%\DriveCrawl\MediaLibrary.db`. `<exe folder>\Database\` stays available as the portable option.
- If the saved location can't be written to, the app explains why and asks again instead of quitting.
- Before migrating an existing library, the app copies it to `MediaLibrary.v{oldVersion}.bak` beside it.
- Library management lives in a Library panel in the Search Locations dialog: which option is in use, the full path, Open folder and Change location. The status-bar Library button is removed; the status bar shows status only (maintainer's call).
- The README explains where the library lives.

**Why:**
- With the exe-folder default, a developer's library lived in `bin\<config>`. Deleting `bin`, switching Debug/Release or using another clone silently started an empty library.
- D-006 avoided the profile because a hidden AppData folder is obscure. The path in the dialog, the open-folder button and the README now make it visible.
- A failed or lossy migration could not be undone, and older builds refuse an upgraded file.

## D-017 · Cache video metadata in the library; the live walk stays the source of truth
**Date:** 2026-12-06 · **Status:** Accepted
**Decision:**
- Only video metadata is cached: `Files` (watched folder, path relative to its root, size, Date Modified) plus `VideoMetadata` (duration, width, height). Bitrate is not stored; it is derived from size and duration.
- A cached row is valid while size and Date Modified both match exactly. Anything else is read again with TagLib and the row is updated.
- Only videos that go through metadata hydration (Videos filter) get rows. Results always come from the live walk, never from the DB.
- No pruning of rows for deleted files yet: a leftover row is harmless because the walk decides what exists. Pruning needs a rule for full, unfiltered walks.
- If the cache fails, hydration falls back to TagLib for every video.
- Caching every file is deferred until a feature reads those rows (for example tags). A background refresh may come later.

**Why:** TagLib costs about 6.8 ms per video, so a Videos search over 1,000 videos spent about 6.8 s on metadata; the walk itself takes about 60 ms. Keying by relative path keeps rows valid when a drive letter changes. Results from the DB could be stale, and in duplicate mode a stale row could auto-select the only real copy for a permanent delete.

**Alternatives considered:** using a folder's Date Modified as a skip signal was rejected. In-place edits don't change it, subfolder changes don't propagate to parents, and the walk is already cheap. On FAT drives a DST change can force a one-time re-read; no tolerance logic was added for that.
Once size and Date Modified come from the directory listing (PR #15), NTFS updates them lazily for files still open for writing, so a video being written can show its previous cached duration until the writer closes it. Accepted: it never affects which results appear.

## D-018 · Clean up merged branches before every new PR
**Date:** 2026-12-06 · **Status:** Accepted
**Decision:** Before starting each new PR, the agent deletes every local and remote branch already merged into `main`, plus leftover agent worktrees, not only the branches it created itself. `main`, `local/*`, unmerged branches and branches checked out in a worktree are never deleted.

**Why:** The maintainer merges PRs by hand, and merged branches, `worktree-*` branches and detached worktrees kept piling up in the local repo and GitHub Desktop.

## D-019 · Shift selection in the results grid, and how we keep features small
**Date:** 2026-12-06 · **Status:** Accepted (PR #18)
**Decision:**
- Pressing Shift checks the Select box of the highlighted row; that row is the start of the run.
- While Shift is held, ↑/↓ lets the grid move its highlight as usual. Moving away from the start row checks the row landed on; moving back toward it unchecks the row left, so reversing clears the far edge first.
- The status bar shows "N items selected (size)", refreshed with the Delete/Move buttons whenever the checked rows or the result list change.
- Only the decision logic sits in a small testable class (`ShiftArrowRowSelection`, plain values in, no controls). The window just wires `PreviewKeyDown` and `SelectionChanged`.

**How we got there:** PR #18 went through four versions. Each time the maintainer steered it back to the spec.
1. An Explorer-style anchored range plus Shift+click range selection: about 110 lines and 17 tests. Shift+click was never asked for.
2. A toggle of the landed row, where the code moved the highlight, scroll and focus itself: about 65 lines. Three reviewers found it still over-engineered: a class wrapping `index ± 1`, a copy of every row per key press, wrapper methods.
3. Let the grid move the highlight and only toggle the landed row: under 40 lines. Testing in the app showed a bug: reversing direction left the edge row checked, because only the landed row was ever changed.
4. The start-row rule above, which fixes the reversal.
Names were corrected twice along the way (`MakeCurrentRow`, `CheckFromClickedBox`, `ForgetRange`), which led to the naming rules in AGENTS.md.

**What the agent didn't know, and claimed anyway:**
- In `SelectionMode=Single`, the WPF DataGrid treats Shift+↑/↓ like plain ↑/↓: it moves the highlight, scrolls and moves keyboard focus itself. Version 2 intercepted those keys and then re-implemented all of that.
- When asked, the agent said the highlight "has to" be moved in code. That was only true because its own handler swallowed the key. It stated this as fact without checking.
- The agent can't run the app, so it can't watch control behaviour. It should have flagged that as unverified rather than designing around an assumption. The maintainer's in-app test later confirmed the native movement works.

**Why it matters for future work:** the rules "build only the spec", "check what the control already does first", "no wrappers for a few lines" and "say what's verified vs assumed" are now in AGENTS.md and CLAUDE.md.
