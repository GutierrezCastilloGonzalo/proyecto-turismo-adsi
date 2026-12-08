#!/bin/sh
# Bloquea commits y push a ramas default. Uso:
#   .husky/protect-default-branch.sh           # pre-commit (rama actual)
#   .husky/protect-default-branch.sh --push    # pre-push (stdin de git)

set -e
PROTECTED='^(develop|main|master)$'

fail() {
  echo ""
  echo "ERROR: no se permite $1 en la rama '$2'."
  echo "Crea una rama (feat/..., chore/..., fix/...) y abre un Pull Request hacia develop."
  echo ""
  exit 1
}

if [ "$1" = "--push" ]; then
  while read -r _local_ref _local_sha remote_ref _remote_sha; do
    [ -z "$remote_ref" ] && continue
    branch=${remote_ref#refs/heads/}
    if echo "$branch" | grep -Eq "$PROTECTED"; then
      fail "push" "$branch"
    fi
  done
  exit 0
fi

branch=$(git rev-parse --abbrev-ref HEAD)
if echo "$branch" | grep -Eq "$PROTECTED"; then
  fail "commit" "$branch"
fi
