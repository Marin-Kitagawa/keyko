{
  lib,
  stdenv,
  buildDotnetModule,
  dotnetCorePackages,
  autoPatchelfHook,
  fontconfig,
  icu,
  libGL,
  libkrb5,
  lttng-ust_2_12,
  openssl,
  xorg,
  zlib,
}:

buildDotnetModule rec {
  pname = "keyko";
  version = "1.5.0";

  # Only the project sources are needed (the solution, docs, screenshots and
  # wiki stay out of the build store path).
  src = ../src/Keyko;

  projectFile = "Keyko.csproj";
  nugetDeps = ./nuget-deps.json;

  dotnet-sdk = dotnetCorePackages.sdk_10_0;
  dotnet-runtime = dotnetCorePackages.runtime_10_0;

  # The project targets net10.0-windows; the flag lets the Linux SDK
  # restore, build and publish it on Linux.
  dotnetFlags = [ "-p:EnableWindowsTargeting=true" ];

  executables = [ "Keyko" ];

  nativeBuildInputs = [ autoPatchelfHook ];

  # libSkiaSharp.so links fontconfig; libstdc++ is linked by the apphost.
  buildInputs = [
    fontconfig
    stdenv.cc.cc.lib
  ];

  # Avalonia's X11 backend and Skia dlopen these at runtime; buildDotnetModule
  # puts runtimeDeps on LD_LIBRARY_PATH in the wrapper.
  runtimeDeps = [
    fontconfig
    icu
    libGL
    libkrb5
    lttng-ust_2_12
    openssl
    xorg.libICE
    xorg.libSM
    xorg.libX11
    xorg.libXcursor
    xorg.libXext
    xorg.libXfixes
    xorg.libXi
    xorg.libXrandr
    zlib
  ];

  # Keep sibling native libraries in $out/lib/keyko resolvable.
  appendRunpaths = [ "$ORIGIN" ];

  postInstall = ''
    install -Dm644 ${./keyko.desktop} $out/share/applications/keyko.desktop
    sed -i "s|@OUT@|$out|g" $out/share/applications/keyko.desktop
    install -Dm644 ${../brand/keyko-256.png} $out/share/icons/hicolor/256x256/apps/keyko.png
  '';

  meta = {
    description = "Cozy pastel global hotkey launcher (Linux/NixOS build; global hotkeys are Windows-only for now)";
    homepage = "https://github.com/Marin-Kitagawa/keyko";
    mainProgram = "Keyko";
    platforms = [
      "x86_64-linux"
      "aarch64-linux"
    ];
  };
}
