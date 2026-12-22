#!/usr/bin/env bash
set -euo pipefail

repo_root=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
sdk_version=$(sed -n 's/.*"version"[[:space:]]*:[[:space:]]*"\([^"]*\)".*/\1/p' "$repo_root/global.json" | head -n 1)
install_dir=${DOTNET_INSTALL_DIR:-"$HOME/.dotnet"}
bin_dir=${DOTNET_BIN_DIR:-"$HOME/.local/bin"}

if [[ -z "$sdk_version" ]]; then
  printf 'No SDK version found in %s\n' "$repo_root/global.json" >&2
  exit 1
fi

if command -v dotnet >/dev/null 2>&1; then
  current_version=$(cd "$repo_root" && dotnet --version 2>/dev/null || true)
  if [[ "$current_version" == "$sdk_version" ]]; then
    printf '.NET SDK %s is already available\n' "$sdk_version"
    exit 0
  fi
fi

install_icu() {
  local elevate=()
  if [[ $(id -u) -ne 0 ]]; then
    if command -v sudo >/dev/null 2>&1; then
      elevate=(sudo -n)
    else
      printf 'ICU is required. Install libicu or run this script with package-manager privileges.\n' >&2
      return 1
    fi
  fi

  if command -v apt-get >/dev/null 2>&1; then
    "${elevate[@]}" apt-get update
    "${elevate[@]}" apt-get install -y libicu-dev
  elif command -v dnf >/dev/null 2>&1; then
    "${elevate[@]}" dnf install -y libicu
  elif command -v yum >/dev/null 2>&1; then
    "${elevate[@]}" yum install -y libicu
  elif command -v apk >/dev/null 2>&1; then
    "${elevate[@]}" apk add --no-cache icu-libs
  else
    printf 'ICU is required. Install libicu with your system package manager.\n' >&2
    return 1
  fi
}

if ! ldconfig -p 2>/dev/null | grep -q 'libicuuc\.so'; then
  install_icu
fi

if [[ ! -x "$install_dir/dotnet" ]] || ! "$install_dir/dotnet" --list-sdks | awk -v version="$sdk_version" '$1 == version { found = 1 } END { exit !found }'; then
  tmp_dir=$(mktemp -d)
  trap 'rm -rf "$tmp_dir"' EXIT
  curl -fsSL https://dot.net/v1/dotnet-install.sh -o "$tmp_dir/dotnet-install.sh"
  bash "$tmp_dir/dotnet-install.sh" --version "$sdk_version" --install-dir "$install_dir" --no-path
fi

mkdir -p "$bin_dir"
if [[ -e "$bin_dir/dotnet" && ! -L "$bin_dir/dotnet" ]]; then
  printf 'Refusing to replace existing file %s\n' "$bin_dir/dotnet" >&2
  exit 1
fi
ln -sf "$install_dir/dotnet" "$bin_dir/dotnet"

actual_version=$(cd "$repo_root" && PATH="$bin_dir:$PATH" dotnet --version)
if [[ "$actual_version" != "$sdk_version" ]]; then
  printf 'Expected .NET SDK %s, found %s\n' "$sdk_version" "$actual_version" >&2
  exit 1
fi

printf '.NET SDK %s is available at %s\n' "$sdk_version" "$bin_dir/dotnet"
