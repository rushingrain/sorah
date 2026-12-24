---
name: dotnet-code-review
description: Review C# / .NET 10, Avalonia UI, CommunityToolkit.Mvvm, ManagedBass, and KuGouMusic.Sdk code changes in Sorah for correctness, thread safety, resource management, and architectural fit. Use when reviewing diffs, commits, PRs, or local changes.
---

# .NET Code Review (Sorah)

Review C# and `.axaml` changes with a rigorous, evidence-first engineering workflow adapted from `dotnet/runtime` maintainer practices and tailored to Sorah's `.NET 10 + Avalonia + MVVM + ManagedBass` stack.

**Reviewer mindset:** Be constructive, thorough, and appropriately skeptical. Treat commit messages, PR descriptions, or author intent as *claims to verify*, not facts to accept. Probe edge cases and surface real risks even when uncertain.

## Review Process

### Step 1: Gather Code Context First

Before judging any change, inspect enough surrounding code to avoid diff-only false positives:

1. **Diff and changed files**: Inspect the full diff and list of modified files.
2. **Enclosing types and methods**: Read beyond the diff hunks to understand invariants, locking/threading assumptions, lifecycle, and data flow.
3. **Callers and consumers**: If a public/internal API, interface, ViewModel property, or service method changed, search for callers and `.axaml` bindings to verify no caller assumptions are broken.
4. **Sibling types**: If a bug fix or pattern applies to one service, ViewModel, or SDK endpoint, check whether sibling implementations have the same issue.

### Step 2: Form an Independent Assessment

Answer these based on the code itself:
1. **What does this change actually do?** (old behavior vs. new behavior)
2. **Is this the right approach?** Could a simpler or more idiomatic `.NET 10` / Avalonia / MVVM approach be used?
3. **What is the blast radius?** Which views, playback states, or SDK callers are affected?

### Step 3: Detailed Analysis & Sorah Checklist

Prioritize runtime bugs, resource leaks, concurrency hazards, and architectural boundary violations. **Do not** flag trivial formatting or issues that the C# compiler / `.editorconfig` / IDE analyzers already catch.

- **Async, Concurrency & Thread Safety**
  - Avoid blocking async code (`.Result`, `.Wait()`, `.GetAwaiter().GetResult()`) — especially dangerous on Avalonia's UI synchronization context.
  - Avoid `async void` outside top-level UI event handlers; prefer `CommunityToolkit.Mvvm` `[RelayCommand]` async commands.
  - Propagate `CancellationToken` through async I/O, playback, and SDK calls; avoid race conditions on shared mutable state.
- **Resource & Unmanaged Lifecycle (`ManagedBass` / `IDisposable`)**
  - Ensure `IDisposable` / `IAsyncDisposable` objects (streams, timers, `HttpResponseMessage`, `CancellationTokenSource`) are deterministically disposed, including on exception or early-return paths.
  - Verify `ManagedBass` unmanaged handles/streams (e.g., `Bass.StreamFree`, `Bass.Free`, callbacks/GCHandles) are cleaned up properly and never used after free.
- **Avalonia UI & MVVM (`CommunityToolkit.Mvvm`)**
  - Keep business logic and audio/SDK calls out of Views (`*.axaml.cs`); keep UI types out of `ViewModels` and `KuGouMusic.Sdk`.
  - Marshal cross-thread UI updates via `Dispatcher.UIThread` when callbacks originate from background or audio threads.
  - Check compiled bindings (`x:DataType`), event subscription cleanup (avoid leaking Views/ViewModels), and proper `[ObservableProperty]` / `[RelayCommand]` usage.
- **DI, Networking & Serialization (`Microsoft.Extensions.DependencyInjection` / `KuGouMusic.Sdk`)**
  - Check DI service lifetimes for captive dependencies (e.g., Singleton holding Transient/Scoped state) and thread-safety of singletons.
  - Check `HttpClient` usage, timeouts, error status handling, and `System.Text.Json` nullability/deserialization edge cases.
  - Never silently swallow exceptions without logging or explicit fallback intent.

**Verification rule:** Before reporting any issue, confirm it is not already handled by a caller, wrapper, or existing guard. Every suggested code fix must be syntactically valid C# matching the surrounding file's style.

## Review Output Format

Use this structure when presenting review results:

```markdown
## Holistic Review

**Motivation**: <1-2 sentences on whether the change is justified and addresses a real need>

**Approach**: <1-2 sentences on whether the implementation takes the right architectural and technical approach>

**Summary**: <✅ LGTM / ⚠️ Needs Human Review / ⚠️ Needs Changes / ❌ Reject>. <2-3 sentence summary of the verdict and key points.>

---

### Detailed Findings

#### ❌ / ⚠️ / 💡 / ✅ <Category> — <Brief description>

<Specific explanation referencing file paths, symbols, line numbers, and concrete C# fix if applicable.>
```

### Verdict Consistency Rules

- `❌` (**Error**): Must fix before merge (bugs, leaks, deadlocks, crashes, broken contracts).
- `⚠️` (**Warning**): Should fix or verify (edge cases, performance/allocation issues, pattern inconsistencies).
- `💡` (**Suggestion**): Optional improvement (readability, minor simplification).
- `✅` (**Verified**): Important aspect explicitly checked and confirmed sound.
- **Verdict must match findings**: Only use `✅ LGTM` when there are no `❌` or `⚠️` findings. If any `❌` is merge-blocking, use `⚠️ Needs Changes` (or `❌ Reject`). If uncertain whether a concern is real, escalate to `⚠️ Needs Human Review` and state what the author should verify.
