// From the passing check back to the sentence you approved: check, artifact, session, packet, revision, your words.
// Expect 1 row: ImportBatch.cs passed with 24 rows, written by the Fixer, which received a packet holding the approved
// revision, which came from the Interaction whose text is: The importer must save each row and its checkpoint together.
MATCH (check:Check {passed: true})-[:CHECKED_AGAINST]->(artifact:Artifact)
MATCH (session:Session)-[:PRODUCED]->(artifact)
MATCH (session)-[:RECEIVED]->(packet:Packet)-[:INCLUDES]->(revision:Revision)
MATCH (revision)-[:DERIVED_FROM]->(words:Interaction)
RETURN check.rowCount AS rows,
       artifact.path AS file,
       session.role AS session,
       packet.id AS packet,
       revision.basis AS basis,
       words.author AS saidBy,
       words.text AS words
