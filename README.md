# MailTip for MediaPortal 1.39

A clean-room AnyCPU POP3/IMAP mail reader for MediaPortal 1. It shows the
latest 20 messages of one mailbox, the message body, and allows deleting a
message.

## Features

- POP3 or IMAP, SSL/TLS
- One account, configured in the plugin setup
- Password stored with Windows DPAPI (current user), not plain text
- Latest 20 messages, sorted newest first
- Subject, sender, date and body
- Delete with confirmation (POP3 or IMAP)
- Backdrop, DefaultWideHD, Titan, Apollo and PureVisionHD skin files plus a
  generic fallback for every other installed skin

## Install

The release page provides an MPE1 (recommended) and a ZIP for manual install.
The MailKit/MimeKit/BouncyCastle dependencies are included in the zip and MPE1.

1. Close MediaPortal.
2. Copy the DLLs to `<MediaPortal>\plugins\windows`.
3. Enable **MailTip** and open its setup to enter server, port, SSL, user and
   password.

## Keys

- `OK` / selection: load the message body
- `DELETE`: delete the selected message after confirmation
- `INFO`: refresh the mailbox
- `MENU`: account settings
- `BACK`: leave the window

## Scope

- One mailbox per installation (the original supported up to 10)
- POP3 and IMAP only; Exchange ActiveSync is not included
- No move-to-trash folder; POP3/IMAP delete is final
- No full MIME attachment viewer

## Third-party libraries

MailKit 3.6.0, MimeKit 3.6.0, BouncyCastle 1.9.0 and the Microsoft
System.Memory/System.Buffers packages. All are MIT-licensed; the DLLs are
included under `lib` and in the plugin package.

## Build

```powershell
.\build.ps1 -MediaPortalPath "C:\Program Files\Team MediaPortal\MediaPortal"
```

## Licence

GNU GPL v3. See `LICENSE`.
