<!--
  ============================================================================
  SYNC IMPACT REPORT
  ============================================================================
  Version Change: N/A → 1.0.0 (Initial ratification)

  Added Sections:
  - Core Principles (5 principles)
    - I. Code Quality First
    - II. C# and .NET Standards
    - III. Readability Over Cleverness
    - IV. Maintainability by Design
    - V. Test-Driven Development
  - Technology Standards section
  - Development Workflow section
  - Governance section

  Templates Status:
  - .specify/templates/plan-template.md ✅ Compatible (Constitution Check section present)
  - .specify/templates/spec-template.md ✅ Compatible (Requirements structure aligns)
  - .specify/templates/tasks-template.md ✅ Compatible (Phase-based structure aligns)

  Deferred Items: None
  ============================================================================
-->

# StarcraftClaude Constitution

## Core Principles

### I. Code Quality First

Code quality is the foundation of every implementation decision. All code MUST:

- Pass static analysis with zero warnings (treat warnings as errors)
- Follow the Single Responsibility Principle—each class and method does one thing
- Use meaningful, self-documenting names for all identifiers
- Maintain cyclomatic complexity below 10 per method
- Avoid code duplication (DRY principle enforced)

**Rationale**: A StarCraft bot requires real-time decision making. Poor code quality leads to bugs that manifest as lost games and are difficult to diagnose during live matches.

### II. C# and .NET Standards

C# and .NET are the preferred technologies for this project. All implementations MUST:

- Target the latest stable .NET version (currently .NET 8+)
- Use modern C# language features (pattern matching, records, nullable reference types)
- Enable nullable reference types project-wide (`<Nullable>enable</Nullable>`)
- Follow Microsoft's .NET naming conventions (PascalCase for public members, camelCase for locals)
- Use `async/await` for all I/O-bound operations
- Prefer LINQ over manual loops when intent is clearer

**Rationale**: The project uses BWAPI.NET which requires C#. Consistency with .NET ecosystem conventions reduces friction for contributors and improves tool support.

### III. Readability Over Cleverness

Code MUST be immediately understandable by any competent C# developer. This means:

- No clever one-liners that sacrifice clarity for brevity
- Complex algorithms MUST include explanatory comments
- Magic numbers MUST be replaced with named constants
- Nested conditionals MUST be refactored (guard clauses, early returns)
- Method bodies SHOULD fit on a single screen (max ~30 lines)

**Rationale**: StarCraft bot logic is inherently complex (managing economy, army, scouting, build orders). The code itself must not add unnecessary cognitive load.

### IV. Maintainability by Design

All code MUST be designed for future modification. Requirements:

- Favor composition over inheritance
- Use dependency injection for external dependencies (BWAPI game instance, timers)
- Separate concerns: game state, decision logic, and command execution in distinct layers
- Document public APIs with XML documentation comments
- Keep coupling low—modules should be replaceable without cascading changes

**Rationale**: Bot strategies evolve. Opponents adapt. The codebase must support rapid iteration without destabilizing existing functionality.

### V. Test-Driven Development

Testing is mandatory for core logic. All implementations MUST:

- Write unit tests for decision-making logic before implementation
- Achieve minimum 80% code coverage on non-BWAPI-dependent code
- Use mocks/stubs to isolate BWAPI dependencies in tests
- Include integration tests for critical game scenarios (build order execution, combat micro)
- Tests MUST be deterministic—no flaky tests allowed

**Rationale**: Bot behavior must be predictable and verifiable. Tests enable confident refactoring and catch regressions before they cost games.

## Technology Standards

All technical decisions MUST align with the following constraints:

- **Runtime**: .NET 8.0 or later (LTS preferred)
- **Language**: C# 12 or later
- **BWAPI Binding**: BWAPI.NET (as specified in project dependencies)
- **Testing Framework**: xUnit (preferred) or NUnit
- **Mocking**: Moq or NSubstitute
- **Code Analysis**: Enable all default analyzers; configure additional rules via `.editorconfig`
- **Build System**: MSBuild via `dotnet` CLI
- **IDE Support**: Code MUST compile and run from command line; IDE-specific features are optional

## Development Workflow

All contributions MUST follow this workflow:

1. **Branch**: Create feature branch from `main` with descriptive name
2. **Implement**: Write tests first, then implementation
3. **Verify**: Run full test suite locally; all tests MUST pass
4. **Format**: Apply consistent formatting (`dotnet format`)
5. **Analyze**: Zero warnings from `dotnet build /warnaserror`
6. **Commit**: Atomic commits with clear messages describing the "why"
7. **Review**: All changes require review before merging to `main`

## Governance

This constitution supersedes all other development practices. Amendments require:

1. **Proposal**: Document the change and rationale
2. **Discussion**: Review impact on existing code and conventions
3. **Approval**: Changes must be explicitly approved
4. **Migration**: Create plan for updating non-compliant code if needed
5. **Version Update**: Increment constitution version per semantic versioning

**Versioning Policy**:
- MAJOR: Breaking changes to principles or removal of established rules
- MINOR: New principles added or existing guidance materially expanded
- PATCH: Clarifications, typo fixes, non-semantic refinements

**Compliance**: All code reviews MUST verify adherence to these principles. Non-compliant code MUST NOT be merged.

**Version**: 1.0.0 | **Ratified**: 2026-01-15 | **Last Amended**: 2026-01-15
