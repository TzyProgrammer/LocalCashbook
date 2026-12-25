"""Makes the fonts that a report is printed with.

In Plus Jakarta Sans, a 1 is narrower than an 8, so amounts below each other would not line up. The font does have
digits of one width, but as an extra that a PDF cannot tell from any other drawing: searching for an amount, or copying
it, would find nothing. In these fonts they are the normal digits. Extras that have the same problem are left out.

    pip install fonttools
    python tools/tabular.py
"""

from pathlib import Path

from fontTools import subset
from fontTools.ttLib import TTFont

FONTS = Path(__file__).parent.parent / "src/LocalCashbook.App/Assets/Fonts"
DIGITS = dict(zip("0123456789", "zero one two three four five six seven eight nine".split()))

for weight in ("Regular", "SemiBold", "Bold"):
    font = TTFont(FONTS / f"PlusJakartaSans-{weight}.ttf", recalcTimestamp=False)
    for table in font["cmap"].tables:
        table.cmap.update({ord(digit): f"{name}.tf" for digit, name in DIGITS.items() if ord(digit) in table.cmap})

    options = subset.Options(layout_features=["ccmp", "kern", "mark", "mkmk"], hinting=False, name_IDs=["*"], notdef_outline=True)
    subsetter = subset.Subsetter(options)
    subsetter.populate(unicodes=font.getBestCmap())
    subsetter.subset(font)

    for record in font["name"].names:
        if record.nameID in (1, 3, 4, 6, 16):
            text = record.toUnicode()
            record.string = text.replace("Plus Jakarta Sans", "Plus Jakarta Sans Tabular").replace("PlusJakartaSans", "PlusJakartaSansTabular")

    font.save(FONTS / f"PlusJakartaSansTabular-{weight}.ttf")
