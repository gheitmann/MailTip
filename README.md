# MailTip for MediaPortal 1.39

## Original project

- Original repository: https://www.team-mediaportal.com/extensions/plugins/system-utilities/email/mailtip
- Original author(s): Micropolis
- Licence: No licence information was published in the original extension listing; the MediaPortal 1.39 port is released under GNU GPL v3 (see LICENSE).
- This repository is an unofficial MediaPortal 1.39 port maintained by the
  Mediaportal-Plugin-Team. All credit for the original work remains with its authors.

A clean-room AnyCPU mail reader for MediaPortal 1. It manages up to ten POP3
or IMAP mailboxes, shows the message list and body, indicates attachments,
supports trash/delete, saves attachments and provides a full-screen overlay.
It publishes the original `#MailTip.*` properties, so existing MailTip skins
keep working.

## Features

- **Up to ten mailboxes**, each with its own protocol, server, port, SSL/TLS,
  user, password, provider image, trash folder and message limit.
- **POP3 and IMAP** via MailKit/MimeKit, with SSL/TLS and STARTTLS.
- **Message list** with sender, subject, date/time, priority and attachment
  indicator.
- **Message view** with sender, date/time, priority, size, subject and body.
- **Attachments:** attachment count, save to
  `Documents\MailTip\<subject>`.
- **Delete / trash:** IMAP messages can be moved to a configured trash folder;
  POP3 messages are deleted.
- **Filters and sorting:** all, unread, high priority, with attachments;
  date ascending/descending, sender, subject.
- **Overlay window** (`INFO`) with subject, body, attachments and provider
  image.
- **Settings** (`MENU`) for mailboxes and general options.
- **Original window IDs 7970 and 79700**, so existing MailTip skins keep
  working.

## Protocols

- POP3 and IMAP are supported.
- **Exchange ActiveSync (EAS) is not included.** EAS is a proprietary
  Exchange protocol; there is no maintained open-source client library in the
  MediaPortal 1 ecosystem. POP3/IMAP covers the standard mail providers.

## Install

The release page provides an MPE1 (recommended) and a ZIP for manual
installation.

1. Close MediaPortal.
2. Copy `Plugins\Windows\MailTip.dll` and the bundled MailKit/MimeKit/
   BouncyCastle/System.* DLLs to `<MediaPortal>\plugins\windows\`.
3. Use a skin that provides `MailTip.xml` and `MailTipOverlay.xml` (Titan,
   DefaultWideHD and the other maintained MediaPortal 1.39 skins do;
   third-party skins can add their own layouts using the control contract in
   `SKINNING.md`).
4. Enable **MailTip** in the MediaPortal plugins list and open it from the
   home or plugins menu.
5. Open `MENU` -> `Einstellungen` and add your mailbox.

## Keys

- `MENU` / `CONTEXT MENU`: action menu (mailbox, delete/trash, save
  attachments, synchronize, settings)
- `INFO`: full-screen message overlay
- `DELETE`: delete/trash the selected message
- `LEFT` / `RIGHT`: move between the list and the action buttons
- `BACK`: leave the window or overlay

## Properties

```
#MailTip.MailboxDescription
#MailTip.MailboxIncomingHost
#MailTip.MailboxProviderImage
#MailTip.MailCount
#MailTip.MailNumber
#MailTip.MailSender
#MailTip.MailSubject
#MailTip.MailDate
#MailTip.MailTime
#MailTip.MailPriority
#MailTip.MailSize
#MailTip.MailText
#MailTip.MailAttachment
#MailTip.MailEnvelopeImage
#MailTip.Action
#MailTip.ReceiveProgress...
#MailTip.TranslationAction
#MailTip.TranslationAttachment
#MailTip.TranslationMailboxEmpty
#MailTip.TranslationMailboxUndefined
#MailTip.TranslationNoAttachment
#MailTip.TranslationOf
#MailTip.TranslationPriority
#MailTip.FooterText
```

## Build

```powershell
.\build.ps1 -MediaPortalPath "C:\Program Files\Team MediaPortal\MediaPortal"
```

Requires Windows, .NET Framework 4.x and MediaPortal 1.39. The MailKit,
MimeKit, BouncyCastle and System.* assemblies are bundled in `lib`.

The build writes `dist\MailTip-2.1.2-AnyCPU.zip` and
`dist\MailTip-2.1.2.mpe1` plus SHA256 files.

## Version

- Package: `2.1.2` (the package ships only the plugin DLLs under
  `Plugins\Windows`, no `%Skin%` files; the window layouts are maintained in
  the skin projects)

## Scope

This is a clean-room implementation. It does not use Micropolis code or
binaries. EAS is intentionally omitted because it needs a proprietary
Exchange protocol implementation; POP3 and IMAP are fully implemented.

## Licence

GNU GPL v3. See `LICENSE`.

<!-- final-verification-screenshots -->
## Screenshots

Curated fullscreen screenshots from the MediaPortal 1.39 end-to-end verification (MailTip, x64, 1920x1080, seeded test data):

| Skin | View | Screenshot |
| --- | --- | --- |
| Apollo | Interaction state | ![MailTip - Apollo - Interaction state](docs/screenshots/x64-Apollo-interact-02.png) |
| Apollo | Main window | ![MailTip - Apollo - Main window](docs/screenshots/x64-Apollo-main-01.png) |
| Ares | Interaction state | ![MailTip - Ares - Interaction state](docs/screenshots/x64-Ares-interact-02.png) |
| Ares | Main window | ![MailTip - Ares - Main window](docs/screenshots/x64-Ares-main-01.png) |
