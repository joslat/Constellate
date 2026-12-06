// Schema v2. P1-P9 and the reviewed shared-mind restoration policy define this contract.
// Values in runtime statements are parameters. These names are fixed application schema.
CREATE CONSTRAINT workspace_id IF NOT EXISTS FOR (w:Workspace) REQUIRE w.id IS UNIQUE;
CREATE CONSTRAINT task_id IF NOT EXISTS FOR (t:Task) REQUIRE t.id IS UNIQUE;
CREATE CONSTRAINT harness_id IF NOT EXISTS FOR (h:Harness) REQUIRE h.id IS UNIQUE;
CREATE CONSTRAINT decision_key IF NOT EXISTS FOR (d:Decision) REQUIRE d.key IS UNIQUE;
CREATE CONSTRAINT revision_id IF NOT EXISTS FOR (r:Revision) REQUIRE r.id IS UNIQUE;
CREATE CONSTRAINT session_id IF NOT EXISTS FOR (s:Session) REQUIRE s.id IS UNIQUE;
CREATE CONSTRAINT run_id IF NOT EXISTS FOR (r:Run) REQUIRE r.id IS UNIQUE;
CREATE CONSTRAINT worktree_id IF NOT EXISTS FOR (w:Worktree) REQUIRE w.id IS UNIQUE;
CREATE CONSTRAINT handoff_id IF NOT EXISTS FOR (h:Handoff) REQUIRE h.id IS UNIQUE;
CREATE CONSTRAINT packet_id IF NOT EXISTS FOR (p:Packet) REQUIRE p.id IS UNIQUE;
// W5: the read-only copy of the owner's personal item for one key, overlaid from the home store.
CREATE CONSTRAINT personal_item_key IF NOT EXISTS FOR (p:PersonalItem) REQUIRE p.key IS UNIQUE;

CREATE CONSTRAINT artifact_id IF NOT EXISTS FOR (a:Artifact) REQUIRE a.id IS UNIQUE;
CREATE CONSTRAINT git_commit_id IF NOT EXISTS FOR (g:GitCommit) REQUIRE g.id IS UNIQUE;
CREATE CONSTRAINT check_id IF NOT EXISTS FOR (c:Check) REQUIRE c.id IS UNIQUE;
CREATE CONSTRAINT interaction_id IF NOT EXISTS FOR (i:Interaction) REQUIRE i.id IS UNIQUE;
CREATE CONSTRAINT constellate_schema_id IF NOT EXISTS FOR (s:ConstellateSchema) REQUIRE s.id IS UNIQUE;
CREATE CONSTRAINT scene_event_source IF NOT EXISTS FOR (e:SceneEvent) REQUIRE (e.workspace, e.sourceId) IS UNIQUE;
CREATE CONSTRAINT scene_event_sequence IF NOT EXISTS FOR (e:SceneEvent) REQUIRE (e.workspace, e.seq) IS UNIQUE;

// Host-owned lifecycle records. These labels are operational metadata, not story graph nodes.
CREATE CONSTRAINT shared_mind_source_id IF NOT EXISTS FOR (s:SharedMindSource) REQUIRE s.id IS UNIQUE;
CREATE CONSTRAINT shared_mind_import_id IF NOT EXISTS FOR (i:SharedMindImport) REQUIRE i.id IS UNIQUE;
CREATE CONSTRAINT shared_mind_note_id IF NOT EXISTS FOR (n:SharedMindNote) REQUIRE n.id IS UNIQUE;
CREATE CONSTRAINT shared_mind_file_candidate_id IF NOT EXISTS FOR (c:SharedMindFileCandidate) REQUIRE c.id IS UNIQUE;
CREATE CONSTRAINT shared_mind_resolution_id IF NOT EXISTS FOR (r:SharedMindResolution) REQUIRE r.id IS UNIQUE;

// Match identity only: never reset or hide an unsupported existing schema version.
// The store validates supported version/source binding before schema writes or export recovery.
// Existing v1 metadata is untouched here; only the reviewed runtime migration may advance it to v2.
MERGE (schema:ConstellateSchema {id: 'constellate-ledger'})
ON CREATE SET schema.version = 2, schema.lastSeq = 0, schema.lifecycleVersion = 0;
