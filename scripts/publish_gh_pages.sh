#!/usr/bin/env bash
set -euo pipefail

PROJECT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
BUILD_DIR="$PROJECT_DIR/Builds/WebGL"
WORKTREE_DIR="/tmp/gamejam15-gh-pages"

if [ ! -f "$BUILD_DIR/index.html" ]; then
  echo "[Error] WebGL build not found at $BUILD_DIR. Run GameJam -> Build WebGL first."
  exit 1
fi

rm -rf "$WORKTREE_DIR"
mkdir -p "$WORKTREE_DIR"
cp -R "$BUILD_DIR"/. "$WORKTREE_DIR"/
touch "$WORKTREE_DIR/.nojekyll"

REMOTE_URL="$(git -C "$PROJECT_DIR" remote get-url origin)"

git -C "$WORKTREE_DIR" init -b gh-pages >/dev/null
git -C "$WORKTREE_DIR" add -A
git -C "$WORKTREE_DIR" commit -m "Deploy WebGL build ($(date '+%Y-%m-%d %H:%M:%S'))" >/dev/null
git -C "$WORKTREE_DIR" remote add origin "$REMOTE_URL"
git -C "$WORKTREE_DIR" push --force origin gh-pages

rm -rf "$WORKTREE_DIR"
echo "==> Deployed WebGL build to gh-pages branch!"
