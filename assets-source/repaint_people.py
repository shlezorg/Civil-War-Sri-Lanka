"""Repaint Microsoft Rocketbox textures (MIT) as people of northern Sri Lanka in 1984.

Usage: python repaint_people.py <folder with one subfolder per avatar> <output folder>
Needs Pillow and numpy. The originals are not stored in this repository. See THIRD_PARTY.md.
Boxes are in 460ths of the texture: left, top, right, bottom.
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OLIVE, BLACK = (74, 80, 50), (30, 28, 27)
SIZE = 2048


def load(path):
    return np.asarray(Image.open(path).convert("RGB").resize((SIZE, SIZE), Image.LANCZOS)).astype(np.float32)


def cut(box):
    l, t, r, b = (int(v * SIZE / 460) for v in box)
    return slice(t, b), slice(l, r)


def light(a):
    return a @ np.array([0.3, 0.59, 0.11], np.float32)


def blur(a, radius):
    return np.asarray(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(radius))).astype(np.float32)


def looks_like_skin(a):
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    return (r > g + 12) & (g > b + 4) & (r - b > 38) & (r > 70)


def tone(a, box, target, contrast=1.0):
    """Shift an area so that its average becomes the target, keeping the detail."""
    s = cut(box)
    part = a[s]
    m = looks_like_skin(part)
    mean = part[m].mean(0)
    out = mean * (part / mean) ** contrast * (np.array(target, np.float32) / mean)
    a[s] = out


def dye(a, mask, colour, keep=1.0, smooth=0):
    """Dye cloth one colour. `smooth` removes the old print and leaves only the large folds."""
    l = light(a)
    if smooth:
        l = blur(l, smooth)
    used = l[mask & (light(a) > 40)]
    shade = np.clip(1 + (l / max(np.median(used), 1) - 1) * keep, 0, 1.25)
    a[mask] = (np.array(colour, np.float32) * shade[..., None])[mask]


def area(*boxes):
    m = np.zeros((SIZE, SIZE), bool)
    for b in boxes:
        m[cut(b)] = True
    return m


def weave(a, mask, amount=5):
    noise = np.random.default_rng(1).normal(0, amount, (SIZE, SIZE, 1)).astype(np.float32)
    a[mask] = (a + noise)[mask]


# Mouth and eyeball. They keep their own colours, except that every iris becomes brown.
EYES = [(0, 285, 78, 460), (90, 384, 162, 460)]
FACE = (150, 100, 310, 230)


def head(path, skin, hat=None, eyes_at=EYES, lift=1.0):
    """`lift` brightens a picture that is too dark for its skin to be recognised."""
    a = load(path)
    if lift != 1:
        a[~area(*eyes_at)] *= lift
    el, et, er, eb = eyes_at[1]
    gy, gx = np.ogrid[:SIZE, :SIZE]
    ball = (gy - (et + eb) / 2 * SIZE / 460) ** 2 + (gx - (el + er) / 2 * SIZE / 460) ** 2 < (33 * SIZE / 460) ** 2
    inside = area(*eyes_at) & (ball | (a[..., 0] > a[..., 1] + 12))
    hat_mask = area(*hat[0]) & ~looks_like_skin(a if lift == 1 else blur(a, 6)) & ~inside if hat else None
    original = a.copy()
    gain = np.array(skin, np.float32) / original[cut(FACE)][looks_like_skin(original[cut(FACE)])].mean(0)
    a *= gain
    # Hair: almost black, with some of its shine.
    hair = ~looks_like_skin(original) & (light(original) < 95)
    a[hair] = light(original)[hair][:, None] * np.array([0.30, 0.27, 0.25], np.float32)
    eyes = area(*eyes_at)
    if hat:
        eyes &= inside
    a[eyes] = original[eyes]
    l, top, right, bottom = eyes_at[1]
    y, x = np.ogrid[:SIZE, :SIZE]
    middle = SIZE / 460 * np.array([(top + bottom) / 2 + 5, (l + right) / 2 - 5])
    iris = (y - middle[0]) ** 2 + (x - middle[1]) ** 2 < (13 * SIZE / 460) ** 2
    coloured = iris & (light(original) < 175)
    a[coloured] = light(original)[coloured][:, None] * np.array([0.75, 0.48, 0.32], np.float32)
    if hat:
        a[hat_mask] = original[hat_mask]
        dye(a, hat_mask, hat[1], 0.12, 30)
        weave(a, hat_mask)
    return a


def boy(src, out):
    """A schoolboy: plain white shirt and blue shorts. The number on the shirt goes."""
    skin_gain = np.array([1.58, 1.52, 1.46], np.float32)

    def lighter(a):
        # Palms and nails are bright already, so they are lifted less.
        much = np.clip((150 - light(a)) / 90, 0, 1)[..., None]
        return a * (1 + (skin_gain - 1) * much)

    body = load(src / "Male_Child_02" / "cm012_body_color.tga")
    collar = area((190, 178, 270, 248)) & (blur(light(body), 3) < 70)
    shorts = area((0, 0, 131, 107), (329, 0, 460, 107))
    shirt = area((147, 0, 313, 412), (0, 197, 140, 279), (320, 197, 460, 279)) & ~collar
    bare = ~shirt & ~shorts & ~area((108, 320, 150, 392), (310, 320, 352, 392))
    body[bare] = lighter(body)[bare]
    # The number and the dark edge of the shirt become as bright as the cloth around them.
    printed = shirt & (blur((np.abs(light(body) - np.median(light(body)[shirt])) > 16) * 255.0, 6) > 25)
    body[printed] = np.median(body[shirt], axis=0)
    dye(body, shirt, (214, 212, 204), 0.30, 34)
    dye(body, shorts, (44, 58, 104), 0.7)
    weave(body, shirt | shorts, 3)

    head = load(src / "Male_Child_02" / "cm012_head_color.tga")
    line = [(0, 0), (460, 0), (460, 195), (385, 172), (374, 132), (338, 122), (322, 84), (308, 62), (232, 54), (152, 62), (138, 84), (122, 122), (86, 132), (75, 172), (0, 195)]
    drawn = Image.new("L", (SIZE, SIZE))
    ImageDraw.Draw(drawn).polygon([(x * SIZE / 460, y * SIZE / 460) for x, y in line], fill=255)
    hair = np.asarray(drawn.filter(ImageFilter.GaussianBlur(26))).astype(np.float32)[..., None] / 255
    dark = light(head)[..., None] * np.array([0.46, 0.41, 0.38], np.float32)
    eyes = area((0, 282, 92, 460), (91, 386, 162, 460))
    painted = lighter(head) * (1 - hair) + dark * hair
    painted[eyes] = head[eyes]
    for a, part in ((body, "body"), (painted, "head")):
        Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(out / f"kugan_{part}.jpg", quality=92)
        n = load(src / "Male_Child_02" / f"cm012_{part}_normal.tga")
        Image.fromarray(n.astype(np.uint8)).resize((1024, 1024), Image.LANCZOS).save(out / f"kugan_{part}_normal.png")


def main(src, out):
    out.mkdir(parents=True, exist_ok=True)

    def save(a, name):
        Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(out / f"{name}.jpg", quality=92)

    def normal(folder, stem, name, flat=None):
        a = load(src / folder / f"{stem}_normal.tga")
        if flat is not None:
            a[flat] = (128, 128, 255)
        Image.fromarray(a.astype(np.uint8)).resize((1024, 1024), Image.LANCZOS).save(out / f"{name}_normal.png")

    def hands(a, boxes, skin):
        for b in boxes:
            tone(a, b, skin)

    # Soldiers: plain olive green, no camouflage, flags, names or unit badges.
    def soldier(f, stem, name, skin, green=OLIVE, lift=1.0):
        a = load(src / f / f"{stem}_body_color_acu.tga")
        boots = area((100, 320, 178, 460), (267, 320, 345, 460), (10, 175, 125, 212), (335, 175, 450, 212))
        # The boots are cream, and the uniform around them is grey.
        soft = blur(a, 6)
        boots &= soft[..., 0] - soft[..., 2] > 17
        boots |= area((112, 326, 139, 400), (102, 400, 150, 460), (150, 412, 165, 460), (165, 425, 192, 460),
                      (321, 326, 347, 400), (310, 400, 361, 460), (295, 412, 310, 460), (268, 425, 295, 460))
        hand_boxes = [(0, 385, 98, 460), (362, 385, 460, 460)]
        skin_mask = area(*hand_boxes) & looks_like_skin(a * lift)
        cloth = ~boots & ~skin_mask & (light(a) > 6)
        kept = a * lift
        hands(kept, hand_boxes, skin)
        dye(a, cloth, green, 0.12, 30)
        weave(a, cloth)
        dye(a, boots, BLACK, 0.6)
        a[skin_mask] = kept[skin_mask]
        save(a, f"{name}_body")
        normal(f, f"{stem}_body", f"{name}_body")
        save(head(src / f / f"{stem}_head_color_acu.tga", skin, ([(0, 215, 460, 460)], green), lift=lift), f"{name}_head")
        normal(f, f"{stem}_head", f"{name}_head")

    soldier("Military_Male_02", "sm024", "nimal", (146, 98, 68))
    soldier("Military_Male_05", "sm022", "asela", (140, 95, 68), (80, 86, 56))
    soldier("Military_Male_06", "sm021", "ruwan", (122, 80, 57), (70, 78, 48), 1.9)

    # Men in the queue: shirt colour, trouser colour, hand boxes.
    men = [
        ("Male_Adult_14", "m012", "sickman", (138, 92, 66), (205, 200, 186), (120, 104, 82), 0,
         [(130, 60, 330, 400), (0, 195, 135, 390), (325, 195, 460, 390)], [(0, 0, 138, 208), (328, 0, 460, 208)], [(0, 383, 112, 460), (346, 383, 460, 460)]),
        ("Male_Adult_08", "m014", "man1", (120, 78, 54), None, None, 0, [], [], [(0, 336, 110, 460), (346, 336, 460, 460)]),
        ("Male_Adult_02", "m003", "man2", (156, 108, 78), (178, 150, 92), (72, 60, 50), 8,
         [(145, 20, 310, 390), (0, 195, 145, 384), (315, 195, 460, 384)], [(0, 0, 142, 205), (322, 0, 460, 205)], [(0, 378, 115, 460), (345, 378, 460, 460)]),
        ("Wood_Male_01", "m110", "man3", (128, 84, 58), (196, 186, 164), (98, 84, 66), 0,
         [(145, 0, 312, 375), (0, 200, 148, 388), (312, 200, 460, 388)], [(0, 12, 142, 200), (318, 12, 460, 200)], [(0, 384, 108, 460), (350, 384, 460, 460)]),
    ]
    for f, stem, name, skin, shirt, trousers, smooth, shirt_boxes, trouser_boxes, hand_boxes in men:
        a = load(src / f / f"{stem}_body_color.tga")
        hand_mask = area(*hand_boxes) & looks_like_skin(a)
        kept = a.copy()
        hands(kept, hand_boxes, skin)
        if shirt:
            sleeves_and_body = area(*shirt_boxes)
            dye(a, area(*trouser_boxes) & ~hand_mask & ~sleeves_and_body, trousers, 0.7)
            dye(a, sleeves_and_body & ~hand_mask, shirt, 0.8, smooth)
        a[hand_mask] = kept[hand_mask]
        save(a, f"{name}_body")
        normal(f, f"{stem}_body", f"{name}_body")
        eyes_at = [(0, 285, 54, 460), (56, 288, 128, 366)] if name == "man3" else EYES
        save(head(src / f / f"{stem}_head_color.tga", skin, None, eyes_at), f"{name}_head")
        normal(f, f"{stem}_head", f"{name}_head")

    # Women: a plain short-sleeved blouse. The saree itself is a separate mesh.
    women = [
        ("Female_Adult_02", "f002", "yogarani", (142, 95, 68), (112, 34, 58), (130, 0, 330, 400), (0, 125, 160, 240), (300, 125, 460, 240), 78),
        ("Female_Adult_11", "f011", "woman2", (126, 82, 58), (40, 78, 74), (140, 0, 320, 460), (0, 160, 160, 275), (300, 160, 460, 275), 78),
    ]
    for f, stem, name, skin, blouse, torso, left, right, elbow in women:
        a = load(src / f / f"{stem}_body_color.tga")
        was_skin = looks_like_skin(a) & (light(a) > 105) & ~area(torso, left, right)
        neck = area((torso[0] + 60, 160, torso[2] - 60, 290)) & looks_like_skin(a) & (light(a) > 105)
        mean = a[was_skin].mean(0)
        toned = a * (np.array(skin, np.float32) / mean)
        cloth = area(torso, left, right) & ~neck
        dye(a, cloth, blouse, 0.6, 10)
        weave(a, cloth, 3)
        arms = area((0, left[1], elbow, left[3]), (460 - elbow, right[1], 460, right[3]))
        a[arms] = np.array(skin, np.float32)
        weave(a, arms, 2)
        a[was_skin | neck] = toned[was_skin | neck]
        save(a, f"{name}_body")
        normal(f, f"{stem}_body", f"{name}_body", cloth | arms)
        save(head(src / f / f"{stem}_head_color.tga", skin), f"{name}_head")
        normal(f, f"{stem}_head", f"{name}_head")
        o = Image.open(src / f / f"{stem}_opacity_color.tga").convert("RGBA").resize((1024, 1024), Image.LANCZOS)
        b = np.asarray(o).astype(np.float32).copy()
        b[..., :3] = light(b[..., :3])[..., None] * np.array([0.30, 0.27, 0.25], np.float32)
        Image.fromarray(b.astype(np.uint8)).save(out / f"{name}_hair.png")
    for f, stem, name in [("Male_Adult_08", "m014", "man1"), ("Male_Adult_02", "m003", "man2")]:
        o = np.asarray(Image.open(src / f / f"{stem}_opacity_color.tga").convert("RGBA").resize((1024, 1024), Image.LANCZOS)).astype(np.float32).copy()
        o[..., :3] = light(o[..., :3])[..., None] * np.array([0.30, 0.27, 0.25], np.float32)
        Image.fromarray(o.astype(np.uint8)).save(out / f"{name}_hair.png")


if __name__ == "__main__":
    main(Path(sys.argv[1]), Path(sys.argv[2]))
    boy(Path(sys.argv[1]), Path(sys.argv[2]))
