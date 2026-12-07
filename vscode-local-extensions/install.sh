#!/usr/bin/env bash
# Install the local VS Code extensions in the "vsix" folder (Linux / macOS / Codespaces / Dev Containers).
# Uses the "code" command when it is available; otherwise copies the unpacked
# extensions in "folders" into the VS Code server's extensions folder.
# Reload the window afterwards ("Developer: Reload Window").
set -u
here="$(cd "$(dirname "$0")" && pwd)"

if command -v code >/dev/null 2>&1 && code --version >/dev/null 2>&1; then
  for f in "$here"/vsix/*.vsix; do
    echo "Installing $(basename "$f") ..."
    code --install-extension "$f" --force || echo "[WARN] failed: $f"
  done
else
  # Codespaces uses ~/.vscode-remote, local Dev Containers use ~/.vscode-server
  for base in "$HOME/.vscode-remote" "$HOME/.vscode-server"; do
    [ -d "$base" ] || continue
    mkdir -p "$base/extensions"
    for d in "$here"/folders/*/; do
      echo "Copying $(basename "$d") to $base/extensions ..."
      cp -R "$d" "$base/extensions/"
    done
  done
fi
echo "Done. Reload the window (Developer: Reload Window) to activate the extensions."
