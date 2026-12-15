# scripts/build_shark_sashimi_assets.py
import os
import urllib.request
from collections import deque
import numpy as np
from PIL import Image, ImageOps

import asset_common as ac

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
OUTPUT_DIR = os.path.join(REPO_ROOT, "assets", "optimized", "shark_sashimi")
ANIM_DIR = os.path.join(OUTPUT_DIR, "animations")
SPRITES_DIR = os.path.join(OUTPUT_DIR, "sprites")
ICONS_DIR = os.path.join(OUTPUT_DIR, "icons")
PACKS_DIR = os.path.join(REPO_ROOT, "assets", "packs")

SCRATCH_DIR = os.environ.get(
    "SHARK_SASHIMI_STICKER_SCRATCH_DIR",
    os.path.join(REPO_ROOT, "scratch", "shark_sashimi_raw"),
)

os.makedirs(ANIM_DIR, exist_ok=True)
os.makedirs(SPRITES_DIR, exist_ok=True)
os.makedirs(ICONS_DIR, exist_ok=True)
os.makedirs(PACKS_DIR, exist_ok=True)
os.makedirs(SCRATCH_DIR, exist_ok=True)

TARGET_SIZE = (270, 240)
BASE_SCALE = 0.72
BOTTOM_MARGIN = 6

# Sticker IDs from LINE Store Product 28857944 (LV.1 野生鯊西米怪)
STICKER_IDS = {
    "stand": "730965849",      # #02 standing cute shark (has tiny ♪ at upper-left)
    "splat": "730965851",      # #04 lying flat on belly ("啊?" at upper-left)
    "burrow": "730965854",     # #07 popping out of brown blanket
    "jump": "730965855",       # #08 jumping up with motion lines
    "heart": "730965856",      # #09 cat perched on back + heart
    "wave": "730965857",       # #10 waving flipper
    "hi": "730965858",         # #11 "安!" holding cat
    "hungry": "730965859",     # #12 "餓了" holding cat
    "want": "730965861",       # #14 "我要那個" pointing
    "thanks": "730965863",     # #16 "謝謝" belly flop
    "angry": "730965865",      # #18 puffing steam biting cat
    "panic": "730965866",      # #19 trembling/panicking (no text)
    "shock": "730965870",      # #23 shocked falling back (yellow mark)
    "sleep": "730965872",      # #25 "晚安" tucked in basket
    "cry": "730965874",        # #27 crying waterfalls (no text)
    "poke": "730965876",       # #29 "戳" poking cat
    "workhard": "730965877",   # #30 "辛苦了!" cheering
    "ok": "730965878",         # #31 "OK"
    "roger": "730965879",      # #32 "收到!!" saluting
    "dizzy": "730965880",      # #33 dizzy head-shake (no text)
    "hug": "730965883",        # #36 "抱住了~" hugging cat
    "eat": "730965885",        # #38 munching checkered cookie
    "phone": "730965887",      # #40 lounging in cloud bed scrolling phone
}


def find_or_download_sticker(sid):
    """Locate cached sticker in SCRATCH_DIR (any prefix) or download @2x PNG from LINE CDN."""
    for fname in os.listdir(SCRATCH_DIR):
        if fname.endswith(f"_{sid}.png") or fname == f"{sid}.png":
            return os.path.join(SCRATCH_DIR, fname)

    target_path = os.path.join(SCRATCH_DIR, f"{sid}.png")
    url = f"https://stickershop.line-scdn.net/stickershop/v1/sticker/{sid}/iPhone/sticker@2x.png"
    print(f"Downloading sticker {sid}...")
    urllib.request.urlretrieve(url, target_path)
    return target_path


def load_sticker(key):
    return ac.load_rgba(find_or_download_sticker(STICKER_IDS[key]))


def keep_largest_component(img, alpha_threshold=15):
    """Isolate the largest connected opaque component to cleanly strip detached
    text captions, music notes, or motion lines from core character sprites."""
    arr = np.array(img)
    mask = arr[:, :, 3] > alpha_threshold
    h, w = mask.shape
    visited = np.zeros((h, w), dtype=bool)
    best_pixels = []

    for y in range(h):
        for x in range(w):
            if mask[y, x] and not visited[y, x]:
                q = deque([(y, x)])
                visited[y, x] = True
                comp = []
                while q:
                    cy, cx = q.popleft()
                    comp.append((cy, cx))
                    for dy, dx in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                        ny, nx = cy + dy, cx + dx
                        if 0 <= ny < h and 0 <= nx < w and mask[ny, nx] and not visited[ny, nx]:
                            visited[ny, nx] = True
                            q.append((ny, nx))
                if len(comp) > len(best_pixels):
                    best_pixels = comp

    out = np.zeros_like(arr)
    if best_pixels:
        ys, xs = zip(*best_pixels)
        out[ys, xs] = arr[ys, xs]

    res = Image.fromarray(out, "RGBA")
    bbox = res.getbbox()
    return res.crop(bbox) if bbox else res


def fit_to_canvas(img, scale=BASE_SCALE, scale_x=1.0, scale_y=1.0,
                  angle=0, dx=0, dy=0, flip=False, anchor_bottom=True):
    return ac.fit_to_canvas(
        img,
        target_size=TARGET_SIZE,
        scale=scale,
        scale_x=scale_x,
        scale_y=scale_y,
        angle=angle,
        dx=dx,
        dy=dy,
        flip=flip,
        anchor_bottom=anchor_bottom,
        bottom_margin=BOTTOM_MARGIN,
    )


def build_animation(anim_name, base_img, frame_params, scale=BASE_SCALE, anchor_bottom=True):
    ac.build_animation(
        ANIM_DIR,
        anim_name,
        base_img,
        frame_params,
        target_size=TARGET_SIZE,
        scale=scale,
        anchor_bottom=anchor_bottom,
        bottom_margin=BOTTOM_MARGIN,
    )


def build_core_sprites_and_walk():
    print("1. Building text-free Core Sprites, Tray Icon, and Walk Loops...")

    # Pure shark body sprites (detached text / notes / motion lines stripped)
    pure_stand = keep_largest_component(load_sticker("stand"))
    pure_grabbed = keep_largest_component(load_sticker("panic"))
    pure_grabbed1 = keep_largest_component(load_sticker("cry"))
    pure_falling = keep_largest_component(load_sticker("shock"))
    pure_fallingend = keep_largest_component(load_sticker("splat"))
    pure_jump = keep_largest_component(load_sticker("jump"))
    raw_shaken = load_sticker("dizzy")  # Keep dizzy swirl lines, already text-free

    # Core sprites (keep shark body height consistent with full-sticker animations)
    core_scale = 0.78

    fit_to_canvas(pure_stand, scale=core_scale).save(os.path.join(SPRITES_DIR, "spawn.png"))
    fit_to_canvas(pure_grabbed, scale=core_scale, scale_x=0.96, scale_y=1.04, dy=-8, anchor_bottom=False).save(
        os.path.join(SPRITES_DIR, "grabbed.png")
    )
    fit_to_canvas(pure_grabbed1, scale=core_scale, scale_x=0.96, scale_y=1.04, angle=3, dy=-10, anchor_bottom=False).save(
        os.path.join(SPRITES_DIR, "grabbed1.png")
    )
    fit_to_canvas(raw_shaken, scale=BASE_SCALE, anchor_bottom=False).save(
        os.path.join(SPRITES_DIR, "shaken.png")
    )
    fit_to_canvas(pure_falling, scale=core_scale, dy=-10, anchor_bottom=False).save(
        os.path.join(SPRITES_DIR, "falling.png")
    )
    fit_to_canvas(pure_fallingend, scale=0.74, scale_x=1.04, scale_y=0.95, dy=2).save(
        os.path.join(SPRITES_DIR, "fallingend.png")
    )
    fit_to_canvas(pure_jump, scale=core_scale, scale_x=0.96, scale_y=1.06, angle=6, dx=-4, dy=-12, flip=True, anchor_bottom=False).save(
        os.path.join(SPRITES_DIR, "jumpleft.png")
    )
    fit_to_canvas(pure_jump, scale=core_scale, scale_x=0.96, scale_y=1.06, angle=-6, dx=4, dy=-12, flip=False, anchor_bottom=False).save(
        os.path.join(SPRITES_DIR, "jumpright.png")
    )

    # 256x256 Tray/Menu Icon (pure shark)
    icon_canvas = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    icon_thumb = pure_stand.copy()
    icon_thumb.thumbnail((224, 224), Image.Resampling.LANCZOS)
    ox = (256 - icon_thumb.width) // 2
    oy = (256 - icon_thumb.height) // 2
    icon_canvas.paste(icon_thumb, (ox, oy), icon_thumb)
    icon_canvas.save(os.path.join(ICONS_DIR, "icon.png"))

    # 10-frame bouncy waddle walk loops (walkleft faces left, walkright faces right)
    walk_cycle = [
        # (dx, dy, sx, sy, ang)
        (0, 0, 1.00, 1.00, 0),
        (-3, -4, 0.97, 1.04, 4),
        (-6, -8, 0.95, 1.06, 6),
        (-4, -2, 1.03, 0.97, 3),
        (-2, 0, 1.05, 0.95, 0),
        (0, 0, 1.00, 1.00, 0),
        (3, -4, 0.97, 1.04, -4),
        (6, -8, 0.95, 1.06, -6),
        (4, -2, 1.03, 0.97, -3),
        (2, 0, 1.05, 0.95, 0),
    ]

    out_left = os.path.join(ANIM_DIR, "walkleft")
    out_right = os.path.join(ANIM_DIR, "walkright")
    os.makedirs(out_left, exist_ok=True)
    os.makedirs(out_right, exist_ok=True)

    for idx, (dx, dy, sx, sy, ang) in enumerate(walk_cycle, 1):
        fl = fit_to_canvas(pure_stand, scale=core_scale, scale_x=sx, scale_y=sy, angle=ang, dx=dx, dy=dy, flip=False)
        fl.save(os.path.join(out_left, f"{idx}.png"))
        fr = fit_to_canvas(pure_stand, scale=core_scale, scale_x=sx, scale_y=sy, angle=-ang, dx=-dx, dy=dy, flip=True)
        fr.save(os.path.join(out_right, f"{idx}.png"))

    print("  [+] Core sprites, icon, and walk loops built.")


def build_expressive_animations():
    print("2. Building 18 Expressive Animations (preserving original sticker typography & effects)...")

    # Reusable procedural motion curves
    cheerful_hop = [
        {"dy": 0, "sx": 1.04, "sy": 0.95},
        {"dy": -6, "sx": 0.97, "sy": 1.04},
        {"dy": -14, "sx": 0.94, "sy": 1.07},
        {"dy": -18, "sx": 0.95, "sy": 1.06},
        {"dy": -12, "sx": 0.97, "sy": 1.03},
        {"dy": -4, "sx": 1.02, "sy": 0.98},
        {"dy": 0, "sx": 1.06, "sy": 0.93},
        {"dy": 0, "sx": 1.02, "sy": 0.98},
        {"dy": 0, "sx": 1.00, "sy": 1.00},
        {"dy": 0, "sx": 1.00, "sy": 1.00},
    ]

    gentle_sway = [
        {"dx": 0, "dy": 0, "sx": 1.00, "sy": 1.00, "ang": 0},
        {"dx": -2, "dy": -2, "sx": 0.99, "sy": 1.02, "ang": 2},
        {"dx": -4, "dy": -3, "sx": 0.98, "sy": 1.03, "ang": 3},
        {"dx": -2, "dy": -2, "sx": 0.99, "sy": 1.02, "ang": 2},
        {"dx": 0, "dy": 0, "sx": 1.02, "sy": 0.98, "ang": 0},
        {"dx": 2, "dy": -2, "sx": 0.99, "sy": 1.02, "ang": -2},
        {"dx": 4, "dy": -3, "sx": 0.98, "sy": 1.03, "ang": -3},
        {"dx": 2, "dy": -2, "sx": 0.99, "sy": 1.02, "ang": -2},
    ]

    nod_bob = [
        {"dy": 0, "sx": 1.00, "sy": 1.00},
        {"dy": 2, "sx": 1.03, "sy": 0.96},
        {"dy": 4, "sx": 1.05, "sy": 0.94},
        {"dy": 1, "sx": 1.01, "sy": 0.99},
        {"dy": -4, "sx": 0.98, "sy": 1.03},
        {"dy": -6, "sx": 0.97, "sy": 1.04},
        {"dy": -2, "sx": 0.99, "sy": 1.01},
        {"dy": 0, "sx": 1.00, "sy": 1.00},
    ]

    tremble_shake = [
        {"dx": -4, "dy": 0, "sx": 0.98, "sy": 1.02, "ang": -2},
        {"dx": 4, "dy": -2, "sx": 1.02, "sy": 0.98, "ang": 2},
        {"dx": -5, "dy": -1, "sx": 0.97, "sy": 1.03, "ang": -3},
        {"dx": 5, "dy": -3, "sx": 1.03, "sy": 0.97, "ang": 3},
        {"dx": -3, "dy": 0, "sx": 0.98, "sy": 1.02, "ang": -2},
        {"dx": 3, "dy": -2, "sx": 1.02, "sy": 0.98, "ang": 2},
        {"dx": -4, "dy": -1, "sx": 0.98, "sy": 1.02, "ang": -2},
        {"dx": 4, "dy": 0, "sx": 1.01, "sy": 0.99, "ang": 1},
    ]

    slow_breathe = [
        {"dy": 0, "sx": 1.00, "sy": 1.00},
        {"dy": 0, "sx": 1.02, "sy": 0.98},
        {"dy": 1, "sx": 1.04, "sy": 0.96},
        {"dy": 1, "sx": 1.05, "sy": 0.95},
        {"dy": 1, "sx": 1.04, "sy": 0.96},
        {"dy": 0, "sx": 1.02, "sy": 0.98},
        {"dy": 0, "sx": 1.00, "sy": 1.00},
        {"dy": -1, "sx": 0.99, "sy": 1.01},
    ]

    munch_cycle = [
        {"dy": 0, "sx": 1.00, "sy": 1.00},
        {"dy": 2, "sx": 1.05, "sy": 0.94},
        {"dy": -1, "sx": 0.98, "sy": 1.03},
        {"dy": 2, "sx": 1.05, "sy": 0.94},
        {"dy": -2, "sx": 0.97, "sy": 1.04},
        {"dy": 1, "sx": 1.03, "sy": 0.97},
        {"dy": 0, "sx": 1.00, "sy": 1.00},
        {"dy": 0, "sx": 1.01, "sy": 0.99},
    ]

    poke_cycle = [
        {"dx": 0, "dy": 0, "sx": 1.00, "sy": 1.00},
        {"dx": -4, "dy": 0, "sx": 1.03, "sy": 0.98},
        {"dx": -8, "dy": 1, "sx": 1.05, "sy": 0.96},
        {"dx": -3, "dy": 0, "sx": 1.01, "sy": 0.99},
        {"dx": 0, "dy": 0, "sx": 1.00, "sy": 1.00},
        {"dx": -6, "dy": 1, "sx": 1.04, "sy": 0.97},
        {"dx": -2, "dy": 0, "sx": 1.01, "sy": 0.99},
        {"dx": 0, "dy": 0, "sx": 1.00, "sy": 1.00},
    ]

    specs = [
        ("bounce", "jump", cheerful_hop, BASE_SCALE),
        ("wave", "wave", gentle_sway, BASE_SCALE),
        ("hi", "hi", nod_bob, BASE_SCALE),
        ("hungry", "hungry", tremble_shake, BASE_SCALE),
        ("want", "want", cheerful_hop, BASE_SCALE),
        ("thanks", "thanks", nod_bob, BASE_SCALE),
        ("angry", "angry", tremble_shake, BASE_SCALE),
        ("cry", "cry", tremble_shake, BASE_SCALE),
        ("sleep", "sleep", slow_breathe, BASE_SCALE),
        ("phone", "phone", slow_breathe, BASE_SCALE),
        ("eat", "eat", munch_cycle, BASE_SCALE),
        ("ok", "ok", nod_bob, BASE_SCALE),
        ("roger", "roger", nod_bob, BASE_SCALE),
        ("hug", "hug", gentle_sway, BASE_SCALE),
        ("heart", "heart", gentle_sway, BASE_SCALE),
        ("burrow", "burrow", nod_bob, BASE_SCALE),
        ("poke", "poke", poke_cycle, BASE_SCALE),
        ("workhard", "workhard", cheerful_hop, BASE_SCALE),
    ]

    for anim_name, sticker_key, frames, sc in specs:
        img = load_sticker(sticker_key)
        build_animation(anim_name, img, frames, scale=sc)
        print(f"  [+] Built animation: {anim_name} ({len(frames)} frames)")


def main():
    print("=== Building Assets for Shark Sashimi (鯊魚沙西米) ===")
    build_core_sprites_and_walk()
    build_expressive_animations()
    print("3. Packaging assets/packs/shark_sashimi.zip via AssetPipeline...")
    ac.pack_with_asset_pipeline("shark_sashimi")
    print("=== Asset Generation Completed! ===")


if __name__ == "__main__":
    main()
