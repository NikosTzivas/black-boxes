# Security Policy

## What Black Boxes is, and is not

Black Boxes draws opaque windows over your screen to stop **people** from reading private information. It is **not** a security boundary against software: window or tab capture, and apps with Screen Recording permission, can still read the content underneath. See the README for details.

## Privacy

- Everything runs locally. The app makes no network connections.
- Screenshots for keyword detection are processed in memory and never stored or sent.
- Templates are stored in `~/Library/Application Support/BlackBoxes/data-v2.json`.

## Reporting a vulnerability

Please do **not** open a public issue for a security problem. Use GitHub's private reporting:
**Security → Report a vulnerability** on the repository page.

You can expect an answer within about a week. This is a hobby project maintained by one person, so please be patient.

## Supported versions

Only the latest release receives fixes.
