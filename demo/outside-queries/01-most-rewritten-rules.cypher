// The most rewritten rules: a variable-length path over SUPERSEDES from a rule's newest words back to its first,
// with the number of revisions and the date of each. Runs on any outside store. stillInFile is false for a rule
// whose heading is no longer in the file; a renamed heading ends one rule and begins another.
// Observed: relate (bd56080): "Merge bar and review-loop bounds", 8 revisions, 2026-11-06 to 2026-11-30, then
// "1. Decision log", "Code-shape rules (stellar prevention, LABS-311)" and "Crate layout", 6 each.
// goose (fa09753, commits since 2025-09-01): "Structure", 8 revisions, 2025-09-05 to 2026-11-19; "Never", 7;
// Copilot's "Project-Specific Context", 6. browser-use (f109c38, since 2025-09-01): "Architecture", 5 revisions in
// AGENTS.md and 5 in CLAUDE.md, all 2026-11-05 to 2026-11-07; then rules of the old AGENTS.md, 4 each, no longer in it.
MATCH p = (newest:Revision)-[:SUPERSEDES*1..]->(first:Revision)
WHERE NOT EXISTS { (:Revision)-[:SUPERSEDES]->(newest) } AND NOT EXISTS { (first)-[:SUPERSEDES]->(:Revision) }
MATCH (d:Decision {key: newest.decision})
RETURN d.path AS file, d.title AS rule, length(p) + 1 AS revisions, d.inTree AS stillInFile,
       [v IN reverse(nodes(p)) | left(v.at, 10)] AS dates, newest.id AS newest
ORDER BY revisions DESC, file, rule
LIMIT 10;