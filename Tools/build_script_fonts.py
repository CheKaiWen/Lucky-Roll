"""Bakes Arabic and Tamil into fonts that Unity's legacy Text can draw.

Legacy Text cannot join Arabic letters or reorder Tamil vowel signs. So this shapes the game's text
ahead of time with HarfBuzz and stores each result as one glyph in the private use area: a whole
word for Arabic, and a syllable for Tamil. ScriptText.cs swaps those glyphs in at runtime.

Run it again after changing any Arabic or Tamil text, from the project root:

    python -I -X utf8 Tools/build_script_fonts.py --libs <folder with fontTools and uharfbuzz>

It needs `pip install fonttools uharfbuzz`. The --libs option is for when they are unpacked somewhere
that is not on the path. The source fonts in Tools/fonts are Noto, under the SIL Open Font License.
"""
import argparse
import os
import re
import sys

SOURCES = ("Assets/Scripts/Battle/LocText.cs", "Assets/Scripts/Battle/LevelIntros.cs", "Assets/Scripts/Battle/GameSettings.cs")
FONT_FOLDER = "Assets/Resources/Fonts"
TABLE_FILE = "script_glyphs.txt"
ARABIC_SOURCE = "Tools/fonts/NotoSansArabic-Regular.ttf"
TAMIL_SOURCE = "Tools/fonts/NotoSansTamil-Regular.ttf"
FIRST_ARABIC_CODE = 0xE000
FIRST_TAMIL_CODE = 0xF000
FIRST_ICON_CODE = 0xF800
ICON_COUNT = 64
ICON_ADVANCE = 1200
LAST_CODE = 0xF8FF

ARABIC_WORD = re.compile("[؀-ۿݐ-ݿ]+")
TAMIL_RUN = re.compile("[஀-௿]+")

CONSONANTS = "கஙசஞடணதநபமயரலவழளறனஜஶஷஸஹ"
CONJUNCTS = ("க்ஷ",)
VOWELS = "அஆஇஈஉஊஎஏஐஒஓஔஃ"
SIGNS = "ாிீுூெேைொோௌ்"
SHRI = "ஸ்ரீ"
TAMIL_SYLLABLE = re.compile(f"{SHRI}|{CONJUNCTS[0]}[{SIGNS}]?|[{CONSONANTS}][{SIGNS}]?|[{VOWELS}]")


def game_text():
    text = ""
    for path in SOURCES:
        with open(path, encoding="utf8") as file:
            text += file.read()
    return text


def arabic_words(text):
    return sorted(set(ARABIC_WORD.findall(text)))


def tamil_syllables(text):
    """Every syllable that can be spelled, so a small text change does not need a new font."""
    found = {SHRI}
    for base in list(CONSONANTS) + list(CONJUNCTS):
        found.add(base)
        found.update(base + sign for sign in SIGNS)
    found.update(VOWELS)

    for run in TAMIL_RUN.findall(text):
        leftover = TAMIL_SYLLABLE.sub("", run)
        if leftover:
            raise SystemExit(f"Cannot split Tamil text {run!r}: left with {leftover!r}")
        found.update(TAMIL_SYLLABLE.findall(run))
    return sorted(found)


def bake(source, strings, first_code, family):
    """Returns the finished font, and a code for each string."""
    import uharfbuzz as hb
    from fontTools import subset
    from fontTools.pens.ttGlyphPen import TTGlyphPen
    from fontTools.ttLib import TTFont
    from fontTools.ttLib.tables._c_m_a_p import CmapSubtable

    with open(source, "rb") as file:
        face = hb.Face(hb.Blob(file.read()))
    shaper = hb.Font(face)

    font = TTFont(source)
    order = font.getGlyphOrder()
    glyph_set = font.getGlyphSet()
    glyf = font["glyf"]
    hmtx = font["hmtx"]

    codes = {}
    mapping = {}
    added = []
    for index, string in enumerate(strings):
        buffer = hb.Buffer()
        buffer.add_str(string)
        buffer.guess_segment_properties()
        hb.shape(shaper, buffer, {})

        pen = TTGlyphPen(glyph_set)
        pen_x = 0
        for info, position in zip(buffer.glyph_infos, buffer.glyph_positions):
            if info.codepoint == 0:
                raise SystemExit(f"{source} has no glyph for {string!r}")
            pen.addComponent(order[info.codepoint], (1, 0, 0, 1, pen_x + position.x_offset, position.y_offset))
            pen_x += position.x_advance

        name = f"baked{index}"
        code = first_code + index
        if code > LAST_CODE:
            raise SystemExit("Ran out of private use codes.")

        glyph = pen.glyph()
        glyf[name] = glyph
        added.append((name, glyph, pen_x))
        codes[string] = code
        mapping[code] = name

    if first_code == FIRST_TAMIL_CODE:
        for index in range(ICON_COUNT):
            name = f"icon{index}"
            glyph = TTGlyphPen(glyph_set).glyph()
            glyf[name] = glyph
            added.append((name, glyph, ICON_ADVANCE))
            mapping[FIRST_ICON_CODE + index] = name

    font.setGlyphOrder(list(dict.fromkeys(order + [name for name, _, _ in added])))
    for name, glyph, advance in added:
        glyph.recalcBounds(glyf)
        hmtx[name] = (advance, getattr(glyph, "xMin", 0))

    table = CmapSubtable.newSubtable(4)
    table.platformID, table.platEncID, table.language = 3, 1, 0
    table.cmap = mapping
    font["cmap"].tables = [table]

    for name, value in ((1, family), (3, family), (4, family), (6, family.replace(" ", "")), (16, family)):
        if font["name"].getDebugName(name) is not None:
            font["name"].setName(value, name, 3, 1, 0x409)

    options = subset.Options()
    options.layout_features = []
    options.hinting = False
    options.name_IDs = ["*"]
    options.notdef_outline = True
    options.glyph_names = False
    subsetter = subset.Subsetter(options)
    subsetter.populate(gids=[font.getGlyphID(name) for name, _, _ in added])
    subsetter.subset(font)
    for tag in ("GSUB", "GPOS", "GDEF", "DSIG", "fpgm", "prep", "cvt ", "gasp", "hdmx", "LTSH", "VDMX"):
        if tag in font:
            del font[tag]
    return font, codes


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--libs", help="a folder holding fontTools and uharfbuzz")
    args = parser.parse_args()
    if args.libs:
        sys.path.append(args.libs)

    text = game_text()
    arabic, arabic_codes = bake(ARABIC_SOURCE, arabic_words(text), FIRST_ARABIC_CODE, "Lucky Arabic")
    tamil, tamil_codes = bake(TAMIL_SOURCE, tamil_syllables(text), FIRST_TAMIL_CODE, "Lucky Tamil")

    arabic.save(os.path.join(FONT_FOLDER, "LuckyArabic.ttf"))
    tamil.save(os.path.join(FONT_FOLDER, "LuckyTamil.ttf"))

    with open(os.path.join(FONT_FOLDER, TABLE_FILE), "w", encoding="utf8", newline="\n") as file:
        for string, code in sorted({**arabic_codes, **tamil_codes}.items(), key=lambda pair: pair[1]):
            file.write(f"{code:04X}\t{string}\n")

    print(len(arabic_codes), "Arabic words,", len(tamil_codes), "Tamil syllables")


if __name__ == "__main__":
    main()
