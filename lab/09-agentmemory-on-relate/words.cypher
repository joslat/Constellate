// From a passing check back to the exact words that set the rule.
MATCH (c:Check {id: $check})-[:CHECKED_AGAINST]->(a:Artifact)<-[:PRODUCED]-(s:Session)
      -[:RECEIVED]->(p:Packet)-[:INCLUDES]->(r:Revision)-[:DERIVED_FROM]->(i:Interaction)
OPTIONAL MATCH (r)-[:PROPOSED_BY]->(by:Session)
OPTIONAL MATCH (r)-[:SUPPORTED_BY]->(ev:Check)
RETURN c.passed AS passed, a.id AS artifact, s.id AS session, p.id AS packet, r.id AS revision,
       i.author AS saidBy, i.text AS words, by.id AS proposedBy, ev.id AS evidence
