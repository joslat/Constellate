using Neo4j.Driver;
using System.Diagnostics;

var driver = GraphDatabase.Driver("bolt://127.0.0.1:17687", AuthTokens.None);
await using var _ = driver;
var info = await driver.GetServerInfoAsync();
Console.WriteLine($"server agent: {info.Agent}, protocol: {info.ProtocolVersion}");

var (rows, _, _) = await driver.ExecutableQuery(
    "MATCH (t:Test {status:'failing'})-[:COVERS]->(s:Symbol)-[:CALLS*0..2]->(callee:Symbol)<-[:MODIFIES]-(c:Change)-[:MADE_IN]->(:Session)-[:RUN_BY]->(a:Agent) RETURN t.name AS test, callee.name AS suspect, a.name AS agent").ExecuteAsync();
foreach (var r in rows) Console.WriteLine($"trace: {r["test"]} -> {r["suspect"]} (last changed by {r["agent"]})");

// Path values come back as Neo4j driver IPath objects
var (prow, _, _) = await driver.ExecutableQuery("MATCH p = shortestPath((t:Test)-[*..8]-(a:Agent {name:'copilot'})) RETURN p").ExecuteAsync();
var path = prow[0]["p"].As<IPath>();
Console.WriteLine($"IPath: {path.Nodes.Count} nodes, {path.Relationships.Count} rels: " + string.Join(" > ", path.Nodes.Select(n => n.Labels[0])));

// The procedure AgentMemory uses today (deprecated on Relate, but does it run?)
try {
    var (v, _, _) = await driver.ExecutableQuery("CALL db.index.vector.queryNodes('mem_embed', 2, $q) YIELD node, score RETURN node.id AS id, score")
        .WithParameters(new { q = new[] { 0.85, 0.2, 0.05, 0.15 } }).ExecuteAsync();
    Console.WriteLine("db.index.vector.queryNodes: " + string.Join(", ", v.Select(x => $"{x["id"]}={x["score"].As<double>():F3}")));
} catch (Exception ex) { Console.WriteLine("vector proc failed: " + ex.Message[..Math.Min(200, ex.Message.Length)]); }
try {
    var (f, _, _) = await driver.ExecutableQuery("CALL db.index.fulltext.queryNodes('mem_text', 'retry') YIELD node, score RETURN node.id AS id, score").ExecuteAsync();
    Console.WriteLine("db.index.fulltext.queryNodes: " + string.Join(", ", f.Select(x => $"{x["id"]}={x["score"].As<double>():F3}")));
} catch (Exception ex) { Console.WriteLine("fulltext proc failed: " + ex.Message[..Math.Min(200, ex.Message.Length)]); }

// A write in an explicit transaction, then latency over Bolt
await using var session = driver.AsyncSession();
await session.ExecuteWriteAsync(async tx => { await tx.RunAsync("MERGE (a:Agent {name:'bolt-smoke'}) SET a.at = datetime()"); });
var sw = Stopwatch.StartNew(); const int N = 500;
for (int i = 0; i < N; i++) await driver.ExecutableQuery("MATCH (n) RETURN count(n) AS n").ExecuteAsync();
Console.WriteLine($"{N} Bolt round trips: {sw.Elapsed.TotalMilliseconds / N:F2} ms each");
