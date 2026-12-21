Migration Guardrails (Avoid Repetition)
Pattern-first implementation
Before writing new handlers or methods, find an existing handler in the same layer with equivalent behavior and reuse that pattern unless there is a documented exception.

Replace fully, then clean up
When replacing a specialized implementation with a generic one:

update all call sites in the same change
remove obsolete classes/usings/imports
run a workspace reference search to confirm zero remaining usages
Single implementation path
For each property, keep exactly one active implementation. Do not keep old and new handlers in parallel.

Redundant override policy
If an override only duplicates base behavior, remove it. Keep overrides only when they add record-specific behavior or required project clarity.

Flag handling policy
Always use the project-approved flag handlers for flag fields. Do not switch flag fields to generic reflection handlers unless explicitly requested.

Migration completion checklist
Every migration must confirm:

migrated properties
intentionally non-migrated properties with reason
removed dead code
diagnostics/build status
Decision note requirement
Add a short migration note for each record type:
what was generalized
what stayed specialized
why
Ambiguity escalation
If generated/decompiled behavior is unclear, stop and ask for the relevant decompiled snippet or docs before finalizing implementation.

Minimize repeated questions
If the same preference is stated once (example: keep flag handlers), treat it as project policy for all subsequent similar changes unless told otherwise.

Decompiled Mutagen reference
Use scripts/Export-MutagenDecompiled.ps1 to regenerate the local decompiled Mutagen reference when exact interface or property surfaces are needed.
The generated output lives under DecompiledMutagen/ and is gitignored.
Treat the decompiled files as reference-only source for investigation and handler authoring, not as project code to edit or compile.
When repo usage is not enough to confirm a Mutagen member surface, consult the decompiled reference before asking for extra snippets.

Documentation audience
Keep installation/downloads, setup, concise settings guidance, and diagnostics in the root README. Do not add detailed per-record forwarding behavior, property groups, coupling rationale, implementation notes, or migration/validation summaries there. Link to the public record patching documentation for those user-facing explanations; keep implementation rationale and evidence in internal developer documentation. This placement is a standing user preference for future changes.
Public record descriptions may link to shared patching rules and other public record pages.
Internal developer documentation is indexed in docs/README.md for the maintainer and AI agents. Do not mention or link to that index, development guides, audits, inventories, review evidence, migration history, or the internal KNOWN-ISSUES.md from the root README or public record pages.

Internal documentation retention
Optimize internal documentation for AI agents: retain current architecture, invariants, record-specific exceptions and rationale, exact reference provenance, regression-test pointers, and unresolved limits. Completed migrations do not require permanent standalone documents. Consolidate useful decisions into the current guides or regression reference, then remove completed plans, duplicate checklists, superseded proposals, and repeated historical validation transcripts. Keep dated validation evidence only when its scope helps future investigation; never present old counts as current certification. Public README and record documentation remain the human-facing documentation.

Handler organization
Match each declared C# namespace to its project root namespace and relative directory, including ByRecord. When moving types, update imports, qualified references, reflection lookups and generated manifests together. Verify the app, tests, audit tools and benchmarks.
Place concrete record handlers directly in RecordHandlers/ByRecord. Coverage, serialization and float audits look for *RecordHandler.cs there. Keep shared record infrastructure outside ByRecord.
Reserve Abstracts for abstract base classes. Place record-specific property handlers in PropertyHandlers/ByRecord/<RecordType>. Put reusable handlers in General, reflection-based handlers and their resolver in Reflection, and shared path and owner utilities in Helpers. Use Collections for list semantics and algorithms, Comparisons for shared equality, Formatting for diagnostic formatting, Policies for shared copying or forwarding rules, and Interfaces for contracts.
Validate file moves separately from behavior changes. Check path-dependent audits, internal links, registrations and generated manifests against the pre-move baseline.
