// The official Neo4j driver for .NET against `relate serve` over Bolt.
// Arguments: <bolt uri> <user> <password> <path to stale.cypher>
// The store must hold ../seed.cypher (the checkpoint story).
using Neo4j.Driver;
using System.Diagnostics;
using System.Reflection;

var uri = args.Length > 0 ? args[0] : "bolt://127.0.0.1:17688";
var user = args.Length > 1 ? args[1] : "constellate";
var pass = args.Length > 2 ? args[2] : "lab-only";
var staleQuery = File.ReadAllText(args.Length > 3 ? args[3] : "../stale.cypher");

#if DRIVER5
// Driver 5.x opens a dual-stack socket unless told otherwise. This switch lets the test run on a machine without IPv6.
var driver = GraphDatabase.Driver(uri, AuthTokens.Basic(user, pass), o => o.WithIpv6Enabled(Environment.GetEnvironmentVariable("BOLT_IPV6") != "0"));
#else
var driver = GraphDatabase.Driver(uri, AuthTokens.Basic(user, pass));
#endif
await using var _ = driver;

var info = await driver.GetServerInfoAsync();
var driverVersion = typeof(GraphDatabase).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0];
Console.WriteLine($"driver {driverVersion} | .NET {Environment.Version} | {System.Runtime.InteropServices.RuntimeInformation.OSDescription} | server agent: {info.Agent} | protocol: {info.ProtocolVersion}");

// 1. The headline query with a parameter: who still holds a superseded revision.
var (stale, _, _) = await driver.ExecutableQuery(staleQuery).WithParameters(new { key = "import.checkpoint" }).ExecuteAsync();
foreach (var r in stale)
    Console.WriteLine($"1 stale: {r["session"]} {r["role"]} holds {r["holds"]} via {r["packet"]}, produced [{string.Join(",", r["produced"].As<List<string>>())}]");

// 2. A write in a managed transaction, then typed values read back.
await using var session = driver.AsyncSession(o => o.WithDatabase("neo4j"));
var key = await session.ExecuteWriteAsync(async tx =>
{
    var c = await tx.RunAsync("MERGE (d:Decision {key:$k}) SET d.touched = datetime() RETURN d.key AS key", new { k = "import.checkpoint" });
    return (await c.SingleAsync())["key"].As<string>();
});
var (rows, _, _) = await driver.ExecutableQuery("MATCH (d:Decision {key:$k})-[:HEAD]->(r:Revision) RETURN r.text AS text, r.at AS at").WithParameters(new { k = key }).ExecuteAsync();
Console.WriteLine($"2 head: {rows[0]["text"]} | at is {rows[0]["at"].GetType().Name} = {rows[0]["at"].As<ZonedDateTime>()}");

// 3. An explicit transaction that is rolled back leaves nothing.
await using (var s2 = driver.AsyncSession())
{
    var tx = await s2.BeginTransactionAsync();
    await (await tx.RunAsync("CREATE (:Tmp {n:1})")).ConsumeAsync();
    await tx.RollbackAsync();
}
var (r2, _, _) = await driver.ExecutableQuery("MATCH (t:Tmp) RETURN count(t) AS n").ExecuteAsync();
Console.WriteLine($"3 rollback leaves Tmp count = {r2[0]["n"]}");

// 4. The unique constraint is enforced through the driver.
try { await driver.ExecutableQuery("CREATE (:Revision {id:'checkpoint-r2'})").ExecuteAsync(); Console.WriteLine("4 constraint NOT enforced"); }
catch (Exception ex) { Console.WriteLine("4 constraint enforced: " + ex.GetType().Name); }

// 5. Two writes to the same node at once.
var q = "MATCH (d:Decision {key:'import.checkpoint'}) SET d.n = coalesce(d.n,0)+1";
try
{
    await Task.WhenAll(driver.ExecutableQuery(q).ExecuteAsync(), driver.ExecutableQuery(q).ExecuteAsync());
    var (r3, _, _) = await driver.ExecutableQuery("MATCH (d:Decision {key:'import.checkpoint'}) RETURN d.n AS n").ExecuteAsync();
    Console.WriteLine($"5 two concurrent writes both applied, n = {r3[0]["n"]}");
}
catch (Exception ex) { Console.WriteLine("5 concurrent write: " + ex.GetType().Name + ": " + ex.Message[..Math.Min(120, ex.Message.Length)]); }
await driver.ExecutableQuery("MATCH (d:Decision {key:'import.checkpoint'}) REMOVE d.n, d.touched").ExecuteAsync();

// 6. Latency of a small read.
var sw = Stopwatch.StartNew(); const int N = 300;
for (int i = 0; i < N; i++)
    await driver.ExecutableQuery("MATCH (d:Decision {key:$k})-[:HEAD]->(r) RETURN r.id AS id").WithParameters(new { k = "import.checkpoint" }).ExecuteAsync();
Console.WriteLine($"6 {N} Bolt round trips from .NET: {sw.Elapsed.TotalMilliseconds / N:F2} ms each");
