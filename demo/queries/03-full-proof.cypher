// The whole proof in one query: 23 rows before (row 17 missing), 24 after, who held the replaced rule, and your exact sentence.
// Expect 1 row; the same text as demo/checkpoint-proof.cypher, which the replay check runs.
MATCH (workspace:Workspace)-[:HAS_DECISION]->(:Decision {key:'import.checkpoint'})
      -[:HEAD]->(approved:Revision {basis:'user-stated',state:'approved'})-[:SUPERSEDES]->(earlier:Revision)
MATCH (approved)-[:DERIVED_FROM]->(human:Interaction)
MATCH (approved)-[:SUPPORTED_BY]->(failed:Check {passed:false})
      -[:CHECKED_AGAINST]->(before:Artifact {path:'ImportBatch.cs'})
MATCH (importer:Session {role:'Importer'})-[:PRODUCED]->(before)
MATCH (importer)-[:RECEIVED]->(:Packet)-[:INCLUDES]->(earlier)
MATCH (fixer:Session {role:'Fixer'})-[delivery:RECEIVED]->(:Packet)-[:INCLUDES]->(approved)
MATCH (fixer)-[:PRODUCED]->(after:Artifact {path:'ImportBatch.cs'})<-[:CHECKED_AGAINST]-(passing:Check {passed:true})
MATCH (workspace)-[:HAS_DECISION]->(controlRule:Decision {key:'summary.format'})-[:HEAD]->(summary:Revision)
MATCH (control:Session {role:'Control'})-[:RECEIVED]->(:Packet)-[:INCLUDES]->(summary)
MATCH (control)-[:PRODUCED]->(exporter:Artifact {path:'SummaryExport.cs'})
OPTIONAL MATCH (holder:Session)-[:RECEIVED]->(:Packet)-[:INCLUDES]->(earlier)
WHERE NOT EXISTS { (holder)-[:RECEIVED]->(:Packet)-[:INCLUDES]->(approved) }
WITH failed, passing, holder, fixer, delivery, after, human, controlRule, exporter
ORDER BY holder.role
WITH failed, passing, fixer, delivery, after, human, controlRule, exporter,
     collect(DISTINCT holder.role) AS earlierRuleRecipients
RETURN failed.rowCount AS rowsBefore, failed.missing AS missingBefore,
       passing.rowCount AS rowsAfter, passing.missing AS missingAfter,
       earlierRuleRecipients,
       fixer.role AS correctedRecipient, after.path AS correctedFile, delivery.basis AS deliveryBasis,
       controlRule.key AS controlRule, exporter.path AS controlFile,
       human.author AS approvedBy, human.text AS approvedInstruction
