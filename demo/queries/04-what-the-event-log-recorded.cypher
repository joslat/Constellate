// What did the event log record about each rule? From a log entry (SceneEvent) to the node it recorded (RECORDS),
// on to the revision that node names (a packet INCLUDES it, a proposal PROPOSES it, an approval APPROVES it),
// and from the revision to its rule over HEAD and SUPERSEDES.
// Expect 8 rows: three proposals, four deliveries and the one approval, which answers the Proposer's proposal.
// The other 14 entries recorded a session, a file version, a check or the owner's sentence; they name no revision.
//
// | entry | recorded         | who                                    | rule                | revisionNow  |
// |-------|------------------|----------------------------------------|---------------------|--------------|
// | 18    | "LedgerProposal" | "proposed by the Importer"             | "import.checkpoint" | "superseded" |
// | 22    | "Packet"         | "received by the Importer"             | "import.checkpoint" | "superseded" |
// | 50    | "LedgerProposal" | "proposed by the Control"              | "summary.format"    | "proposed"   |
// | 55    | "Packet"         | "received by the Control"              | "summary.format"    | "proposed"   |
// | 83    | "Packet"         | "received by the Proposer"             | "import.checkpoint" | "superseded" |
// | 94    | "LedgerProposal" | "proposed by the Proposer"             | "import.checkpoint" | "approved"   |
// | 103   | "LedgerApproval" | "answers the proposal of the Proposer" | "import.checkpoint" | "approved"   |
// | 119   | "Packet"         | "received by the Fixer"                | "import.checkpoint" | "approved"   |
//
// revisionNow is the revision's state today, not at the entry. Entry 94 proposed other words than the approved
// sentence: the proposal's own words are in that entry's JSON (event.json), the approved words are on the revision.
MATCH (event:SceneEvent)-[:RECORDS]->(recorded)
MATCH (recorded)-[:INCLUDES|PROPOSES|APPROVES]->(revision:Revision)
MATCH (rule:Decision)-[:HEAD]->(:Revision)-[:SUPERSEDES*0..]->(revision)
OPTIONAL MATCH (recorded)-[:MADE_BY]->(proposer:Session)
OPTIONAL MATCH (receiver:Session)-[:RECEIVED]->(recorded)
OPTIONAL MATCH (recorded)-[:ANSWERS]->(:LedgerProposal)-[:MADE_BY]->(answered:Session)
RETURN event.seq AS entry,
       labels(recorded)[0] AS recorded,
       CASE WHEN proposer IS NOT NULL THEN 'proposed by the ' + proposer.role
            WHEN receiver IS NOT NULL THEN 'received by the ' + receiver.role
            WHEN answered IS NOT NULL THEN 'answers the proposal of the ' + answered.role
       END AS who,
       rule.key AS rule,
       revision.state AS revisionNow
ORDER BY entry
