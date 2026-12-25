{
  description = "Keyko — cozy pastel global hotkey launcher (NixOS/Linux build)";

  inputs.nixpkgs.url = "github:NixOS/nixpkgs/nixos-unstable";

  outputs =
    { self, nixpkgs }:
    let
      systems = [
        "x86_64-linux"
        "aarch64-linux"
      ];
      forAllSystems = nixpkgs.lib.genAttrs systems;
    in
    {
      packages = forAllSystems (
        system:
        let
          pkgs = nixpkgs.legacyPackages.${system};
          keyko = pkgs.callPackage ./nix/package.nix { };
        in
        {
          inherit keyko;
          default = keyko;
        }
      );

      apps = forAllSystems (system: rec {
        keyko = {
          type = "app";
          program = "${self.packages.${system}.keyko}/bin/Keyko";
        };
        default = keyko;
      });

      overlays.default = final: _prev: {
        keyko = final.callPackage ./nix/package.nix { };
      };

      nixosModules = rec {
        keyko = import ./nix/module.nix;
        default = keyko;
      };

      checks = forAllSystems (system: {
        keyko = self.packages.${system}.keyko;
      });
    };
}
