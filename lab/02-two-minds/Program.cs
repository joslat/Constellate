using System.Diagnostics;
using System.Runtime.InteropServices;

static unsafe partial class Native
{
    const string Lib = "relate_ffi";
    [LibraryImport(Lib)] public static partial void relate_free_string(nint s);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial int relate_database_open(string uri, out nint db, out nint err);
    [LibraryImport(Lib)] public static partial int relate_database_close(nint db);
    [LibraryImport(Lib)] public static partial int relate_connect_namespace(nint db, nint name, out nint conn, out nint err);
    [LibraryImport(Lib)] public static partial int relate_disconnect(nint conn);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial int relate_query_params(nint conn, string cypher, nint prms, out nint result, out nint err);
    [LibraryImport(Lib)] public static partial long relate_column_count(nint r);
    [LibraryImport(Lib)] public static partial long relate_row_count(nint r);
    [LibraryImport(Lib)] public static partial nint relate_value_at(nint r, long row, long col);
    [LibraryImport(Lib)] public static partial int relate_value_kind(nint v);
    [LibraryImport(Lib)] public static partial int relate_value_int(nint v, out long o);
    [LibraryImport(Lib)] public static partial nint relate_value_string(nint v, out nuint len);
    [LibraryImport(Lib)] public static partial double relate_result_elapsed_ms(nint r);
    [LibraryImport(Lib)] public static partial void relate_destroy_result(nint r);
}

static class P
{
    static string? Str(nint p) => p == 0 ? null : Marshal.PtrToStringUTF8(p);
    static void Check(int status, nint err, string what)
    {
        if (status != 0) { var m = Str(err); if (err != 0) Native.relate_free_string(err); throw new Exception($"{what} failed ({status}): {m}"); }
    }
    static nint Q(nint conn, string q) { Check(Native.relate_query_params(conn, q, 0, out var r, out var e), e, q); return r; }
    static void Run(nint conn, string q) { Native.relate_destroy_result(Q(conn, q)); }
    static string Cell(nint r, long row, long col)
    {
        var v = Native.relate_value_at(r, row, col);
        if (Native.relate_value_int(v, out var n) == 0) return n.ToString();
        var s = Str(Native.relate_value_string(v, out _)); return s ?? "(kind " + Native.relate_value_kind(v) + ")";
    }
    static void Show(nint conn, string title, string q)
    {
        var r = Q(conn, q); long rows = Native.relate_row_count(r), cols = Native.relate_column_count(r);
        Console.WriteLine($"-- {title}: {rows} row(s), engine {Native.relate_result_elapsed_ms(r):F3} ms");
        for (long i = 0; i < rows; i++) { var parts = new List<string>(); for (long c = 0; c < cols; c++) parts.Add(Cell(r, i, c)); Console.WriteLine("   " + string.Join(" | ", parts)); }
        Native.relate_destroy_result(r);
    }
    static void Main(string[] args)
    {
        // 1. Two DIRECTORY stores open at once in one process: workspace mind and personal mind
        Check(Native.relate_database_open(args[0], out var ws, out var e1), e1, "open workspace");
        Check(Native.relate_database_open(args[1], out var me, out var e2), e2, "open personal");
        Check(Native.relate_connect_namespace(ws, 0, out var cw, out var e3), e3, "connect ws");
        Check(Native.relate_connect_namespace(me, 0, out var cp, out var e4), e4, "connect personal");
        Console.WriteLine("two directory stores open in one process");

        Run(cp, "CREATE (:Habit {key:'retry-policy', text:'Prefer exponential backoff with jitter', seen_in:3})");
        Run(cp, "CREATE (:Habit {key:'test-first', text:'Write the failing test before the fix', seen_in:5})");
        Show(cp, "personal mind", "MATCH (h:Habit) RETURN h.key, h.seen_in ORDER BY h.key");

        // 2. Overlay: copy personal items into the working store, marked with their origin
        var r = Q(cp, "MATCH (h:Habit) RETURN h.key, h.text"); long n = Native.relate_row_count(r);
        var sw = Stopwatch.StartNew();
        for (long i = 0; i < n; i++)
        {
            string k = Cell(r, i, 0).Replace("'", "\\'"), t = Cell(r, i, 1).Replace("'", "\\'");
            Run(cw, $"MERGE (h:Habit {{key:'{k}'}}) SET h.text='{t}', h.origin='personal', h.readonly=true");
        }
        sw.Stop(); Native.relate_destroy_result(r);
        Console.WriteLine($"overlay of {n} personal items into the working store: {sw.Elapsed.TotalMilliseconds:F2} ms");

        // 3. One statement in the working store now spans workspace and personal knowledge
        Show(cw, "one statement across both scopes",
            "MATCH (d:Decision) WITH count(d) AS decisions MATCH (h:Habit {origin:'personal'}) RETURN decisions, count(h) AS habits");

        // 4. Wait-for graph and deadlock detection, on a scratch store
        Check(Native.relate_database_open(":memory:", out var mem, out var e5), e5, "open memory");
        Check(Native.relate_connect_namespace(mem, 0, out var cm, out var e6), e6, "connect mem");
        Run(cm, @"CREATE (a:Session {id:'A'}),(b:Session {id:'B'}),(c:Session {id:'C'}),(d:Session {id:'D'}),
                  (t1:Task {id:'T1', status:'open'}),(t2:Task {id:'T2', status:'open'}),(t3:Task {id:'T3', status:'open'}),(t4:Task {id:'T4', status:'done'}),
                  (a)-[:CLAIMED]->(t1),(b)-[:CLAIMED]->(t2),(c)-[:CLAIMED]->(t3),(d)-[:CLAIMED]->(t4),
                  (t1)-[:DEPENDS_ON]->(t2),(t2)-[:DEPENDS_ON]->(t1),(t3)-[:DEPENDS_ON]->(t1),(t3)-[:DEPENDS_ON]->(t4)");
        Show(cm, "who waits on whom",
            @"MATCH (s:Session)-[:CLAIMED]->(:Task)-[:DEPENDS_ON]->(t:Task)<-[:CLAIMED]-(h:Session)
              WHERE t.status <> 'done' RETURN s.id AS waiting, h.id AS on_whom, t.id AS for_task ORDER BY waiting");
        try {
            Show(cm, "deadlock, quantified path with the same node at both ends",
                @"MATCH p = (s:Session) ((x:Session)-[:CLAIMED]->(:Task)-[:DEPENDS_ON]->(t:Task WHERE t.status <> 'done')<-[:CLAIMED]-(y:Session)){1,6} (s)
                  RETURN s.id AS in_cycle, length(p) AS hops ORDER BY in_cycle");
        } catch (Exception ex) { Console.WriteLine("   QPP equijoin form refused: " + ex.Message); }
        try {
            Show(cm, "deadlock, quantified path with an end filter",
                @"MATCH (s:Session) ((x:Session)-[:CLAIMED]->(:Task)-[:DEPENDS_ON]->(t:Task WHERE t.status <> 'done')<-[:CLAIMED]-(y:Session)){1,6} (e:Session)
                  WHERE e = s RETURN DISTINCT s.id AS in_cycle ORDER BY in_cycle");
        } catch (Exception ex) { Console.WriteLine("   QPP filter form refused: " + ex.Message); }

        Native.relate_disconnect(cw); Native.relate_disconnect(cp); Native.relate_disconnect(cm);
        Native.relate_database_close(ws); Native.relate_database_close(me); Native.relate_database_close(mem);
        Console.WriteLine("closed cleanly");
    }
}
