#!/usr/bin/env bash
# ============================================================
# IcomRigControl — snapshot the finished documents for history
#
# Copies the current published deliverables into a dated folder under
# docs/published/archive/ and logs the snapshot (date + git commit + note) to
# docs/published/archive/VERSIONS.md, so you can always open an older version
# directly — on top of git history, which already keeps every committed copy.
#
# Usage:
#   bash scripts/archive-docs.sh ["a short note about this version"]
#
# Example:
#   bash scripts/archive-docs.sh "Installation Guide complete, 14 chapters"
# ============================================================
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
PUBLISHED="$REPO_ROOT/docs/published"
ARCHIVE="$PUBLISHED/archive"
NOTE="${1:-}"

DATE="$(date +%Y-%m-%d)"
SHA="$(git -C "$REPO_ROOT" rev-parse --short HEAD 2>/dev/null || echo "nogit")"
DEST="$ARCHIVE/${DATE}"

mkdir -p "$DEST"

# Copy every published deliverable (docx / pdf / md), but never the archive itself.
shopt -s nullglob
copied=0
for f in "$PUBLISHED"/*.docx "$PUBLISHED"/*.pdf "$PUBLISHED"/*.md; do
  cp -f "$f" "$DEST/"
  echo "  archived $(basename "$f")"
  copied=$((copied + 1))
done

# Also snapshot each guide's markdown mirror (the readable source form), but
# skip folder READMEs — those document the pipeline, they aren't deliverables.
for md in "$REPO_ROOT"/docs/*-guide/*.md "$REPO_ROOT"/docs/*-manual/*.md; do
  [ -e "$md" ] || continue
  [[ "$(basename "$md")" == "README.md" ]] && continue
  cp -f "$md" "$DEST/"
  echo "  archived $(basename "$md") (mirror)"
  copied=$((copied + 1))
done

if [[ "$copied" -eq 0 ]]; then
  echo "Nothing found to archive in $PUBLISHED" >&2
  rmdir "$DEST" 2>/dev/null || true
  exit 1
fi

# Append to the versions log.
LOG="$ARCHIVE/VERSIONS.md"
if [[ ! -f "$LOG" ]]; then
  {
    echo "# Document version history"
    echo ""
    echo "Each row is a saved snapshot under this folder (\`archive/<date>/\`). Git also"
    echo "keeps every committed version; this is the easy-to-open copy."
    echo ""
    echo "| Date | Commit | Files | Note |"
    echo "|---|---|---|---|"
  } > "$LOG"
fi
FILES_LIST="$(ls "$DEST" | tr '\n' ' ' | sed 's/ $//')"
echo "| ${DATE} | \`${SHA}\` | ${FILES_LIST} | ${NOTE} |" >> "$LOG"

echo ""
echo "Snapshot saved to: $DEST"
echo "Logged in:        $LOG"
