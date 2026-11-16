import re, logging
logging.getLogger('neo4j').setLevel(logging.ERROR)
from neo4j import GraphDatabase
drv=GraphDatabase.driver('bolt://127.0.0.1:17687',auth=None,notifications_min_severity='OFF')
def t(name,q,p=None,show=True):
    try:
        with drv.session() as s:
            rows=s.run(q,p or {}).data()
        print('OK  ',name,'|',(str(rows)[:150] if show else '')); return rows
    except Exception as e:
        print('FAIL',name,'|',re.sub(r'\s+',' ',str(e))[:230]); return None
t('vector index, Neo4j 5 form',"CREATE VECTOR INDEX fact_embedding_idx IF NOT EXISTS FOR (n:Fact) ON (n.embedding) OPTIONS {indexConfig: {`vector.dimensions`: 4, `vector.similarity_function`: 'cosine'}}")
t('vector index, Cypher 25 with filter property',"CYPHER 25 CREATE VECTOR INDEX fact_embedding_owner_idx IF NOT EXISTS FOR (n:Fact) ON n.embedding WITH [n.owner_key] OPTIONS {indexConfig: {`vector.dimensions`: 4, `vector.similarity_function`: 'cosine'}}")
t('fulltext index',"CREATE FULLTEXT INDEX entity_name IF NOT EXISTS FOR (e:Entity) ON EACH [e.name, e.description]")
t('unique constraint',"CREATE CONSTRAINT fact_id IF NOT EXISTS FOR (f:Fact) REQUIRE f.id IS UNIQUE")
t('write facts',"UNWIND $rows AS r MERGE (f:Fact {id:r.id}) SET f.text=r.text, f.embedding=r.e, f.owner_key=r.o, f.created_at=datetime(), f.invalidated_at=null RETURN count(f) AS n",{'rows':[{'id':'f1','text':'Persist the cursor before the row commits','e':[0.9,0.1,0.0,0.1],'o':'me'},{'id':'f2','text':'Commit the row and the cursor together','e':[0.8,0.3,0.1,0.0],'o':'me'},{'id':'f3','text':'Export a summary','e':[0.0,0.1,0.9,0.3],'o':'other'}]})
t('unique constraint is enforced',"CREATE (f:Fact {id:'f1'})")
t('db.index.vector.queryNodes',"CALL db.index.vector.queryNodes('fact_embedding_idx', 2, $e) YIELD node, score WHERE node.invalidated_at IS NULL RETURN node.id AS id, round(score,3) AS score ORDER BY score DESC",{'e':[0.85,0.2,0.05,0.1]})
t('vector.similarity.cosine',"MATCH (f:Fact) WHERE f.embedding IS NOT NULL WITH f, vector.similarity.cosine(f.embedding,$e) AS score WHERE score >= 0.5 RETURN f.id AS id, round(score,3) AS score ORDER BY score DESC",{'e':[0.85,0.2,0.05,0.1]})
t('write entities',"UNWIND ['Importer','Checkpoint','Exporter'] AS n MERGE (e:Entity {id:toLower(n)}) SET e.name=n, e.description=n+' component' RETURN count(e) AS n")
t('db.index.fulltext.queryNodes',"CALL db.index.fulltext.queryNodes('entity_name', 'checkpoint') YIELD node, score RETURN node.id AS id, score")
t('SHOW VECTOR INDEXES options',"SHOW VECTOR INDEXES YIELD name, state, options RETURN name, state, options")
t('SHOW INDEXES failed state',"SHOW INDEXES YIELD name, state, type WHERE state <> 'ONLINE' RETURN count(*) AS notOnline")
t('datetime compare and bitemporal filter',"MATCH (f:Fact) WHERE f.created_at <= datetime($asOf) AND (f.invalidated_at IS NULL OR f.invalidated_at > datetime($asOf)) RETURN count(f) AS n",{'asOf':'2030-01-01T00:00:00Z'})
t('FOREACH with CASE and SET += properties',"MATCH (a:Entity {id:'importer'}),(b:Entity {id:'checkpoint'}) MERGE (a)-[r:RELATED_TO]->(b) SET r.w=1 WITH a,b,r MATCH (c:Entity {id:'exporter'}) FOREACH (_ IN CASE WHEN c <> a THEN [1] ELSE [] END | CREATE (c)-[nr:RELATED_TO]->(b) SET nr = properties(r), nr.updated_at = datetime()) RETURN count(*) AS n")
t('CALL subquery + EXISTS + COUNT',"MATCH (e:Entity) CALL (e) { MATCH (e)-[:RELATED_TO]->(x) RETURN count(x) AS deg } WITH e, deg WHERE EXISTS { (e)-[:RELATED_TO]-() } RETURN e.id AS id, deg, COUNT { (e)--() } AS c ORDER BY id")
t('randomUUID, point, reduce',"RETURN size(randomUUID()) AS uuidLen, point({latitude:47.37, longitude:8.54}).latitude AS lat, reduce(s=0, x IN [1,2,3] | s+x) AS sum")
t('quantified path over supersession',"MERGE (r1:Revision {id:'r1'}) MERGE (r2:Revision {id:'r2'}) MERGE (r3:Revision {id:'r3'}) MERGE (r2)-[:SUPERSEDES]->(r1) MERGE (r3)-[:SUPERSEDES]->(r2) WITH r3 MATCH (r3) (()-[:SUPERSEDES]->()){1,5} (old:Revision) RETURN collect(old.id) AS superseded")
t('multi-database: CREATE DATABASE',"CREATE DATABASE project2 IF NOT EXISTS")
t('multi-database: SHOW DATABASES',"SHOW DATABASES YIELD name RETURN collect(name) AS names")
t('gds.version (Graph Data Science)',"RETURN gds.version() AS v")
t('apoc.version',"RETURN apoc.version() AS v")
