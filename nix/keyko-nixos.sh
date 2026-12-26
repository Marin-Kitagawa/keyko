#!/usr/bin/env bash
# Keyko-nixos — run the standalone Linux Keyko binary on NixOS.
#
# The release tarball is a self-contained .NET bundle built for FHS Linux: its
# runtime expects ICU, libstdc++, fontconfig, OpenSSL, krb5, lttng-ust and the
# X11/GL libraries on the system loader path. NixOS has no global /usr/lib, so
# this launcher builds a small symlink-join of those libraries from nixpkgs and
# starts Keyko through the Nix glibc loader with them on the library path.
#
# Usage:
#   ./Keyko-nixos [Keyko arguments...]
#
# Keep this script next to the Keyko binary (it ships inside the Linux
# tarballs), or point KEYKO_BINARY at the binary. The combined library set is
# cached as a GC root under ${XDG_CACHE_HOME:-~/.cache}/keyko/nixos-libs and
# reused on later launches.
#
# Overrides:
#   KEYKO_BINARY         path to the Keyko binary (default: next to this script)
#   KEYKO_NIXOS_LIBS     use an existing library directory (with lib/)
#   KEYKO_NIXPKGS_FLAKE  nixpkgs flake ref (default: "nixpkgs" registry entry)
set -euo pipefail

die() { printf 'Keyko-nixos: %s\n' "$*" >&2; exit 1; }

self="$(readlink -f -- "${BASH_SOURCE[0]}")"
here="$(dirname -- "$self")"
bin="${KEYKO_BINARY:-$here/Keyko}"
[[ -x "$bin" ]] || die "cannot find the Keyko binary at $bin (keep Keyko-nixos beside Keyko, or set KEYKO_BINARY)"

case "$(uname -m)" in
  x86_64 | amd64) loader_name="ld-linux-x86-64.so.2" ;;
  aarch64 | arm64) loader_name="ld-linux-aarch64.so.1" ;;
  *) die "unsupported architecture $(uname -m)" ;;
esac

if [[ -n "${KEYKO_NIXOS_LIBS:-}" ]]; then
  libs="$KEYKO_NIXOS_LIBS"
else
  command -v nix >/dev/null 2>&1 || die "nix was not found on PATH; install Keyko with 'nix run github:Marin-Kitagawa/keyko' instead, or run ./Keyko if your environment already provides its libraries."

  cache_dir="${XDG_CACHE_HOME:-$HOME/.cache}/keyko"
  link="$cache_dir/nixos-libs"

  if [[ -L "$link" && -e "$link/lib/$loader_name" ]]; then
    libs="$(readlink -f -- "$link")"
  else
    mkdir -p "$cache_dir"
    libs="$(
      nix --extra-experimental-features 'nix-command flakes' build \
        --impure --print-out-paths --out-link "$link" --expr '
          let
            flakeRef = let e = builtins.getEnv "KEYKO_NIXPKGS_FLAKE"; in if e == "" then "nixpkgs" else e;
            pkgs = (builtins.getFlake flakeRef).legacyPackages.${builtins.currentSystem};
          in
          pkgs.symlinkJoin {
            name = "keyko-nixos-libs";
            paths = with pkgs; [
              glibc
              icu
              fontconfig
              freetype
              openssl
              libkrb5
              zlib
              lttng-ust_2_12
              stdenv.cc.cc.lib
              libGL
              xorg.libICE
              xorg.libSM
              xorg.libX11
              xorg.libXcursor
              xorg.libXext
              xorg.libXfixes
              xorg.libXi
              xorg.libXrandr
            ];
          }
        '
    )" || die "could not build the NixOS library set (check network access and flakes; alternatively run 'nix run github:Marin-Kitagawa/keyko')."
  fi
fi

loader="$libs/lib/$loader_name"
[[ -e "$loader" ]] || die "missing dynamic loader $loader"
[[ -e "$libs/lib/libicuuc.so" ]] || die "missing ICU in $libs/lib"
loader="$(readlink -f -- "$loader")"

lib_path="$libs/lib${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"
export LD_LIBRARY_PATH="$lib_path"

exec "$loader" --library-path "$lib_path" "$bin" "$@"
