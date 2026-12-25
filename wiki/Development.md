# Building, publishing and releases

### Local build and publish

```bash
dotnet build src/Keyko/Keyko.csproj -c Release
dotnet publish src/Keyko/Keyko.csproj -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableCompressionInSingleFile=true -o dist
```

The published `dist\Keyko.exe` is a self-contained single file (~56 MB compressed, includes the .NET runtime and Avalonia native libraries). A `Keyko.pdb` is emitted beside it. The app can be launched with `--minimized` to start in the tray.

### Release workflow

Three GitHub Actions workflows listen for pushes of tags matching `v*` (and manual `workflow_dispatch`):

| Workflow | Runner | Artifact |
| --- | --- | --- |
| `release-windows.yml` | windows-latest, .NET 10 | `Keyko-<version>-win-x64.zip` (Keyko.exe + README.adoc) |
| `release-linux.yml` | ubuntu-latest (x64, arm64) | `Keyko-<version>-linux-x64.tar.gz`, `Keyko-<version>-linux-arm64.tar.gz` |
| `release-macos.yml` | macos-latest (arm64, x64) | `Keyko-<version>-osx-arm64.tar.gz`, `Keyko-<version>-osx-x64.tar.gz` |

A final job downloads the artifacts and runs `gh release create` (or uploads with `--clobber` if the release exists); notes come from the annotated tag message. Linux and macOS builds are experimental: the UI, config, snippets and theming build and launch, but global hotkeys, tray autostart and the Windows-only overlays are inactive until a platform layer exists. macOS binaries are unsigned (right-click → Open on first launch). Artifacts are not code-signed.

![From tag to release artifacts](diagrams/release-pipeline.png)

### Tooling

| Tool | Purpose |
| --- | --- |
| `tools/IconGen` | Generates app.ico and PNG icon sizes from a source logo PNG. |
| `tools/FontSampler`, `tools/FontProbe` | Render font sample sheets / probe glyph coverage while choosing typefaces. |
| `tools/HotkeyProbe` | Small harness for testing `RegisterHotKey` behaviour. |
| `tools/capture-*.ps1`, `dump-windows.ps1`, `insert-memory.ps1`, `set-line.ps1`, `patch-release.ps1` | Screen/toast capture helpers used while documenting releases. |
| `docs/diagrams/` | Eight Diagram Design sources (`.html` with inline SVG, `keyko` profile) + `build_diagrams.py` + `png/` 2× exports used in the README and this wiki: architecture, hotkey flow, hotkey sequence, shortcut states, config model, launcher flow, system actions, release pipeline. No external diagram DSL is used. |
| `wiki/` | Markdown sources for this GitHub wiki (pages, `_Sidebar.md`, `_Footer.md`, diagrams and screenshots) + `publish-wiki.ps1`. |
| `design-mockups-v3.html` | Eight clickable, interactive UI design mockups (Parisienne / Pristina / Ruthie / Tangerine) for choosing the next visual direction. |
| `wiki/` | Markdown sources for the GitHub wiki (Home, guides, reference, architecture, troubleshooting). `wiki\publish-wiki.ps1` pushes them with git once the wiki has its first page. |
