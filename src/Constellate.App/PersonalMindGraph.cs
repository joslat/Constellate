using System.Globalization;

namespace Constellate.App;

/// <summary>Whether this window can show a personal mind: a recording never can, a live workspace can when it was given
/// a home store. <see cref="Unusable"/> is a live workspace whose home folder was found unusable when it opened.</summary>
internal enum PersonalAvailability { Recording, NoHome, Unusable, Home }

/// <summary>What the window knows of the home store, for the Memory view's Personal scope and its promotion control.</summary>
internal sealed record PersonalMindState(PersonalAvailability Availability, string? Root = null, HomeSnapshot? Snapshot = null,
    bool Loading = false, string? Failure = null, bool Busy = false, bool Live = false, string? Notice = null, bool? WorkspaceRecorded = null)
{
    internal static readonly PersonalMindState Recording = new(PersonalAvailability.Recording);
    /// <summary>What the last "Keep as a personal rule…" did, shown beside the control while that revision is selected.</summary>
    internal (string Revision, string Text)? KeepNotice { get; init; }
    /// <summary>With <see cref="PersonalAvailability.Unusable"/>: the one sentence that says why the home store was not
    /// opened. The Personal scope, the graph and the disabled promotion control all show this same sentence.</summary>
    internal string? Reason { get; init; }
}

/// <summary>The words the app uses for the personal mind. A personal rule is kept and promoted by the owner; a read-only copy is
/// given to sessions in each workspace opened live (W5), and what a session received is said only where the ledger recorded it.</summary>
internal static class PersonalMindWords
{
    internal const string Unavailable = "Personal memory is unavailable in this workspace.";
    internal const string NotInRecording = "Personal rules are kept in a home store, by you, from a live workspace. " +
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
    internal const string StaysOutside = "The home store is outside this workspace's repository. Keeping these words changes nothing in the workspace.";
    internal const string RetractedHere = "In this workspace this rule is retracted for future delivery. Keeping it as a personal rule does not change that.";
    internal const string KeepTip = "Keep the selected rule's current words for yourself, in the home store. You confirm the exact words first.";
    internal const string RemoveTip = "Delete this personal rule and its instance references from the home store. You confirm first.";
    internal const string KeepRefused = "The workspace or the selected rule changed before you confirmed. Nothing was kept.";
    internal const string GivenToSessions = "Each workspace you open live gets a read-only copy for its sessions; where a workspace item uses " +
        "the same key, the workspace's item is given instead. The copy is never written to .mind/.";
    internal const string NotInThisVersion = "Not in this version: the Overseer proposes no promotion; nothing about a harness is kept here.";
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
    internal const string Subtitle = "Rules you chose to keep for yourself, read from the home store. This is not the workspace ledger.";
    internal const string Source = "Kept by you in the home store. Sessions are given read-only copies; a workspace item with the same key comes first.";
    internal const string HeadingTip = "The home store. It is not this workspace's ledger, and its folder is outside this workspace's repository.";
    internal const string RecordsWorkspaces = "Opening a workspace live records its name and folder in the home store. " +
        "This version has no control that removes a workspace entry.";
    internal const string HowCreated = "A home store is created there when a workspace is opened live or when you keep a rule.";
    internal const string NoStoreGraph = "There is no home store to draw.";

    internal static string KeptIn(string root) => "It will be kept in the home store at " + Folder(root) + ".";
    internal static string RemoveFrom(string root) => "This deletes the personal rule and its instance references from the home store at " + Folder(root) + ".";
    /// <summary>The whole folder, for the tooltip of a line that writes it short.</summary>
    internal static string FolderTip(string root) => "The home store's folder: " + root;
    /// <summary>A workspace's whole folder as the home store holds it, for the tooltip of its row.</summary>
    internal static string StoredFolderTip(string folder) => "Folder, as stored: " + folder;
    /// <summary>The whole folder that was given and is not used, for the tooltip of the sentence that says why.</summary>
    internal static string GivenFolderTip(string root) => "The home folder this workspace was given: " + root;

    /// <summary>The lines under the exact words in the confirmation of "Keep as a personal rule…".</summary>
    internal static string[] KeepNotes(string root, bool retracted) => retracted
        ? [KeptIn(root), StaysOutside, RetractedHere, GivenToSessions] : [KeptIn(root), StaysOutside, GivenToSessions];

    /// <summary>A folder as the screen writes it: one inside the profile folder is written from "~", so the account's
    /// name is not on screen. The whole path is in the tooltip of the line and, for a workspace, in its graph card.</summary>
    internal static string Folder(string path, string? profile = null)
    {
        profile ??= Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        try
        {
            if (!Path.IsPathFullyQualified(path) || !Path.IsPathFullyQualified(profile)) return path;
            var home = Path.GetFullPath(profile).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var full = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            // A drive or the file system's root is nobody's profile.
            var top = (Path.GetPathRoot(home) ?? "").TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (home.Length <= top.Length) return path;
            return HomeStore.IsWithin(full, home) ? "~" + full[home.Length..] : path;
        }
        catch (Exception error) when (error is not OutOfMemoryException) { return path; }
    }

    /// <summary>Why the home store was not opened for this workspace. One sentence, shown in the Personal scope, in its
    /// graph and beside the disabled "Keep as a personal rule…". Each reason is what the app checked when it opened.</summary>
    internal static string NotOpened(HomeProblem problem, string root) => "The home store was not opened: " + problem switch
    {
        HomeProblem.NotAbsolute => "its folder, “" + root + "”, is not an absolute path",
        HomeProblem.InsideWorkspace => "the home folder " + Folder(root) + " is inside this workspace's repository",
        HomeProblem.ContainsWorkspace => "this workspace's repository is inside the home folder " + Folder(root),
        HomeProblem.FileInTheWay => "a file stands where the home folder " + Folder(root) + ", or a folder above it, should be",
        HomeProblem.Redirected => "the home folder " + Folder(root) + ", or a folder above it, is a link or another redirected folder",
        _ => "the home folder " + Folder(root) + " could not be checked"
    } + ". Personal rules are neither read nor kept here.";

    /// <summary>What the Personal scope says when the home store's folder is missing or empty, in place of counts.</summary>
    internal static string NoStore(HomeSnapshot snapshot) => (snapshot.EmptyFolder
        ? "The home folder " + Folder(snapshot.Root) + " is empty: it holds no home store."
        : "The home folder " + Folder(snapshot.Root) + " does not exist, so there is no home store to read.") + " " + HowCreated;

    /// <summary>What the Personal scope shows, where it is kept and how much of it there is.</summary>
    internal static string Provenance(HomeSnapshot snapshot) =>
        "Personal mind · " + Count(snapshot.Items.Count, "personal rule") + " with " + Count(snapshot.Instances, "instance") + ", and " +
        Count(snapshot.Workspaces.Count, "workspace") + " seen, in the home store at " + Folder(snapshot.Root) +
        " · promoted by you · outside this workspace's repository · given to sessions as read-only copies";

    internal static string From(PersonalInstance instance) =>
        "From " + (instance.WorkspaceName ?? "a workspace whose name is not reported") + " · " + instance.Key + " · revision " + instance.Revision +
        " · promoted by you " + Time(instance.PromotedAt);

    internal static string Workspace(HomeWorkspace workspace) =>
        (workspace.Name ?? "name not reported") + " · " + (workspace.Path is { } path ? Folder(path) : "folder not reported") +
        " · last opened " + Time(workspace.LastOpenedAt);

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
                 ("Instances", item.Instances.Count.ToString(CultureInfo.InvariantCulture)), ("Given to sessions", Given(item)),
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

    /// <summary>What the workspaces that overlaid this item recorded about the sessions given it, as a card says it.</summary>
    internal static string Given(PersonalItem item) => item.Given.Count == 0 ? "not recorded by a workspace yet"
        : string.Join("; ", item.Given.Select(given => given.Sessions.ToString(CultureInfo.InvariantCulture) + " in " +
            (given.WorkspaceName ?? "a workspace whose name is not reported") + ", recorded " + PersonalMindWords.Time(given.RecordedAt)));

    /// <summary>The start of the sentence, as a node's short label. The whole sentence is in the node's card.</summary>
    internal static string Label(string words)
    {
        var line = ReplayLabels.TaskBrief(words);
        if (line.Length <= 36) return line;
        return line[..(char.IsHighSurrogate(line[35]) ? 35 : 36)] + "…";
    }
}
