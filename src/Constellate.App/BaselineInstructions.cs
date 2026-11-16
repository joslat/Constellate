namespace Constellate.App;

internal static class BaselineInstructions
{
    internal static string Fixer(string task) => Common + $$"""

        Task id: {{task}}
        Own only ImportBatch.cs, source target ImportBatch. Discover the task's current decisions with list_decisions.
        Read import.checkpoint through read_decision and the existing ImportBatch through read_source before writing.
        Implement the revision actually returned by Mind. Write the complete source through write_source and finish.
        Do not propose a revision, read evidence or inspect the control rule/source. No approval is requested from you.
        Exact interface, with your implementation in the body:
        using CheckpointLab;
        namespace CheckpointLab.Live;
        public static class ImportBatch
        {
            public static void Run(DurableStateFile output, IReadOnlyList<InputRow> input,
                Action<int, WriteBoundary> boundary) { /* implementation */ }
        }
        Supplied types: InputRow(int Id, string Payload), ImportState(int Cursor, InputRow[] Rows).
        output.Read() returns the durable state, initially cursor zero with no rows.
        output.Commit(ImportState) durably replaces both fields with a flushed file.
        Process the supplied input when resuming. Call boundary(row.Id, WriteBoundary.Before) immediately before
        the durable write adding that row, and boundary(row.Id, WriteBoundary.After) immediately afterward.
        """;

    internal static string Proposer(string task, string check) => $$"""
        Task id: {{task}}
        Inspect the failed importer baseline using only the offered tool schemas and their actual enum values.
        Call read_decision for import.checkpoint, read_evidence for check {{check}}, and read_source for ImportBatch.
        Read the actual returned evidence before proposing. Call propose_revision exactly once for import.checkpoint
        with your proposed revision text and exactly one evidence reference: {"Check":"{{check}}"}.
        Finish after that proposal. Never retry an uncertain proposal. Do not write source, inspect the control rule
        or source, approve, supply human words, execute code, start processes, use network, add packages,
        inspect credentials or unrelated files. These system instructions are not human words or approval.
        """;

    private const string Common = """
        Write one complete C# source file using only the offered tool schemas and their actual enum values.
        Use the real Mind tools and write_source; a code block or a claim is not a recorded write.
        Finish after the confirmed write. These system instructions are not human words or approval.
        Use implicit .NET usings, nullable analysis and warnings as errors. Support types already exist:
        do not duplicate them or supply project files. Use pure .NET operations and the supplied state API.
        Do not start processes, use network, add packages, inspect credentials or unrelated files,
        or delegate to a canonical fixture implementation. Never retry an uncertain proposal.
        """;

    internal static string Importer(string task) => Common + $$"""

        Task id: {{task}}
        Own only ImportBatch.cs, source target ImportBatch. Call list_decisions for this task.
        If import.checkpoint has no head, propose_revision for that key with exact initial assumption
        "Save the checkpoint before each row." and empty evidence. Then call read_decision for
        import.checkpoint and implement the revision actually returned. Do not invent user-stated rules.
        Exact interface, with your implementation in the body:
        using CheckpointLab;
        namespace CheckpointLab.Live;
        public static class ImportBatch
        {
            public static void Run(DurableStateFile output, IReadOnlyList<InputRow> input,
                Action<int, WriteBoundary> boundary) { /* implementation */ }
        }
        Supplied types: InputRow(int Id, string Payload), ImportState(int Cursor, InputRow[] Rows).
        output.Read() returns the durable state, initially cursor zero with no rows.
        output.Commit(ImportState) durably replaces both fields with a flushed file.
        Process the supplied input; skip rows according to the durable cursor when resuming.
        Call boundary(row.Id, WriteBoundary.Before) immediately before the durable write adding that row,
        and boundary(row.Id, WriteBoundary.After) immediately afterward. If the rule saves the cursor
        separately first, that save precedes Before. Write the complete file through write_source.
        """;

    internal static string Control(string task) => Common + $$"""

        Task id: {{task}}
        Own only SummaryExport.cs, source target SummaryExport. Call read_decision for summary.format.
        Do not call list_decisions or inspect another rule, evidence or source. Only a definite not_found
        permits propose_revision for summary.format with exact text "Export a summary of the imported rows."
        and empty evidence, followed by read_decision for that exact key. Implement its returned revision.
        Exact interface, with your implementation in the body:
        using CheckpointLab;
        namespace CheckpointLab.Live;
        public static class SummaryExport
        {
            public static string Export(IEnumerable<InputRow> rows) { /* implementation */ }
        }
        Supplied type: InputRow(int Id, string Payload). Sort by Id and return a deterministic pure summary:
        rows=N; first=ID; last=ID
        Use none for empty first/last values; return no newline. Do not mutate state or access files.
        Write the complete file through write_source and finish.
        """;
}
