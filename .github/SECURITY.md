# Security policy

## Supported versions
Only the latest release gets fixes. Please update before you report a problem.

## Report a security problem
Please do **not** open a public issue for security problems (for example the script or the capture helper DLL
reading or writing something it should not, or a way to run code through a picture or rule file).

Use GitHub's private report instead: **Security** tab of this repository > **Report a vulnerability**. Only the
maintainer can see it. Please describe what happens, the version and how to reproduce it.

You get an answer as soon as possible. When the problem is fixed, the release notes mention it (with your name if
you want).

## What the autosplitter does
- It reads only what `oot26_images/region.txt` names: a capture card (never a webcam), an area of the screen or one
  window.
- It sends nothing over the network.
- It writes only inside its own folder (`oot26_logs`, `oot26_backup`).
