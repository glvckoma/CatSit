# winget manifest (draft)

The manifests under `manifests/g/glvckoma/CatSit/0.1.1` are ready for a pull request to [microsoft/winget-pkgs](https://github.com/microsoft/winget-pkgs) once v0.1.1 is released.

Before submitting:

1. Publish the v0.1.1 release so `CatSit-Setup-0.1.1.exe` exists at the `InstallerUrl`.
2. Replace the zeroed `InstallerSha256` with the real hash: `winget hash CatSit-Setup-0.1.1.exe` (or `Get-FileHash -Algorithm SHA256`).
3. Set `ReleaseDate` to the release date.
4. Validate: `winget validate --manifest manifests/g/glvckoma/CatSit/0.1.1`, then a local test with `winget install --manifest manifests/g/glvckoma/CatSit/0.1.1` after enabling local manifests (`winget settings --enable LocalManifestFiles`).
5. Copy the `manifests` tree into a fork of winget-pkgs and open the pull request. `wingetcreate update glvckoma.CatSit --version <v> --urls <url> --submit` does later versions.

The installer is Inno Setup, per user (`PrivilegesRequired=lowest`), so the manifest uses `InstallerType: inno` and `Scope: user`.
