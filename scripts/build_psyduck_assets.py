# scripts/build_psyduck_assets.py
import os
import urllib.request
import numpy as np
from PIL import Image, ImageSequence, ImageOps

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
OUTPUT_DIR = os.path.join(REPO_ROOT, "assets", "optimized", "psyduck")
ANIM_DIR = os.path.join(OUTPUT_DIR, "animations")
SPRITES_DIR = os.path.join(OUTPUT_DIR, "sprites")
ICONS_DIR = os.path.join(OUTPUT_DIR, "icons")

SCRATCH_DIR = os.environ.get(
    "PSYDUCK_STICKER_SCRATCH_DIR",
    os.path.join(REPO_ROOT, "scratch", "psyduck_raw")
)

os.makedirs(ANIM_DIR, exist_ok=True)
os.makedirs(SPRITES_DIR, exist_ok=True)
os.makedirs(ICONS_DIR, exist_ok=True)
os.makedirs(SCRATCH_DIR, exist_ok=True)

TARGET_SIZE = (320, 300)
GROUND_Y = 294

# 24 Official Animated Sticker metadata mapping (LINE Product 37070)
# (Sticker ID, Internal Action Name, Chinese Description)
STICKER_MAP = [
    ("830895225", "stare", "湊近呆呆凝視"),
    ("830895226", "thumbsup", "眨眼比讚"),
    ("830895227", "nod", "閉眼乖巧點頭"),
    ("830895228", "smirk", "眼神發亮偷瞄"),
    ("830895229", "wave", "搖擺揮手打招呼"),
    ("830895230", "bow", "鞠躬道歉"),
    ("830895231", "party", "拉炮慶祝歡呼"),
    ("830895232", "laugh", "仰天大笑"),
    ("830895233", "soulout", "靈魂出竅"),
    ("830895234", "frizzy", "炸毛觸電"),
    ("830895235", "gloom", "陰鬱縮角落"),
    ("830895236", "sweat", "緊張冒冷汗"),
    ("830895237", "peek", "圓窗探頭偷看"),
    ("830895238", "cry", "趴地哭成淚海"),
    ("830895239", "sing", "哼歌開心跳舞"),
    ("830895240", "headache", "抱頭頭痛煩惱"),
    ("830895241", "shy", "搓手手害羞"),
    ("830895242", "shiver", "雙手摀嘴發抖"),
    ("830895243", "tumble", "往後翻滾跌倒"),
    ("830895244", "swim", "泡水沉浮冒泡"),
    ("830895245", "heart", "高舉大愛心"),
    ("830895246", "cheer", "張嘴揮手歡呼"),
    ("830895247", "psychic", "念力覺醒爆發"),
    ("830895248", "slowpoke", "與呆呆獸對望"),
]


def find_sticker_path(idx, sid):
    """Locate downloaded sticker file (supports both 01_sid and 02_sid naming)."""
    candidates = [
        os.path.join(SCRATCH_DIR, f"{idx:02d}_{sid}.png"),
        os.path.join(SCRATCH_DIR, f"{idx + 1:02d}_{sid}.png"),
        os.path.join(SCRATCH_DIR, f"{sid}.png"),
    ]
    for path in candidates:
        if os.path.exists(path):
            return path
    return candidates[0]


def ensure_stickers():
    """Ensure all 24 raw APNG stickers are downloaded."""
    for idx, (sid, name, _desc) in enumerate(STICKER_MAP, 1):
        target_path = find_sticker_path(idx, sid)
        if not os.path.exists(target_path):
            url = f"https://stickershop.line-scdn.net/stickershop/v1/sticker/{sid}/iPhone/sticker_animation@2x.png?v=1"
            print(f"Downloading {idx:02d} ({name}: {sid})...")
            urllib.request.urlretrieve(url, target_path)


def fit_to_ground(im_frame, orig_size, max_bottom):
    """Pastes an APNG frame onto the 320x300 canvas aligned to the ground level."""
    canvas = Image.new("RGBA", TARGET_SIZE, (0, 0, 0, 0))
    x_offset = (TARGET_SIZE[0] - orig_size[0]) // 2
    y_offset = GROUND_Y - max_bottom
    canvas.paste(im_frame, (x_offset, y_offset), im_frame)
    return canvas


def export_animation(idx, sid, name):
    """Exports all frames of an APNG sticker into the animation directory."""
    raw_path = find_sticker_path(idx, sid)
    out_dir = os.path.join(ANIM_DIR, name)
    os.makedirs(out_dir, exist_ok=True)

    with Image.open(raw_path) as im:
        orig_size = im.size
        max_bottom = 0
        frames = []
        for frame in ImageSequence.Iterator(im):
            frame_rgba = frame.convert("RGBA")
            frames.append(frame_rgba)
            arr = np.array(frame_rgba)
            if arr.shape[2] == 4:
                nz = np.where(arr[:, :, 3] > 10)
                if len(nz[0]) > 0:
                    max_bottom = max(max_bottom, nz[0].max())

        for f_idx, frame_rgba in enumerate(frames, 1):
            grounded = fit_to_ground(frame_rgba, orig_size, max_bottom)
            grounded.save(os.path.join(out_dir, f"{f_idx}.png"))
    print(f"  [+] Exported animation: {name} ({len(frames)} frames)")


def build_base_sprites():
    """Build core sprites: spawn, grabbed, grabbed1, shaken, falling, fallingend, jumpleft, jumpright, icon."""
    print("Building Base Sprites...")

    # Clean standing full-body Psyduck from sticker 06 (bow, 830895230) frame 7 (index 6)
    with Image.open(find_sticker_path(6, "830895230")) as im:
        raw_base = [f.convert("RGBA") for f in ImageSequence.Iterator(im)][6]

    # Floating / lifted helplessly from sticker 19 (tumble, 830895243)
    with Image.open(find_sticker_path(19, "830895243")) as im:
        frames_tumble = [f.convert("RGBA") for f in ImageSequence.Iterator(im)]
        raw_grabbed = frames_tumble[0]
        raw_grabbed1 = frames_tumble[7]
        raw_falling = frames_tumble[15]

    # Frizzy electrocuted / stunned from sticker 10 (frizzy, 830895234)
    with Image.open(find_sticker_path(10, "830895234")) as im:
        frames_frizzy = [f.convert("RGBA") for f in ImageSequence.Iterator(im)]
        raw_shaken = frames_frizzy[len(frames_frizzy) // 2]

    # Face-down flat impact from sticker 14 (cry, 830895238)
    with Image.open(find_sticker_path(14, "830895238")) as im:
        frames_cry = [f.convert("RGBA") for f in ImageSequence.Iterator(im)]
        raw_fallingend = frames_cry[len(frames_cry) // 2]

    def fit_single(img, sx=1.0, sy=1.0, ang=0, dx=0, dy=0, flip=False, anchor_ground=True):
        w, h = img.size
        new_w = max(1, int(w * sx))
        new_h = max(1, int(h * sy))
        scaled = img.resize((new_w, new_h), Image.Resampling.LANCZOS)
        if ang != 0:
            scaled = scaled.rotate(ang, resample=Image.Resampling.BICUBIC, expand=True)
            new_w, new_h = scaled.size
        if flip:
            scaled = ImageOps.mirror(scaled)

        canvas = Image.new("RGBA", TARGET_SIZE, (0, 0, 0, 0))
        arr = np.array(scaled)
        nz = np.where(arr[:, :, 3] > 10)
        if anchor_ground and len(nz[0]) > 0:
            content_bottom = nz[0].max()
            y = GROUND_Y + dy - content_bottom
            x = (TARGET_SIZE[0] - new_w) // 2 + dx
        else:
            x = (TARGET_SIZE[0] - new_w) // 2 + dx
            y = (TARGET_SIZE[1] - new_h) // 2 + dy
        canvas.paste(scaled, (x, y), scaled)
        return canvas

    # 1. spawn.png
    fit_single(raw_base, sx=1.0, sy=1.0).save(os.path.join(SPRITES_DIR, "spawn.png"))

    # 2. grabbed.png & grabbed1.png
    fit_single(raw_grabbed, sx=0.96, sy=1.04, dy=-10, anchor_ground=False).save(
        os.path.join(SPRITES_DIR, "grabbed.png")
    )
    fit_single(raw_grabbed1, sx=0.96, sy=1.04, ang=3, dy=-12, anchor_ground=False).save(
        os.path.join(SPRITES_DIR, "grabbed1.png")
    )

    # 3. shaken.png
    fit_single(raw_shaken, sx=1.0, sy=1.0).save(os.path.join(SPRITES_DIR, "shaken.png"))

    # 4. falling.png
    fit_single(raw_falling, sx=0.96, sy=1.04, dy=-12, anchor_ground=False).save(
        os.path.join(SPRITES_DIR, "falling.png")
    )

    # 5. fallingend.png
    fit_single(raw_fallingend, sx=1.02, sy=0.98, dy=2).save(
        os.path.join(SPRITES_DIR, "fallingend.png")
    )

    # 6. jumpleft.png & jumpright.png
    fit_single(raw_base, sx=0.94, sy=1.08, ang=6, dx=-6, dy=-14, flip=False, anchor_ground=False).save(
        os.path.join(SPRITES_DIR, "jumpleft.png")
    )
    fit_single(raw_base, sx=0.94, sy=1.08, ang=-6, dx=6, dy=-14, flip=True, anchor_ground=False).save(
        os.path.join(SPRITES_DIR, "jumpright.png")
    )

    # 7. icons/icon.png (256x256)
    icon_canvas = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    bbox = raw_base.getbbox()
    cropped = raw_base.crop(bbox)
    cropped.thumbnail((224, 224), Image.Resampling.LANCZOS)
    ox = (256 - cropped.width) // 2
    oy = (256 - cropped.height) // 2
    icon_canvas.paste(cropped, (ox, oy), cropped)
    icon_canvas.save(os.path.join(ICONS_DIR, "icon.png"))
    print("  [+] Base sprites & icon built successfully.")


def build_walk_loops():
    """Build 10-frame waddle walk loops for walkleft and walkright."""
    print("Building Walk Loops (walkleft & walkright)...")
    with Image.open(find_sticker_path(6, "830895230")) as im:
        im_base = [f.convert("RGBA") for f in ImageSequence.Iterator(im)][6]

    walk_cycle = [
        # (dx, dy, sx, sy, ang)
        (0, 0, 1.0, 1.0, 0),
        (-3, -4, 0.97, 1.04, 4),
        (-6, -7, 0.95, 1.06, 6),
        (-4, -2, 1.03, 0.97, 3),
        (-2, 0, 1.05, 0.95, 0),
        (0, 0, 1.0, 1.0, 0),
        (3, -4, 0.97, 1.04, -4),
        (6, -7, 0.95, 1.06, -6),
        (4, -2, 1.03, 0.97, -3),
        (2, 0, 1.05, 0.95, 0),
    ]

    out_left = os.path.join(ANIM_DIR, "walkleft")
    out_right = os.path.join(ANIM_DIR, "walkright")
    os.makedirs(out_left, exist_ok=True)
    os.makedirs(out_right, exist_ok=True)

    def render_walk_frame(img, dx, dy, sx, sy, ang, flip):
        w, h = img.size
        new_w = max(1, int(w * sx))
        new_h = max(1, int(h * sy))
        scaled = img.resize((new_w, new_h), Image.Resampling.LANCZOS)
        if ang != 0:
            scaled = scaled.rotate(ang, resample=Image.Resampling.BICUBIC, expand=True)
            new_w, new_h = scaled.size
        if flip:
            scaled = ImageOps.mirror(scaled)
        canvas = Image.new("RGBA", TARGET_SIZE, (0, 0, 0, 0))
        arr = np.array(scaled)
        nz = np.where(arr[:, :, 3] > 10)
        if len(nz[0]) > 0:
            content_bottom = nz[0].max()
            y = GROUND_Y + dy - content_bottom
            x = (TARGET_SIZE[0] - new_w) // 2 + dx
        else:
            x = (TARGET_SIZE[0] - new_w) // 2 + dx
            y = (TARGET_SIZE[1] - new_h) // 2 + dy
        canvas.paste(scaled, (x, y), scaled)
        return canvas

    for idx, (dx, dy, sx, sy, ang) in enumerate(walk_cycle, 1):
        fl = render_walk_frame(im_base, dx=dx, dy=dy, sx=sx, sy=sy, ang=ang, flip=False)
        fl.save(os.path.join(out_left, f"{idx}.png"))

        fr = render_walk_frame(im_base, dx=-dx, dy=dy, sx=sx, sy=sy, ang=-ang, flip=True)
        fr.save(os.path.join(out_right, f"{idx}.png"))
    print("  [+] Walk loops built successfully.")


def main():
    print("=== Building Assets for Psyduck (可達鴨) ===")
    ensure_stickers()
    build_base_sprites()
    build_walk_loops()
    print("Exporting 24 Animated Stickers...")
    for idx, (sid, name, _desc) in enumerate(STICKER_MAP, 1):
        export_animation(idx, sid, name)
    print("=== Asset Generation Completed! ===")


if __name__ == "__main__":
    main()
