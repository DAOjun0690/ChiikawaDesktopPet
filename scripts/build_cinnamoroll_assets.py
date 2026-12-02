# scripts/build_cinnamoroll_assets.py
import os
import urllib.request
import numpy as np
from PIL import Image, ImageSequence, ImageOps

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
OUTPUT_DIR = os.path.join(REPO_ROOT, "assets", "optimized", "cinnamoroll")
ANIM_DIR = os.path.join(OUTPUT_DIR, "animations")
SPRITES_DIR = os.path.join(OUTPUT_DIR, "sprites")
ICONS_DIR = os.path.join(OUTPUT_DIR, "icons")

SCRATCH_DIR = os.environ.get(
    "CINNAMOROLL_STICKER_SCRATCH_DIR",
    os.path.join(REPO_ROOT, "scratch", "cinnamoroll_raw")
)

os.makedirs(ANIM_DIR, exist_ok=True)
os.makedirs(SPRITES_DIR, exist_ok=True)
os.makedirs(ICONS_DIR, exist_ok=True)
os.makedirs(SCRATCH_DIR, exist_ok=True)

TARGET_SIZE = (320, 300)
GROUND_Y = 294
# LINE Product 7333 stickers are up to 370x300; scale uniformly so wide ears never clip
UNIFORM_SCALE = 320.0 / 370.0

# 24 Official Animated Sticker metadata mapping (LINE Product 7333: Cinnamoroll Animated Goodness)
# (Sticker ID, Internal Action Name, Chinese Description)
STICKER_MAP = [
    ("13477470", "yay", "耶～愛心歡呼"),
    ("13477471", "yahoo", "呀呼♪晴空飛翔"),
    ("13477472", "thanks", "謝謝♡微笑致謝"),
    ("13477473", "sorry", "對不起啦…低頭道歉"),
    ("13477474", "pretty", "好看嗎？蝴蝶結裝扮"),
    ("13477475", "ok", "耳朵圈圈 OK"),
    ("13477476", "window", "開窗打招呼"),
    ("13477477", "coffee", "辛苦了♡咖啡廳端茶"),
    ("13477478", "sure", "好啊！開心點頭"),
    ("13477479", "mocha", "不要這樣嘛～摩卡害羞"),
    ("13477480", "congrats", "恭喜你！禮物盒驚喜"),
    ("13477481", "wiggle", "好友貼貼扭動"),
    ("13477482", "boom", "拍耳登場咚！"),
    ("13477483", "nap", "呼嚕…趴墊打盹"),
    ("13477484", "wake", "蛤！睡夢驚醒"),
    ("13477485", "dream", "以上都是我夢到的"),
    ("13477486", "march", "噠噠噠！好友列隊跑"),
    ("13477487", "heartbreak", "心碎成片"),
    ("13477488", "onmyway", "馬上到喔！光速飛奔"),
    ("13477489", "bike", "久等啦！加速騎腳踏車"),
    ("13477490", "skate", "雲朵滑板特技"),
    ("13477491", "faint", "虛脫昏倒…"),
    ("13477492", "stack", "好友疊羅漢"),
    ("13477493", "prince", "小王子揮手"),
]


def find_sticker_path(idx, sid):
    """Locate downloaded sticker file."""
    candidates = [
        os.path.join(SCRATCH_DIR, f"{idx:02d}_{sid}.png"),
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


def scale_frame(frame_rgba, scale=UNIFORM_SCALE):
    """Resize a frame uniformly with high-quality Lanczos resampling."""
    w, h = frame_rgba.size
    new_w = max(1, int(round(w * scale)))
    new_h = max(1, int(round(h * scale)))
    return frame_rgba.resize((new_w, new_h), Image.Resampling.LANCZOS)


def fit_to_ground(im_frame, scaled_size, max_bottom):
    """Pastes a scaled APNG frame onto the 320x300 canvas aligned to the ground level."""
    canvas = Image.new("RGBA", TARGET_SIZE, (0, 0, 0, 0))
    x_offset = (TARGET_SIZE[0] - scaled_size[0]) // 2
    y_offset = max(0, GROUND_Y - max_bottom)
    canvas.paste(im_frame, (x_offset, y_offset), im_frame)
    return canvas


def export_animation(idx, sid, name):
    """Exports all frames of an APNG sticker into the animation directory."""
    raw_path = find_sticker_path(idx, sid)
    out_dir = os.path.join(ANIM_DIR, name)
    os.makedirs(out_dir, exist_ok=True)

    with Image.open(raw_path) as im:
        max_bottom = 0
        frames = []
        for frame in ImageSequence.Iterator(im):
            frame_rgba = scale_frame(frame.convert("RGBA"))
            frames.append(frame_rgba)
            arr = np.array(frame_rgba)
            if arr.shape[2] == 4:
                nz = np.where(arr[:, :, 3] > 10)
                if len(nz[0]) > 0:
                    max_bottom = max(max_bottom, int(nz[0].max()))

        scaled_size = frames[0].size
        for f_idx, frame_rgba in enumerate(frames, 1):
            grounded = fit_to_ground(frame_rgba, scaled_size, max_bottom)
            grounded.save(os.path.join(out_dir, f"{f_idx}.png"))
    print(f"  [+] Exported animation: {name} ({len(frames)} frames)")


def fit_single(img, sx=1.0, sy=1.0, ang=0, dx=0, dy=0, flip=False, anchor_ground=True):
    """Transform a single RGBA sprite frame and place it onto the 320x300 canvas."""
    w, h = img.size
    new_w = max(1, int(round(w * UNIFORM_SCALE * sx)))
    new_h = max(1, int(round(h * UNIFORM_SCALE * sy)))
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
        content_bottom = int(nz[0].max())
        y = GROUND_Y + dy - content_bottom
        x = (TARGET_SIZE[0] - new_w) // 2 + dx
    else:
        x = (TARGET_SIZE[0] - new_w) // 2 + dx
        y = (TARGET_SIZE[1] - new_h) // 2 + dy
    canvas.paste(scaled, (x, y), scaled)
    return canvas


def build_base_sprites():
    """Build core sprites: spawn, grabbed, grabbed1, shaken, falling, fallingend, jumpleft, jumpright, icon."""
    print("Building Base Sprites...")

    # Sticker 13 (boom, 13477482) has ultra-clean, text-free full-body ear-flapping frames (f[2]..f[10])
    with Image.open(find_sticker_path(13, "13477482")) as im:
        frames_13 = [f.convert("RGBA") for f in ImageSequence.Iterator(im)]
        raw_base = frames_13[4]       # Iconic wide-ears standing pose
        raw_jump = frames_13[7]       # Mid-air flapping ears pose
        raw_grabbed = frames_13[9]    # Ears lifted up helplessly
        raw_grabbed1 = frames_13[10]  # Ears straight up
        raw_falling = frames_13[10]   # Ears blown straight up while falling

    # Sticker 18 (heartbreak, 13477487) frame 9: cracked/stunned text-free pose for shaken
    with Image.open(find_sticker_path(18, "13477487")) as im:
        frames_18 = [f.convert("RGBA") for f in ImageSequence.Iterator(im)]
        raw_shaken = frames_18[9]

    # Sticker 04 (sorry, 13477473) frame 8: eyes closed, ears drooped flat (text-free) for fallingend
    with Image.open(find_sticker_path(4, "13477473")) as im:
        frames_04 = [f.convert("RGBA") for f in ImageSequence.Iterator(im)]
        raw_fallingend = frames_04[8]

    # 1. spawn.png
    fit_single(raw_base, sx=1.0, sy=1.0).save(os.path.join(SPRITES_DIR, "spawn.png"))

    # 2. grabbed.png & grabbed1.png
    fit_single(raw_grabbed, sx=0.96, sy=1.04, dy=-10, anchor_ground=False).save(
        os.path.join(SPRITES_DIR, "grabbed.png")
    )
    fit_single(raw_grabbed1, sx=0.96, sy=1.04, ang=4, dy=-12, anchor_ground=False).save(
        os.path.join(SPRITES_DIR, "grabbed1.png")
    )

    # 3. shaken.png
    fit_single(raw_shaken, sx=1.0, sy=1.0).save(os.path.join(SPRITES_DIR, "shaken.png"))

    # 4. falling.png
    fit_single(raw_falling, sx=0.96, sy=1.05, ang=-5, dy=-10, anchor_ground=False).save(
        os.path.join(SPRITES_DIR, "falling.png")
    )

    # 5. fallingend.png
    fit_single(raw_fallingend, sx=1.02, sy=0.98, dy=2).save(
        os.path.join(SPRITES_DIR, "fallingend.png")
    )

    # 6. jumpleft.png & jumpright.png
    fit_single(raw_jump, sx=0.96, sy=1.06, ang=6, dx=-4, dy=-14, flip=False, anchor_ground=False).save(
        os.path.join(SPRITES_DIR, "jumpleft.png")
    )
    fit_single(raw_jump, sx=0.96, sy=1.06, ang=-6, dx=4, dy=-14, flip=True, anchor_ground=False).save(
        os.path.join(SPRITES_DIR, "jumpright.png")
    )

    # 7. icons/icon.png (256x256)
    icon_canvas = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    bbox = raw_base.getbbox()
    cropped = raw_base.crop(bbox)
    cropped.thumbnail((228, 228), Image.Resampling.LANCZOS)
    ox = (256 - cropped.width) // 2
    oy = (256 - cropped.height) // 2
    icon_canvas.paste(cropped, (ox, oy), cropped)
    icon_canvas.save(os.path.join(ICONS_DIR, "icon.png"))
    print("  [+] Base sprites & icon built successfully.")


def build_walk_loops():
    """Build 10-frame ear-flapping floating loops for walkleft and walkright."""
    print("Building Ear-Flapping Floating Walk Loops (walkleft & walkright)...")
    with Image.open(find_sticker_path(13, "13477482")) as im:
        frames_13 = [f.convert("RGBA") for f in ImageSequence.Iterator(im)]

    # Authentic ear-flapping sequence (f[2]..f[10] are all clean, text-free frames)
    # Note: in original frames_13, Cinnamoroll's curly tail is on the left side (facing slightly right),
    # so flip=True faces left (tail trailing right) and flip=False faces right (tail trailing left).
    # (frame_idx, dy_float, sx, sy, ang_right)
    fly_cycle = [
        (2,  -10, 1.00, 1.00, -3),
        (4,  -14, 0.99, 1.01, -4),
        (6,  -19, 0.98, 1.02, -5),
        (7,  -23, 0.97, 1.03, -6),
        (9,  -25, 0.97, 1.04, -6),
        (10, -24, 0.98, 1.03, -5),
        (9,  -20, 0.99, 1.02, -4),
        (7,  -16, 1.00, 1.01, -3),
        (6,  -12, 1.01, 0.99, -2),
        (4,  -9,  1.01, 0.99, -2),
    ]

    out_left = os.path.join(ANIM_DIR, "walkleft")
    out_right = os.path.join(ANIM_DIR, "walkright")
    os.makedirs(out_left, exist_ok=True)
    os.makedirs(out_right, exist_ok=True)

    for idx, (fi, dy, sx, sy, ang_right) in enumerate(fly_cycle, 1):
        src = frames_13[fi]
        # walkleft: tail on right, leaning gently left
        fl = fit_single(src, sx=sx, sy=sy, ang=-ang_right, dy=dy, flip=True, anchor_ground=True)
        fl.save(os.path.join(out_left, f"{idx}.png"))

        # walkright: tail on left, leaning gently right
        fr = fit_single(src, sx=sx, sy=sy, ang=ang_right, dy=dy, flip=False, anchor_ground=True)
        fr.save(os.path.join(out_right, f"{idx}.png"))

    print("  [+] Ear-flapping floating walk loops built successfully.")


def main():
    print("=== Building Assets for Cinnamoroll (大耳狗喜拿) ===")
    ensure_stickers()
    build_base_sprites()
    build_walk_loops()
    print("Exporting 24 Animated Stickers...")
    for idx, (sid, name, _desc) in enumerate(STICKER_MAP, 1):
        export_animation(idx, sid, name)
    print("=== Asset Generation Completed! ===")


if __name__ == "__main__":
    main()
