using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// W13b: "Open" on a page the agents built serves the workspace's checkout on this computer only, read-only, and opens the
/// browser at it, so the page can load its own module scripts, which a browser refuses from a file. The launcher is a
/// stand-in: no browser opens, and the requests are made here, to 127.0.0.1.
/// </summary>
public sealed class PageServingTests(ITestOutputHelper output)
{
    private const string Workspace = "cooking-lab";
    private const string Page = "<!doctype html><title>What can I cook?</title><script type=\"module\" src=\"src/app.js\"></script>";
    private const string Module = "import { answer } from './answer.js';\ndocument.title = answer();\n";

    [Fact]
    public async Task TheServerSendsThePageAndTheFilesBesideItReadOnlyAndRefusesEveryPathOutOfTheCheckout()
    {
        using var scratch = new Scratch();
        var root = scratch.Checkout;
        Write(root, "index.html", Page);
        Write(root, "src/app.js", Module);
        Write(root, "src/answer.mjs", "export const answer = () => 'Pancakes';\n");
        Write(root, "src/recipes.json", "{\"recipes\":[]}");
        Write(root, "styles.css", "body{}");
        Write(root, "art/logo.svg", "<svg xmlns=\"http://www.w3.org/2000/svg\"/>");
        Write(root, "art/plate.png", "png");
        Write(root, "art/plate.jpg", "jpg");
        Write(root, "relate.wasm", "wasm");
        Write(root, "notes.txt", "notes");
        Write(root, "README.md", "# Cook");
        Write(root, "data.bin", "bytes");
        Write(root, ".git/config", "[core]");
        Write(root, ".relate/ledger.txt", "ledger");
        Write(root, ".mind/Revision/revision.md", "rule");
        Write(root, ".env", "SECRET=1");
        Write(root, "src/.hidden.js", "hidden");
        Write(scratch.Outside, "secret.html", "outside");
        LinkFolder(Path.Combine(root, "linked"), scratch.Outside);

        using (var server = WorkspacePageServer.Start(root))
        {
            // It listens on 127.0.0.1 alone, on a port the system chose.
            Assert.Equal(IPAddress.Loopback, server.Endpoint.Address);
            var port = server.Endpoint.Port;
            Assert.True(port > 0);
            Assert.Equal($"http://127.0.0.1:{port}/index.html", server.Address("index.html")!.AbsoluteUri);
            Assert.Equal($"http://127.0.0.1:{port}/site/my%20page.html", server.Address("site/my page.html")!.AbsoluteUri);
            Assert.Null(server.Address(".git/config"));
            Assert.Null(server.Address("site/.drafts/index.html"));
            Assert.Null(server.Address("../outside.html"));

            // The page and a module beside it, each with its content type and as it is on disk.
            var page = await RequestAsync(port, "GET /index.html HTTP/1.1");
            Assert.Equal((200, Page), (page.Status, Encoding.UTF8.GetString(page.Body)));
            Assert.Contains("Content-Type: text/html; charset=utf-8", page.Head, StringComparison.Ordinal);
            var module = await RequestAsync(port, "GET /src/app.js?v=1 HTTP/1.1");
            Assert.Equal((200, Module), (module.Status, Encoding.UTF8.GetString(module.Body)));
            Assert.Contains("Content-Type: text/javascript; charset=utf-8", module.Head, StringComparison.Ordinal);
            Assert.Contains("Cache-Control: no-store", module.Head, StringComparison.Ordinal);
            foreach (var (target, type) in new[]
            {
                ("/src/answer.mjs", "text/javascript; charset=utf-8"), ("/src/recipes.json", "application/json; charset=utf-8"),
                ("/styles.css", "text/css; charset=utf-8"), ("/art/logo.svg", "image/svg+xml"), ("/art/plate.png", "image/png"),
                ("/art/plate.jpg", "image/jpeg"), ("/relate.wasm", "application/wasm"), ("/notes.txt", "text/plain; charset=utf-8"),
                ("/README.md", "text/markdown; charset=utf-8"), ("/data.bin", "application/octet-stream")
            })
            {
                var sent = await RequestAsync(port, "GET " + target + " HTTP/1.1");
                Assert.Equal(200, sent.Status);
                Assert.Contains("Content-Type: " + type + "\r\n", sent.Head + "\r\n", StringComparison.Ordinal);
            }
            // HEAD says what GET would send, without the body.
            var head = await RequestAsync(port, "HEAD /src/app.js HTTP/1.1");
            Assert.Equal(200, head.Status);
            Assert.Contains("Content-Length: " + Encoding.UTF8.GetByteCount(Module), head.Head, StringComparison.Ordinal);
            Assert.Empty(head.Body);

            // Nothing outside the checkout, as text, encoded, absolute or through a folder link; no dot folder or file.
            var outside = Path.Combine(scratch.Outside, "secret.html").Replace('\\', '/');
            foreach (var target in new[]
            {
                "/../outside/secret.html", "/src/../../outside/secret.html", "/%2e%2e/outside/secret.html", "/%2E%2E%2Foutside%2Fsecret.html",
                "/src/%2e%2e/%2e%2e/outside/secret.html", "/..%5coutside%5csecret.html", "/src%5c..%5c..%5coutside%5csecret.html",
                "/%5c%5cserver%5cshare%5csecret.html", "/C:/Windows/win.ini", "/C%3A/Windows/win.ini", "//" + outside.TrimStart('/'),
                "/%2F" + outside.TrimStart('/'),"/./index.html", "/src//app.js", "/src/app.js/", "/index.html%00.txt", "/index.html:stream",
                "/.git/config", "/.relate/ledger.txt", "/.mind/Revision/revision.md", "/.env", "/src/.hidden.js", "/%2egit/config",
                "/linked/secret.html"
            })
            {
                var refused = await RequestAsync(port, "GET " + target + " HTTP/1.1");
                Assert.True(refused.Status == 403, $"{target} answered {refused.Status}.");
                Assert.DoesNotContain("outside", Encoding.UTF8.GetString(refused.Body), StringComparison.Ordinal);
            }
            // A name that is not there, a folder (never listed) and a name that is not listed as it is written: not found.
            foreach (var target in new[] { "/missing.html", "/src", "/", "/index.html." })
                Assert.Equal(404, (await RequestAsync(port, "GET " + target + " HTTP/1.1")).Status);
            // Read-only: no other method; a request must be a path, and must name this server as its host.
            foreach (var method in new[] { "POST", "PUT", "DELETE", "OPTIONS" })
            {
                var refused = await RequestAsync(port, method + " /index.html HTTP/1.1");
                Assert.Equal(405, refused.Status);
                Assert.Contains("Allow: GET, HEAD", refused.Head, StringComparison.Ordinal);
            }
            Assert.Equal(400, (await RequestAsync(port, $"GET http://127.0.0.1:{port}/index.html HTTP/1.1")).Status);
            Assert.Equal(400, (await RequestAsync(port, "GET /index.html")).Status);
            Assert.Equal(400, (await RequestAsync(port, "GET /index.html HTTP/1.1", host: null)).Status);
            Assert.Equal(403, (await RequestAsync(port, "GET /index.html HTTP/1.1", host: "example.com:" + port)).Status);
            Assert.Equal(403, (await RequestAsync(port, "GET /index.html HTTP/1.1", host: "127.0.0.1")).Status);
            Assert.Equal(200, (await RequestAsync(port, "GET /index.html HTTP/1.1", host: "localhost:" + port)).Status);
            // Another site's page cannot embed or read the workspace's files through the server.
            Assert.Equal(403, (await RequestAsync(port, "GET /index.html HTTP/1.1", extra: "Sec-Fetch-Site: cross-site\r\n")).Status);
            Assert.Equal(200, (await RequestAsync(port, "GET /index.html HTTP/1.1", extra: "Sec-Fetch-Site: same-origin\r\n")).Status);
            Assert.Contains("Cross-Origin-Resource-Policy: same-origin", (await RequestAsync(port, "GET /index.html HTTP/1.1")).Head, StringComparison.Ordinal);
            // Only 127.0.0.1: the socket is bound to the IPv4 loopback alone, so it never answers on the IPv6 loopback or
            // another address. (Connecting to [::1] on the same port number proves nothing: in a full test run another
            // process may hold that number on IPv6, as it did once on a Mac.)
            Assert.Equal(IPAddress.Loopback, server.Endpoint.Address);
            Assert.Equal(AddressFamily.InterNetwork, server.Endpoint.AddressFamily);

            // Stopped, the port is closed.
            server.Dispose();
            await server.Stopped.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            await AssertNoLongerServedAsync(port);
        }
    }

    [AvaloniaFact]
    public async Task OpenOnAPageServesItAndOpensTheBrowserThereWhileOtherFilesOpenAsBefore()
    {
        using var scratch = new Scratch();
        var root = scratch.Checkout;
        var page = Write(root, "index.html", Page);
        Write(root, "src/app.js", Module);
        var notes = Write(root, "notes.txt", "Pancakes need eggs.");
        var draft = Write(root, ".drafts/index.html", Page);
        RecordedEvent[] records =
        [
            Recorded(1, SceneKind.SessionStarted, new { role = "Coding" }),
            Recorded(2, SceneKind.FileWritten, new { Artifact = new { id = "page@1", path = "index.html", digest = Digest(page) } }),
            Recorded(3, SceneKind.FileWritten, new { Artifact = new { id = "notes@1", path = "notes.txt", digest = Digest(notes) } }),
            Recorded(4, SceneKind.FileWritten, new { Artifact = new { id = "draft@1", path = ".drafts/index.html", digest = Digest(draft) } })
        ];
        // The page's version first, so the frame shows it without the later file drawn over it.
        var controller = new ReplayController(ReplayDocument.Connected(Workspace, records[..2]));
        controller.Connect(null);
        var window = App.CreateWindow(controller);
        var opened = new List<string>();
        window.OpenWithShell = opened.Add;
        window.WorkspaceCheckout = () => root;
        window.Width = 1440; window.Height = 900;
        window.Show(); Settle();
        int port;
        try
        {
            // Nothing is served before Open.
            Assert.Null(window.PageServer);
            controller.Select("page@1", InspectorTab.Inspector); Settle();
            var note = Find<TextBlock>(window, "RecordedFileOpenNote");
            await ClickAsync(window, Find<Button>(window, "OpenRecordedFile"));

            // The browser is opened at the page, served from this checkout on 127.0.0.1, and the note says what was checked.
            var server = Assert.IsType<WorkspacePageServer>(window.PageServer);
            port = server.Endpoint.Port;
            var address = $"http://127.0.0.1:{port}/index.html";
            Assert.Equal([address], opened);
            Assert.Equal(IPAddress.Loopback, server.Endpoint.Address);
            Assert.Equal(Path.GetFullPath(root), server.Root);
            Assert.Equal($"Served from this workspace on this computer only ({address}) and opened in your browser. index.html matches its " +
                "recorded version; the files it loads are served as they are on disk now.", note.Text);
            Assert.False(Find<Button>(window, "OpenRecordedFileAnyway").IsVisible);
            // What the browser asks for next: the page, then the module beside it.
            using (var http = new HttpClient(new SocketsHttpHandler { UseProxy = false }))
            {
                Assert.Equal(Page, await http.GetStringAsync(address, TestContext.Current.CancellationToken));
                using var script = await http.GetAsync($"http://127.0.0.1:{port}/src/app.js", TestContext.Current.CancellationToken);
                Assert.Equal(("text/javascript", Module), (script.Content.Headers.ContentType?.MediaType,
                    await script.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)));
            }
            Capture(window, "open-page-served.png");

            // Open again: the same server, the same address.
            await ClickAsync(window, Find<Button>(window, "OpenRecordedFile"));
            Assert.Same(server, window.PageServer);
            Assert.Equal([address, address], opened);

            // Changed on disk: nothing opens until "Open anyway", and then the note says the page is served as it is now.
            await File.AppendAllTextAsync(page, "<p>edited later</p>", TestContext.Current.CancellationToken);
            await ClickAsync(window, Find<Button>(window, "OpenRecordedFile"));
            Assert.Equal(2, opened.Count);
            Assert.Equal("The file in this checkout at index.html differs from this recorded version.", note.Text);
            var anyway = Find<Button>(window, "OpenRecordedFileAnyway");
            Assert.True(anyway.IsVisible);
            Assert.Equal(RecordedFileOpening.ServeAnywayTip, ToolTip.GetTip(anyway));
            await ClickAsync(window, anyway);
            Assert.Equal([address, address, address], opened);
            Assert.Equal($"Served from this workspace on this computer only ({address}) and opened in your browser. index.html differs from " +
                "its recorded version, so it is served as it is on disk now, as are the files it loads.", note.Text);
            Capture(window, "open-page-served-as-on-disk.png");

            // Any other file opens as before, with the system's default program, and is not served.
            controller.Receive(ReplayDocument.Connected(Workspace, records)); Settle();
            controller.Select("notes@1", InspectorTab.Inspector); Settle();
            Assert.Equal(RecordedFileOpening.AnywayTip, ToolTip.GetTip(Find<Button>(window, "OpenRecordedFileAnyway")));
            await ClickAsync(window, Find<Button>(window, "OpenRecordedFile"));
            Assert.Equal(Path.GetFullPath(notes), opened[^1]);
            Assert.Equal(RecordedFileOpening.Opened, Find<TextBlock>(window, "RecordedFileOpenNote").Text);
            Assert.Same(server, window.PageServer);

            // A page in a folder whose name starts with a dot is not served, and nothing opens.
            controller.Select("draft@1", InspectorTab.Inspector); Settle();
            await ClickAsync(window, Find<Button>(window, "OpenRecordedFile"));
            Assert.Equal(4, opened.Count);
            Assert.Equal(RecordedFileOpening.NotServable(".drafts/index.html"), Find<TextBlock>(window, "RecordedFileOpenNote").Text);
            // When the system cannot open the browser, the note says the page is served and the browser was not opened.
            window.OpenWithShell = _ => throw new System.ComponentModel.Win32Exception();
            controller.Select("page@1", InspectorTab.Inspector); Settle();
            await ClickAsync(window, Find<Button>(window, "OpenRecordedFile"));
            Assert.True(Find<Button>(window, "OpenRecordedFileAnyway").IsVisible);
            await ClickAsync(window, Find<Button>(window, "OpenRecordedFileAnyway"));
            Assert.Equal(RecordedFileOpening.ServedNotOpened(new Uri(address)), Find<TextBlock>(window, "RecordedFileOpenNote").Text);
            window.OpenWithShell = opened.Add;

            // Another checkout: the first server stops and one for the new checkout starts.
            var other = Path.Combine(scratch.Root, "other");
            Write(other, "index.html", Page);
            window.WorkspaceCheckout = () => other;
            controller.Select("page@1", InspectorTab.Inspector); Settle();
            await ClickAsync(window, Find<Button>(window, "OpenRecordedFile"));
            var moved = Assert.IsType<WorkspacePageServer>(window.PageServer);
            Assert.NotSame(server, moved);
            Assert.Equal(Path.GetFullPath(other), moved.Root);
            Assert.Equal(moved.Address("index.html")!.AbsoluteUri, opened[^1]);
            await server.Stopped.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            await AssertNoLongerServedAsync(port);
            port = moved.Endpoint.Port;
        }
        finally { window.Close(); }

        // The server stops with its window.
        Assert.Null(window.PageServer);
        await AssertNoLongerServedAsync(port);
    }

    /// <summary>
    /// In a live workspace the Inspector reads a file version's recorded source from the ledger after the file is selected, and
    /// draws the file again when it arrives. Open pressed before then used to lose its line: the browser had been opened, and the
    /// redrawn Inspector said nothing. What Open found now stays under the file until the owner selects something else.
    /// </summary>
    [AvaloniaFact]
    public async Task InALiveWorkspaceWhatOpenFoundStaysWhenTheRecordedSourceArrivesAfterThePress()
    {
        var ct = TestContext.Current.CancellationToken;
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        var script = new WalkthroughEndToEndTests.Script(Path.Combine(paths.Root, ControlledOwnedClaudeChild.ControlFolder));
        var choice = WorkspaceSelection.New(paths.Root, "page");
        var options = paths.Options with
        {
            Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = ControlledOwnedClaudeChild.Executable,
            WorkspacePath = choice.Checkout, DesktopSelection = choice
        };
        await using var walk = await WalkthroughEndToEndTests.Walk.OpenAsync(output, options, script, controlled: true);
        script.SkipLookup(1);
        script.Writes(1, ("index.html", Page), ("src/app.js", Module));
        var session = await walk.StartSessionAsync("Write the page.");
        var page = Assert.Single(walk.Controller.Scene.Artifacts.Values, file => file.Path == "index.html");
        var opened = new List<string>();
        walk.Window.OpenWithShell = opened.Add;
        walk.Controller.SetView(ReplayView.Timeline);

        // The file is selected and Open pressed at once, while its recorded source is still being read.
        walk.Controller.Select(page.Id, InspectorTab.Inspector);
        Assert.Equal("Loading recorded source…", Find<TextBlock>(walk.Window, "ArtifactSourceLoading").Text);
        var pressed = Find<TextBlock>(walk.Window, "RecordedFileOpenNote");
        Find<Button>(walk.Window, "OpenRecordedFile").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await walk.Window.FileOpenCompletion.WaitAsync(TimeSpan.FromSeconds(30), ct);
        await walk.UntilAsync(() => walk.Window.GetLogicalDescendants().OfType<TextBox>().SingleOrDefault(box => box.Name == "RecordedArtifactSource")?.Text == Page,
            "the recorded source was shown");
        var address = Assert.Single(opened);
        Assert.Equal($"http://127.0.0.1:{Assert.IsType<WorkspacePageServer>(walk.Window.PageServer).Endpoint.Port}/index.html", address);
        // The file was drawn again when its source arrived, and the line under it says what Open did.
        var shown = Find<TextBlock>(walk.Window, "RecordedFileOpenNote");
        Assert.NotSame(pressed, shown);
        Assert.Equal((true, $"Served from this workspace on this computer only ({address}) and opened in your browser. index.html matches its " +
            "recorded version; the files it loads are served as they are on disk now."), (shown.IsVisible, shown.Text));
        Assert.False(Find<Button>(walk.Window, "OpenRecordedFileAnyway").IsVisible);

        // Another selection, and back: the line has gone with the selection it answered.
        walk.Controller.Select(session.Id, InspectorTab.Inspector);
        walk.Settle();
        walk.Controller.Select(page.Id, InspectorTab.Inspector);
        await walk.UntilAsync(() => walk.Window.GetLogicalDescendants().OfType<TextBox>().Any(box => box.Name == "RecordedArtifactSource"), "the recorded source was shown again");
        Assert.False(Find<TextBlock>(walk.Window, "RecordedFileOpenNote").IsVisible);
        Assert.Single(opened);
    }

    /// <summary>
    /// The final take of 8 December (FT1, problem 1): Session 1 wrote index.html with Write and then changed it with Edit; a later
    /// session on the same task wrote other files only. A file version is listed under the session that wrote it, in its
    /// Inspector (PRODUCED) and in its Conversation, each version a button that UI Automation names by its path, the newest last:
    /// that is how the take's script finds the page. The later session lists no index.html, which is what the take's script met
    /// with that session selected. Selected from either place, the edited version opens the page, served from this checkout;
    /// the version before the edit is refused, since the file on disk is the edited one.
    /// </summary>
    [AvaloniaFact]
    public async Task APageASessionWroteThenEditedIsListedUnderThatSessionAndOpensFromItsInspectorAndItsConversation()
    {
        var ct = TestContext.Current.CancellationToken;
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        var script = new WalkthroughEndToEndTests.Script(Path.Combine(paths.Root, ControlledOwnedClaudeChild.ControlFolder));
        var choice = WorkspaceSelection.New(paths.Root, "page");
        var options = paths.Options with
        {
            Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = ControlledOwnedClaudeChild.Executable,
            WorkspacePath = choice.Checkout, DesktopSelection = choice
        };
        await using var walk = await WalkthroughEndToEndTests.Walk.OpenAsync(output, options, script, controlled: true);
        const string Tonight = "<!doctype html><title>What can I cook tonight?</title><script type=\"module\" src=\"src/app.js\"></script>";
        script.SkipLookup(1);
        script.Writes(1, ("index.html", Page), ("src/app.js", Module));
        script.SkipLookup(2);
        script.Edits(2, ("index.html", "What can I cook?", "What can I cook tonight?"));
        var writer = await walk.StartSessionAsync("Write the page.");
        await walk.SendAsync(writer, "Call it what can I cook tonight.");
        Assert.Single(walk.Journal("edit"));
        Assert.Equal(Tonight, await File.ReadAllTextAsync(Path.Combine(choice.Checkout, "index.html"), ct));
        var versions = walk.Controller.Scene.Artifacts.Values.Where(file => file.Path == "index.html").ToArray();
        Assert.Equal(2, versions.Length);
        Assert.All(versions, file => Assert.Equal(writer.Id, file.Session));

        // A later session on the same task writes another file and never touches the page.
        await walk.EndAsync(writer);
        script.Reset();
        script.SkipLookup(1);
        script.Writes(1, ("src/short.js", "export const short = [];\n"));
        var later = await walk.StartSessionAsync("List the recipes one ingredient short.");
        Assert.Equal(writer.Task, later.Task);
        var opened = new List<string>();
        walk.Window.OpenWithShell = opened.Add;

        // Its Inspector and its chat list no index.html: what the take's script found with that session selected.
        walk.Inspect(later);
        Assert.Empty(Pages(walk.Window));
        walk.Press("OpenConversationSession");
        Assert.Empty(Pages(walk.Window));

        // The writer's Inspector lists both versions, the newest last. The newest opens the page, served from this checkout.
        walk.Inspect(writer);
        Assert.Equal(versions.Select(file => file.Id), Pages(walk.Window).Select(button => button.Tag as string));
        await OpenAsync(walk, Pages(walk.Window)[^1], versions[1]);
        var address = Assert.Single(opened);
        Assert.Equal($"http://127.0.0.1:{Assert.IsType<WorkspacePageServer>(walk.Window.PageServer).Endpoint.Port}/index.html", address);
        Assert.Equal($"Served from this workspace on this computer only ({address}) and opened in your browser. index.html matches its " +
            "recorded version; the files it loads are served as they are on disk now.", Find<TextBlock>(walk.Window, "RecordedFileOpenNote").Text);

        // From the chats, as the take's script now does when the selection lists no page: Switch session…, the sessions newest
        // first, the writer's chat, its last index.html row. The row selects the version in the Inspector, and it opens again.
        walk.Inspect(later);
        walk.Press("OpenConversationSession");
        walk.Press("SwitchConversationSession");
        var sessions = walk.Window.GetLogicalDescendants().OfType<Button>().Where(button => Name(button)?.StartsWith("Claude Code · ", StringComparison.Ordinal) == true).ToArray();
        Assert.Equal(2, sessions.Length);
        Assert.Contains(later.Name!, Name(sessions[0]) ?? "", StringComparison.Ordinal);
        Press(walk, sessions[1]);
        Assert.Equal(versions.Select(file => file.Id), Pages(walk.Window).Select(button => button.Tag as string));
        await OpenAsync(walk, Pages(walk.Window)[^1], versions[1]);
        Assert.Equal([address, address], opened);

        // The version before the edit differs from the file on disk, and is not opened.
        walk.Inspect(writer);
        await OpenAsync(walk, Pages(walk.Window)[0], versions[0]);
        Assert.Equal("The file in this checkout at index.html differs from this recorded version.", Find<TextBlock>(walk.Window, "RecordedFileOpenNote").Text);
        Assert.Equal(2, opened.Count);

        // The buttons UI Automation names "index.html", as the take's script finds them.
        static Button[] Pages(Window window) => window.GetLogicalDescendants().OfType<Button>()
            .Where(button => button.IsEffectivelyVisible && Name(button) == "index.html").ToArray();
        static string? Name(Button button) => ControlAutomationPeer.CreatePeerForElement(button).GetName();
        static void Press(WalkthroughEndToEndTests.Walk walk, Button button)
        {
            Assert.True(button.IsEffectivelyEnabled);
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            walk.Settle();
        }
        async Task OpenAsync(WalkthroughEndToEndTests.Walk walk, Button version, ArtifactNode expected)
        {
            Press(walk, version);
            Assert.Equal((InspectorTab.Inspector, (string?)expected.Id), (walk.Controller.Tab, walk.Controller.LedgerSelection));
            await walk.UntilAsync(() => walk.Window.GetLogicalDescendants().OfType<TextBox>().Any(box => box.Name == "RecordedArtifactSource"),
                "the recorded source was shown");
            Find<Button>(walk.Window, "OpenRecordedFile").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await walk.Window.FileOpenCompletion.WaitAsync(TimeSpan.FromSeconds(30), ct);
            walk.Settle();
        }
    }

    private static async Task<(int Status, string Head, byte[] Body)> RequestAsync(int port, string line, string? host = "", string extra = "")
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = new TcpClient(AddressFamily.InterNetwork);
        await client.ConnectAsync(IPAddress.Loopback, port, ct);
        var stream = client.GetStream();
        var hostLine = host is null ? "" : "Host: " + (host.Length == 0 ? "127.0.0.1:" + port : host) + "\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(line + "\r\n" + hostLine + extra + "\r\n"), ct);
        using var received = new MemoryStream();
        await stream.CopyToAsync(received, ct).WaitAsync(TimeSpan.FromSeconds(10), ct);
        var bytes = received.ToArray();
        var split = bytes.AsSpan().IndexOf("\r\n\r\n"u8);
        Assert.True(split > 0, "The server answered without a head: " + Encoding.ASCII.GetString(bytes));
        var head = Encoding.ASCII.GetString(bytes, 0, split);
        return (int.Parse(head.Split(' ')[1], System.Globalization.CultureInfo.InvariantCulture), head, bytes[(split + 4)..]);
    }

    // A stopped server no longer serves the page. The port is usually closed; but in a full test run many tests open
    // servers, and the operating system may already have given the number to another one (seen on a Mac), so whatever
    // answers there now must not be this server with this workspace's page.
    private static async Task AssertNoLongerServedAsync(int port)
    {
        var ct = TestContext.Current.CancellationToken;
        byte[] answer;
        try
        {
            using var client = new TcpClient(AddressFamily.InterNetwork);
            await client.ConnectAsync(IPAddress.Loopback, port, ct).AsTask().WaitAsync(TimeSpan.FromSeconds(10), ct);
            var stream = client.GetStream();
            await stream.WriteAsync(Encoding.ASCII.GetBytes("GET /index.html HTTP/1.1\r\nHost: 127.0.0.1:" + port + "\r\n\r\n"), ct);
            using var received = new MemoryStream();
            await stream.CopyToAsync(received, ct).WaitAsync(TimeSpan.FromSeconds(10), ct);
            answer = received.ToArray();
        }
        catch (Exception error) when (error is SocketException or IOException or TimeoutException) { return; }
        Assert.DoesNotContain("What can I cook?", Encoding.UTF8.GetString(answer), StringComparison.Ordinal);
    }

    private static string Write(string root, string relative, string content)
    {
        var path = Path.Combine([root, .. relative.Split('/')]);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content, new UTF8Encoding(false));
        return path;
    }

    private static string Digest(string path) => "sha256:" + Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));

    private static RecordedEvent Recorded(long seq, SceneKind kind, object payload)
    {
        var item = new SceneEvent(seq, "test:page:" + seq, DateTimeOffset.Parse("2026-12-06T21:00:00Z").AddMinutes(seq), Workspace, "coding-1",
            HarnessId.ClaudeCode, kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));
        return new(item, new EventReceipt("event:" + seq, Workspace, item.SourceId, seq),
            new EventMetadata(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false));
    }

    /// <summary>A folder link: on Windows a junction, which needs no privilege, elsewhere a symbolic link.</summary>
    private static void LinkFolder(string link, string target)
    {
        if (!OperatingSystem.IsWindows()) { Directory.CreateSymbolicLink(link, target); return; }
        var start = new System.Diagnostics.ProcessStartInfo("cmd.exe")
        { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in new[] { "/d", "/c", "mklink", "/J", link, target }) start.ArgumentList.Add(argument);
        using var junction = System.Diagnostics.Process.Start(start)!;
        junction.WaitForExit();
        Assert.True(junction.ExitCode == 0 && Directory.Exists(link), "The folder link was not made.");
    }

    private sealed class Scratch : IDisposable
    {
        internal string Root { get; } = Path.Combine(Path.GetTempPath(), "constellate-serve-" + Guid.NewGuid().ToString("N"));
        internal string Checkout => Path.Combine(Root, "checkout");
        internal string Outside => Path.Combine(Root, "outside");

        internal Scratch() { Directory.CreateDirectory(Checkout); Directory.CreateDirectory(Outside); }

        public void Dispose()
        {
            var link = Path.Combine(Checkout, "linked");
            if (Directory.Exists(link)) Directory.Delete(link);
            Directory.Delete(Root, true);
        }
    }

    private static async Task ClickAsync(MainWindow window, Button button)
    {
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await window.FileOpenCompletion;
        Settle();
    }

    private static void Capture(Window window, string name)
    {
        Settle();
        using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
        var folder = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(folder);
        frame.Save(Path.Combine(folder, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }

    private static T Find<T>(Window window, string name) where T : Control
        => Assert.IsType<T>(Assert.Single(window.GetLogicalDescendants().OfType<T>(), item => item.Name == name));

    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
}
