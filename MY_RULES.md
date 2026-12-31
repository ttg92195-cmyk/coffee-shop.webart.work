## STRICT C# & PROJECT CLEAN CODE RULES

### 1. Project-Specific Architecture (Code-Built Scene & Data)
- **Respect procedural scene generation:** Scenes in this project are generated via code (`Coffee Shop > Build Scene`). Never assume objects exist in `Main.unity` by default; check how builders instantiate and wire components.
- **Centralize game balance & constants:** Keep all timing values in `Assets/Scripts/Play/Timings.cs` and tax/financial rules in `Assets/Scripts/Business/Taxes2026.cs`. Never hardcode magic numbers inside gameplay scripts.
- **Modular software & activity sinks:** When adding software integrations or logs, follow the existing folder structure under `Assets/Scripts/Software` and implement `IActivitySink` properly without breaking offline simulation calculations.

### 2. Completeness & No Lazy Edits
- **Write full, compilable C# code:** Never use placeholders like `// TODO`, `// ... existing code ...`, or `// rest of method`. Always output complete methods or complete files.
- **Read before modifying:** Always inspect the target script, related builders, and existing `MYANMAR_BUILD_NOTES.md` rules before writing code. Never guess field names or method signatures.
- **Minimal, surgical changes:** Only modify code directly related to the requested task. Do not rename existing public methods, serialized fields, or change namespaces unless asked.

### 3. Unity 6000.7 & Mobile (Android) Performance
- **Zero allocations in Update():** Never call `GetComponent()`, `FindFirstObjectByType()`, LINQ, string concatenation (`+`), or `new` heap allocations inside `Update()` or `FixedUpdate()`. Cache references during initialization.
- **Offline time & simulation safety:** Ensure any new business, staff, or stock logic works deterministically for both real-time play (1 real sec = 1 game min) and offline catch-up calculations when the game reopens.
- **UI & Text safety:** When modifying UI builders or `UI.Text` / layout code, ensure text wrapping and overflow settings handle multi-language strings cleanly without clipping.
- **Protect Myanmar text shaping:** Never modify, bypass, or break existing Burmese Unicode shaping logic (`GameFont.Shape()`) or Myanmar font assets unless explicitly instructed.

### 4. Clean C# Formatting & Naming
- **Naming conventions:** Use `PascalCase` for classes, structs, public properties, and methods; `camelCase` for local variables/parameters; `_camelCase` for private fields; and `is`/`has`/`can`/`should` prefixes for booleans.
- **Short, single-purpose methods:** Keep methods concise (under 30 lines). Use early returns (`if (x == null) return;`) instead of deep `if-else` nesting.
- **Clean up:** Remove unused `using` statements, unused variables, and commented-out dead code before finishing.
