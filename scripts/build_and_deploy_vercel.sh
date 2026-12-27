#!/usr/bin/env bash
set -euo pipefail

PROJECT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
UNITY_BIN="${UNITY_BIN:-/Applications/Unity/Hub/Editor/6000.3.10f1/Unity.app/Contents/MacOS/Unity}"
WEBGL_MODULE="/Applications/Unity/Hub/Editor/6000.3.10f1/Unity.app/Contents/PlaybackEngines/WebGLSupport"
BUILD_DIR="$PROJECT_DIR/Builds/WebGL"
LOG_FILE="$PROJECT_DIR/Logs/webgl-cli-build.log"

if [ ! -x "$UNITY_BIN" ]; then
  echo "[Error] Unity binary not found at: $UNITY_BIN"
  echo "You can override it via: UNITY_BIN=/path/to/Unity ./scripts/build_and_deploy_vercel.sh"
  exit 1
fi

if [ ! -d "$WEBGL_MODULE" ]; then
  echo "[Error] WebGL Build Support module is not installed for 6000.3.10f1."
  echo "Install it via Unity Hub -> Installs -> 6000.3.10f1 -> Add Modules -> Web Build Support."
  echo "Or via Unity Hub CLI:"
  echo "  \"/Applications/Unity Hub.app/Contents/MacOS/Unity Hub\" -- --headless install-modules --version 6000.3.10f1 -m webgl"
  exit 1
fi

echo "==> Building WebGL via Unity CLI..."
mkdir -p "$(dirname "$LOG_FILE")"
"$UNITY_BIN" \
  -batchmode \
  -quit \
  -projectPath "$PROJECT_DIR" \
  -executeMethod GameJam.Editor.WebGLBuilder.BuildReleaseCLI \
  -logFile "$LOG_FILE"

echo "==> WebGL build succeeded: $BUILD_DIR"

if [ "${1:-}" = "--deploy" ]; then
  echo "==> Deploying Builds/WebGL to Vercel (Production)..."
  npx --yes vercel "$BUILD_DIR" --prod
else
  echo "Tip: Pass --deploy to automatically deploy to Vercel:"
  echo "  ./scripts/build_and_deploy_vercel.sh --deploy"
fi
