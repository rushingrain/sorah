#!/usr/bin/env bash
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$repo_root"

dotnet format Sorah.slnx
dotnet tool run xstyler -- -r -d src/Sorah -c Settings.XamlStyler

# XamlStyler.Console writes files with a UTF-8 BOM; strip it to keep files UTF-8 without BOM.
while IFS= read -r -d '' file; do
  if [ "$(head -c 3 "$file" | od -An -tx1 | tr -d ' \n')" = "efbbbf" ]; then
    tmp_file="$(mktemp)"
    tail -c +4 "$file" > "$tmp_file"
    mv "$tmp_file" "$file"
  fi
done < <(find src -type f \( -name '*.cs' -o -name '*.axaml' \) ! -path '*/bin/*' ! -path '*/obj/*' -print0)
