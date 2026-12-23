# Coding standards

What a review checks because no tool can. The code rules a tool can check are the tests in
`api/tests/Architecture.Tests`, the analyzers and ESLint.

- **Comments** say only what the code cannot show: a reason, a danger, or a fact about something outside the
  file. Delete one that repeats a name, a type or the next line. Keep one that warns, such as "the browser sees
  all of it" on `/api/config`, even when the code around it is obvious.
- **One module per functionality** (ADR-0008): a functionality is not split over two modules, and admin logic is
  only in Operations.
