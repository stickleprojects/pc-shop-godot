#!/usr/bin/env bash
# Installs the apt packages CI needs, unless they are all there already. The list lives here only. Usage: tools/ci_packages.sh
set -euo pipefail

# pulseaudio runs the private null-sink server of `make audio`, and pulseaudio-utils has its pactl and parec.
# xvfb and Mesa's software GL draw the frame checks (and give headless Godot a display); shellcheck lints tools/.
packages=(xvfb libgl1-mesa-dri libglx-mesa0 libxi6 libxcursor1 libxrandr2 libxinerama1 shellcheck pulseaudio pulseaudio-utils)

if dpkg -s "${packages[@]}" >/dev/null 2>&1; then
  echo "ci_packages: all present, skipping apt"
  exit 0
fi
sudo apt-get update -qq
sudo apt-get install -y -qq "${packages[@]}"
