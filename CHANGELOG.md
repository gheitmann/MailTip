# Changelog

## 2.1.2 – 2026-12-25

### Changed

- The package ships only `Plugins\Windows\MailTip.dll` and its bundled
  MailKit/MimeKit/BouncyCastle/System.* assemblies; all `%Skin%` entries were
  removed because the maintained skins own `MailTip.xml` and
  `MailTipOverlay.xml`.

## 2.1.1 – 2026-12-23

### Added

- Per-skin `MailTip.xml` and `MailTipOverlay.xml` layouts for all 26 selectable
  MediaPortal 1.39 skins, scaled to each skin reference resolution. Existing
  skin-local files on DefaultWideHD, LCARS and PureVisionHD variants are
  protected with `NeverOverwrite`; aMPed imports `aMPed.settings.xml` so its
  list-width define resolves.
- `tools/generate_skins.py` and XML escaping in `tools/build_mpe1.py` for skin
  names containing `&`.

## 2.1.0 – 2026-12-10

### Fixed

- Messages are fetched on a worker thread and published back to the UI thread
  with `GUIWindowManager.SendThreadCallback`. Previously the client froze for
  the duration of the mail server connection, up to the 30 second socket
  timeout, on every open and every refresh tick.
- A fetch that is still running when the window closes no longer touches the
  destroyed window; the service connection is disposed in that case.

### Added

- Log line `MailTip: loaded N message(s) from <host>` for support requests.
- `packaging/mpe1.json` and `tools/build_mpe1.py` / `tools/verify_mpe1.py`, so
  the package is built from the repository like the other plugins.

### Changed

- The window opens immediately and shows the `Receive` action until the first
  result arrives.
