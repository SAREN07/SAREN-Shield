# Requirements

## Release scope
- Inventory accessible C: files and directories, reporting skipped paths and errors. Never claim complete coverage of inaccessible files.
- Quick, deep and custom scans with cancellation, progress and bounded resource usage.
- Gather metadata; distinguish logical size from reclaimable space, hard links and reparse points.
- Group duplicate candidates by size, hash remaining candidates, verify bytes before declaring exact duplicates. Report only by default.
- Classify protected, personal, application, unknown and approved disposable files with reasons. Unknown means keep.
- Preview explicit cleanup candidates from narrowly allowlisted rules; revalidate identity and path at action time.
- Recoverable cleanup with manifest, restore validation and clear storage costs. No irreversible deletion in early beta.
- Local history, storage visualization and optional Defender status/scanning through supported interfaces.
- Startup and resource monitoring are stretch goals, not blockers for safe first release.

## Nonfunctional
Offline core, least privilege, no telemetry by default, no network uploads, responsive UI, accessible controls, documented limitations.
## Acceptance
Unit and integration tests on fixtures and Windows VM; locked files, denied paths, junctions, hard links, races, cancellation, failed recovery and clean-machine executable launch tested. No user documents or system binaries deleted. No security efficacy claims without evidence.
