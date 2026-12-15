#!/usr/bin/env bash
# Installs the apt packages CI needs, and the pinned ruff, unless they are all there already. The lists live here only. Usage: tools/ci_packages.sh
set -euo pipefail

# pulseaudio runs the private null-sink server of `make audio`, and pulseaudio-utils has its pactl and parec.
# xvfb and Mesa's software GL draw the frame checks (and give headless Godot a display); shellcheck lints tools/.
# python3-yaml is what tools/tests/release_files_test.py reads the workflow with.
packages=(xvfb libgl1-mesa-dri libglx-mesa0 libxi6 libxcursor1 libxrandr2 libxinerama1 shellcheck pulseaudio pulseaudio-utils python3-yaml)
# ruff lints tools/tests/*.py (make lint); it is not in apt, so it comes from pip at this pinned version.
ruff_version="0.15.20"

if dpkg -s "${packages[@]}" >/dev/null 2>&1; then
  echo "ci_packages: all present, skipping apt"
else
  sudo apt-get update -qq
  sudo apt-get install -y -qq "${packages[@]}"
fi

if [ "$(ruff --version 2>/dev/null || true)" = "ruff $ruff_version" ]; then
  echo "ci_packages: ruff $ruff_version present, skipping pip"
else
  sudo python3 -m pip install -q --break-system-packages "ruff==$ruff_version"
fi
