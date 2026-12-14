#!/usr/bin/env bash
# Installs the apt packages CI needs, unless they are all there already (the AWS runners have no
# sudo and bake them in). The list lives here only. Usage: tools/ci_packages.sh
set -euo pipefail

# xvfb and Mesa's software GL draw the frame checks (and give headless Godot a display); shellcheck lints tools/.
packages=(xvfb libgl1-mesa-dri libglx-mesa0 libxi6 libxcursor1 libxrandr2 libxinerama1 shellcheck)

if dpkg -s "${packages[@]}" >/dev/null 2>&1; then
  echo "ci_packages: all present, skipping apt"
  exit 0
fi
sudo apt-get update -qq
sudo apt-get install -y -qq "${packages[@]}"
