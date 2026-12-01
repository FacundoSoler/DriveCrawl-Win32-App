# Coding Standards & Project Rules

## Project Philosophy
- **SOLID and DRY:** Strict adherence to SOLID and DRY, along with general Clean Code practice.
- **Simplicity:** Prefer clear, readable code over clever one-liners.
- **Extraction:** If a method does more than one thing or is too long, extract it.
- **Minimal change ("no code is the best code"):** First check whether the problem can be solved without code. If not, write the smallest change that solves it.
- **No over-engineering:** Don't code for problems we don't have yet, unless it's an architectural choice we already know will pay off in the medium to long term.
- **Architecture:** Always ask the maintainer before an architectural change or a new pattern (DI, MVVM, interfaces, a new library). The maintainer decides.

## C# / WPF Conventions
- **File Structure:** 
  - Fields / Properties at the top.
  - Constructors next.
  - Publics first. Follow Step-down Rule: order methods by appearance in their callers.
  - Private Methods (Logic) in the middle.
  - Event Handlers (Click, etc.) ALWAYS at the bottom of the file.
- **Naming:** Methods must be self-explanatory. If a name needs a comment to be understood, the name is wrong.
- **Comments:** 
  - NO one-liner comments describing what the code does (e.g., `// Increment i`).
  - ONLY use comments for "Why" (reasoning/intent), not "What".
- **Refactoring:** Extract complex logic (e.g., Thumbnailing, COM operations) into dedicated service classes.

## UI/XAML
- Keep `MainWindow.xaml.cs` as thin as possible. 
- Business logic belongs in Services or ViewModels.