#!/usr/bin/env python3
"""Generate per-skin MailTip.xml and MailTipOverlay.xml for all selectable 1.39 skins.

Layouts are scaled from Skins/Generic to each skin reference resolution.
Existing polish layouts (Apollo, Backdrop, Titan) are left untouched; skins
that already ship skin-local MailTip files are installed NeverOverwrite.
"""
import json
import pathlib
import re

ROOT = pathlib.Path(__file__).resolve().parent.parent
MATRIX = pathlib.Path(r"C:\OpenCode\mp-tools\audit\skin_plugin_matrix.json")
SKINS = ROOT / "Skins"
KEEP = {"Apollo", "Backdrop", "Titan"}

X_TAGS = {"posX", "width", "textureWidth", "itemWidth", "scrollbarWidth",
          "textXOff", "textXOff2", "textXOff3", "IconXOff"}
Y_TAGS = {"posY", "height", "textureHeight", "itemHeight", "scrollbarHeight",
          "textYOff", "textYOff2", "textYOff3", "IconYOff"}
TAG_RE = re.compile(r"<(" + "|".join(sorted(X_TAGS | Y_TAGS)) + r")>(\d+)</\1>")


def scale_xml(text, sx, sy):
    if sx == 1.0 and sy == 1.0:
        return text

    def repl(m):
        tag, value = m.group(1), int(m.group(2))
        if value == 0:
            return m.group(0)
        factor = sx if tag in X_TAGS else sy
        return "<%s>%d</%s>" % (tag, max(1, int(round(value * factor))), tag)

    return TAG_RE.sub(repl, text)


def main():
    data = json.load(open(MATRIX, encoding="utf-8"))
    made = 0
    for item in data["skins"]:
        skin = item["skin"]
        if skin in KEEP:
            continue
        w, h = [int(x) for x in item["resolution"].split("x")]
        sx, sy = w / 1920.0, h / 1080.0
        d = SKINS / skin
        (d / "Media").mkdir(parents=True, exist_ok=True)
        for name in ("MailTip.xml", "MailTipOverlay.xml"):
            src = SKINS / "Generic" / name
            text = src.read_text(encoding="utf-8-sig")
            out = scale_xml(text, sx, sy)
            if skin == "aMPed":
                out = out.replace("<controls>", "<controls>" + chr(10) + "    <import>aMPed.settings.xml</import>", 1)
            (d / name).write_text(out, encoding="utf-8")
        for asset in ("MailTip_panel.png", "MailTip_focus.png"):
            (d / "Media" / asset).write_bytes((SKINS / "Generic" / "Media" / asset).read_bytes())
        made += 1
        print("generated", skin, "%dx%d" % (w, h))
    print("total", made)


if __name__ == "__main__":
    main()
