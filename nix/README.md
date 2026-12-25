# Keyko for NixOS / Nix

Keyko ships as a Nix flake with a package, an overlay and a NixOS module. The
package is built from source with nixpkgs' `buildDotnetModule` using the .NET 10
SDK and runs on `x86_64-linux` and `aarch64-linux`.

> **Note:** the Linux/NixOS build is experimental. The UI, config, snippets,
> themes and text expansion work, but global hotkeys, the tray icon and the
> Windows-only overlays are inactive until a platform layer exists (the same
> limitation as the Linux tarball release).

## Run or install

```bash
# try it without installing
nix run github:Marin-Kitagawa/keyko

# install into your user profile
nix profile install github:Marin-Kitagawa/keyko
```

The binary is installed as `Keyko` (with a desktop entry and icon under
`$out/share`).

## NixOS module

Add the repository as a flake input and enable the module:

```nix
{
  inputs = {
    nixpkgs.url = "github:NixOS/nixpkgs/nixos-unstable";
    keyko.url = "github:Marin-Kitagawa/keyko";
  };

  outputs = { self, nixpkgs, keyko, ... }: {
    nixosConfigurations.myhost = nixpkgs.lib.nixosSystem {
      system = "x86_64-linux";
      modules = [
        keyko.nixosModules.default
        {
          programs.keyko.enable = true;
          # optional: start with the graphical session (XDG autostart entry)
          programs.keyko.autostart = false;
        }
      ];
    };
  };
}
```

| Option | Default | Meaning |
| --- | --- | --- |
| `programs.keyko.enable` | `false` | Install Keyko system-wide. |
| `programs.keyko.package` | `pkgs.callPackage ./package.nix { }` | Package to install (override with `keyko.packages.${system}.default` or your own build). |
| `programs.keyko.autostart` | `false` | Install `/etc/xdg/autostart/keyko.desktop` so the graphical session starts Keyko. |

### Without the module

Use the overlay or the flake package directly:

```nix
# overlay
{
  nixpkgs.overlays = [ inputs.keyko.overlays.default ];
  environment.systemPackages = [ pkgs.keyko ];
}
```

Or with Home Manager:

```nix
{
  home.packages = [ inputs.keyko.packages.${pkgs.stdenv.hostPlatform.system}.default ];

  # optional: per-user autostart
  xdg.configFile."autostart/keyko.desktop".source =
    "${inputs.keyko.packages.${pkgs.stdenv.hostPlatform.system}.default}/share/applications/keyko.desktop";
}
```

## Files

| File | Purpose |
| --- | --- |
| `flake.nix` | Flake outputs: `packages.<system>.keyko` (default), `apps`, `overlays.default`, `nixosModules.default`, `checks`. |
| `flake.lock` | Pins `nixpkgs` (nixos-unstable rev `cdaea047`, .NET SDK 10.0.405 / runtime 10.0.16) for reproducible builds. |
| `nix/package.nix` | `buildDotnetModule` derivation: builds `src/Keyko` for Linux, vendors NuGet packages from `nuget-deps.json`, patches native libraries with `autoPatchelfHook`, wraps `Keyko` with the X11/GL/fontconfig runtime libraries, installs the desktop entry and icon. |
| `nix/module.nix` | NixOS module: `programs.keyko.{enable,package,autostart}`. |
| `nix/nuget-deps.json` | Locked NuGet dependencies (all packages restored by `dotnet restore` for `linux-x64` and `linux-arm64`, including .NET framework packs). |
| `nix/keyko.desktop` | Desktop entry template (`@OUT@` is replaced by the store path at build time). |

## How the package works

- The project targets `net10.0-windows10.0.19041.0`. The derivation passes
  `-p:EnableWindowsTargeting=true` so the Linux .NET 10 SDK restores, builds and
  publishes it.
- The publish is framework-dependent: the apphost runs on
  `dotnetCorePackages.runtime_10_0` (patched by nixpkgs for NixOS's ICU/OpenSSL
  layout), so `.NET` itself needs no extra patching.
- `autoPatchelfHook` rewrites `libSkiaSharp.so` (which needs `libfontconfig`).
  Avalonia's X11 backend and Skia `dlopen` X11, GL and fontconfig at runtime, so
  those are passed through `runtimeDeps` on `LD_LIBRARY_PATH` in the wrapper.
- The flake is validated by `.github/workflows/nix.yml`, which builds the package
  on `ubuntu-latest` and runs `Keyko help` plus the `--selftest` offscreen UI
  check under Xvfb.

## Updating the NuGet lockfile

When dependencies in `src/Keyko/Keyko.csproj` change, regenerate
`nix/nuget-deps.json`. With Nix installed:

```bash
nix build .#keyko --print-build-logs   # first run reports missing packages, if any
# or use the fetch-deps helper exposed by buildDotnetModule:
nix-shell -A keyko.fetch-deps   # legacy nix, or expose keyko.fetch-deps in a devShell
```

`nix/nuget-deps.json` is a JSON array of `{ "pname", "version", "hash" }`
entries, where `hash` is the SRI SHA-256 of the `.nupkg` file (the same format
`nuget-to-json` produces). The current list was generated from a clean restore
of `Keyko.csproj` for `-r linux-x64` and `-r linux-arm64` with the .NET 10 SDK.

## Notes

- Config lives in `$XDG_CONFIG_HOME/Keyko/config.json` (or
  `$KEYKO_CONFIG_DIR` if set), same as on other platforms.
- Fonts: Parisienne, Ruthie and Tangerine are bundled in the app; Pristina is a
  Windows system font, so the Linux build falls back to the system font for body
  text.
- The desktop file's `Exec` points at the Nix store wrapper, so both the menu
  entry and the optional autostart entry start the packaged app.
