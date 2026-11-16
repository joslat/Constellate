using Constellate.Contracts;
using Neo4j.Driver;

namespace Constellate.Store.Relate;

public sealed record TaskBootstrap(string Id, string Goal);
public sealed record HarnessBootstrap(HarnessId Harness, string Name);
public sealed record WorkspaceBootstrap(string Name, IReadOnlyList<TaskBootstrap> Tasks, IReadOnlyList<HarnessBootstrap> Harnesses);

public sealed partial class RelateMindStore
{
    private async Task InitializeWorkspaceAsync(WorkspaceBootstrap bootstrap, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(bootstrap.Name) || bootstrap.Name.Length > ContractLimits.MaxIdentifierLength
            || bootstrap.Tasks.Any(task => string.IsNullOrWhiteSpace(task.Goal) || task.Goal.Length > ContractLimits.MaxRevisionTextLength)
            || bootstrap.Harnesses.Any(harness => string.IsNullOrWhiteSpace(harness.Name) || harness.Name.Length > ContractLimits.MaxIdentifierLength)
            || bootstrap.Tasks.Select(task => task.Id).Distinct(StringComparer.Ordinal).Count() != bootstrap.Tasks.Count
            || bootstrap.Harnesses.Select(harness => harness.Harness).Distinct().Count() != bootstrap.Harnesses.Count)
            throw Error(MindStoreError.InvalidInput, "Invalid workspace bootstrap configuration.");
        foreach (var task in bootstrap.Tasks) SceneEventValidation.Identifier(task.Id);
        await WriteAsync(async tx =>
        {
            // Verify all configured metadata before any mutation. No rule/HEAD can be created here.
            var workspace = await Rows(tx, "MATCH (w:Workspace {id:$id}) RETURN w.name AS name", new { id = options.Workspace });
            if (workspace.Any(row => row["name"].As<string>() != bootstrap.Name))
                throw Error(MindStoreError.Conflict, "Configured workspace name conflicts with stored metadata.");
            foreach (var task in bootstrap.Tasks)
            {
                var rows = await Rows(tx, "MATCH (t:Task {id:$id}) RETURN t.goal AS goal", new { id = task.Id });
                if (rows.Any(row => row["goal"].As<string>() != task.Goal)) throw Error(MindStoreError.Conflict, "Configured task conflicts with stored metadata.");
            }
            foreach (var harness in bootstrap.Harnesses)
            {
                var rows = await Rows(tx, "MATCH (h:Harness {id:$id}) RETURN h.name AS name", new { id = HarnessKey(harness.Harness) });
                if (rows.Any(row => row["name"].As<string>() != harness.Name)) throw Error(MindStoreError.Conflict, "Configured harness conflicts with stored metadata.");
            }
            await Run(tx, "MERGE (w:Workspace {id:$id}) ON CREATE SET w.name=$name", new { id = options.Workspace, name = bootstrap.Name });
            foreach (var task in bootstrap.Tasks)
                await Run(tx, "MATCH (w:Workspace {id:$workspace}) MERGE (t:Task {id:$id}) ON CREATE SET t.goal=$goal MERGE (w)-[:HAS_TASK]->(t)", new { workspace = options.Workspace, id = task.Id, goal = task.Goal });
            foreach (var harness in bootstrap.Harnesses)
                await Run(tx, "MERGE (h:Harness {id:$id}) ON CREATE SET h.name=$name", new { id = HarnessKey(harness.Harness), name = harness.Name });
            return true;
        }, ct);
    }
}
