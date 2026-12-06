using System.Globalization;

namespace Constellate.App;

/// <summary>Whether this window can show a personal mind: a recording never can, a live workspace can when it was given a home store.</summary>
internal enum PersonalAvailability { Recording, NoHome, Home }

/// <summary>What the window knows of the home store, for the Memory view's Personal scope and its promotion control.</summary>
internal sealed record PersonalMindState(PersonalAvailability Availability, string? Root = null, HomeSnapshot? Snapshot = null,
    bool Loading = false, string? Failure = null, bool Busy = false, bool Live = false, string? Notice = null, bool? WorkspaceRecorded = null)
{
    internal static readonly PersonalMindState Recording = new(PersonalAvailability.Recording);
    /// <summary>What the last "Keep as a personal rule…" did, shown beside the control while that revision is selected.</summary>
    internal (string Revision, string Text)? KeepNotice { get; init; }
}

/// <summary>The words the app uses for the personal mind. A personal rule is kept and promoted by the owner; no word
/// here says that an agent received it.</summary>
internal static class PersonalMindWords
{
    internal const string Unavailable = "Personal memory is unavailable in this workspace.";
    internal const string NotInRecording = "Personal rules are kept in a home store on your own machine, by you, from a live workspace. " +
        "A recording holds none and never opens or creates that store.";
    internal const string NotInRecordingGraph = "Personal memory is not part of a recording.";
    internal const string NoHome = "This workspace was opened without a home store, so personal rules are neither read nor kept here.";
    internal const string NoHomeGraph = "This workspace was opened without a home store.";
    internal const string Reading = "Reading the home store…";
    internal const string ReadFailed = "The home store could not be read. Nothing in it was changed.";
    internal const string Empty = "No personal rules yet.";
    internal const string HowToKeep = "To keep one, choose the Workspace scope, select a rule you approved in your own words, and choose “" + Keep + "”.";
    internal const string Keep = "Keep as a personal rule…";
    internal const string KeepTitle = "Keep as a personal rule";
    internal const string KeepConfirm = "Keep these words";
    internal const string Cancel = "Cancel";
    internal const string StaysHere = "It stays on this machine and never enters the repository.";
    internal const string NotGivenYet = "Sessions are not given personal rules yet.";
    internal const string NotInThisVersion = "Not in this version: personal rules are not overlaid into a workspace and are not given to sessions; " +
        "the Overseer proposes no promotion; nothing about a harness is kept here.";
    internal const string RecordingReason = "Personal rules are kept from a live workspace, not from a recording.";
    internal const string NoHomeReason = "This workspace was opened without a home store, so a rule cannot be kept as personal here.";
    internal const string NotLiveReason = "Return to Live to keep a rule as personal.";
    internal const string Kept = "Kept as a personal rule in the home store.";
    internal const string InstanceAdded = "Kept. These words are now the personal rule’s words; its earlier words stay in the home store as history.";
    internal const string AlreadyKept = "This revision is already kept as a personal rule. Nothing was added.";
    internal const string KeepFailed = "The rule was not kept: the home store could not be written.";
    internal const string Remove = "Remove…";
    internal const string RemoveTitle = "Remove this personal rule";
    internal const string RemoveConfirm = "Remove from the home store";
    internal const string RemoveLeavesWorkspace = "The rule in the workspace it came from is not changed.";
    internal const string Removed = "Personal rule removed from the home store.";
    internal const string RemoveMissing = "The home store no longer held that personal rule. Nothing was removed.";
    internal const string RemoveFailed = "The personal rule was not removed: the home store could not be written.";
    internal const string RulesHeading = "PERSONAL RULES · PROMOTED BY YOU";
    internal const string WorkspacesHeading = "Workspaces this home has seen";
    internal const string NoWorkspaces = "No workspace is recorded in this home store.";
    internal const string WorkspaceNotRecorded = "This workspace could not be recorded in the home store.";
    internal const string ReadAgain = "Read again";
    internal const string Heading = "Your personal rules";
    internal const string Subtitle = "Rules you chose to keep for yourself, read from the home store on this machine. This is not the workspace ledger.";
    internal const string Source = "Kept by you in the home store. No session is given these rules.";
    internal const string HeadingTip = "The home store on this machine. It is not this workspace's ledger and it is not in any repository.";

    internal static string KeptIn(string root) => "It will be kept in the home store at " + root + ".";
    internal static string RemoveFrom(string root) => "This deletes the personal rule and its instance references from the home store at " + root + ".";

    /// <summary>What the Personal scope shows, where it is kept and how much of it there is.</summary>
    internal static string Provenance(HomeSnapshot snapshot) =>
        "Personal mind · " + Count(snapshot.Items.Count, "personal rule") + " with " + Count(snapshot.Instances, "instance") + ", and " +
        Count(snapshot.Workspaces.Count, "workspace") + " seen, in the home store at " + snapshot.Root +
        " · promoted by you · kept on this machine · not in any repository · not given to sessions yet";

    internal static string From(PersonalInstance instance) =>
        "From " + (instance.WorkspaceName ?? "a workspace whose name is not reported") + " · " + instance.Key + " · revision " + instance.Revision +
        " · promoted by you " + Time(instance.PromotedAt);

    internal static string Workspace(HomeWorkspace workspace) =>
        (workspace.Name ?? "name not reported") + " · " + (workspace.Path ?? "folder not reported") + " · last opened " + Time(workspace.LastOpenedAt);

    /// <summary>A stored time as the screen writes it; a missing one is "not reported".</summary>
    internal static string Time(string? stored) => stored is null ? "not reported"
        : DateTimeOffset.TryParse(stored, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var at)
            ? at.ToUniversalTime().ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture) : stored;

    private static string Count(int value, string noun) => value.ToString(CultureInfo.InvariantCulture) + " " + noun + (value == 1 ? "" : "s");
}

/// <summary>Projects what the home store answered into the Memory graph: personal rules, the revisions they were promoted
/// from, and the workspaces this home has seen. Every node and relationship is one the store holds.</summary>
internal static class PersonalMindGraph
{
    internal const string HasInstance = "HAS_INSTANCE";
    internal const string FromWorkspace = "FROM_WORKSPACE";
    internal const string HasInstanceDescription = "Stored in the home store: the personal rule keeps a reference to this revision as you promoted it.";
    internal const string FromWorkspaceDescription = "Stored in the home store: the promoted revision came from this workspace's ledger.";

    internal static IReadOnlyDictionary<string, string> Relationships { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [HasInstance] = HasInstanceDescription,
        [FromWorkspace] = FromWorkspaceDescription
    };

    internal static IReadOnlyList<(MemoryGraphKind Kind, string Label)> NodeKinds { get; } =
    [
        (MemoryGraphKind.PersonalItem, "Personal rule · a sentence you chose to keep, stored word for word"),
        (MemoryGraphKind.Instance, "Promoted revision · the rule key, revision and words it came from, as stored"),
        (MemoryGraphKind.Workspace, "Workspace · one this home has seen, stored with its name and folder")
    ];

    internal static MemoryGraph Create(HomeSnapshot snapshot)
    {
        var nodes = new Dictionary<MemoryGraphKey, MemoryGraphNode>();
        var edges = new List<MemoryGraphEdge>();
        foreach (var workspace in snapshot.Workspaces)
        {
            var key = new MemoryGraphKey(MemoryGraphKind.Workspace, workspace.Id);
            nodes.TryAdd(key, new(key, workspace.Name ?? workspace.Id, null,
                [("Workspace identity", workspace.Id), ("Folder", workspace.Path ?? "not reported"),
                 ("Last opened", PersonalMindWords.Time(workspace.LastOpenedAt)), ("Basis", "stored in the home store")]));
        }
        foreach (var item in snapshot.Items)
        {
            var key = new MemoryGraphKey(MemoryGraphKind.PersonalItem, item.Id);
            nodes.TryAdd(key, new(key, Label(item.Words), item.Words,
                [("Home store identity", item.Id), ("Promoted by you", PersonalMindWords.Time(item.PromotedAt)),
                 ("Instances", item.Instances.Count.ToString(CultureInfo.InvariantCulture)), ("Given to sessions", "no, not in this version"),
                 ("Basis", "stored in the home store")]));
            foreach (var instance in item.Instances)
            {
                var promoted = new MemoryGraphKey(MemoryGraphKind.Instance, instance.Id);
                nodes.TryAdd(promoted, new(promoted, instance.Key + " · " + instance.Revision, instance.Words,
                    [("Rule key", instance.Key), ("Revision", instance.Revision), ("From workspace", instance.WorkspaceName ?? "name not reported"),
                     ("Promoted by you", PersonalMindWords.Time(instance.PromotedAt)), ("Basis", "stored in the home store")]));
                edges.Add(new(HasInstance, key, promoted) { Description = HasInstanceDescription });
                var workspace = new MemoryGraphKey(MemoryGraphKind.Workspace, instance.Workspace);
                if (nodes.ContainsKey(workspace)) edges.Add(new(FromWorkspace, promoted, workspace) { Description = FromWorkspaceDescription });
            }
        }
        return MemoryGraph.Create(nodes.Values, edges, null);
    }

    /// <summary>The start of the sentence, as a node's short label. The whole sentence is in the node's card.</summary>
    internal static string Label(string words)
    {
        var line = ReplayLabels.TaskBrief(words);
        if (line.Length <= 36) return line;
        return line[..(char.IsHighSurrogate(line[35]) ? 35 : 36)] + "…";
    }
}
