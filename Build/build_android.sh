#!/usr/bin/env bash
set -euo pipefail

# Automated Unity Android Landscape APK/AAB build helper.
# Set UNITY_BIN to your local Unity 6 LTS executable path before running.
PROJECT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
UNITY_BIN="${UNITY_BIN:-unity-editor}"

echo "Building Monkey King: Cloud & Iron (Android Landscape) from ${PROJECT_DIR}..."
"${UNITY_BIN}" \
  -quit \
  -batchmode \
  -nographics \
  -projectPath "${PROJECT_DIR}" \
  -buildTarget Android \
  -executeMethod MonkeyKing.EditorTools.ProjectAutoSetup.ConfigureAndBuildAndroid \
  -logFile "${PROJECT_DIR}/Build/unity_android_build.log"

echo "Done! Check Build/MonkeyKing_CloudAndIron.apk and Build/unity_android_build.log."
