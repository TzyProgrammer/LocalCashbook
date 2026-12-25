#!/usr/bin/env bash
# Fails when a ledger, a key file, a backup, or a report was committed by accident.
set -euo pipefail

if git ls-files | grep -iE '\.(db|db-wal|db-shm|lcbackup|xlsx|pdf|docx)$|(^|/)keys\.json$'; then
  echo "These files can contain real financial data and do not belong in the repository." >&2
  exit 1
fi

echo "No data files found."
