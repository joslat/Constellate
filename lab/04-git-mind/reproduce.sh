#!/usr/bin/env bash
# Reproduces the Git and Markdown-store checks from the Comparison tab.
# Needs: the relate 1.0.0 binary, git 2.38 or newer, curl.
# Usage: RELATE=/path/to/relate ./reproduce.sh        (works in a throwaway folder it creates)
set -u
R="${RELATE:-relate}"; export DO_NOT_TRACK=1
HERE="$(cd "$(dirname "$0")" && pwd)"
W="$(mktemp -d)"; cd "$W"; echo "working in $W"

echo; echo "== 1. A Markdown mind with one decision, one fact and a full-text index"
mkdir mind
cat > seed.cypher <<'CY'
CREATE (x:Symbol {name:'PaymentClient.ChargeAsync'}),
       (d:Decision {name:'retry-3x', question:'charge-retry-policy', status:'active', by:'claude-code', body:'Retry ChargeAsync three times with backoff.'}),
       (f:Fact {name:'provider-drops-calls', by:'codex', body:'The provider drops about one call in fifty.'}),
       (d)-[:ABOUT]->(x), (d)-[:BASED_ON]->(f);
CREATE FULLTEXT INDEX mind_text IF NOT EXISTS FOR (n:Decision|Fact) ON EACH [n.body];
CY
"$R" query -d mind --snapshot-format markdown < seed.cypher > /dev/null
find mind -name '*.md' -not -name index.md -not -name log.md | sort

echo; echo "== 2. A fresh clone holds only the .md files"
mkdir clone; (cd mind && find . -name '*.md' -not -name index.md -not -name log.md -not -path './.cypherlite/*' -print0 | xargs -0 -I{} cp --parents {} ../clone/)
mkdir clone2; cp -r clone/. clone2/
echo "-- opened without the Markdown flag (expect a failure):"
echo "MATCH (n) RETURN count(n);" | "$R" query -d clone2 --csv 2>&1 | head -2
echo "-- opened with the flag (expect 3 nodes, 2 relationships, no mind_text index):"
printf 'MATCH (n) RETURN count(n) AS nodes;\nMATCH ()-[r]->() RETURN count(r) AS rels;\nSHOW INDEXES YIELD name RETURN collect(name) AS indexes;\n' | "$R" query -d clone --snapshot-format markdown --csv 2>&1
echo "-- search before the schema is replayed (expect IndexDoesNotExist):"
Q="MATCH (n:Decision|Fact) SEARCH n IN (FULLTEXT INDEX mind_text FOR 'retry' LIMIT 3) RETURN n.name;"
echo "$Q" | "$R" query -d clone --csv 2>&1 | head -2
cp mind/.cypherlite/schema/schema.cypher schema.cypher
"$R" query -d clone < schema.cypher > /dev/null
echo "-- search after replaying schema.cypher (expect retry-3x):"
echo "$Q" | "$R" query -d clone --csv 2>&1 | head -2

echo; echo "== 3. Outside edits: closed, then open"
sed -i 's/^status: active/status: superseded/' clone/Decision/retry-3x.md
echo "-- edited while closed, then reopened (expect superseded):"
echo "MATCH (d:Decision) RETURN d.name, d.status;" | "$R" query -d clone --csv 2>&1 | tail -1
( "$R" serve --database clone --http 7477 --auth relate:pw > serve.out 2> serve.err & echo $! > serve.pid ); sleep 2
curl -s -m 5 -u relate:pw -X POST http://127.0.0.1:7477/db/neo4j/query/v2 -H 'Content-Type: application/json' \
     -d '{"statement":"CREATE (:Fact {name:\"written-through-engine\", by:\"lab\", body:\"hello\"}) RETURN 1 AS ok"}' > /dev/null
sed -i 's/^status: superseded/status: rejected/' clone/Decision/retry-3x.md      # what git pull would do
kill -TERM "$(cat serve.pid)"; sleep 3
echo "-- server shutdown message (expect: final checkpoint failed):"; tail -1 serve.err
echo "-- reopen with the outside edit in place (expect a refusal):"
echo "MATCH (n:Fact) RETURN n.name;" | "$R" query -d clone --csv 2>&1 | head -1
sed -i 's/^status: rejected/status: superseded/' clone/Decision/retry-3x.md      # put the edit back
echo "-- reopen after reverting the edit (expect both facts; nothing lost):"
echo "MATCH (n:Fact) RETURN n.name ORDER BY n.name;" | "$R" query -d clone --csv 2>&1 | tail -2

echo; echo "== 4. A merge that is clean for Git and wrong for the graph"
mkdir repo; cd repo; git init -q -b main .; git config user.email lab@example.invalid; git config user.name lab
mkdir -p .mind/Symbol .mind/Fact
printf -- '---\ntype: Symbol\nname: PaymentClient.ChargeAsync\nfile: src/Payments/PaymentClient.cs\n---\n' > .mind/Symbol/PaymentClient.ChargeAsync.md
printf -- '---\ntype: Fact\nid: F-2QK7\nby: codex\nname: provider-drops-calls\n---\n\nThe provider drops about one call in fifty.\n' > .mind/Fact/provider-drops-calls.md
printf '.mind/.cypherlite/\n.mind/.cypherlite.lock\n.mind/.cypherlite.writer\n.mind/index.md\n.mind/log.md\n.mind/*/index.md\n.mind/*/log.md\n' > .gitignore
git add -A; git commit -q -m 'base mind'
git checkout -q -b a; mkdir -p .mind/Decision
printf -- '---\ntype: Decision\nid: D-7K2Q\nby: claude-code\nname: retry-3x\nquestion: charge-retry-policy\nstatus: active\nABOUT:\n  - "[[Symbol/PaymentClient.ChargeAsync]]"\nBASED_ON:\n  - "[[Fact/provider-drops-calls]]"\n---\n\nRetry ChargeAsync three times with backoff.\n' > .mind/Decision/retry-3x.md
git add -A; git commit -q -m 'a: decide to retry'
git checkout -q main; git checkout -q -b b; mkdir -p .mind/Decision
printf -- '---\ntype: Decision\nid: D-7K2Q\nby: codex\nname: no-retry-idempotent\nquestion: charge-retry-policy\nstatus: active\nABOUT:\n  - "[[Symbol/PaymentClient.ChargeAsync]]"\n  - "[[Symbol/IdempotencyStore.Put]]"\n---\n\nDo not retry. Send an Idempotency-Key and let the provider deduplicate.\n' > .mind/Decision/no-retry-idempotent.md
printf -- '---\ntype: Fact\nname: charges-are-not-idempotent\n---\n\nA repeated charge bills the customer twice.\n' > .mind/Fact/charges-are-not-idempotent.md
git add -A; git commit -q -m 'b: decide not to retry'
git checkout -q main; git merge -q --no-edit a; git merge -q --no-edit b
echo "-- git merged both branches: exit $?, conflict markers in $(grep -rl '<<<<<<<' .mind | wc -l) files"
cd ..
echo "-- the five graph checks, run on a temporary copy (expect four problems):"
T="$(mktemp -d)"; cp -r repo/.mind/. "$T/"
"$R" query -d "$T" --snapshot-format markdown --csv < "$HERE/mindcheck.cypher" 2>&1 | grep -v '^problem,about,items$'
echo "-- files changed in the repository by the check: $(cd repo && git status --porcelain | wc -l)"

echo; echo "== 5. Overlap or conflict: ask Git without touching a working tree"
mkdir wt; cd wt; git init -q -b main .; git config user.email lab@example.invalid; git config user.name lab
printf 'line1\nline2\nline3\n' > PaymentClient.cs; printf 'readme\n' > README.md; git add -A; git commit -q -m base
git checkout -q -b claude;  sed -i 's/line2/retry three times/' PaymentClient.cs;   git commit -q -am 'claude: retry'
git checkout -q main; git checkout -q -b codex;   sed -i 's/line2/send idempotency key/' PaymentClient.cs; git commit -q -am 'codex: idempotency'
git checkout -q main; git checkout -q -b copilot; echo more >> README.md;            git commit -q -am 'copilot: docs'
git checkout -q main
for pair in "claude codex" "claude copilot"; do set -- $pair; git merge-tree --write-tree --name-only "$1" "$2" > mt.out 2>&1; echo "merge-tree $1 x $2 -> exit $? $(sed -n '2p' mt.out)"; done
cd ..

echo; echo "== 6. PROFILE runs the statement; EXPLAIN does not"
printf 'PROFILE CREATE (:Probe {n:1});\nMATCH (p:Probe) RETURN count(p) AS after_profile;\nEXPLAIN CREATE (:Probe {n:2});\nMATCH (p:Probe) RETURN count(p) AS after_explain;\n' | "$R" query --csv 2>&1 | grep -A1 'after_'
