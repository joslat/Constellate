#!/usr/bin/env bash
# Checks behind the "Stores and folders" section of the Application tab.
# Needs the relate binary (set RELATE_BIN, default "relate") and git. Works in a throwaway folder.
set -euo pipefail
export DO_NOT_TRACK=1
R="${RELATE_BIN:-relate}"; W="$(mktemp -d)"; cd "$W"; echo "working in $W"

echo
echo "1. A Markdown mind that also holds other files."
echo "   Expect three rows: Decision D-1, Vault README, File auth.cs. The other files are ignored."
mkdir mind
printf 'CREATE (:Decision {name:"D-1", id:"D-1", question:"auth", status:"active", by:"copilot"})-[:ABOUT]->(:File {name:"auth.cs", path:"src/auth.cs"});\n' \
  | "$R" query -d mind --snapshot-format markdown > /dev/null
printf '# The shared mind\n' > mind/README.md
printf '* text eol=lf\n' > mind/.gitattributes
printf '{"workspace":"shop"}\n' > mind/mind.json
mkdir -p mind/_notes; echo scratch > mind/_notes/todo.txt
echo 'MATCH (n) RETURN labels(n) AS l, n.name AS name ORDER BY name;' \
  | "$R" query -d mind --snapshot-format markdown | grep -A3 "^rows"

echo
echo "2. A working store under .relate/store, in a folder that ignores itself."
echo "   Expect the engine's own files: .cypherlite, manifest.json, nodes, wal."
mkdir -p repo/.relate; printf '*\n' > repo/.relate/.gitignore
echo 'CREATE (:Session {id:"s1"});' | "$R" query -d repo/.relate/store > /dev/null
ls -A repo/.relate/store

echo
echo "3. The home checkout, seen from a linked worktree."
echo "   Expect the path of home/.git on both lines."
git init -q home; cd home
git -c user.email=a@b -c user.name=x commit -q --allow-empty -m init
git worktree add -q ../feature -b feature; cd ../feature
git rev-parse --git-common-dir
git rev-parse --path-format=absolute --git-common-dir
