# C next increment: production coding and observations

Source-backed preparation after the actual owned SDK/Mind catalogue check. Follow the existing
[C brief](C-recorder.md), contracts and [execution rules](../execution-rules.md). This plan is not
implementation or model/authentication evidence. EmptyLauncher keeps its no-prompt public surface.

## Owned run and capability gates

Build a separate coding-run facade: one fresh app-owned Git workspace, one pinned SDK client and
four newly acknowledged/verified contexts (importer, control, proposer, fixer). Associate one fixed
Mind registration and private bridge with each verified handle. Reuse the demonstrated proof,
closed bridge wire and retained SDK shutdown owner. Extract a small internal lifetime owner only
where actual shared ownership logic would otherwise be duplicated; add no generic session/RPC API.

Before inference, separately verify the public existing-login status and exact offered-tool set.
UseLoggedInUser=true supports stored OAuth or gh CLI authentication, but compatibility with Empty
mode's private home/no keytar is unproven. Only GetAuthStatusAsync and session GitHubAuth.GetStatusAsync
are candidates for a sanitized status-only check. No Login, SetCredentials, raw credential file/
gh-token extraction, provider-token fallback, copied credentials, interactive/browser flow or storage
change to manufacture success. Do not execute a model request until a reviewed capability gate passes.

Keep only four Mind tools plus enum-bounded read_source/write_source handlers. Role checks limit
which of ImportBatch.cs and SummaryExport.cs a context may write; no shell, arbitrary paths/packages/
processes or approval tool. Implement callbacks via SessionConfig.Tools. Typed options can update
availableTools/toolFilterPrecedence; initialize and inspect actual tool metadata. Match reported
McpServerName/McpToolName and Name/NamespacedName rather than guessing a prefix. The exact filter
transition and six-tool metadata need a fail-closed no-model compatibility check first. Tools.SetAsync
alone is not an offered-tool restriction. Source enum/signatures follow [the fixture interface](../../fixture/CheckpointLab/LiveSourceRecovery.md).

## Recorder and execution

Install SessionConfig.OnEvent before creation and subscribe before Send to avoid losing early
events. Synchronous callbacks enqueue into a bounded recorder queue without async void or HTTP
waits. Controller prompts use MessageSource.System and a stable ClientTurnId, never default user
provenance or author you. Correlate the submitted message id and observed turn/tool/event IDs and
timestamps. Missing facts remain unreported; never treat an assistant turn ending as session shutdown.

SendAndWaitAsync timeout does not abort. Retain the original send result, explicitly AbortAsync on
cancellation, then boundedly drain terminal/idle observations, source handlers and recorder receipts.
Unknown prompt/abort/receipt completion must not authorize retry, another write or false success.
Preserve completed-task cancellation checks and ownership through all close/dispose races.

Generic native turn/tool observations remain raw-only under current contracts. Their payloads must
avoid reserved tool=read_decision delivery grammar. The host owns actual packets and proposals;
the recorder must not duplicate them or fabricate composer words. Write handlers are actual observed
writers: validate role/scope, serialize exact writes, verify bytes, retain immutable snapshots/digests
and durable tool-call/content identities, then submit FileWritten through the host. A lost receipt
does not repeat a write. Feed independently observed versions into SourceRecoveryExperiment,
never canonical substitutes. Keep the exporter snapshot/control independent.

## Reviewed increments and proof

1. Shared owned run/session lifetime and bounded source tools, with existing-login/offered-tool
   compatibility gates. Tests cover wrong-handle/role/path, redirection, changed-content retries and cleanup.
2. Recorder correlation/outbox and abort/drain. Test early/duplicate/late events, overflow, lost receipts,
   cancellation/complete-task races and no duplicate host packet/proposal effects.
3. Four-stage composition with actual source compilation, R1 failure and R2 pass, unchanged exporter,
   stale holders and provenance. A real human's exact composer words remain required between proposer
   and fixer; no controller-generated approval can satisfy the live loop.

No model hello-world or scripted source replacement counts as the coding proof. Actual native tests
remain coordinator-scoped and follow two independent code reviews. Native UI/computer use is not authorized.

Primary pinned sources: [authentication](https://github.com/github/copilot-sdk/blob/v1.0.31/docs/auth/authenticate.md),
[client](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Client.cs),
[types](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Types.cs),
[RPC](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Generated/Rpc.cs),
[session](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Session.cs),
[events](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Generated/SessionEvents.cs).
Research by contract_event_review changed no files and ran no SDK/auth/model/UI action.
