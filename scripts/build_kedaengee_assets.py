# scripts/build_kedaengee_assets.py
import os
import urllib.request
import zipfile
import numpy as np
from PIL import Image, ImageSequence, ImageOps

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
OUTPUT_DIR = os.path.join(REPO_ROOT, "assets", "optimized", "kedaengee")
ANIM_DIR = os.path.join(OUTPUT_DIR, "animations")
SPRITES_DIR = os.path.join(OUTPUT_DIR, "sprites")
ICONS_DIR = os.path.join(OUTPUT_DIR, "icons")
PACKS_DIR = os.path.join(REPO_ROOT, "assets", "packs")

SCRATCH_DIR = os.environ.get(
    "KEDAENGEE_STICKER_SCRATCH_DIR",
    os.path.join(REPO_ROOT, "scratch", "kedaengee_raw"),
)

os.makedirs(ANIM_DIR, exist_ok=True)
os.makedirs(SPRITES_DIR, exist_ok=True)
os.makedirs(ICONS_DIR, exist_ok=True)
os.makedirs(PACKS_DIR, exist_ok=True)
os.makedirs(SCRATCH_DIR, exist_ok=True)

TARGET_SIZE = (320, 300)
GROUND_Y = 294
UNIFORM_SCALE = 1.15
MAX_CONTENT_W = 316
MAX_CONTENT_H = 290

# 24 Official Animated Stickers (LINE Product 37044: 米糕狗 Kedaengee 職場小可愛)
# (Sticker ID, Internal Action Name, Chinese Description)
STICKER_MAP = [
    ("836573145", "peace", "開心轉圈比耶"),
    ("836573146", "sparkle", "舉手閃亮比讚"),
    ("836573147", "rainbow", "腦袋開蓋冒彩虹"),
    ("836573148", "note", "認真抄筆記"),
    ("836573149", "gohome", "好想回家"),
    ("836573150", "bow", "90度誠懇鞠躬"),
    ("836573151", "polite", "職場假笑"),
    ("836573152", "cheer", "舉手歡呼轉圈"),
    ("836573153", "throw_badge", "怒摔識別證"),
    ("836573154", "sweat", "緊張爆汗坐地"),
    ("836573155", "grumble", "內心崩潰碎念"),
    ("836573156", "chair", "辦公椅沉思"),
    ("836573157", "panic", "抱頭崩潰發抖"),
    ("836573158", "melt", "融化趴地大哭"),
    ("836573159", "peek", "辦公隔板偷看"),
    ("836573160", "paperwork", "埋在文件堆哭泣"),
    ("836573161", "sit", "乖巧坐著晃動"),
    ("836573162", "boba", "狂吸珍珠奶茶"),
    ("836573163", "slump", "趴在筆電前放空"),
    ("836573164", "typing", "含淚狂敲鍵盤"),
    ("836573165", "clock", "盯著時鐘等下班"),
    ("836573166", "party", "彩帶撒花慶祝"),
    ("836573167", "commute", "搭車通勤發呆"),
    ("836573168", "knockout", "倒地陣亡流淚"),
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


def fit_single(img, sx=1.0, sy=1.0, ang=0, dx=0, dy=0, flip=False, anchor_ground=True, base_scale=UNIFORM_SCALE):
    """Transform a single RGBA sprite frame and place it onto the 320x300 canvas."""
    bbox = img.getbbox()
    cropped = img.crop(bbox) if bbox else img.copy()
    w, h = cropped.size
    new_w = max(1, int(round(w * base_scale * sx)))
    new_h = max(1, int(round(h * base_scale * sy)))
    scaled = cropped.resize((new_w, new_h), Image.Resampling.LANCZOS)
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


def export_animation(idx, sid, name):
    """Exports all frames of an APNG sticker onto the 320x300 ground-aligned canvas."""
    raw_path = find_sticker_path(idx, sid)
    out_dir = os.path.join(ANIM_DIR, name)
    os.makedirs(out_dir, exist_ok=True)

    with Image.open(raw_path) as im:
        raw_frames = [frame.convert("RGBA") for frame in ImageSequence.Iterator(im)]

    # Compute union bounding box across all frames to preserve relative motion without clipping
    ux0, uy0, ux1, uy1 = 9999, 9999, 0, 0
    for fr in raw_frames:
        bb = fr.getbbox()
        if bb:
            ux0 = min(ux0, bb[0])
            uy0 = min(uy0, bb[1])
            ux1 = max(ux1, bb[2])
            uy1 = max(uy1, bb[3])

    uw = max(1, ux1 - ux0)
    uh = max(1, uy1 - uy0)
    scale = min(UNIFORM_SCALE, MAX_CONTENT_W / uw, MAX_CONTENT_H / uh)
    new_w = max(1, int(round(uw * scale)))
    new_h = max(1, int(round(uh * scale)))

    x_offset = (TARGET_SIZE[0] - new_w) // 2
    y_offset = max(0, GROUND_Y - new_h)

    for f_idx, fr in enumerate(raw_frames, 1):
        cropped = fr.crop((ux0, uy0, ux1, uy1))
        scaled = cropped.resize((new_w, new_h), Image.Resampling.LANCZOS)
        canvas = Image.new("RGBA", TARGET_SIZE, (0, 0, 0, 0))
        canvas.paste(scaled, (x_offset, y_offset), scaled)
        canvas.save(os.path.join(out_dir, f"{f_idx}.png"))

    print(f"  [+] Exported animation: {name} ({len(raw_frames)} frames, scale={scale:.2f})")


def build_base_sprites_and_walk_loops():
    """Build core sprites, tray icon, and walkleft/walkright loops."""
    print("Building Base Sprites & Walk Loops...")

    # Sticker 01 (peace, 836573145) frame 2: clean symmetrical standing Kedaengee
    with Image.open(find_sticker_path(1, "836573145")) as im:
        raw_stand = [f.convert("RGBA") for f in ImageSequence.Iterator(im)][2]

    # Sticker 08 (cheer, 836573152): stretched / arms raised for grabbed & falling
    with Image.open(find_sticker_path(8, "836573152")) as im:
        frames_cheer = [f.convert("RGBA") for f in ImageSequence.Iterator(im)]
        raw_grabbed = frames_cheer[5]
        raw_grabbed1 = frames_cheer[6]
        raw_falling = frames_cheer[7]

    # Sticker 13 (panic, 836573157): hands covering face trembling for shaken
    with Image.open(find_sticker_path(13, "836573157")) as im:
        raw_shaken = [f.convert("RGBA") for f in ImageSequence.Iterator(im)][0]

    # Sticker 14 (melt, 836573158): face-down melting splat for fallingend
    with Image.open(find_sticker_path(14, "836573158")) as im:
        raw_fallingend = [f.convert("RGBA") for f in ImageSequence.Iterator(im)][4]

    # Sticker 22 (party, 836573166) frame 3: clean hopping pose (no confetti) for jump
    with Image.open(find_sticker_path(22, "836573166")) as im:
        raw_jump = [f.convert("RGBA") for f in ImageSequence.Iterator(im)][3]

    # 1. spawn.png
    fit_single(raw_stand).save(os.path.join(SPRITES_DIR, "spawn.png"))

    # 2. grabbed.png & grabbed1.png
    fit_single(raw_grabbed, sx=0.96, sy=1.04, dy=-10, anchor_ground=False).save(
        os.path.join(SPRITES_DIR, "grabbed.png")
    )
    fit_single(raw_grabbed1, sx=0.96, sy=1.04, ang=3, dy=-12, anchor_ground=False).save(
        os.path.join(SPRITES_DIR, "grabbed1.png")
    )

    # 3. shaken.png
    fit_single(raw_shaken).save(os.path.join(SPRITES_DIR, "shaken.png"))

    # 4. falling.png
    fit_single(raw_falling, sx=0.98, sy=1.02, dy=-10, anchor_ground=False).save(
        os.path.join(SPRITES_DIR, "falling.png")
    )

    # 5. fallingend.png
    fit_single(raw_fallingend, sx=1.02, sy=0.98, dy=2).save(
        os.path.join(SPRITES_DIR, "fallingend.png")
    )

    # 6. jumpleft.png & jumpright.png
    fit_single(raw_jump, sx=0.96, sy=1.06, ang=6, dx=-5, dy=-14, flip=False, anchor_ground=False).save(
        os.path.join(SPRITES_DIR, "jumpleft.png")
    )
    fit_single(raw_jump, sx=0.96, sy=1.06, ang=-6, dx=5, dy=-14, flip=True, anchor_ground=False).save(
        os.path.join(SPRITES_DIR, "jumpright.png")
    )

    # 7. icons/icon.png (256x256)
    icon_canvas = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    bbox = raw_stand.getbbox()
    cropped = raw_stand.crop(bbox) if bbox else raw_stand.copy()
    cropped.thumbnail((224, 224), Image.Resampling.LANCZOS)
    ox = (256 - cropped.width) // 2
    oy = (256 - cropped.height) // 2
    icon_canvas.paste(cropped, (ox, oy), cropped)
    icon_canvas.save(os.path.join(ICONS_DIR, "icon.png"))

    # 8. walkleft & walkright (10-frame bouncy waddle walk loop)
    walk_cycle = [
        # (dx, dy, sx, sy, ang)
        (0, 0, 1.0, 1.0, 0),
        (-3, -4, 0.97, 1.04, 4),
        (-6, -8, 0.95, 1.06, 6),
        (-4, -2, 1.03, 0.97, 3),
        (-2, 0, 1.05, 0.95, 0),
        (0, 0, 1.0, 1.0, 0),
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
        fl = fit_single(raw_stand, sx=sx, sy=sy, ang=ang, dx=dx, dy=dy, flip=False, anchor_ground=True)
        fl.save(os.path.join(out_left, f"{idx}.png"))

        fr = fit_single(raw_stand, sx=sx, sy=sy, ang=-ang, dx=-dx, dy=dy, flip=True, anchor_ground=True)
        fr.save(os.path.join(out_right, f"{idx}.png"))

    print("  [+] Base sprites, icon, and 10-frame walk loops built successfully.")


def build_zip_pack():
    """Package assets/optimized/kedaengee into assets/packs/kedaengee.zip."""
    zip_path = os.path.join(PACKS_DIR, "kedaengee.zip")
    with zipfile.ZipFile(zip_path, "w", zipfile.ZIP_DEFLATED) as zf:
        for root, _dirs, files in os.walk(OUTPUT_DIR):
            for fname in sorted(files):
                full_path = os.path.join(root, fname)
                rel_path = os.path.relpath(full_path, OUTPUT_DIR)
                zf.write(full_path, rel_path)
    size_kb = os.path.getsize(zip_path) / 1024.0
    print(f"  [+] Packaged {zip_path} ({size_kb:.1f} KB)")


def main():
    print("=== Building Assets for Kedaengee (米糕狗) ===")
    ensure_stickers()
    build_base_sprites_and_walk_loops()
    print("Exporting 24 Animated Stickers...")
    for idx, (sid, name, _desc) in enumerate(STICKER_MAP, 1):
        export_animation(idx, sid, name)
    print("Packaging zip pack...")
    build_zip_pack()
    print("=== Asset Generation Completed! ===")


if __name__ == "__main__":
    main()
