#!/usr/bin/env bash
# Keyko-nixos — run the standalone Linux Keyko binary on NixOS.
#
# The release tarball is a self-contained .NET bundle built for FHS Linux: its
# runtime expects ICU, libstdc++, fontconfig, OpenSSL, krb5, lttng-ust and the
# X11/GL libraries on the system loader path. NixOS has no global /usr/lib, so
# this launcher builds a small symlink-join of those libraries from nixpkgs,
# puts them on LD_LIBRARY_PATH, and starts Keyko.
#
# NixOS still needs an FHS ELF interpreter for any prebuilt Linux binary (that
# is what programs.nix-ld.enable or an FHS environment provides); the wrapper
# checks for it and points you at the native flake package if it is missing.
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

# The single-file .NET apphost reads its own bundle through /proc/self/exe, so
# it must be started normally (not via `ld-linux --library-path`); NixOS needs
# the FHS interpreter (nix-ld / FHS env) for that.
case "$(uname -m)" in
  x86_64 | amd64)
    interp=""
    for p in /lib64/ld-linux-x86-64.so.2 /lib/ld-linux-x86-64.so.2; do
      [[ -e "$p" ]] && interp="$p" && break
    done
    ;;
  aarch64 | arm64)
    interp=""
    for p in /lib/ld-linux-aarch64.so.1 /lib64/ld-linux-aarch64.so.1; do
      [[ -e "$p" ]] && interp="$p" && break
    done
    ;;
  *) die "unsupported architecture $(uname -m)" ;;
esac
[[ -n "$interp" ]] || die "no FHS ELF interpreter found (/lib64/ld-linux-*.so.*). Enable programs.nix-ld.enable (optionally with icu in programs.nix-ld.libraries), or use the native NixOS package: nix run github:Marin-Kitagawa/keyko"

if [[ -n "${KEYKO_NIXOS_LIBS:-}" ]]; then
  libs="$KEYKO_NIXOS_LIBS"
else
  command -v nix >/dev/null 2>&1 || die "nix was not found on PATH; install Keyko with 'nix run github:Marin-Kitagawa/keyko' instead, or run ./Keyko if your environment already provides its libraries."

  cache_dir="${XDG_CACHE_HOME:-$HOME/.cache}/keyko"
  link="$cache_dir/nixos-libs"

  if [[ -L "$link" && -e "$link/lib/libicuuc.so" ]]; then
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

[[ -e "$libs/lib/libicuuc.so" ]] || die "missing ICU in $libs/lib"
[[ -e "$libs/lib/libicui18n.so" ]] || die "missing ICU in $libs/lib"

export LD_LIBRARY_PATH="$libs/lib${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"
exec "$bin" "$@"
