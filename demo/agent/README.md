# Bring your own agent

Point your own coding agent at the committed store `demo/constellate-loop.rl` and ask it questions about the
recorded loop. The agent talks to Relate's own MCP server (`relate serve --mcp stdio --read-only`), which offers
two tools, `get_schema` and `read_cypher`. No code of Constellate runs, and the server is read-only, so the file
cannot change.

## 1. Make the config for your machine

An MCP config needs the absolute path of the `relate` binary, and that file is named differently on each system.
From the repository root (PowerShell 7, any system):

```powershell
pwsh demo/agent/New-McpConfig.ps1
```

It runs `tools/relate/Get-Relate.ps1` (downloads and checks the pinned binary if needed), writes
`.relate/agent/constellate-loop.mcp.json` and prints that path. Options: `-Store build` (config for the build graph
`demo/constellate-build.rl`, written to `.relate/agent/constellate-build.mcp.json`) and `-OutputPath <file>`. The file
holds absolute paths of your machine and `.relate/` is ignored by Git: do not commit it.

The script has been run on Windows only. The binary names for macOS and Linux are pinned in
`tools/relate/releases.json`, but the script itself was not run there.

The entry it writes looks like this (paths are examples):

```json
{
  "mcpServers": {
    "constellate-loop": {
      "command": "/abs/path/to/tools/relate/bin/relate-<system>",
      "args": ["serve", "--database", "/abs/path/to/demo/constellate-loop.rl", "--mcp", "stdio", "--read-only"]
    }
  }
}
```

## 2. Connect your agent

Claude Code, for one run, using only this server:

```powershell
claude -p "<briefing + question>" --mcp-config .relate/agent/constellate-loop.mcp.json --strict-mcp-config `
  --allowedTools mcp__constellate-loop__get_schema mcp__constellate-loop__read_cypher
```

The same in bash:

```bash
claude -p "<briefing + question>" --mcp-config .relate/agent/constellate-loop.mcp.json --strict-mcp-config   --allowedTools mcp__constellate-loop__get_schema mcp__constellate-loop__read_cypher
```

Or add it as a standing server: `claude mcp add-json constellate-loop '<the JSON of the one server above>'`.
Leave `--scope` at its default (local), which keeps the entry out of the repository. With `--scope project`, Claude Code
writes a `.mcp.json` into the repository with the absolute paths of your machine in it: do not commit that file.

Any other MCP host (Cursor, VS Code, Codex, ...): add a stdio server with the same `command` and `args`; the
host's own config file differs, the two parts do not: command = the `relate` binary, args = `serve --database
<file>.rl --mcp stdio --read-only`.

## 3. Ask

Paste `briefing.md` to your agent, then a question from `questions.md`. `transcript.md` is a real recorded session
(one model, one question) so you can see what to expect.

## 4. The build graph

`pwsh demo/agent/New-McpConfig.ps1 -Store build` writes the same kind of config for `demo/constellate-build.rl`, the
history of this repository as a Relate store (server name `constellate-build`; use `--mcp-config
.relate/agent/constellate-build.mcp.json` and `mcp__constellate-build__...` in the commands above). `briefing.md`
describes the loop store, not this one: tell your agent to call `get_schema` first. No model session was run on the
build graph. A question a judge can ask of it:

> Which code was written while the brief still named GitHub Copilot as the first harness, and never touched after the
> brief named Claude Code?

The reference query is `demo/build-queries/01-work-under-a-replaced-rule.cypher`; compare your agent's rows with it.
