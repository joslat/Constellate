# T3 Code and the VS Code Agents window

## T3 Code

T3 Code is an open-source control surface that drives the coding agents already installed on your machine, from desktop, web and mobile. It organises work as threads and passes context by copying conversation. It documents no shared memory.

I read the [repository](https://github.com/pingdotgg/t3code) at its 12 November commit, including the internals and orchestration design docs, and the [product site](https://t3.codes/).

| Topic | Finding | Source |
| --- | --- | --- |
| Positioning | The README calls it an "agent harness control surface"; the site calls it a control plane for coding agents | [README](https://github.com/pingdotgg/t3code), [site](https://t3.codes/) |
| Licence and stage | MIT, by T3 Tools Inc. The README says it is very early and mostly not taking contributions | README |
| Reach | The site cites over 57,000 GitHub stars and over 500,000 developers | Site |
| Clients | Electron desktop app, web app, iOS and Android apps, and a `t3` command that runs the server | README |
| Harnesses | Claude Code, Codex, Cursor, Grok Build, OpenCode, Google Antigravity and fx, each on your own subscription | README |
| Units of work | Environment (one server and its machine), project (a directory), thread (a durable conversation), turn, and execution nodes for tools, approvals and subagents | [Glossary](https://github.com/pingdotgg/t3code/blob/main/docs/internals/glossary.md), [orchestration design](https://github.com/pingdotgg/t3code/blob/main/docs/orchestration-v2/README.md) |
| Isolation | A thread can use its own Git worktree; checkpoints are hidden Git refs | Glossary |
| Engine | Event-sourced: commands produce events, and projections are stored with them in SQLite. The event log keeps about a day | [Architecture overview](https://github.com/pingdotgg/t3code/blob/main/docs/internals/overview.md) |
| MCP endpoint | Every environment serves `/mcp`. Agents in a thread get it injected. Outside agents sign in at a level from read-only to full access | [Outside agents](https://github.com/pingdotgg/t3code/blob/main/docs/user/outside-agents.md) |
| MCP tools | List, read, search, launch, message, steer, interrupt and wait on threads; list and answer pending questions, though not approvals; delegate tasks; schedule recurring work | [Orchestrator MCP design](https://github.com/pingdotgg/t3code/blob/main/docs/orchestration-v2/orchestrator-mcp-server.md) |
| Context passing | A "portable handoff" on a provider switch or fork: a budgeted selection of saved messages, 16,000 tokens by default, with references to what was left out. A subagent receives only its task prompt | [Portable handoffs](https://github.com/pingdotgg/t3code/blob/main/docs/user/portable-handoffs.md), Orchestrator MCP design |
| Memory | None documented. In the user docs the word refers only to RAM | User docs |
| Visual surface | Thread list, an activity log that groups tool calls, diffs, pull-request stacks, terminals. No relationship view | [Activity log](https://github.com/pingdotgg/t3code/blob/main/docs/user/activity-log.md) |

The design docs describe orchestration as a graph of threads, runs and execution nodes, with context transfers between them. The storage is relational, and the user docs describe no view of that graph.

## VS Code Agents window

The Agents window is a dedicated VS Code window for running and reviewing many agent sessions across projects. Sessions live in a separate Agent Host process that speaks an open protocol. Memory is per harness, and chat history is not shared between sessions.

| Topic | Finding | Source |
| --- | --- | --- |
| What it is | A window built for agent-first work: assign tasks, watch several sessions, review outcomes across projects | [Agents window](https://code.visualstudio.com/docs/agents/agents-window) |
| Status | In the Stable build as a preview since 1.120 on 13 May 2026. Releases are weekly; 1.146 shipped on 11 November 2026 | [1.120 notes](https://code.visualstudio.com/updates/v1_120), [1.146 notes](https://code.visualstudio.com/updates/v1_146) |
| Layout | A sessions list across projects with Automations and Customizations; a session area that tiles sessions in a grid; a side bar with Files, Changes, Search, Browser and Canvases | Agents window |
| Harnesses | Copilot, Claude and Codex, the last experimental. The older Local harness is deprecated for removal in February 2027 | Agents window |
| Session model | A session groups a workspace and its code changes for one task and holds one or more chats. A nested session starts without the other chats' history. A subagent works in its own context and reports back | [Sessions](https://code.visualstudio.com/docs/agents/concepts/sessions) |
| Isolation | Branch mode edits the current folder. New Worktree gives the session its own Git worktree. Worktrees isolate files, not access to the machine | Agents window |
| Handoff | Continues work under a different harness, environment or role, and carries the full conversation history | Sessions |
| Agent Host | A separate process that runs the harnesses and owns their sessions, so several clients can share one session and a turn can outlive its window | [Agent Host](https://code.visualstudio.com/docs/agents/concepts/agent-host) |
| Agent Host Protocol | Open, MIT-licensed, spec labelled v1.0.0. The host is the source of truth; a client receives a snapshot and then ordered actions on channels for sessions, chats, terminals and changesets. Client libraries are listed for TypeScript, Rust, Kotlin, Swift, Go and .NET | [Protocol site](https://microsoft.github.io/agent-host-protocol/), Agent Host |
| Memory, Copilot harness | Cloud Copilot Memory holds repository facts and user preferences, deletes unused entries after 28 days, and is shared with Copilot CLI, the cloud agent and code review. An experimental option keeps repository facts in `.github/copilot-memories.jsonl` | [Memory](https://code.visualstudio.com/docs/copilot/agents/memory) |
| Memory, other harnesses | The Local harness keeps note files in user, repository and session scopes, and loads the first 200 lines of user memory into each session. The page does not cover Claude or Codex | Memory |
| Shared context | Chat history is not shared automatically between chats or sessions. Sessions in the same folder share only the files | Sessions |
| Telemetry | Copilot Chat can export OpenTelemetry traces, metrics and events. An `invoke_agent` span wraps a turn, with `chat`, `execute_tool` and `execute_hook` children. Prompt and tool content is off by default | [Monitoring](https://code.visualstudio.com/docs/agents/guides/monitoring-agents) |
| Newest additions | An experimental inbox of sessions that need attention; model comparison with a judge and a synthesizer; chat windows; canvases | 1.146 notes |
| Visual surface | Session list and grid, changes views, canvases. No view of how sessions relate to each other | Agents window |

## Side by side

Both tools are a list of sessions with a review surface beside it. They differ in how many harnesses they drive and in the door they leave open for an outside tool.

| Dimension | T3 Code | VS Code Agents window |
| --- | --- | --- |
| Maker and licence | T3 Tools; the whole product is MIT | Microsoft; the Agent Host Protocol is MIT |
| Shape | One server per machine, with desktop, web and mobile clients | A VS Code window over an Agent Host process, with a browser client over a dev tunnel |
| Harnesses | Seven, on your own subscriptions | Three: Copilot, Claude and Codex |
| Unit of work | Thread, made of turns | Session, holding chats |
| Parallel isolation | A worktree per thread; checkpoints as hidden Git refs | Branch or new worktree per session; checkpoints |
| Context between units | A budgeted copy of messages on handoff; a subagent gets only its prompt; agents can read other threads through MCP | Full history on handoff; nested sessions start clean; nothing shared automatically |
| Memory | None documented | Per harness: cloud Copilot Memory or local note files |
| Door for outside tools | An MCP endpoint with scoped sign-in | The Agent Host Protocol with client libraries, plus OpenTelemetry export |
| What you look at | Thread list, activity log, diffs, pull-request stacks | Session list and grid, changes views, canvases, inbox |

## The gap

Neither tool gives its agents a shared, structured model of the workspace, and neither shows how sessions relate. A Relate store can supply that layer, and both tools leave a door open for it.

### What neither has

- **A shared model.** Context moves by copying conversation or by loading notes. Nothing records that a decision in one session concerns a method another session is editing.
- **Memory across harnesses.** Copilot Memory serves Copilot surfaces, T3 documents none, and each harness keeps its own.
- **Relationships on screen.** Both show lists and grids. Neither shows which sessions touch the same files, rest on the same decision, or wait on each other.
- **Provenance you can query.** "Which session introduced this change, and why" is a transcript search in both.

### What a graph answers

| Question an agent or a person asks | Graph answer |
| --- | --- |
| Who is touching this file right now? | One hop: sessions that `TOUCHES` the file |
| What was decided about this method? | Search by meaning, then one hop along `ABOUT` |
| Why does this test fail? | The five-hop trace from test to session to decision |
| What must finish before this task? | A quantified path over `DEPENDS_ON` |
| What did another agent learn that I need? | Two hops: facts learned in other sessions about symbols I am editing |

### How to attach

| Capture path | Reaches | Gives | State |
| --- | --- | --- | --- |
| MCP tools | Any harness that speaks MCP | Explicit reads and writes: recall, remember, claim | Your templates exist for Claude Code, Codex and Copilot |
| Hooks | Copilot in the CLI, VS Code and its app; Claude Code; Codex | Lifecycle events from session start to stop. A stop hook can keep the agent going, and a pre-tool hook can refuse a call | Your templates exist |
| OpenTelemetry | VS Code Copilot Chat as traces; [Claude Code](https://code.claude.com/docs/en/monitoring-usage) as events and metrics, with traces in beta | Turns and tool calls without changing the agent; content is off by default | To build: a receiver |
| Agent Host Protocol | Every harness in the VS Code Agent Host | Live sessions, chats, terminals and changesets | To build; a .NET client is listed, and I did not run it |
| T3 MCP endpoint | Every harness T3 drives | Thread list, read and search. With broader access: message, steer, interrupt, and answer pending questions | To build: an importer with read-only sign-in first, control later |

The last three are stretch work. I read their documentation and did not run them.

These doors also let an outside agent act when work stops. All three harnesses document a stop hook that can continue the turn, and [T3 Code's tool definitions](https://github.com/pingdotgg/t3code/blob/main/apps/server/src/mcp/toolkits/orchestrator/tools.ts) include a send that steers a running turn. The overseer section of the Proposal tab lists each lever and its limit.

### The Agent Host Protocol as a second eye

The second proposal makes this protocol its first connection. Here it stays a stretch adapter, but its research is worth keeping. I checked each fact below against the [protocol repository](https://github.com/microsoft/agent-host-protocol) and VS Code's [endpoint document](https://github.com/microsoft/vscode/blob/main/src/vs/platform/agentHost/LOCAL_ENDPOINT.md) on 12 November 2026. Neither proposal has run the connection.

| Step | What the sources say |
| --- | --- |
| Find the host | Each running host writes one file under the VS Code user-data folder, in `agent-host/local-endpoint/entries/`. It holds the process id, the protocol version, a connection token and the endpoint |
| Dial it | The editor's endpoint is a named pipe on Windows and a Unix socket on macOS and Linux. The standalone `code agent host` command listens on TCP |
| Authenticate | WebSocket framing, with the token in the `tkn` query parameter. A wrong token is refused with HTTP 403 during the upgrade |
| Speak the protocol | The .NET client is `Microsoft.VisualStudioCode.AgentHostProtocol`, version 1.0.0 on NuGet: a client, reducers, a WebSocket transport and a multi-host client |
| Read state | A session is idle, in progress, input needed or in error. A tool call moves through pending confirmation, running and completed |
| Act | A client can start a turn, cancel one, queue or steer a message, and approve or deny a pending tool call |

The open point is the pipe. The client's simple connect takes a URL. To reach a named pipe, a C# client would hand `ClientWebSocket` an `HttpMessageInvoker` whose `SocketsHttpHandler.ConnectCallback` opens the pipe, then wrap the socket with `WebSocketTransport.FromClientWebSocket`. That is the half-day spike in the Proposal's first-day checks.

The four session states map onto the attention states without a new mark: idle is resting, in progress is working, input needed is waiting on you, and error is failed. The adapter would also bring transcripts for the chat peek and approvals onto a gate. Through this protocol a client may approve a tool call, which T3 Code's endpoint forbids to outside agents. The overseer still never does.

### GitHub Copilot first

The first release attaches GitHub Copilot before Claude Code and Codex. VS Code's documentation, read from its source on 12 November, makes that cheaper than it was.

- **One Copilot harness, three surfaces.** VS Code's session target offers Copilot, Claude and Codex. The Copilot harness is the one that the GitHub Copilot app and the Copilot command line also run, and all three share one hook format.
- **Hooks stay vendor-specific.** A Claude or Codex session inside VS Code uses that vendor's own hook format. VS Code warns that a shared file location does not make a hook portable.
- **One tool file.** The Copilot harness reads a root `.mcp.json` with a top-level `mcpServers` object, the format Claude Code uses. `.vscode/mcp.json` belongs to the older Local harness.
- **Instruction files.** Copilot reads `.github/copilot-instructions.md` or `AGENTS.md`, Claude reads `CLAUDE.md`, and Codex reads `AGENTS.md`.
- **Managed settings can remove two harnesses.** Where enterprise-managed Copilot settings apply, VS Code disables the Claude and Codex harnesses. Constellate attaches those two through their own command lines.
- **The SDK can host the protocol.** The Copilot SDK has an experimental call that publishes its sessions over the Agent Host Protocol. Later, a session that Constellate starts could appear in the Agents window.

Application lists the five routes into Copilot and what each gives. Its sources are in the Sources tab.

### Positioning

Do not build another launcher. T3 Code and VS Code already start, stop and review sessions well. Build the layer they lack, the shared mind and its window, and attach it to both.
