# Coding Standards & Project Rules

## Project Philosophy
- **SOLID and DRY:** Strict adherence to SOLID and DRY, along with general Clean Code practice.
- **Simplicity:** Prefer clear, readable code over clever one-liners.
- **Extraction:** If a method does more than one thing or is too long, extract it.
- **Minimal change ("no code is the best code"):** First check whether the problem can be solved without code. If not, write the smallest change that solves it.
- **No over-engineering:** Don't code for problems we don't have yet, unless it's an architectural choice we already know will pay off in the medium to long term.
- **Scope and the framework first:** Build exactly the behaviour the maintainer described; anything extra needs their OK first. Before writing code that selects, moves, focuses or scrolls, check what the WPF control already does and hook its event instead of re-implementing it. If you aren't sure of a control's default behaviour, say so; never present a guess as fact. No new class, wrapper method or `#region` for a few lines, unless it's the smallest way to make the logic testable.
- **Design patterns:** Use well-known design patterns (Strategy, Factory, Command, Repository, ...) where they remove duplication or make a SOLID violation go away. Follow the patterns the code already uses.
- **Propose, then ask:** Propose a new design pattern or an architectural change (DI, MVVM, interfaces, a new library) only when it solves a real problem in the code you're working on or reviewing. When it does, don't leave it out, even if it's outside the task. Never implement it on your own: explain the problem it solves, its cost and your recommendation. The maintainer decides.

## C# / WPF Conventions
- **File Structure:** 
  - Fields / Properties at the top.
  - Constructors next.
  - Publics first. Follow Step-down Rule: order methods by appearance in their callers.
  - Private Methods (Logic) in the middle.
  - Event Handlers (Click, etc.) ALWAYS at the bottom of the file.
- **Naming:** Methods must be self-explanatory. If a name needs a comment to be understood, the name is wrong.
  - Name a method by **what it achieves**, ideally in terms of known UI or framework behaviour, not by when it runs or how: `ApplyMultipleRowsSelection`, not `UpdateSelectBoxesAfterShiftArrowMove`. Use a verb plus the concrete noun it changes.
  - Use words with one meaning, in terms the user sees: `previouslyHighlightedRow`, not `rowLeft`; `isExtendingSelection`, not `movedAwayFromStartRow`.
  - Use plain verbs (Get, Set, Add, Remove, Clear, Update, Start, Move, Find), not `Forget` or `Make`. Longer names are fine; the same rules apply to parameters, fields and locals.
- **Comments:** 
  - NO one-liner comments describing what the code does (e.g., `// Increment i`).
  - ONLY use comments for "Why" (reasoning/intent), not "What".
- **Refactoring:** Extract complex logic (e.g., Thumbnailing, COM operations) into dedicated service classes.

## UI/XAML
- Keep `MainWindow.xaml.cs` as thin as possible. 
- Business logic belongs in Services or ViewModels.