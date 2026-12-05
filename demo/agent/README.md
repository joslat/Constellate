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
`.relate/agent/constellate-loop.mcp.json` and prints that path. Options: `-Store build` (for
`demo/constellate-build.rl`, once it exists) and `-OutputPath <file>`. The file holds absolute paths of your
machine and `.relate/` is ignored by Git: do not commit it.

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

Or add it for a project: `claude mcp add-json constellate-loop '<the JSON of the one server above>'`.

Any other MCP host (Cursor, VS Code, Codex, ...): add a stdio server with the same `command` and `args`; the
host's own config file differs, the three parts do not: command = the `relate` binary, args = `serve --database
<file>.rl --mcp stdio --read-only`.

## 3. Ask

Paste `briefing.md` to your agent, then a question from `questions.md`. `transcript.md` is a real recorded session
(one model, one question) so you can see what to expect.
