# Security and privacy

Maintainer: [Felipe Araujo](https://github.com/feliperzk/).

WinNotificationLogger reads notification text that can include private data such as messages, email previews, calendar details, or one-time codes.

## Data handling

- Notifications are stored locally in `%LOCALAPPDATA%\WinNotificationLogger\notifications.json`.
- The app displays the locally stored notification history in the UI.
- Generated build artifacts, certificates, and packages are ignored by Git.

## Distribution

The development installer uses a locally generated self-signed certificate so Windows can install the MSIX package. For broad public distribution, prefer one of these options:

- publish through Microsoft Store;
- sign the MSIX with a certificate from a trusted code-signing authority;
- distribute inside a managed environment where the signing certificate is deployed by policy.

Do not commit private signing keys such as `.pfx`, `.p12`, `.snk`, `.key`, or `.pem` files.

## Reporting issues

For public repositories, report security issues privately if your hosting provider supports private vulnerability reports. Otherwise, avoid posting notification contents, credentials, or personal data in issues.
