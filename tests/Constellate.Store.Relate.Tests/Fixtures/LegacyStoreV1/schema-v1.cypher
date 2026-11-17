// Schema v1. P1-P9 approved and standing build authority granted on 16 November 2026.
// Values in runtime statements are parameters. These names are fixed application schema.
CREATE CONSTRAINT workspace_id IF NOT EXISTS FOR (w:Workspace) REQUIRE w.id IS UNIQUE;
CREATE CONSTRAINT task_id IF NOT EXISTS FOR (t:Task) REQUIRE t.id IS UNIQUE;
CREATE CONSTRAINT harness_id IF NOT EXISTS FOR (h:Harness) REQUIRE h.id IS UNIQUE;
CREATE CONSTRAINT decision_key IF NOT EXISTS FOR (d:Decision) REQUIRE d.key IS UNIQUE;
CREATE CONSTRAINT revision_id IF NOT EXISTS FOR (r:Revision) REQUIRE r.id IS UNIQUE;
CREATE CONSTRAINT session_id IF NOT EXISTS FOR (s:Session) REQUIRE s.id IS UNIQUE;
CREATE CONSTRAINT packet_id IF NOT EXISTS FOR (p:Packet) REQUIRE p.id IS UNIQUE;

CREATE CONSTRAINT artifact_id IF NOT EXISTS FOR (a:Artifact) REQUIRE a.id IS UNIQUE;
CREATE CONSTRAINT check_id IF NOT EXISTS FOR (c:Check) REQUIRE c.id IS UNIQUE;
CREATE CONSTRAINT interaction_id IF NOT EXISTS FOR (i:Interaction) REQUIRE i.id IS UNIQUE;
CREATE CONSTRAINT constellate_schema_id IF NOT EXISTS FOR (s:ConstellateSchema) REQUIRE s.id IS UNIQUE;
CREATE CONSTRAINT scene_event_source IF NOT EXISTS FOR (e:SceneEvent) REQUIRE (e.workspace, e.sourceId) IS UNIQUE;
CREATE CONSTRAINT scene_event_sequence IF NOT EXISTS FOR (e:SceneEvent) REQUIRE (e.workspace, e.seq) IS UNIQUE;

// Match identity only: never reset or hide an unsupported existing schema version.
// The store must read and validate version = 1 before any data write.
MERGE (schema:ConstellateSchema {id: 'constellate-ledger'})
ON CREATE SET schema.version = 1, schema.lastSeq = 0;
