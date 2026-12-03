#!/usr/bin/env bash
# Helpers for .github/workflows/release.yml (see docs/decisions/ADR-006.md). Run from the repository root.
#
#   release.sh detect
#       Prints "version=vX.Y.Z" when exactly one release in docs/releases/ is marked "Released in vX.Y.Z (" and
#       has no tag on origin yet, or "version=" when there is none. Fails when the release is not ready.
#   release.sh title vX.Y.Z
#       Prints the release title: the first heading of the release notes, without "# ".
#   release.sh notes vX.Y.Z owner/repo
#       Prints the release notes without their first heading, with relative links made absolute at the tag, so
#       they work on the GitHub release page.
set -euo pipefail

notes_file() { echo "docs/releases/$1.md"; }

check_version() {
  [[ "$1" =~ ^v[0-9]+\.[0-9]+\.[0-9]+$ ]] || { echo "::error::Not a version: '$1'" >&2; exit 1; }
}

detect() {
  local tags candidates=() file version
  tags=$(git ls-remote --tags origin | sed -n 's#.*refs/tags/\([^^]*\)$#\1#p')

  for file in docs/releases/v*.md; do
    version=$(basename "$file" .md)
    [[ "$version" =~ ^v[0-9]+\.[0-9]+\.[0-9]+$ ]] || continue
    grep -qxF "$version" <<<"$tags" && continue
    # Notes prepared for a release that is not published yet stay in the repository without a tag.
    if ! grep -qF "Released in $version (" "$file"; then
      echo "::notice::$version has release notes but is not marked as released; nothing to publish for it." >&2
      continue
    fi
    candidates+=("$version")
  done

  if [[ ${#candidates[@]} -eq 0 ]]; then
    echo "::notice::No release to publish." >&2
    echo "version="
    return
  fi
  if [[ ${#candidates[@]} -gt 1 ]]; then
    echo "::error::More than one release is marked as released without a tag: ${candidates[*]}" >&2
    exit 1
  fi

  version=${candidates[0]}
  if ! grep -qE "^## ${version//./\\.} — " CHANGELOG.md; then
    echo "::error::CHANGELOG.md has no '## $version — <date>' section." >&2
    exit 1
  fi
  if ! head -n 1 "$(notes_file "$version")" | grep -qE "^# ${version//./\\.}( |$)"; then
    echo "::error::$(notes_file "$version") must start with '# $version'." >&2
    exit 1
  fi
  echo "::notice::Release $version is ready and waits for approval." >&2
  echo "version=$version"
}

title() {
  check_version "$1"
  head -n 1 "$(notes_file "$1")" | sed 's/^# //'
}

notes() {
  check_version "$1"
  [[ "$2" =~ ^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$ ]] || { echo "::error::Not a repository: '$2'" >&2; exit 1; }
  local base="https://github.com/$2/blob/$1"
  # The notes live in docs/releases/: "../../" is the repository root, "../" is docs/ and "./" is docs/releases/.
  tail -n +2 "$(notes_file "$1")" | sed \
    -e "s#](\.\./\.\./#](${base}/#g" \
    -e "s#](\.\./#](${base}/docs/#g" \
    -e "s#](\./#](${base}/docs/releases/#g"
}

case "${1:-}" in
  detect) detect ;;
  title) title "${2:-}" ;;
  notes) notes "${2:-}" "${3:-}" ;;
  *) echo "Usage: release.sh detect | title vX.Y.Z | notes vX.Y.Z owner/repo" >&2; exit 2 ;;
esac
