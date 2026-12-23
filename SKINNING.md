# Skinning MailTip

MailTip uses two windows:

- `MailTip.xml` – window ID `7970` (message list and detail view)
- `MailTipOverlay.xml` – window ID `79700` (full-screen message overlay)

The plugin publishes all data as `#MailTip.*` properties, so a skin only has
to place a listcontrol, labels, a textbox and the action buttons.

## Installation strategy

The MPE1 installs:

- polished files for **Backdrop**, **Titan** and **Apollo**
- per-skin layouts for all 26 selectable MediaPortal 1.39 skins
  (`Skins\<skin>\MailTip.xml` and `MailTipOverlay.xml`, scaled from the generic
  layout to the skin reference resolution; existing skin-local files on
  DefaultWideHD, LCARS, PureVisionHD 1080 and PureVisionHD 1080 XMAS 2026 are
  installed `NeverOverwrite`; aMPed includes `aMPed.settings.xml` for its skin
  defines)
- a **generic fallback** via `GenericSkinFile` into every other installed skin
- generic media assets into every supported skin

The fallback files are installed with `NeverOverwrite`, so skin-specific files
always win. All included layouts use only `font10`, `font11`, `font12`,
`font14` and `font16`, which are present in all supported skins.

## Controls – MailTip.xml (7970)

| ID | Type | Purpose |
| --- | --- | --- |
| 2 | `button` | change mailbox |
| 3 | `button` | delete/trash selected message |
| 4 | `button` | delete/trash all messages |
| 5 | `button` | save attachments |
| 9 | `button` | synchronize |
| 50 | `listcontrol` | message list |
| 6 | `textboxscrollup` | message body |
| 0 | `label` | any label bound to `#MailTip.*` properties |

The listcontrol uses the item `Label` for the subject, `Label2` for the sender
and `Label3` for the date/time. `IconImage` is set to `high.png`, `normal.png`,
`low.png` or the `*attachment.png` variants.

## Controls – MailTipOverlay.xml (79700)

| ID | Type | Purpose |
| --- | --- | --- |
| 10 | `fadelabel` | subject |
| 10 | `textboxscrollup` | body |
| 0 | `label` | sender/date/priority/size and attachment count |
| 0 | `image` | provider image (`#MailTip.MailboxProviderImage`) |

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

`#MailTip.Action` is one of `Idle`, `Receive`, `Delete`, `Trash`, `Connect`,
`Disconnect`. `#MailTip.MailAttachment` is the attachment count (0 or more).
`#MailTip.MailEnvelopeImage` is the priority/attachment icon file name.

## Customising

1. Copy `Skins\Generic\MailTip.xml` and `MailTipOverlay.xml` into your skin
   folder.
2. Adjust positions, fonts and textures.
3. Keep the control IDs and types unchanged.
4. Do not change the window IDs.

The included layout uses `black.png` as background and does not depend on
skin-specific MailTip media. The provider image property is empty unless the
account defines a `ProviderImage` file name.

## Loading behaviour

The mailbox is fetched in the background. On open `#MailTip.Action` shows
`Receive` and `#MailTip.ReceiveProgress...` shows `...`; the list,
`#MailTip.MailCount` and the `#MailTip.Mail*` properties fill in when the
server answers. A slow or unreachable server therefore no longer stalls the
render loop.
