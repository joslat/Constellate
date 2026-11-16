# Sources

Every page and repository below was opened on 12 November 2026. Where a finding comes from a test and not from a page, the research tabs say so.

## Hackathon

- [Announcing the Relate by Neo4j Hackathon 2026](https://neo4j.com/blog/graph-database/announcing-the-relate-by-neo4j-hackathon-2026-build-ai-agents-on-an-embedded-graph-database/), Neo4j blog
- [Devpost overview](https://relate.devpost.com/), with judges, prizes and the submission checklist
- [Official rules](https://relate.devpost.com/rules)
- [Resources page](https://relate.devpost.com/resources)
- [relate-ideas](https://github.com/jexp/relate-ideas), the idea list linked from the resources page; cloned and opened as a Relate store
- [What 40 AI Agents Revealed About the Future of Graph Intelligence](https://neo4j.com/?p=424170), Neo4j blog, 7 July 2026: the write-up of the Aura Agent Hackathon
- [Aura Agent Hackathon timeline and judging process](https://community.neo4j.com/t/aura-agent-hackathon-timeline-judging-process/79366), Neo4j community
- [The final 40, Aura Agent Hackathon builders](https://community.neo4j.com/t/the-final-40-aura-agent-hackathon-builders/79459), Neo4j community

## Relate

- [Meet Relate by Neo4j](https://neo4j.com/blog/news/meet-relate-by-neo4j-an-embedded-database-for-ai-agents/), launch post
- [relatedb/relate](https://github.com/relatedb/relate), source repository: README, limitations, changelog, decision records, and the C, MCP, Bolt, ontology and vault references
- [Release v1.0.0](https://github.com/relatedb/relate/releases/tag/v1.0.0): the Linux binary and the C library packages for Linux, Windows and macOS
- [relatedb.ai](https://relatedb.ai/), product site, and its [documentation index](https://relatedb.ai/llms.txt)
- [Differences from Neo4j](https://relatedb.ai/docs/reference/cypher/differences-from-neo4j/)
- [Cookbook](https://relatedb.ai/cookbook/) and the [skill bundle page](https://relatedb.ai/skill.md)

- [Decision record 0256](https://github.com/relatedb/relate/blob/main/docs/adr/0256-vector-search-flat-scan-rewrite.md): vector search as an exact flat scan, with its benchmark. Read in the source at the 12 November commit.
- [Decision record 0406](https://github.com/relatedb/relate/blob/main/docs/adr/0406-markdown-vault-snapshot-codec.md): the Markdown store, including what happens to outside edits while it is open or closed.
- [Schema as files](https://github.com/relatedb/relate/blob/main/docs/guides/schema-as-files.md): the text mirror of the graph type, the ontology and the index catalogue.

## T3 Code

- [t3.codes](https://t3.codes/), product site
- [pingdotgg/t3code](https://github.com/pingdotgg/t3code), repository: README, glossary, architecture overview, orchestration design, outside agents, portable handoffs, activity log
- [Orchestrator tool definitions](https://github.com/pingdotgg/t3code/blob/main/apps/server/src/mcp/toolkits/orchestrator/tools.ts) and the thread toolkit beside them, read from a clone at the 12 November commit

## VS Code

- [Use the Agents window](https://code.visualstudio.com/docs/agents/agents-window)
- [Agent Host architecture](https://code.visualstudio.com/docs/agents/concepts/agent-host)
- [Sessions and handoff](https://code.visualstudio.com/docs/agents/concepts/sessions)
- [Use memory with agents](https://code.visualstudio.com/docs/copilot/agents/memory)
- [Monitor agent usage with OpenTelemetry](https://code.visualstudio.com/docs/agents/guides/monitoring-agents)
- [VS Code 1.120 release notes](https://code.visualstudio.com/updates/v1_120) and [1.146 release notes](https://code.visualstudio.com/updates/v1_146)
- [Agent Host Protocol](https://microsoft.github.io/agent-host-protocol/)
- [Configure agent hooks](https://code.visualstudio.com/docs/agent-customization/hooks) and the [hooks reference](https://code.visualstudio.com/docs/agents/reference/hooks-reference)

- [Agent Host Protocol repository](https://github.com/microsoft/agent-host-protocol): the [actions](https://github.com/microsoft/agent-host-protocol/blob/main/docs/guide/actions.md) and [state model](https://github.com/microsoft/agent-host-protocol/blob/main/docs/guide/state-model.md) guides and the [.NET client](https://github.com/microsoft/agent-host-protocol/blob/main/clients/dotnet/README.md), read at the 12 November commit. The [NuGet index](https://api.nuget.org/v3-flatcontainer/microsoft.visualstudiocode.agenthostprotocol/index.json) lists versions 0.9.0 and 1.0.0.
- [Local Agent Host endpoint discovery](https://github.com/microsoft/vscode/blob/main/src/vs/platform/agentHost/LOCAL_ENDPOINT.md), in the VS Code source: the entry file, the token, and the pipe, socket or TCP endpoint.

## Other

- [Claude Code: monitoring usage](https://code.claude.com/docs/en/monitoring-usage), for its OpenTelemetry export
- [joslat/agent-memory-dotnet](https://github.com/joslat/agent-memory-dotnet): README, coding-service and coding-clients docs, and the CodingMemory sample
- [Claude Code hooks reference](https://code.claude.com/docs/en/hooks)
- [Codex hooks](https://developers.openai.com/codex/hooks)
- [Copilot CLI hooks reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-hooks-reference)
- [MCP C# SDK 1.0 release](https://devblogs.microsoft.com/dotnet/release-v10-of-the-official-mcp-csharp-sdk/)
- Avalonia: [12.0](https://avaloniaui.net/blog/avalonia-12), [12.1](https://avaloniaui.net/blog/release-12-1) and the [breaking changes in 12](https://docs.avaloniaui.net/docs/avalonia12-breaking-changes)
- [StereoKit on NuGet](https://www.nuget.org/packages/StereoKit/)
- [Ware and Franck, 1996](https://scholars.unh.edu/ccom/939), on stereo and motion cues for graphs in three dimensions
- [Kotlarek, Kwon, Ma and Eades, 2020](https://par.nsf.gov/servlets/purl/10388133), on mental maps in immersive network visualization
- [WebXR browser support, a 2026 guide](https://www.testmuai.com/learning-hub/webxr-compatible-browsers/)
- Target sizes: [WCAG 2.2](https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum), a [comparison of platform guidance](https://smashingmagazine.com/2024/07/getting-bottom-minimum-wcag-conformant-interactive-element-size/) and [Apple's visionOS design session](https://developer.apple.com/wwdc23/10073)

- The second proposal: `AgentMind_Workspace_Research_and_Design_Proposal.docx` in your Relate folder, written with Codex and revised on 12 November 2026. The Comparison tab reviews it. Its claims are used here only where the Comparison tab shows a check.

## Copilot, Claude Code and Codex

Read on 12 November 2026 for the Application tab.

- [GitHub Copilot SDK](https://github.com/github/copilot-sdk), commit 540dc4e: the .NET reference, steering and queueing, session persistence, MCP and hooks. The NuGet package is GitHub.Copilot.SDK 1.0.31.
- [GitHub Copilot CLI changelog](https://github.com/github/copilot-cli/blob/main/changelog.md), version 1.0.109 of 10 November 2026: prompt mode, resume, hooks, and the root .mcp.json.
- [Copilot hooks reference](https://docs.github.com/en/copilot/reference/hooks-reference) on GitHub Docs: handler types, events, and what each can answer. I read the first 100,000 characters of the page.
- VS Code documentation source, commit 3dff05f: [hooks](https://github.com/microsoft/vscode-docs/blob/main/docs/agent-customization/hooks.md), [MCP configuration](https://github.com/microsoft/vscode-docs/blob/main/docs/agents/reference/mcp-configuration.md), [custom instructions](https://github.com/microsoft/vscode-docs/blob/main/docs/agent-customization/custom-instructions.md) and the [Agent Host](https://github.com/microsoft/vscode-docs/blob/main/docs/agents/concepts/agent-host.md).
- [Codex source](https://github.com/openai/codex), commit d2f7632: exec resume, hook events, MCP over HTTP, and the app server's thread and turn methods.
- [Claude Code headless mode](https://code.claude.com/docs/en/headless): print mode, output formats, and resume by session id.
- NuGet package index: Avalonia and Avalonia.Fonts.Inter 12.1.6, Whisper.net 1.9.1, ModelContextProtocol 2.4.0 and Microsoft.Agents.AI.GitHub.Copilot 1.28.0.

- Claude Code, dynamic workflows and ultracode: the [workflows page](https://code.claude.com/docs/id/workflows), in the Indonesian edition the search returned, and the announcement, [Introducing dynamic workflows in Claude Code](https://claude.com/blog/introducing-dynamic-workflows-in-claude-code).
- Claude Code, what a program can read and set: the type files `sdk.d.ts` and `sdk-tools.d.ts` in the [Agent SDK package](https://www.npmjs.com/package/@anthropic-ai/claude-agent-sdk) 0.3.322, and the [changelog](https://github.com/anthropics/claude-code/blob/main/CHANGELOG.md) at commit 927b664.
- Copilot, models, effort, modes, fleet and events: the generated .NET types in the [Copilot SDK](https://github.com/github/copilot-sdk) at commit 540dc4e, and the [Copilot CLI changelog](https://github.com/github/copilot-cli/blob/main/changelog.md) at commit 16e7863.
- VS Code, thinking effort and context size: the [language models page](https://github.com/microsoft/vscode-docs/blob/main/docs/agent-customization/language-models.md) at commit 3dff05f.
- Codex, models, effort, settings, goals and sub-agents: `codex-rs/app-server-protocol`, `codex-rs/protocol/src/openai_models.rs` and `codex-rs/core/config.schema.json` in the [Codex source](https://github.com/openai/codex) at commit d2f7632.

## Checks I ran

All on Linux x64 in a sandbox, against the Relate 1.0.0 binary whose SHA-256 matched the release list.

| Check | Tooling |
| --- | --- |
| Create, query, profile and inspect a sample workspace graph | `relate` CLI |
| Writer and live follower in two processes; second-writer lock | `relate serve`, curl |
| MCP tools over stdio | `relate serve --mcp stdio` |
| Vector, full-text, search-then-traverse, shortest path, quantified paths | `relate` CLI |
| Graph type enforcement; ontology preview gate | `relate` CLI |
| Bolt: paths, transactions, both search procedures, missing GDS and APOC | Official Neo4j Python driver |
| In-process C library from C#: two stores, plan JSON, timing | .NET SDK 10.0.115, P/Invoke |
| 20,000-node load, topology pull, indexed change poll | `relate` CLI |
| Markdown store: Cypher writes, hand edits, two-branch Git merge, conflict, stub links | `relate` CLI, Git |
| Identity palette on the navy surface | Palette validator script |
| Two directory stores in one process; personal items overlaid into the working store; one statement across both scopes | .NET SDK 10.0.115, P/Invoke |
| Wait-for relationships, deadlock detection by a quantified path, and the overseer's record queries | relate CLI |
| A fresh clone of a Markdown store, with only the Markdown files copied | Opens with the Markdown flag: 3 nodes, 2 relationships. The full-text index is missing until its CREATE statement is replayed |
| An outside edit to a Markdown store, while closed and while a server holds it open | Closed: picked up. Open: the final checkpoint fails. With pending writes the next open fails until the edit is reverted, and then nothing is lost |
| Five graph checks after a clean two-branch Git merge | 4 problems found in 29 ms on a temporary copy, copy included |
| Sessions that were given a superseded decision, and the files they changed while holding it | 2 of 3 sample sessions named, in 0.74 ms |
| PROFILE and EXPLAIN on a write statement | PROFILE created the node. EXPLAIN did not |
| Git's dry-run merge (merge-tree, Git 2.43) on two pairs of sample branches | Exit 1 with the file name for the conflicting pair, exit 0 for the other; no working tree touched |
| Relate's HTTP query endpoint with basic authentication | A write and a read returned; the read took 0.36 ms inside the engine |
| A Markdown store with other files in it | Files that are not Markdown are ignored. A Markdown file at the root becomes a node labelled Vault. Relate 1.0.0 |
| Does Relate reserve a .relate folder? | No. Its repository at commit b650fc63 never uses the name. Engine files sit in .cypherlite/ inside each store |
| Finding the home checkout from a linked worktree | git rev-parse --git-common-dir returns the home repository's .git folder. Git 2.43 |
| Contrast of the interface colours | By the WCAG formula, the three text colours reach 15.7, 10.1 and 6.3 to 1 on the ground colour. Every agent hue and state colour reaches at least 3.6 to 1 |
| The mock-ups in the Application and Screens tabs | Drawn as SVG with the listed colours, Inter and JetBrains Mono, and rendered to PNG. They are pictures of the design and not screenshots of running code |

Not run: Windows and macOS builds, the Neo4j .NET driver, the AgentMemory compatibility kit, the `git-to-graph` and `fs-to-graph` extensions, Aura pull and push, the Agent Host Protocol client, and the T3 MCP endpoint.

Also not run: any harness hook, the tilt projection, and anything on a tablet or in a headset. Those sections rest on documentation and on the two studies cited.

Not run from the second review: the Agent Host Protocol connection from C#, the three-condition evaluation and the reading test. They are plans.

Not run from the application design: Copilot's hooks in VS Code, the Copilot SDK from C#, a second client on a live Copilot session, one .mcp.json for two harnesses, and dictation with Whisper.net.

Not run from the connector design of 12 November: anything about settings, models, sub-agents or workflows on a live session. That design rests on type files, protocol source, changelogs and documentation read that day. The Application tab lists the six checks it still needs under Not yet run.

## Added on 15 November

Read or run on 15 November 2026, for the Using Relate, Build plan, Application and Repository tabs.

### Relate and AgentMemory

- [Relate 1.0.1](https://github.com/relatedb/relate/releases/tag/v1.0.1), commit ef436ce. The Linux binary was run. Its own help text is the source for `serve`, `clone`, `push`, `pull`, the password, the read-only follower and the Markdown format. `docs/guides/obsidian-vault.md` describes the Markdown format and still calls it in development.
- [AgentMemory for .NET](https://github.com/joslat/agent-memory-dotnet), commit e3af52e: `docs/coding-contract.md` for AM-CODING/1, `docs/coding-service.md` for the rule of one database for each project, and `docs/coding-clients.md` for the client versions checked on 13 October 2026.
- [AgentMemory 2.3.1 on NuGet](https://www.nuget.org/packages/AgentMemory/2.3.1). It was run unchanged against Relate, and it brought Neo4j.Driver 6.3.0.
- [Neo4j.Driver on NuGet](https://www.nuget.org/packages/Neo4j.Driver), versions 5.28.4, 6.3.0 and 6.5.1. All three were run against `relate serve`.
- The tests themselves are in the folder, under `lab\09-agentmemory-on-relate`, with the output of each run.

### Agent Host Protocol

- [microsoft/agent-host-protocol](https://github.com/microsoft/agent-host-protocol), commit f1f4d4a of 13 November 2026.
- [Microsoft.VisualStudioCode.AgentHostProtocol on NuGet](https://www.nuget.org/packages/Microsoft.VisualStudioCode.AgentHostProtocol), version 1.1.0: the .NET client.
- `LOCAL_ENDPOINT.md` in the VS Code source at 1.146.0: a WebSocket endpoint for clients of the same user, found through entry files, with a token. It states no stability level.

### Usage, resets and hand-over

- Anthropic's help pages [What is a limit reset?](https://support.claude.com/en/articles/17007452-what-is-a-limit-reset) and [Claude Fable 5.2 launch offers](https://support.claude.com/en/articles/17506494). Three kinds of reset: five-hour, weekly and Fable. They are used in the Claude apps under Settings and then Usage, and not in Claude Code. They expire, and using one cannot be undone.
- The Claude Agent SDK types, [@anthropic-ai/claude-agent-sdk](https://www.npmjs.com/package/@anthropic-ai/claude-agent-sdk) 0.3.325: the `get_usage` control request with its windows, and the `rate_limit_event`. No field for the resets you hold.
- The [Claude Code changelog](https://github.com/anthropics/claude-code/blob/main/CHANGELOG.md) at 2.1.325, commit 0cb75ce: the weekly Fable limit in `/usage`, and continuing automatically when a limit resets.
- The [Codex source](https://github.com/openai/codex), commit d2f7632, `codex-rs/app-server-protocol/src/protocol/v2/account.rs`: the rate-limit windows, the count of reset credits with their expiry, and the call that spends one.
- The [Copilot SDK](https://github.com/github/copilot-sdk), commit 540dc4e, `dotnet/src/Generated/Rpc.cs`: `account.getQuota`, the `session.quota_observation` event, the `session.handoff` event and `session.history.summarizeForHandoff`.

### A second proposal

- Codex's implementation brief, architecture page and kit of 14 November, in the `codex` folder. Read in full. The kit was not run.

### The name and the repository

- ITHAKA Labs on [Constellate](https://labs.ithaka.org/project/text-mining/): a text-analysis platform, sunset on 1 July 2025.
- The [Capterra listing](https://www.capterra.com/p/10034630/Constellate/alternatives/) of an entity-management product called Constellate.
- [Constellagent](https://github.com/owengretzinger/constellagent) on GitHub: a desktop app that runs agents side by side in worktrees.
- The GitHub search API, the NuGet package index and the npm registry, asked for the names constellate, nightchart, orrery, asterism and agentmind.
- The hackathon's [overview](https://relate.devpost.com/) and [rules](https://relate.devpost.com/rules), read again for the README template, the required topic `relate`, and the store that judges inspect.

Not run on 15 November: anything on Windows itself, AgentMemory's extraction with a model, AgentMemory's hook helper against another host, the Agent Host from C#, any of the three usage readers, and the Codex call that spends a reset.
