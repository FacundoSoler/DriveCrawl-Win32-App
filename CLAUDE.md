@AGENTS.md

# Claude Code notes

AGENTS.md above is the shared source of truth for every coding agent. Put project facts there.
Use this file only for Claude Code–specific workflow.

- `D:\DEV PROJECTS\CLAUDE.md` (the parent directory) also loads and holds the same coding standards.
  If they ever conflict, this repo's AGENTS.md wins.
- Claude Code reads AGENTS.md only through the `@AGENTS.md` import above. A parent CLAUDE.md exists,
  so Claude Code would otherwise skip AGENTS.md. Keep the import on the first line.
- The shell is Windows. Use PowerShell or Git Bash syntax, and always quote paths that contain
  `DriveCrawl Win32 App`.
- When you verify a change, build with `dotnet build "DriveCrawl Win32 App.slnx"` and run
  `dotnet test --solution "DriveCrawl Win32 App.slnx"`. The task isn't done if the build adds new
  warnings or any test fails.
- Do not launch the app unless asked. On first run it opens a dialog on the user's desktop and writes
  `%LocalAppData%\DriveCrawl\settings.json` into their real profile.
  - Because of that, UI behaviour usually can't be verified here. In every UI report, say which control behaviour you
    verified, which you assumed, and what the maintainer must try in the app (D-019).
- Design workflow (D-019):
  - Before coding, restate the maintainer's spec in one or two lines and build only that. Ask before adding behaviour.
  - Before the PR, re-read the diff once for lines the spec doesn't need: wrapper classes, copied lists, regions, extra UI.
  - When the maintainer doubts a design, *propose* independent read-only reviewers with distinct focuses
    (framework behaviour, minimal code, user scenarios). Run them only after they approve. Report each one, then a combined summary.
- Never start anything that costs the maintainer extra tokens without their approval first: subagents, reviewers,
  extra review passes, long benchmarks. Propose it in one line with why it's worth it, then wait. An explicit request counts as approval.
- Never modify the user's real library (`MediaLibrary.db` in either location) or `settings.json`.
  To inspect the library, copy it to a temp directory first. Never stage or commit any `.db` file.
- Git: work in a worktree, branch off the latest `main`, push, then open the PR with `gh pr create`.
  Never merge. End the report with a table of open PRs and the suggested merge order.
- Branches created in a worktree also appear in the maintainer's local repo and stay there after the worktree
  is removed. The maintainer merges PRs by hand, so before starting each new PR, clean up everything already merged (D-018):
  1. Run `git fetch --prune`.
  2. Delete every merged local branch: an upstream that is `[gone]`, or a leftover `worktree-*` branch with no upstream.
     Confirm each with `git merge-base --is-ancestor <branch> origin/main` first.
  3. Delete any merged remote branch GitHub didn't remove, with `git push origin --delete <branch>`.
  4. Remove finished worktrees under `.claude/worktrees/` that are detached, clean and not locked.
  - Never delete `main`, a `local/*` branch, an unmerged branch, or a branch checked out in any worktree.
  - List what you deleted in the report.
- Hand back **every** branch you finish, pushed or local-only (D-012, D-013), so the maintainer can test it from their
  normal folder:
  1. Commit (and push, unless it's `local/*`), then run `git switch --detach` in the worktree.
     Git checks a branch out in only one folder, so this frees it. Do this before writing the final report.
  2. Tell the maintainer to switch their normal folder to the branch and rebuild. In GitHub Desktop they must select
     the *main* worktree first, then the branch, or the switch lands in your worktree instead.
  - A worktree-isolated session can't run git against the main checkout, and neither can `!` commands the maintainer
    types into it. Never hand them `git -C "<main repo>"` commands from inside a worktree.
  - To update a branch the maintainer has checked out, run `git switch --detach origin/<branch>` in your worktree,
    commit, then `git push origin HEAD:<branch>`. Tell them to Fetch and Pull in GitHub Desktop.
  - Keep git commands simple and separate in a worktree session. Long chains mixing git with other commands are refused
    by the worktree safety check.
- Local-only branches (`local/<name>`, see AGENTS.md):
  - Never call `ExitWorktree` with `remove` on a local-only branch. It deletes the branch, which exists nowhere else.
  - If `.git/hooks/pre-push` is missing, tell the maintainer before committing. A worktree session can't write `.git/hooks`.
- Personal or machine-specific notes go in `CLAUDE.local.md`, which is gitignored. Don't put them here.
