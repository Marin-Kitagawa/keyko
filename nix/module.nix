{ config, lib, pkgs, ... }:

let
  cfg = config.programs.keyko;
in
{
  options.programs.keyko = {
    enable = lib.mkEnableOption "Keyko, a cozy pastel global hotkey launcher (Linux support is experimental)";

    package = lib.mkOption {
      type = lib.types.package;
      default = pkgs.callPackage ./package.nix { };
      defaultText = lib.literalExpression "pkgs.callPackage ./package.nix { }";
      description = "The Keyko package to install.";
    };

    autostart = lib.mkOption {
      type = lib.types.bool;
      default = false;
      description = "Start Keyko automatically when the graphical session starts (installs an XDG autostart entry).";
    };
  };

  config = lib.mkIf cfg.enable {
    environment.systemPackages = [ cfg.package ];

    environment.etc = lib.mkIf cfg.autostart {
      "xdg/autostart/keyko.desktop".source = "${cfg.package}/share/applications/keyko.desktop";
    };
  };
}
