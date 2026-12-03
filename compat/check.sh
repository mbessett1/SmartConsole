#!/usr/bin/env bash
# Binary drop-in check: does an app compiled against the published package still run,
# unchanged, with this repo's SmartConsole.dll? Exits non-zero if the output differs.
set -euo pipefail
BASELINE="${1:-3.1.0}"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT

dotnet build "$ROOT/SmartConsole/SmartConsole.csproj" -c Release -nologo -v q
dotnet build "$ROOT/compat/Consumer.csproj" -c Release -nologo -v q -p:BaselineVersion="$BASELINE" -o "$WORK/baseline"

cp -r "$WORK/baseline" "$WORK/current"
cp "$ROOT/SmartConsole/bin/Release/netstandard2.0/SmartConsole.dll" "$WORK/current/"

run() { (cd "$1" && dotnet Consumer.dll </dev/null 2>&1 | sed -E 's/Completed in [0-9.]+ [a-z]+/Completed in N/'); }
run "$WORK/baseline" > "$WORK/baseline.log"
run "$WORK/current"  > "$WORK/current.log"

if diff -u "$WORK/baseline.log" "$WORK/current.log"; then
  echo "compat: output identical to Bessett.SmartConsole $BASELINE ($(wc -l < "$WORK/baseline.log") lines)"
else
  echo "compat: output differs from Bessett.SmartConsole $BASELINE" >&2
  exit 1
fi
