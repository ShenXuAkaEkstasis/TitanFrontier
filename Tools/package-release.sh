#!/usr/bin/env bash
set -euo pipefail
VERSION="${1:-v0.1.0}"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"
mkdir -p Releases

if [ -d "Builds/macOS/Titan Frontier.app" ]; then
  ditto -c -k --sequesterRsrc --keepParent "Builds/macOS/Titan Frontier.app" "Releases/TitanFrontier-${VERSION}-macOS.zip"
fi
if [ -d "Builds/Windows" ]; then
  (cd Builds/Windows && zip -r "../../Releases/TitanFrontier-${VERSION}-Windows.zip" .)
fi
if [ -d "Builds/Linux" ]; then
  (cd Builds/Linux && zip -r "../../Releases/TitanFrontier-${VERSION}-Linux.zip" .)
fi

echo "Release archives are in Releases/."
