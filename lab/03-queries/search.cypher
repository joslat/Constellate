MATCH (n) WHERE n:Fact OR n:Decision SET n:Memory;
MATCH (m:Memory {id:'D1'}) SET m.embedding = vector([0.9,0.1,0.0,0.2],4,FLOAT32);
MATCH (m:Memory {id:'F1'}) SET m.embedding = vector([0.8,0.3,0.1,0.1],4,FLOAT32);
MATCH (m:Memory {id:'F2'}) SET m.embedding = vector([0.1,0.9,0.2,0.0],4,FLOAT32);
CREATE (m:Memory:Fact {id:'F3', text:'Orders table uses soft deletes; never hard delete rows', embedding: vector([0.0,0.1,0.9,0.3],4,FLOAT32)});
CREATE VECTOR INDEX mem_embed IF NOT EXISTS FOR (m:Memory) ON m.embedding;
CREATE FULLTEXT INDEX mem_text IF NOT EXISTS FOR (m:Memory) ON EACH [m.text];
SHOW INDEXES YIELD name, type, labelsOrTypes, properties RETURN name, type, labelsOrTypes, properties;
MATCH (m:Memory) SEARCH m IN (VECTOR INDEX mem_embed FOR vector([0.85,0.2,0.05,0.15],4,FLOAT32) LIMIT 3) SCORE AS s RETURN m.id AS id, round(s,3) AS score, left(m.text,50) AS text;
MATCH (m:Memory) SEARCH m IN (FULLTEXT INDEX mem_text FOR 'retry' LIMIT 5) SCORE AS s RETURN m.id AS id, round(s,3) AS score, left(m.text,50) AS text;
MATCH (m:Memory) SEARCH m IN (VECTOR INDEX mem_embed FOR vector([0.85,0.2,0.05,0.15],4,FLOAT32) LIMIT 3) SCORE AS s
MATCH (m)-[:ABOUT]->(sym:Symbol)-[:DEFINED_IN]->(f:File)<-[:TOUCHES]-(c:Change)-[:MADE_IN]->(sess:Session)-[:RUN_BY]->(a:Agent)
RETURN m.id AS memory, round(s,3) AS score, sym.name AS symbol, f.path AS file, a.name AS last_touched_by LIMIT 5;
MATCH p = shortestPath((t:Test {name:'PlaceOrder_charges_once'})-[*..8]-(a:Agent {name:'copilot'})) RETURN [n IN nodes(p) | coalesce(n.name, n.id, n.path)] AS hops, length(p) AS len;
MATCH (t:Task {id:'T3'}) (()-[:DEPENDS_ON]->(x:Task)){1,3} RETURN [y IN x | y.id] AS upstream;
