import time
from neo4j import GraphDatabase
d = GraphDatabase.driver("bolt://127.0.0.1:17687", auth=None)
with d.session() as s:
    info = d.get_server_info()
    print("server agent:", info.agent, "| protocol:", info.protocol_version)
    for r in s.run("MATCH (t:Test {status:'failing'})-[:COVERS]->(:Symbol)-[:CALLS*0..2]->(callee:Symbol)<-[:MODIFIES]-(c:Change)-[:MADE_IN]->(:Session)-[:RUN_BY]->(a:Agent) RETURN t.name AS test, callee.name AS suspect, a.name AS agent"):
        print("trace:", dict(r))
    p = s.run("MATCH p = shortestPath((t:Test)-[*..8]-(a:Agent {name:'copilot'})) RETURN p").single()["p"]
    print("Path object:", type(p).__name__, len(p.nodes), "nodes;", " > ".join(list(n.labels)[0] for n in p.nodes))
    for name, q, params in [
        ("db.index.vector.queryNodes", "CALL db.index.vector.queryNodes('mem_embed', 2, $q) YIELD node, score RETURN node.id AS id, score", {"q":[0.85,0.2,0.05,0.15]}),
        ("db.index.fulltext.queryNodes", "CALL db.index.fulltext.queryNodes('mem_text', 'retry') YIELD node, score RETURN node.id AS id, score", {}),
        ("gds.version()", "RETURN gds.version() AS v", {}),
        ("apoc.version()", "RETURN apoc.version() AS v", {}),
    ]:
        try:
            res = s.run(q, **params); rows = [dict(r) for r in res]; notes = res.consume().notifications
            print(name, "->", rows, "| notifications:", [n.get("code") for n in (notes or [])][:2])
        except Exception as e:
            print(name, "-> FAILED:", str(e)[:150])
    with s.begin_transaction() as tx:
        tx.run("MERGE (a:Agent {name:'bolt-smoke'}) SET a.at = datetime()"); tx.commit()
    t=time.perf_counter(); N=500
    for _ in range(N): s.run("MATCH (n) RETURN count(n) AS n").single()
    print(f"{N} Bolt round trips: {(time.perf_counter()-t)/N*1000:.2f} ms each")
d.close()
