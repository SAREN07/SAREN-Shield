# Architecture proposal

Modular monolith: Desktop (WPF/MVVM) -> Core orchestration -> Scanner, Classification, Duplicates, Cleaner, Recovery, Security adapters, Infrastructure. A CLI harness exercises Core before GUI. SQLite stores local index/history; no external service required.

Scan -> metadata -> policy classification -> preview -> explicit approval -> revalidation -> recoverable action -> audit/restore. Scanning and deletion are separate interfaces. Plugins return findings, never arbitrary deletion commands. Skip reparse points by default; handle denied paths and cancellation. Recheck file identity, containment, attributes and rule applicability before changes. Avoid elevation until a narrowly scoped need is established.

Group by size before SHA-256; byte verify matches, distinguish hard links. Cache invalidation must account for changed identity/content; avoid false certainty.

Security providers are replaceable adapters; start with Defender status. KicomAV and cloud reputation require separate review. No kernel driver, remote command execution or cloud uploads in v1. Future server may distribute signed releases and optional consent-based feedback.
