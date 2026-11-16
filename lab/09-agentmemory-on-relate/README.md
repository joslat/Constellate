# Lab 09: Relate directly, and AgentMemory on Relate

Run on 15 November 2026 against Relate 1.0.1. Everything here ran on Linux. Nothing here has run on Windows yet.

The write-up is `docs/design/using-relate.md`.

## What is here

| File | What it does |
|---|---|
| `seed.cypher` | The checkpoint story in the ledger's schema v1: 23 nodes, 32 relationships |
| `stale.cypher` | Who still holds a superseded revision. Parameter `key` |
| `words.cypher` | From a check back to your recorded words. Parameter `check` |
| `received.cypher` | Who received a revision. Parameter `revision` |
| `BoltFromDotNet\` | The Neo4j driver for .NET against `relate serve`: six checks |
| `AgentMemoryOnRelate\` | AgentMemory 2.3.1 from NuGet, unchanged, against `relate serve`: 13 steps |
| `agentmemory_statements.py` | Pulls the Cypher out of AgentMemory's C# and asks Relate to plan each statement |
| `agentmemory_features.py` | Runs the Neo4j features AgentMemory depends on, one at a time |

## 1. The story and its three queries

```bash
relate query -d ./db < seed.cypher
relate query -d ./db --param key=import.checkpoint < stale.cypher
relate query -d ./db --param check=r2-17-before < words.cypher
relate query -d ./db --param revision=checkpoint-r1 < received.cypher
```

`stale.cypher` returned:

```text
chat-1,Implementer,checkpoint-r1,ctx-import-01,["ImportBatch.cs@1"],[false]
```

Chat 3, the Reviewer, also received revision 1. It is not in the result because your approval was sent to it at 10:47, so it holds revision 2 as well.

`words.cypher` returned:

```text
true,ImportBatch.cs@2,chat-4,ctx-import-02,checkpoint-r2,you,The importer must save each row and its checkpoint together.,chat-3,r1-17-before
```

## 2. The Neo4j driver for .NET

```bash
relate serve --database ./db --bolt 17688 --auth constellate:lab-only &
cd BoltFromDotNet
dotnet run -c Release -p:DriverVersion=6.3.0 -- bolt://127.0.0.1:17688 constellate lab-only ../stale.cypher
```

Output with driver 6.3.0, in the Linux machine that the Claude app runs on the PC:

```text
driver 6.3.0 | .NET 10.0.15 | Ubuntu 22.04.5 LTS | server agent: Relate/1.0.1 | protocol: 5.4
1 stale: chat-1 Implementer holds checkpoint-r1 via ctx-import-01, produced [ImportBatch.cs@1]
2 head: The importer must save each row and its checkpoint together. | at is ZonedDateTime = 2026-11-16T10:47:00Z
3 rollback leaves Tmp count = 0
4 constraint enforced: ClientException
5 two concurrent writes both applied, n = 2
6 300 Bolt round trips from .NET: 0.45 ms each
```

| Driver | Result | Where |
|---|---|---|
| 5.28.4 | Six of six, 0.52 ms | Cloud workspace, Ubuntu 24.04, IPv4 only (`BOLT_IPV6=0`) |
| 6.3.0 | Six of six, 0.45 ms | Linux machine on the PC, Ubuntu 22.04 |
| 6.5.1 | Six of six, 0.48 ms | Linux machine on the PC, Ubuntu 22.04 |

Two things to know:

- Driver 6.x always opens a dual-stack socket and has no switch for it. On a machine without IPv6 it cannot connect to anything. Driver 5.x has `WithIpv6Enabled`, and the test turns it off when `BOLT_IPV6=0`.
- The Linux `relate` binary needs glibc 2.39. Ubuntu 22.04 has 2.35, so there I started it through the loader from Ubuntu 24.04's `libc6` package.

## 3. AgentMemory, unchanged

Use a second, empty store, so the step counts are clean.

```bash
relate serve --database ./db-am --bolt 17689 --auth constellate:lab-only &
cd AgentMemoryOnRelate
dotnet run -c Release -- bolt://127.0.0.1:17689 constellate lab-only
```

Output:

```text
OK    bootstrap the schema (constraints, indexes, vector indexes, migrations)
OK    resolve the short-term and long-term services
OK    add a conversation and two messages
OK    read the messages back: 2 message(s)
OK    search messages by vector: 2 hit(s)
OK    add an entity
OK    add two facts
OK    supersede the first fact with the second: returned True
OK    read facts by subject: the cursor, then the row | each row and its checkpoint together
OK    search facts by vector: 1 hit(s), first: each row and its checkpoint together
OK    add a preference and search it: 1 hit(s)
OK    search entities by vector: 1 hit(s)
OK    assemble recall for a query (the full read path): RecallResult

13 step(s) passed, 0 failed
```

The embeddings are a local hash of the words, 16 numbers wide. No model is called, so this proves the storage and search path and says nothing about the quality of recall.

After the run the store held 14 constraints and 56 indexes (44 range, 6 vector, 3 full-text, 2 lookup, 1 point), and 12 `Migration` nodes. AgentMemory 2.3.1 brought Neo4j.Driver 6.3.0.

Then I loaded `seed.cypher` into the same store and ran `stale.cypher`. It returned the same row as in part 1. The labels after that:

```text
Artifact, Check, Conversation, Decision, Entity, Fact, Harness, Interaction, MemoryReadAudit,
Message, Migration, OBJECT, Packet, Preference, Revision, Session, Task, Workspace
```

## 4. What does not work

```text
session on database "coding-checkpoint-lab"  ->  Neo.ClientError.Database.DatabaseNotFound
CREATE DATABASE `coding-checkpoint-lab` ...  ->  UnsupportedAdministrationCommand
gds.version()                                ->  not available
```

Relate has one database, named `neo4j`. AgentMemory's coding service gives each project its own database, so it cannot start on Relate as published.

## 5. On Windows

Not run. From PowerShell in this folder:

```powershell
curl.exe -L -o relate.exe https://github.com/relatedb/relate/releases/download/v1.0.1/relate-windows-amd64.exe
cmd /c ".\relate.exe query -d .\db < seed.cypher"
Start-Process .\relate.exe -ArgumentList 'serve','--database','.\db','--bolt','17688','--auth','constellate:lab-only'
dotnet run -c Release --project BoltFromDotNet -p:DriverVersion=6.3.0 -- bolt://127.0.0.1:17688 constellate lab-only stale.cypher

Start-Process .\relate.exe -ArgumentList 'serve','--database','.\db-am','--bolt','17689','--auth','constellate:lab-only'
dotnet run -c Release --project AgentMemoryOnRelate -- bolt://127.0.0.1:17689 constellate lab-only
```

The release also carries `SHA256SUMS` for checking the download.
