<#
.SYNOPSIS
Writes an MCP config that starts Relate's own MCP server, read-only, on a committed store.
.DESCRIPTION
Resolves the pinned Relate binary with tools/relate/Get-Relate.ps1 and writes a JSON file with one
server entry. The binary path and the store path are absolute, as MCP hosts need. The file therefore
contains paths of this machine: do not commit it. The default output is under .relate/, which Git ignores.
.EXAMPLE
pwsh demo/agent/New-McpConfig.ps1
pwsh demo/agent/New-McpConfig.ps1 -Store build -OutputPath .relate/agent/build.mcp.json
#>
[CmdletBinding()]
param(
    [ValidateSet('loop', 'build')][string]$Store = 'loop',
    [string]$OutputPath
)
$ErrorActionPreference = 'Stop'
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$database = Join-Path $repo "demo/constellate-$Store.rl"
if (-not (Test-Path -LiteralPath $database)) { throw "Store not found: demo/constellate-$Store.rl" }
if (-not $OutputPath) { $OutputPath = Join-Path $repo ".relate/agent/constellate-$Store.mcp.json" }
$OutputPath = [IO.Path]::GetFullPath($OutputPath, (Get-Location).Path)
$relate = (& (Join-Path $repo 'tools/relate/Get-Relate.ps1') | Select-Object -Last 1)
$config = [ordered]@{
    mcpServers = [ordered]@{
        "constellate-$Store" = [ordered]@{
            command = $relate
            args    = @('serve', '--database', $database, '--mcp', 'stdio', '--read-only')
        }
    }
}
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($OutputPath)) | Out-Null
$config | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $OutputPath -Encoding utf8
Write-Output $OutputPath
