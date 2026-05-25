# Releasing

Maintainer: [Felipe Araujo](https://github.com/feliperzk/).

This project must be distributed as an MSIX package because `UserNotificationListener` requires package identity and the `userNotificationListener` capability.

## Build a local release package

From the repository root:

```powershell
.\scripts\build-installer.ps1
```

Output:

```text
artifacts\installer\WinNotificationLogger-Setup\
artifacts\installer\WinNotificationLogger-Setup.zip
```

Upload `WinNotificationLogger-Setup.zip` to the GitHub release.

## First-run install behavior

The generated installer includes:

- `Install.cmd`: prompts for administrator elevation.
- `Install.ps1`: trusts the local certificate and installs the MSIX.
- `WinNotificationLogger.cer`: public certificate used for the local package signature.
- `WinNotificationLogger.msix`: packaged application.

The generated `.pfx` private key remains under `artifacts\cert\` and is ignored by Git.

## Public release signing

The local self-signed certificate is useful for development and testing. For a public release, use a trusted code-signing certificate or Microsoft Store packaging so users do not need to trust a local root certificate manually.
