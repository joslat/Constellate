using System.Diagnostics;
using System.Runtime.InteropServices;

// Minimal P/Invoke over Relate's typed C ABI (relate.h, ABI v2). Smoke test only.
static unsafe partial class Native
{
    const string Lib = "relate_ffi";
    [LibraryImport(Lib)] public static partial int relate_abi_version();
    [LibraryImport(Lib)] public static partial void relate_free_string(nint s);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial int relate_database_open(string uri, out nint db, out nint err);
    [LibraryImport(Lib)] public static partial int relate_database_close(nint db);
    [LibraryImport(Lib)] public static partial int relate_connect_namespace(nint db, nint name, out nint conn, out nint err);
    [LibraryImport(Lib)] public static partial int relate_disconnect(nint conn);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial int relate_query_params(nint conn, string cypher, nint prms, out nint result, out nint err);
    [LibraryImport(Lib)] public static partial long relate_column_count(nint r);
    [LibraryImport(Lib)] public static partial long relate_row_count(nint r);
    [LibraryImport(Lib)] public static partial nint relate_column_name(nint r, long col);
    [LibraryImport(Lib)] public static partial nint relate_value_at(nint r, long row, long col);
    [LibraryImport(Lib)] public static partial int relate_value_kind(nint v);
    [LibraryImport(Lib)] public static partial int relate_value_int(nint v, out long o);
    [LibraryImport(Lib)] public static partial nint relate_value_string(nint v, out nuint len);
    [LibraryImport(Lib)] public static partial nint relate_result_plan_json(nint r);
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
    static nint Query(nint conn, string q)
    {
        Check(Native.relate_query_params(conn, q, 0, out var r, out var e), e, q);
        return r;
    }
    static void Main(string[] args)
    {
        Console.WriteLine($"ABI version: {Native.relate_abi_version()}");
        // Two independent stores open in ONE process: a directory store and :memory:
        Check(Native.relate_database_open(args[0], out var db1, out var e1), e1, "open dir");
        Check(Native.relate_database_open(":memory:", out var db2, out var e2), e2, "open memory");
        Check(Native.relate_connect_namespace(db1, 0, out var c1, out var e3), e3, "connect 1");
        Check(Native.relate_connect_namespace(db2, 0, out var c2, out var e4), e4, "connect 2");

        var w = Query(c2, "UNWIND range(1,1000) AS i CREATE (:N {i:i})"); Native.relate_destroy_result(w);
        var r2 = Query(c2, "MATCH (n:N) RETURN count(n) AS n");
        Native.relate_value_int(Native.relate_value_at(r2, 0, 0), out var cnt);
        Console.WriteLine($":memory: store -> {cnt} nodes"); Native.relate_destroy_result(r2);

        var r1 = Query(c1, "MATCH (a:Agent)<-[:RUN_BY]-(s:Session) RETURN a.name AS agent, count(s) AS sessions ORDER BY agent");
        long rows = Native.relate_row_count(r1), cols = Native.relate_column_count(r1);
        Console.WriteLine($"directory store -> {rows} rows x {cols} cols, engine elapsed {Native.relate_result_elapsed_ms(r1):F3} ms");
        for (long i = 0; i < rows; i++)
        {
            var name = Str(Native.relate_value_string(Native.relate_value_at(r1, i, 0), out _));
            Native.relate_value_int(Native.relate_value_at(r1, i, 1), out var n);
            Console.WriteLine($"  {name}: {n}");
        }
        Native.relate_destroy_result(r1);

        var rp = Query(c1, "PROFILE MATCH (t:Test)-[:COVERS]->(s:Symbol) RETURN t.name, s.name");
        var plan = Str(Native.relate_result_plan_json(rp)) ?? "(null)";
        Console.WriteLine($"plan json ({plan.Length} chars): {plan[..Math.Min(160, plan.Length)]}...");
        Native.relate_destroy_result(rp);

        // Latency of a small polling query through the C ABI
        var sw = Stopwatch.StartNew(); const int N = 2000;
        for (int i = 0; i < N; i++) { var r = Query(c1, "MATCH (n) RETURN count(n) AS n"); Native.relate_destroy_result(r); }
        sw.Stop();
        Console.WriteLine($"{N} in-process queries: {sw.Elapsed.TotalMilliseconds / N * 1000:F1} microseconds each");

        Native.relate_disconnect(c1); Native.relate_disconnect(c2);
        Native.relate_database_close(db1); Native.relate_database_close(db2);
        Console.WriteLine("closed cleanly");
    }
}
