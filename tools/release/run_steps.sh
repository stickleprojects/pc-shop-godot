#!/usr/bin/env bash
# What the run instructions must name: both zips, each system's run step, and the two SmartScreen buttons.
# Sourced by release_notes.sh (refuses to write instructions without them) and check_zip.sh (checks them in the zip).
# shellcheck disable=SC2034 # used by the scripts that source this
run_steps=('windows-x86_64.zip' 'linux-x86_64.zip' 'PcShop.exe' 'chmod +x' 'More info' 'Run anyway')
