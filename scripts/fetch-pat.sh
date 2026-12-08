#!/usr/bin/env bash
#
# fetch-pat.sh <rid> <dest_dir>
#
# Downloads the pinned Pat (Winlink engine, https://github.com/la5nta/pat, MIT) release
# binary for the given .NET runtime identifier, verifies it against a pinned SHA-256, and
# stages it at <dest_dir>/pat/ so it ships inside the IcomRigControl package. The app finds
# it next to its own executable (PatConfigWriter.BundledPatPath) and uses it as the default
# Pat path in the Winlink window.
#
# Pinned to Pat v1.1.0 (the version the config writer + status reader are grounded on).
# Asset names and SHA-256s were taken from the real v1.1.0 release assets (never guessed):
#   gh release view v1.1.0 --repo la5nta/pat  + sha256sum of each downloaded asset.
#
# Honest platform coverage (Pat v1.1.0 publishes no macOS arm64 build and no 64-bit Windows
# build):
#   win-x64     -> windows_i386  (32-bit; runs fine on 64-bit Windows)
#   linux-x64   -> linux_amd64
#   linux-arm64 -> linux_arm64   (Raspberry Pi 4/5 64-bit OS)
#   osx-x64     -> darwin_amd64  (extracted from the .pkg)
#   osx-arm64   -> built natively from the pinned v1.1.0 source with Go (Pat is Go, so a native
#                  Apple Silicon binary cross-/host-compiles cleanly; the Go module system verifies
#                  the source against the public checksum database). Falls back to the Intel .pkg
#                  binary + a Rosetta note if Go is not available on the build host.
#
# Never fails the packaging build: if a download or checksum fails, it stages a short
# README explaining how to install Pat by hand instead, and exits 0. A tampered or wrong
# asset is caught by the SHA-256 check and is NOT staged.
set -uo pipefail

RID="${1:-}"
DEST="${2:-}"
if [[ -z "$RID" || -z "$DEST" ]]; then
  echo "usage: fetch-pat.sh <rid> <dest_dir>" >&2
  exit 2
fi

PAT_VERSION="1.1.0"
BASE="https://github.com/la5nta/pat/releases/download/v${PAT_VERSION}"

case "$RID" in
  win-x64)     ASSET="pat_${PAT_VERSION}_windows_i386.zip"; SHA="b5854b1bc6dc8341b2ee8d5648e8a5990d1bf6d3a4c729df6ba8ce4145b373e0"; KIND="zip"; OUT="pat.exe" ;;
  linux-x64)   ASSET="pat_${PAT_VERSION}_linux_amd64.tar.gz"; SHA="0154a384b251be7ea31ddcbaed13ccf1cd3732a29392e883970b7b3e4340755a"; KIND="tgz"; OUT="pat" ;;
  linux-arm64) ASSET="pat_${PAT_VERSION}_linux_arm64.tar.gz"; SHA="c41f4439cc54246fad161ff020ca110f9927c1e5448477d5dffe97a0d4016c9a"; KIND="tgz"; OUT="pat" ;;
  osx-x64|osx-arm64) ASSET="pat_${PAT_VERSION}_darwin_amd64.pkg"; SHA="2e91cbcbfc307a1a37baa6cfc78d203934a2d16668b141ae70d864f4d142b849"; KIND="pkg"; OUT="pat" ;;
  *) echo "fetch-pat: unknown rid '$RID' — skipping Pat bundling." >&2; exit 0 ;;
esac

PATDIR="$DEST/pat"
mkdir -p "$PATDIR"

stage_license() {
  # MIT requires shipping the full license text + copyright notice with the binary, so fetch
  # the real LICENSE from the pinned tag. Fall back to a pointer only if the fetch fails.
  cat > "$PATDIR/PAT-LICENSE.txt" <<EOF
This folder contains Pat ${PAT_VERSION} (https://github.com/la5nta/pat), the Winlink engine
IcomRigControl bundles and drives for radio email. Pat is free, open-source software under
the MIT License. Its full license text follows.

----------------------------------------------------------------------
EOF
  if curl -fsSL "https://raw.githubusercontent.com/la5nta/pat/v${PAT_VERSION}/LICENSE" >> "$PATDIR/PAT-LICENSE.txt" 2>/dev/null; then
    :
  else
    cat >> "$PATDIR/PAT-LICENSE.txt" <<EOF
(Could not fetch the license text at build time. Read it at
https://github.com/la5nta/pat/blob/v${PAT_VERSION}/LICENSE — Pat is MIT-licensed,
Copyright (c) the Pat authors.)
EOF
  fi
}

# Apple Silicon: Pat ships no native arm64 binary, but Pat is Go — build one from the pinned
# source tag. Go's module system verifies the source against the public checksum database, so
# this is a trustworthy supply chain without a pinned binary hash. Returns 0 if it staged a
# native binary, 1 to fall through to the Intel/Rosetta path.
build_pat_from_source_arm64() {
  command -v go >/dev/null 2>&1 || { echo "fetch-pat: Go not found; falling back to the Intel binary." >&2; return 1; }
  echo "fetch-pat: building a native arm64 Pat ${PAT_VERSION} from source with Go…"
  local gp
  gp="$(go env GOPATH 2>/dev/null)" || return 1
  ( export GOOS=darwin GOARCH=arm64 GOFLAGS= ; go install "github.com/la5nta/pat@v${PAT_VERSION}" ) 2>"$TMP/goerr" || {
    echo "fetch-pat: go build failed: $(tail -n2 "$TMP/goerr" 2>/dev/null)" >&2; return 1; }
  # A host-arch (arm64) install lands in bin/pat; a cross install in bin/darwin_arm64/pat.
  local built
  built="$(find "$gp/bin" -type f -name pat 2>/dev/null | head -n1)"
  [[ -n "$built" && -f "$built" ]] || return 1
  cp "$built" "$PATDIR/pat"
  chmod +x "$PATDIR/pat" 2>/dev/null || true
  stage_license
  echo "fetch-pat: staged a native arm64 $PATDIR/pat (built from source)"
  return 0
}

stage_fallback_note() {
  cat > "$PATDIR/INSTALL-PAT.txt" <<EOF
Winlink needs the Pat program, which could not be bundled automatically this build.
Install Pat ${PAT_VERSION} (or newer) yourself from https://github.com/la5nta/pat/releases
and point the Winlink window (REMOTE -> Winlink) at it. Reason: $1
EOF
  # On a Mac, Pat's own release page has no simple installer (Intel .pkg only, no Apple
  # Silicon build), so Pat's author publishes a Homebrew tap — the easiest manual path,
  # and it compiles a NATIVE binary (Apple Silicon included). Point Mac users at it.
  if [[ "$RID" == osx-* ]]; then
    cat >> "$PATDIR/INSTALL-PAT.txt" <<'EOF'

On a Mac the simplest way to install Pat yourself is Homebrew:
  brew install la5nta/tap/pat
That builds a native binary for your Mac (both Apple Silicon and Intel). Then enter the
path it reports (run "which pat") in the Winlink window.
EOF
  fi
  echo "fetch-pat: $1 — staged INSTALL-PAT.txt instead." >&2
}

sha256_of() {
  if command -v sha256sum >/dev/null 2>&1; then sha256sum "$1" | awk '{print $1}';
  elif command -v shasum  >/dev/null 2>&1; then shasum -a 256 "$1" | awk '{print $1}';
  else echo "NO_SHA_TOOL"; fi
}

TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT

# Apple Silicon: prefer a native arm64 binary built from source; fall through to the Intel
# .pkg (already selected in the case above) + a Rosetta note only if Go is unavailable.
if [[ "$RID" == "osx-arm64" ]]; then
  if build_pat_from_source_arm64; then exit 0; fi
  echo "fetch-pat: using the Intel binary for osx-arm64 (will run under Rosetta 2)." >&2
fi

echo "fetch-pat: downloading $ASSET for $RID"
if ! curl -fsSL -o "$TMP/$ASSET" "$BASE/$ASSET"; then
  stage_fallback_note "download failed"
  exit 0
fi

GOT="$(sha256_of "$TMP/$ASSET")"
if [[ "$GOT" == "NO_SHA_TOOL" ]]; then
  stage_fallback_note "no SHA-256 tool on the build host to verify the download"
  exit 0
fi
if [[ "$GOT" != "$SHA" ]]; then
  stage_fallback_note "checksum mismatch (expected $SHA, got $GOT)"
  exit 0
fi

case "$KIND" in
  zip)
    if command -v unzip >/dev/null 2>&1; then
      ( cd "$TMP" && unzip -qo "$ASSET" )
    elif command -v python >/dev/null 2>&1; then
      python -c "import sys,zipfile; zipfile.ZipFile(sys.argv[1]).extractall(sys.argv[2])" "$TMP/$ASSET" "$TMP"
    elif command -v python3 >/dev/null 2>&1; then
      python3 -c "import sys,zipfile; zipfile.ZipFile(sys.argv[1]).extractall(sys.argv[2])" "$TMP/$ASSET" "$TMP"
    else
      stage_fallback_note "no unzip or python on the build host to open $ASSET"
      exit 0
    fi
    SRC="$(find "$TMP" -type f -name 'pat.exe' | head -n1)"
    ;;
  tgz)
    ( cd "$TMP" && tar xzf "$ASSET" 2>/dev/null )
    SRC="$(find "$TMP" -type f -name 'pat' ! -name '._*' | head -n1)"
    ;;
  pkg)
    # macOS component package: fully expand it and find the installed binary.
    if command -v pkgutil >/dev/null 2>&1; then
      pkgutil --expand-full "$TMP/$ASSET" "$TMP/expanded" >/dev/null 2>&1
      SRC="$(find "$TMP/expanded" -type f -name 'pat' -perm +111 2>/dev/null | head -n1)"
      [[ -z "${SRC:-}" ]] && SRC="$(find "$TMP/expanded" -type f -name 'pat' 2>/dev/null | head -n1)"
    else
      stage_fallback_note "pkgutil not available to open the macOS package"
      exit 0
    fi
    ;;
esac

if [[ -z "${SRC:-}" || ! -f "$SRC" ]]; then
  stage_fallback_note "could not find the pat binary inside $ASSET"
  exit 0
fi

cp "$SRC" "$PATDIR/$OUT"
chmod +x "$PATDIR/$OUT" 2>/dev/null || true
stage_license

if [[ "$RID" == "osx-arm64" ]]; then
  cat > "$PATDIR/README-apple-silicon.txt" <<EOF
Pat ${PAT_VERSION} has no native Apple Silicon build, so this is the Intel (amd64) binary. It
runs on Apple Silicon through Rosetta 2. If Winlink reports Pat will not start, install Rosetta
once with:  softwareupdate --install-rosetta --agree-to-license

Prefer a native Apple Silicon Pat? Install it with Homebrew (Pat's author's own tap, which
compiles a native binary), then point the Winlink window at it:
  brew install la5nta/tap/pat
  which pat        # the path to enter in REMOTE -> Winlink
EOF
fi

echo "fetch-pat: staged $PATDIR/$OUT"
exit 0
