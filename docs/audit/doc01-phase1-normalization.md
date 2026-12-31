# DOC-01 Phase 1 normalization (2026-12-31)

The 38 Phase 1 rows without Completed/Partial/Pending labels are
crosswalk/decomposition rows awaiting classification and exact-SHA
evidence, not delivery statuses. Groups: Title/Song associations and
credits, Recording/Release/Track, aliases (recovery remains RP-001.02/.03),
core lifecycles, LineUp, merge, default roles, bounded reads
(RP-001.06 fan-out remains), auxiliary catalogs (5), public list
navigation (5, admin reach RP-001.08-.12).

Next: classify each atomic row Completed/Partial/Pending against master
code/tests with exact-SHA evidence; only then compute Phase 1 percentage.
