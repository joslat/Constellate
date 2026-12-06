using System.Reflection;
using Constellate.Store.Relate;
using Neo4j.Driver;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// The home store on its own: where it is by default, what it holds after each act, and that every statement that
/// writes it is a constant with parameters. Every test uses a temporary home folder that it creates and removes; the
/// profile's own folder is named here as a string and never opened.
/// </summary>
public sealed class HomeStoreTests
{
    private const string Workspace = "live:0123456789abcdef0123456789abcdef";
    private const string Words = "Save each row and its checkpoint together.";
    private const string LaterWords = "Save each row and its checkpoint in one transaction.";

    [Fact]
    public void TheDefaultFolderIsDotConstellateHomeInTheProfileAndOnlyTheLiveDesktopUsesIt()
    {
        var profile = Path.Combine(Path.GetTempPath(), "a-profile-that-is-never-created-" + Guid.NewGuid().ToString("N"));
        Assert.Equal(Path.Combine(profile, ".constellate", "home"), HomeStore.DefaultRoot(profile));
        Assert.Equal(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".constellate", "home"), HomeStore.DefaultRoot());
        Assert.EndsWith(Path.Combine(".constellate", "home"), HomeStore.DefaultRoot(), StringComparison.Ordinal);
        // Naming the folder creates nothing.
        Assert.False(Directory.Exists(profile));

        using var paths = new LiveWorkspaceTests.Paths();
        // A live workspace opened without a home folder has none: only the interactive desktop supplies the default.
        Assert.Null(paths.Options.HomeRoot);
        var asked = 0;
        string Default() { asked++; return HomeStore.DefaultRoot(profile); }
        var live = AppLaunchOptions.Parse(["--live", "--dotnet", paths.Options.DotnetPath, "--live-root", paths.Root]);
        Assert.Null(live.Live!.HomeRoot);
        Assert.Equal(HomeStore.DefaultRoot(profile), Program.WithHome(live, Default).Live!.HomeRoot);
        var chosen = Path.Combine(paths.Root, "chosen-home");
        var named = AppLaunchOptions.Parse(["--live", "--dotnet", paths.Options.DotnetPath, "--live-root", paths.Root, "--home-root", chosen]);
        Assert.Equal(chosen, named.Live!.HomeRoot);
        // The folder is in the owner's profile: the options never write it into a report.
        var written = System.Text.Json.JsonSerializer.Serialize(named.Live);
        Assert.Contains("DotnetPath", written, StringComparison.Ordinal);
        Assert.DoesNotContain("chosen-home", written, StringComparison.Ordinal);
        Assert.DoesNotContain("HomeRoot", written, StringComparison.OrdinalIgnoreCase);
        Assert.Same(named, Program.WithHome(named, Default));
        // The startup verification and a recording never get a home store, and cannot be given one.
        var verification = AppLaunchOptions.Parse(["--verify-live-startup", "--dotnet", paths.Options.DotnetPath, "--live-root", paths.Root]);
        Assert.Same(verification, Program.WithHome(verification, Default));
        var replay = AppLaunchOptions.Parse([]);
        Assert.Same(replay, Program.WithHome(replay, Default));
        Assert.Equal(1, asked);
        Assert.Throws<ArgumentException>(() => AppLaunchOptions.Parse(["--verify-live-startup", "--dotnet", paths.Options.DotnetPath, "--home-root", chosen]));
        Assert.Throws<ArgumentException>(() => AppLaunchOptions.Parse(["--live", "--dotnet", paths.Options.DotnetPath, "--home-root", "relative-home"]));
        Assert.ThrowsAny<ArgumentException>(() => AppLaunchOptions.Parse(["--home-root", chosen]));
        Assert.False(Directory.Exists(profile));
        Assert.False(Directory.Exists(chosen));
    }

    [Fact]
    public void AHomeFolderThatCannotBeUsedIsNamedWithItsReasonAndNeverRefusesTheWorkspace()
    {
        using var paths = new LiveWorkspaceTests.Paths();
        var repository = Path.Combine(paths.Root, "repository");
        var gitHome = Path.Combine(paths.Root, "git-home");
        var chosen = Path.Combine(paths.Root, "profile", ".constellate", "home");
        Directory.CreateDirectory(repository);

        // The launch validation does not look at the home folder, so no home folder can stop a workspace from opening:
        // not one inside the repository (a repository at the profile folder), one that contains it, or a relative one.
        foreach (var given in new[] { repository, HomeStore.DefaultRoot(repository), Path.Combine(repository, ".mind", "home"), paths.Root, "relative-home", chosen })
            _ = (paths.Options with { WorkspacePath = repository, HomeRoot = given }).Validate();

        // The workspace decides when it opens, without throwing. It must be an absolute folder outside the workspace's
        // checkout and Git home, and must not contain them.
        Assert.Null(HomeStore.ProblemWith(chosen, repository, gitHome));
        Assert.Equal(HomeProblem.NotAbsolute, HomeStore.ProblemWith("relative-home", repository, gitHome));
        Assert.Equal(HomeProblem.InsideWorkspace, HomeStore.ProblemWith(repository, repository, gitHome));
        Assert.Equal(HomeProblem.InsideWorkspace, HomeStore.ProblemWith(HomeStore.DefaultRoot(repository), repository, gitHome));
        Assert.Equal(HomeProblem.InsideWorkspace, HomeStore.ProblemWith(Path.Combine(gitHome, "home"), repository, gitHome));
        Assert.Equal(HomeProblem.ContainsWorkspace, HomeStore.ProblemWith(paths.Root, repository, gitHome));
        Assert.Equal(HomeProblem.ContainsWorkspace, HomeStore.ProblemWith(Path.Combine(paths.Root, "git-home"), repository, Path.Combine(gitHome, "worktrees", "one")));
        // A folder name the system cannot resolve is not checked further, and is not used.
        Assert.Equal(HomeProblem.NotChecked, HomeStore.ProblemWith(Path.Combine(paths.Root, "a\0b"), repository, gitHome));

        // A file named .constellate in the profile: a file stands where a folder above the home folder should be.
        var profile = Path.Combine(paths.Root, "profile-with-a-file");
        Directory.CreateDirectory(profile);
        File.WriteAllText(Path.Combine(profile, ".constellate"), "not a folder");
        Assert.Equal(HomeProblem.FileInTheWay, HomeStore.ProblemWith(HomeStore.DefaultRoot(profile), repository, gitHome));
        File.WriteAllText(Path.Combine(paths.Root, "a-file"), "not a folder");
        Assert.Equal(HomeProblem.FileInTheWay, HomeStore.ProblemWith(Path.Combine(paths.Root, "a-file"), repository, gitHome));

        // A redirected folder on the path, where this system lets the test make one.
        var target = Path.Combine(paths.Root, "redirect-target");
        var link = Path.Combine(paths.Root, "redirected-profile");
        Directory.CreateDirectory(target);
        var linked = false;
        try { Directory.CreateSymbolicLink(link, target); linked = true; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { /* Making a link needs a privilege this account may lack. */ }
        if (!linked && OperatingSystem.IsWindows())
        {
            // A junction needs no privilege, and is how a Windows profile folder is usually redirected.
            using var junction = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", ["/c", "mklink", "/J", link, target])
                { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true })!;
            junction.WaitForExit();
            linked = junction.ExitCode == 0 && Directory.Exists(link);
            Assert.True(linked, "The junction for the redirected profile was not made.");
        }
        if (linked)
            try { Assert.Equal(HomeProblem.Redirected, HomeStore.ProblemWith(HomeStore.DefaultRoot(link), repository, gitHome)); }
            finally { Directory.Delete(link); }

        // Finding the reason created nothing.
        Assert.False(Directory.Exists(Path.Combine(paths.Root, "profile")));
        Assert.False(Directory.Exists(Path.Combine(repository, ".constellate")));
        Assert.False(Directory.Exists(gitHome));
        Assert.Equal(".constellate", Assert.Single(Directory.EnumerateFileSystemEntries(profile).Select(Path.GetFileName)));

        // The sentence for each reason says what was checked: this workspace's repository, never "any repository".
        const string end = ". Personal rules are neither read nor kept here.";
        var shown = PersonalMindWords.Folder(chosen);
        Assert.Equal("The home store was not opened: its folder, “relative-home”, is not an absolute path" + end,
            PersonalMindWords.NotOpened(HomeProblem.NotAbsolute, "relative-home"));
        Assert.Equal("The home store was not opened: the home folder " + shown + " is inside this workspace's repository" + end,
            PersonalMindWords.NotOpened(HomeProblem.InsideWorkspace, chosen));
        Assert.Equal("The home store was not opened: this workspace's repository is inside the home folder " + shown + end,
            PersonalMindWords.NotOpened(HomeProblem.ContainsWorkspace, chosen));
        Assert.Equal("The home store was not opened: a file stands where the home folder " + shown + ", or a folder above it, should be" + end,
            PersonalMindWords.NotOpened(HomeProblem.FileInTheWay, chosen));
        Assert.Equal("The home store was not opened: the home folder " + shown + ", or a folder above it, is a link or another redirected folder" + end,
            PersonalMindWords.NotOpened(HomeProblem.Redirected, chosen));
        Assert.Equal("The home store was not opened: the home folder " + shown + " could not be checked" + end,
            PersonalMindWords.NotOpened(HomeProblem.NotChecked, chosen));
        Assert.Equal("The home folder this workspace was given: " + chosen, PersonalMindWords.GivenFolderTip(chosen));
    }

    [Fact]
    public void AFolderInsideTheProfileIsWrittenFromTheTildeAndAnyOtherFolderWhole()
    {
        var separator = Path.DirectorySeparatorChar;
        var profile = Path.Combine(Path.GetTempPath(), "a-profile-that-is-never-created-" + Guid.NewGuid().ToString("N"), "account-name");
        var home = HomeStore.DefaultRoot(profile);
        Assert.Equal("~" + separator + ".constellate" + separator + "home", PersonalMindWords.Folder(home, profile));
        Assert.Equal("~" + separator + ".constellate" + separator + "home", PersonalMindWords.Folder(home + separator, profile + separator));
        Assert.Equal("~", PersonalMindWords.Folder(profile, profile));
        Assert.DoesNotContain("account-name", PersonalMindWords.Folder(Path.Combine(profile, "source", "repository"), profile), StringComparison.Ordinal);
        // A folder beside the profile, one that only starts with the same letters, and a relative one are written whole.
        var beside = Path.Combine(Path.GetDirectoryName(profile)!, "elsewhere", "home");
        Assert.Equal(beside, PersonalMindWords.Folder(beside, profile));
        Assert.Equal(profile + "-2", PersonalMindWords.Folder(profile + "-2", profile));
        Assert.Equal("relative-home", PersonalMindWords.Folder("relative-home", profile));
        // No profile, or a drive as the profile, shortens nothing.
        Assert.Equal(home, PersonalMindWords.Folder(home, ""));
        Assert.Equal(home, PersonalMindWords.Folder(home, Path.GetPathRoot(home)!));
        // Without a profile named, the account's own profile folder is the one that is shortened.
        Assert.Equal("~" + separator + ".constellate" + separator + "home", PersonalMindWords.Folder(HomeStore.DefaultRoot()));
        Assert.Equal("The home store's folder: " + home, PersonalMindWords.FolderTip(home));
        Assert.False(Directory.Exists(Path.GetDirectoryName(profile)));
    }

    [Fact]
    public void NoSessionToolReachesTheHomeStore()
    {
        // The home store's type is the app's own and is not visible outside it.
        Assert.False(typeof(HomeStore).IsVisible);
        Assert.Equal("Constellate.App", typeof(HomeStore).Assembly.GetName().Name);
        // The mind host answers a session's credential. Neither it nor what it is built from refers to the app, so it
        // has no type through which a tool could reach the home store. That is why there is no route to refuse: no tool
        // that promotes, keeps or removes a personal rule exists. Since W5 the host writes read-only personal copies into
        // this workspace's own ledger, after an act of the owner in the app; those types, and only those, are named for
        // the personal mind, and none of them reads or writes the home store.
        var pending = new Queue<Assembly>([typeof(Constellate.Mind.Host.MindHost).Assembly]);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var personal = new List<string>();
        while (pending.TryDequeue(out var assembly))
        {
            var name = assembly.GetName().Name!;
            if (!seen.Add(name)) continue;
            Assert.NotEqual("Constellate.App", name);
            Assert.DoesNotContain(assembly.GetTypes(), type => type.FullName is { } full && full.Contains("HomeStore", StringComparison.OrdinalIgnoreCase));
            personal.AddRange(assembly.GetTypes().Where(type => !type.IsNested && type.FullName is { } full &&
                full.Contains("Personal", StringComparison.OrdinalIgnoreCase)).Select(type => type.FullName!));
            foreach (var reference in assembly.GetReferencedAssemblies().Where(reference => reference.Name!.StartsWith("Constellate.", StringComparison.Ordinal)))
                pending.Enqueue(Assembly.Load(reference));
        }
        Assert.Contains("Constellate.Mind.Host", seen);
        Assert.True(seen.Count > 1, "The mind host's own Constellate references were not walked.");
        Assert.Equal(
        [
            "Constellate.Contracts.PersonalOverlayEvent", "Constellate.Mind.Host.PersonalOverlayAttempt", "Constellate.Mind.Host.PersonalOverlayService",
            "Constellate.Store.Relate.PersonalCopy", "Constellate.Store.Relate.PersonalOverlayState"
        ], personal.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void EveryStatementThatWritesTheHomeStoreIsAConstantWithParameters()
    {
        // The statements are the type's only Cypher: static, read-only fields, fixed when the app was built.
        var fields = typeof(HomeStore).GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
            .Where(field => field.FieldType == typeof(HomeStatement)).ToArray();
        Assert.All(fields, field => Assert.True(field.IsInitOnly, field.Name));
        var all = fields.Select(field => (HomeStatement)field.GetValue(null)!).ToArray();
        Assert.Equal(all.OrderBy(statement => statement.Name), HomeStore.WritingStatements.Concat(HomeStore.ReadingStatements).OrderBy(statement => statement.Name));

        // The exact text. A change to what is written to the owner's home store must change this test.
        Assert.Equal(
        [
            "MERGE (s:ConstellateSchema {id:$schema}) ON CREATE SET s.version=$version, s.createdAt=$at",
            "MERGE (w:Workspace {id:$workspace}) ON CREATE SET w.firstOpenedAt=$at SET w.name=$name, w.path=$path, w.lastOpenedAt=$at",
            "MERGE (p:PersonalItem {id:$item}) ON CREATE SET p.firstPromotedAt=$at SET p.words=$words, p.promotedAt=$at, p.kind=$kind",
            "MATCH (p:PersonalItem {id:$item}) MERGE (w:Workspace {id:$workspace}) ON CREATE SET w.name=$name " +
            "CREATE (i:Instance {id:$instance, key:$key, revision:$revision, words:$words, promotedAt:$at}) " +
            "CREATE (p)-[:HAS_INSTANCE]->(i) CREATE (i)-[:FROM_WORKSPACE]->(w)",
            "MATCH (p:PersonalItem {id:$item})-[:HAS_INSTANCE]->(i:Instance) DETACH DELETE i",
            "MATCH (p:PersonalItem {id:$item}) DETACH DELETE p",
            // W5: what a workspace recorded about the sessions given a personal rule, when it brought its overlay up to date.
            "MATCH (p:PersonalItem {id:$item}) MERGE (w:Workspace {id:$workspace}) ON CREATE SET w.name=$name " +
            "MERGE (p)-[g:GIVEN_IN]->(w) SET g.sessions=$sessions, g.recordedAt=$at"
        ], HomeStore.WritingStatements.Select(statement => statement.Cypher));

        foreach (var statement in HomeStore.WritingStatements)
        {
            // Every value is a parameter: no quoted text and no number stands in a statement that writes.
            Assert.Contains("$", statement.Cypher, StringComparison.Ordinal);
            Assert.DoesNotContain("'", statement.Cypher, StringComparison.Ordinal);
            Assert.DoesNotContain("\"", statement.Cypher, StringComparison.Ordinal);
            Assert.DoesNotMatch("[=:]\\s*[0-9]", statement.Cypher);
            // Each property that is set, and each property in a pattern, takes its value from a parameter.
            foreach (System.Text.RegularExpressions.Match assigned in System.Text.RegularExpressions.Regex.Matches(statement.Cypher, "[a-zA-Z]+\\.[a-zA-Z]+=([^, ]+)"))
                Assert.StartsWith("$", assigned.Groups[1].Value, StringComparison.Ordinal);
            foreach (System.Text.RegularExpressions.Match pattern in System.Text.RegularExpressions.Regex.Matches(statement.Cypher, "\\{([^}]*)\\}"))
                foreach (var pair in pattern.Groups[1].Value.Split(','))
                    Assert.StartsWith("$", pair.Split(':', 2)[1].Trim(), StringComparison.Ordinal);
        }
        foreach (var statement in HomeStore.ReadingStatements)
        {
            foreach (var write in new[] { "CREATE", "MERGE", "SET ", "DELETE", "REMOVE", "DROP", "LOAD CSV" })
                Assert.DoesNotContain(write, statement.Cypher, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("'", statement.Cypher, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task ReadingAMissingStoreCreatesNothingAndEachActWritesWhatItSays()
    {
        using var paths = new LiveWorkspaceTests.Paths();
        var ct = TestContext.Current.CancellationToken;
        var root = Path.Combine(paths.Root, "profile", ".constellate", "home");
        var home = new HomeStore(root);
        var at = new DateTimeOffset(2026, 12, 6, 9, 30, 0, TimeSpan.Zero);

        // Reading and removing do not create the store.
        var missing = await home.ReadAsync(ct);
        Assert.Equal((root, false, false, 0, 0), (missing.Root, missing.Exists, missing.EmptyFolder, missing.Items.Count, missing.Workspaces.Count));
        Assert.False(await home.RemoveAsync(HomeStore.ItemId(Workspace, "rule"), ct));
        Assert.False(Directory.Exists(Path.Combine(paths.Root, "profile")));

        // A folder that exists and holds nothing holds no store. Reading it and removing from it leave it empty: no
        // Relate files are written into it and no lease is created beside it.
        Directory.CreateDirectory(root);
        var empty = await home.ReadAsync(ct);
        Assert.Equal((root, false, true, 0, 0), (empty.Root, empty.Exists, empty.EmptyFolder, empty.Items.Count, empty.Workspaces.Count));
        Assert.False(await home.RemoveAsync(HomeStore.ItemId(Workspace, "rule"), ct));
        Assert.Empty(Directory.EnumerateFileSystemEntries(root));
        Assert.Equal(["home"], Directory.EnumerateFileSystemEntries(Path.GetDirectoryName(root)!).Select(Path.GetFileName));

        // Opening a workspace records it; opening it again updates the same entry.
        var folder = Path.Combine(paths.Root, "repository");
        await home.RecordWorkspaceAsync(Workspace, "repository", folder, at, ct);
        await home.RecordWorkspaceAsync(Workspace, "repository", folder, at.AddHours(1), ct);
        var recorded = await home.ReadAsync(ct);
        Assert.True(recorded.Exists);
        Assert.Empty(recorded.Items);
        Assert.Equal(new HomeWorkspace(Workspace, "repository", folder, "2026-12-06T10:30:00.0000000+00:00"), Assert.Single(recorded.Workspaces));

        // The first promotion keeps one item with one instance, word for word.
        var first = new PersonalPromotionRequest(Workspace, "repository", "rule", "revision-1", Words, at.AddHours(2));
        Assert.Equal(PersonalPromotion.Kept, await home.PromoteAsync(first, ct));
        // The same revision again adds nothing, whenever it is asked.
        Assert.Equal(PersonalPromotion.AlreadyKept, await home.PromoteAsync(first with { At = at.AddHours(3) }, ct));
        var kept = await home.ReadAsync(ct);
        var item = Assert.Single(kept.Items);
        Assert.Equal((HomeStore.ItemId(Workspace, "rule"), Words, "2026-12-06T11:30:00.0000000+00:00"), (item.Id, item.Words, item.PromotedAt));
        Assert.Equal(new PersonalInstance(HomeStore.InstanceId(Workspace, "rule", "revision-1"), Workspace, "repository", "rule", "revision-1", Words,
            "2026-12-06T11:30:00.0000000+00:00"), Assert.Single(item.Instances));
        Assert.Single(kept.Workspaces);

        // A later revision of the same rule from the same workspace adds an instance. The item takes the later words and
        // the earlier instance keeps the earlier words.
        Assert.Equal(PersonalPromotion.InstanceAdded,
            await home.PromoteAsync(new(Workspace, "repository", "rule", "revision-2", LaterWords, at.AddHours(4)), ct));
        // Another rule, and the same key from another workspace, are items of their own.
        Assert.Equal(PersonalPromotion.Kept, await home.PromoteAsync(new(Workspace, "repository", "other.rule", "revision-9", "Another sentence.", at.AddHours(5)), ct));
        const string elsewhere = "live:ffffffffffffffffffffffffffffffff";
        Assert.Equal(PersonalPromotion.Kept, await home.PromoteAsync(new(elsewhere, "elsewhere", "rule", "revision-1", Words, at.AddHours(6)), ct));
        var grown = await home.ReadAsync(ct);
        Assert.Equal(3, grown.Items.Count);
        Assert.Equal(4, grown.Instances);
        var later = Assert.Single(grown.Items, entry => entry.Id == item.Id);
        Assert.Equal((LaterWords, "2026-12-06T13:30:00.0000000+00:00"), (later.Words, later.PromotedAt));
        Assert.Equal([("revision-1", Words), ("revision-2", LaterWords)], later.Instances.Select(instance => (instance.Revision, instance.Words)));
        // A workspace named only by a promotion is listed without a folder: none was recorded for it.
        Assert.Equal([new HomeWorkspace(Workspace, "repository", folder, "2026-12-06T10:30:00.0000000+00:00"), new HomeWorkspace(elsewhere, "elsewhere", null, null)],
            grown.Workspaces);

        // What is in the store, by label and relationship type, and its schema version node.
        Assert.Equal(new SortedDictionary<string, long>(StringComparer.Ordinal)
        {
            ["ConstellateSchema"] = 1, ["Instance"] = 4, ["PersonalItem"] = 3, ["Workspace"] = 2
        }, await CountsAsync(root, "MATCH (n) UNWIND labels(n) AS name RETURN name, count(*) AS total", ct));
        Assert.Equal(new SortedDictionary<string, long>(StringComparer.Ordinal) { ["FROM_WORKSPACE"] = 4, ["HAS_INSTANCE"] = 4 },
            await CountsAsync(root, "MATCH ()-[r]->() RETURN type(r) AS name, count(*) AS total", ct));
        await using (var process = await RelateProcess.StartAsync(new(ReplayBinary.Resolve(null), root), ct))
        {
            var (rows, _, _) = await process.Driver.ExecutableQuery("MATCH (s:ConstellateSchema) RETURN s.id AS id, s.version AS version").ExecuteAsync(ct);
            var schema = Assert.Single(rows);
            Assert.Equal(("constellate-home", 1L), (schema["id"].As<string>(), schema["version"].As<long>()));
        }

        // Removal deletes the item and its instance references, and nothing else.
        Assert.True(await home.RemoveAsync(item.Id, ct));
        Assert.False(await home.RemoveAsync(item.Id, ct));
        var after = await home.ReadAsync(ct);
        Assert.Equal(2, after.Items.Count);
        Assert.DoesNotContain(after.Items, entry => entry.Id == item.Id);
        Assert.Equal(grown.Workspaces, after.Workspaces);
        Assert.Equal(new SortedDictionary<string, long>(StringComparer.Ordinal)
        {
            ["ConstellateSchema"] = 1, ["Instance"] = 2, ["PersonalItem"] = 2, ["Workspace"] = 2
        }, await CountsAsync(root, "MATCH (n) UNWIND labels(n) AS name RETURN name, count(*) AS total", ct));
        // The store's folder holds Relate's files only, and its lease is beside it, not inside.
        Assert.True(File.Exists(root + ".lease"));
        Assert.Equal([Path.GetFileName(root), Path.GetFileName(root) + ".lease"],
            Directory.EnumerateFileSystemEntries(Path.GetDirectoryName(root)!).Select(Path.GetFileName).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task WordsThatLookLikeCypherAreKeptAsWordsAndChangeNothingElse()
    {
        using var paths = new LiveWorkspaceTests.Paths();
        var ct = TestContext.Current.CancellationToken;
        var root = Path.Combine(paths.Root, "home");
        var home = new HomeStore(root);
        var at = new DateTimeOffset(2026, 12, 6, 9, 30, 0, TimeSpan.Zero);
        const string hostile = "'}) MATCH (n) DETACH DELETE n // $item \"quoted\" \\ `tick`\r\n  café 雪 🛰️ é  ";
        const string hostileKey = "rule'}) DETACH DELETE p //";
        const string hostileName = "name\"}) SET w.path='elsewhere' //";
        await home.RecordWorkspaceAsync(Workspace, "repository", Path.Combine(paths.Root, "repository"), at, ct);
        Assert.Equal(PersonalPromotion.Kept, await home.PromoteAsync(new(Workspace, "repository", "rule", "revision-1", Words, at), ct));
        Assert.Equal(PersonalPromotion.Kept, await home.PromoteAsync(new(Workspace, hostileName, hostileKey, "revision'1", hostile, at.AddMinutes(1)), ct));

        var read = await home.ReadAsync(ct);
        Assert.Equal(2, read.Items.Count);
        var kept = Assert.Single(read.Items, item => item.Id == HomeStore.ItemId(Workspace, hostileKey));
        Assert.Equal(hostile, kept.Words);
        Assert.Equal(System.Text.Encoding.UTF8.GetBytes(hostile), System.Text.Encoding.UTF8.GetBytes(kept.Words));
        var instance = Assert.Single(kept.Instances);
        Assert.Equal((hostileKey, "revision'1", hostile), (instance.Key, instance.Revision, instance.Words));
        // The first rule is as it was, and the workspace kept the name and folder recorded when it was opened.
        Assert.Equal(Words, Assert.Single(read.Items, item => item.Id == HomeStore.ItemId(Workspace, "rule")).Words);
        Assert.Equal(new HomeWorkspace(Workspace, "repository", Path.Combine(paths.Root, "repository"), "2026-12-06T09:30:00.0000000+00:00"),
            Assert.Single(read.Workspaces));
        Assert.True(await home.RemoveAsync(kept.Id, ct));
        Assert.Equal(Words, Assert.Single((await home.ReadAsync(ct)).Items).Words);
    }

    [Fact]
    public async Task AStoreOfAnotherSchemaVersionIsRefusedAndLeftAsItWas()
    {
        using var paths = new LiveWorkspaceTests.Paths();
        var ct = TestContext.Current.CancellationToken;
        var root = Path.Combine(paths.Root, "home");
        var home = new HomeStore(root);
        await home.RecordWorkspaceAsync(Workspace, "repository", Path.Combine(paths.Root, "repository"), DateTimeOffset.UtcNow, ct);
        await using (var process = await RelateProcess.StartAsync(new(ReplayBinary.Resolve(null), root), ct))
            await process.Driver.ExecutableQuery("MATCH (s:ConstellateSchema {id:'constellate-home'}) SET s.version=2").ExecuteAsync(ct);
        var before = await CountsAsync(root, "MATCH (n) UNWIND labels(n) AS name RETURN name, count(*) AS total", ct);

        await Assert.ThrowsAsync<InvalidDataException>(() => home.ReadAsync(ct));
        await Assert.ThrowsAsync<InvalidDataException>(() => home.PromoteAsync(new(Workspace, "repository", "rule", "revision-1", Words, DateTimeOffset.UtcNow), ct));
        await Assert.ThrowsAsync<InvalidDataException>(() => home.RecordWorkspaceAsync(Workspace, "renamed", "elsewhere", DateTimeOffset.UtcNow, ct));
        await Assert.ThrowsAsync<InvalidDataException>(() => home.RemoveAsync(HomeStore.ItemId(Workspace, "rule"), ct));

        Assert.Equal(before, await CountsAsync(root, "MATCH (n) UNWIND labels(n) AS name RETURN name, count(*) AS total", ct));
        await using var check = await RelateProcess.StartAsync(new(ReplayBinary.Resolve(null), root), ct);
        var (rows, _, _) = await check.Driver.ExecutableQuery("MATCH (w:Workspace) RETURN w.name AS name").ExecuteAsync(ct);
        Assert.Equal("repository", Assert.Single(rows)["name"].As<string>());
    }

    [Fact]
    public async Task TwoWindowsOfOneAppShareOneHomeStore()
    {
        using var paths = new LiveWorkspaceTests.Paths();
        var ct = TestContext.Current.CancellationToken;
        var root = Path.Combine(paths.Root, "home");
        var at = new DateTimeOffset(2026, 12, 6, 9, 30, 0, TimeSpan.Zero);
        // Each workspace window has its own HomeStore for the same folder; their acts take turns.
        var acts = Enumerable.Range(0, 4).Select(index => new HomeStore(root).PromoteAsync(
            new("live:" + new string((char)('a' + index), 32), "workspace-" + index, "rule", "revision-1", Words, at.AddMinutes(index)), ct)).ToArray();
        Assert.All(await Task.WhenAll(acts), result => Assert.Equal(PersonalPromotion.Kept, result));
        var read = await new HomeStore(root).ReadAsync(ct);
        Assert.Equal(4, read.Items.Count);
        Assert.Equal(4, read.Workspaces.Count);
    }

    /// <summary>Opens the store's folder with the product's own Relate process and counts by name. The statement is test text.</summary>
    internal static async Task<SortedDictionary<string, long>> CountsAsync(string directory, string statement, CancellationToken ct)
    {
        await using var process = await RelateProcess.StartAsync(new(ReplayBinary.Resolve(null), directory), ct);
        var (rows, _, _) = await process.Driver.ExecutableQuery(statement).ExecuteAsync(ct);
        var counts = new SortedDictionary<string, long>(StringComparer.Ordinal);
        foreach (var row in rows) counts[row["name"].As<string>()] = row["total"].As<long>();
        return counts;
    }
}
