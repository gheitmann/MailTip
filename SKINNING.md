# Skinning MailTip

The plugin loads GUIGraphicsContext.Skin + "\\MailTip.xml".

## Installation strategy

The MPE1 installs polished files for DefaultWideHD, Backdrop, Titan, Apollo and
PureVisionHD 1080 (+ XMAS), and a generic fallback via GenericSkinFile into
every other installed skin. Generic files use NeverOverwrite.

The generic fallback uses ont12 and MailTip_panel.png / MailTip_focus.png.

## Window ID

3364

## Controls

- 3 listcontrol – messages
- 4 label – subject/sender
- 5 	extboxscrollup – body
- 6 label – status

## Customising

Copy Skins\\Generic\\MailTip.xml into the skin folder, adjust positions/fonts/
textures, and keep the control IDs and types unchanged.
