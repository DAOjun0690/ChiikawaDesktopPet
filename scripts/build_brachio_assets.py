# scripts/build_brachio_assets.py
from collections import deque
import os
import urllib.request
import zipfile
import numpy as np
from PIL import Image, ImageSequence, ImageOps

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
OUTPUT_DIR = os.path.join(REPO_ROOT, "assets", "optimized", "brachio")
ANIM_DIR = os.path.join(OUTPUT_DIR, "animations")
SPRITES_DIR = os.path.join(OUTPUT_DIR, "sprites")
ICONS_DIR = os.path.join(OUTPUT_DIR, "icons")
PACKS_DIR = os.path.join(REPO_ROOT, "assets", "packs")

SCRATCH_DIR = os.environ.get(
    "BRACHIO_STICKER_SCRATCH_DIR",
    os.path.join(REPO_ROOT, "scratch", "brachio_raw"),
)

os.makedirs(ANIM_DIR, exist_ok=True)
os.makedirs(SPRITES_DIR, exist_ok=True)
os.makedirs(ICONS_DIR, exist_ok=True)
os.makedirs(PACKS_DIR, exist_ok=True)
os.makedirs(SCRATCH_DIR, exist_ok=True)

TARGET_SIZE = (320, 300)
GROUND_Y = 294
# LINE Product 36733 stickers are up to 370x300; scale uniformly so wide poses never clip
UNIFORM_SCALE = 320.0 / 370.0

# 24 Official Animated Stickers (LINE Product 36733: JOGUMAN Brachio & Diplo's Love Daily)
# (Sticker ID, Internal Action Name, Chinese Description)
STICKER_MAP = [
    ("812342577", "bouquet", "手捧黃花束"),
    ("812342578", "heartpull", "胸口掏出愛心"),
    ("812342579", "texting", "滑手機傳愛心"),
    ("812342580", "balloon", "愛心氣球漂浮"),
    ("812342581", "punch", "一拳打穿大愛心"),
    ("812342582", "bubble", "吹出愛心氣球"),
    ("812342583", "letter", "打開愛心卡片"),
    ("812342584", "loveframe", "愛心相框對望"),
    ("812342585", "hugheart", "雙手緊抱大愛心"),
    ("812342586", "lovehug", "張開雙手討抱抱"),
    ("812342587", "duo_run", "雙恐龍歡樂跳躍"),
    ("812342588", "diplo_nod", "迪布羅微微點頭"),
    ("812342589", "sorry", "舉牌道歉 sorry"),
    ("812342590", "basket", "裝滿一籃愛心"),
    ("812342591", "sitheart", "坐地接住愛心"),
    ("812342592", "cheers", "舉杯暢飲乾杯"),
    ("812342593", "longhug", "伸長雙手大擁抱"),
    ("812342594", "diplo_calm", "迪布羅抱胸淡定"),
    ("812342595", "hairflip", "飄逸秀髮回眸"),
    ("812342596", "goodnight", "蓋棉被互道晚安"),
    ("812342597", "grassdance", "草地牽手轉圈"),
    ("812342598", "shockduo", "雙恐龍呆滯石化"),
    ("812342599", "diplo_gasp", "迪布羅一臉驚訝"),
    ("812342600", "shock", "震驚呆住！！"),
]


def find_sticker_path(idx, sid):
    """Locate downloaded sticker file."""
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


def extract_green_dino_from_duo(frame_rgba):
    """Isolate solo green Brachio (and its black outline + right shadow) from Sticker 11 (duo_run)."""
    arr = np.array(frame_rgba)
    h, w, _ = arr.shape
    r = arr[:, :, 0].astype(int)
    g = arr[:, :, 1].astype(int)
    a = arr[:, :, 3]

    is_pink = (a > 20) & (r > 170) & (r - g > 15)
    is_green = (a > 20) & (g - r > 15)

    dist_pink = np.full((h, w), 9999, dtype=np.int32)
    dist_green = np.full((h, w), 9999, dtype=np.int32)

    q_p = deque()
    for y, x in zip(*np.where(is_pink)):
        dist_pink[y, x] = 0
        q_p.append((y, x))
    while q_p:
        y, x = q_p.popleft()
        d = dist_pink[y, x]
        if d >= 25:
            continue
        for dy, dx in ((-1, 0), (1, 0), (0, -1), (0, 1)):
            ny, nx = y + dy, x + dx
            if 0 <= ny < h and 0 <= nx < w and a[ny, nx] > 10 and dist_pink[ny, nx] > d + 1:
                dist_pink[ny, nx] = d + 1
                q_p.append((ny, nx))

    q_g = deque()
    for y, x in zip(*np.where(is_green)):
        dist_green[y, x] = 0
        q_g.append((y, x))
    while q_g:
        y, x = q_g.popleft()
        d = dist_green[y, x]
        if d >= 25:
            continue
        for dy, dx in ((-1, 0), (1, 0), (0, -1), (0, 1)):
            ny, nx = y + dy, x + dx
            if 0 <= ny < h and 0 <= nx < w and a[ny, nx] > 10 and dist_green[ny, nx] > d + 1:
                dist_green[ny, nx] = d + 1
                q_g.append((ny, nx))

    out = arr.copy()
    remove = is_pink | (dist_pink < dist_green) | ((dist_green >= 25) & (np.arange(w)[None, :] < 185))
    out[remove, 3] = 0
    img = Image.fromarray(out)
    bbox = img.getbbox()
    return img.crop(bbox) if bbox else img


def fit_single(img, sx=1.0, sy=1.0, ang=0, dx=0, dy=0, flip=False, anchor_ground=True, base_scale=UNIFORM_SCALE):
    """Transform a single RGBA sprite frame and place it onto the 320x300 canvas."""
    w, h = img.size
    new_w = max(1, int(round(w * base_scale * sx)))
    new_h = max(1, int(round(h * base_scale * sy)))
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


def build_base_sprites_and_walk_loops():
    """Build solo Brachio core sprites, tray icon, and walkleft/walkright loops."""
    print("Building Base Sprites & Walk Loops (Solo Green Brachio)...")

    # Extract all 10 clean solo green Brachio frames from Sticker 11 (duo_run, 812342587)
    with Image.open(find_sticker_path(11, "812342587")) as im:
        duo_frames = [extract_green_dino_from_duo(f.convert("RGBA")) for f in ImageSequence.Iterator(im)]

    # Use a slightly larger scale for the cropped solo Brachio so it feels nicely sized on 320x300
    solo_scale = 1.05

    raw_stand = duo_frames[3]  # Happy standing Brachio (facing left)
    raw_jump = duo_frames[0]   # Mid-air hopping Brachio (facing left)

    # Sticker 17 (longhug, 812342593): arms lifted up for grabbed / grabbed1
    with Image.open(find_sticker_path(17, "812342593")) as im:
        frames_17 = [f.convert("RGBA") for f in ImageSequence.Iterator(im)]
        raw_grabbed = frames_17[4]
        raw_grabbed1 = frames_17[5]

    # Sticker 24 (shock, 812342600): shocked with !! for shaken
    with Image.open(find_sticker_path(24, "812342600")) as im:
        frames_24 = [f.convert("RGBA") for f in ImageSequence.Iterator(im)]
        raw_shaken = frames_24[5]

    # Sticker 04 (balloon, 812342580): floating with pink heart balloon for falling
    with Image.open(find_sticker_path(4, "812342580")) as im:
        frames_04 = [f.convert("RGBA") for f in ImageSequence.Iterator(im)]
        raw_falling = frames_04[2]

    # Sticker 15 (sitheart, 812342591) frame 2: clean solo Brachio sitting on ground for fallingend
    with Image.open(find_sticker_path(15, "812342591")) as im:
        frames_15 = [f.convert("RGBA") for f in ImageSequence.Iterator(im)]
        raw_fallingend = frames_15[2]

    # 1. spawn.png
    fit_single(raw_stand, base_scale=solo_scale).save(os.path.join(SPRITES_DIR, "spawn.png"))

    # 2. grabbed.png & grabbed1.png
    fit_single(raw_grabbed, sx=0.98, sy=1.03, dy=-10, anchor_ground=False).save(
        os.path.join(SPRITES_DIR, "grabbed.png")
    )
    fit_single(raw_grabbed1, sx=0.98, sy=1.03, ang=4, dy=-12, anchor_ground=False).save(
        os.path.join(SPRITES_DIR, "grabbed1.png")
    )

    # 3. shaken.png
    fit_single(raw_shaken, sx=1.0, sy=1.0).save(os.path.join(SPRITES_DIR, "shaken.png"))

    # 4. falling.png
    fit_single(raw_falling, sx=1.0, sy=1.0, dy=-10, anchor_ground=False).save(
        os.path.join(SPRITES_DIR, "falling.png")
    )

    # 5. fallingend.png
    fit_single(raw_fallingend, sx=1.0, sy=1.0, dy=2).save(
        os.path.join(SPRITES_DIR, "fallingend.png")
    )

    # 6. jumpleft.png & jumpright.png (duo_frames naturally face left)
    fit_single(raw_jump, sx=0.98, sy=1.04, ang=6, dx=-4, dy=-14, flip=False, anchor_ground=False, base_scale=solo_scale).save(
        os.path.join(SPRITES_DIR, "jumpleft.png")
    )
    fit_single(raw_jump, sx=0.98, sy=1.04, ang=-6, dx=4, dy=-14, flip=True, anchor_ground=False, base_scale=solo_scale).save(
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

    # 8. walkleft & walkright (10-frame hopping walk loop from solo Brachio)
    out_left = os.path.join(ANIM_DIR, "walkleft")
    out_right = os.path.join(ANIM_DIR, "walkright")
    os.makedirs(out_left, exist_ok=True)
    os.makedirs(out_right, exist_ok=True)

    for idx, src in enumerate(duo_frames, 1):
        fl = fit_single(src, flip=False, anchor_ground=True, base_scale=solo_scale)
        fl.save(os.path.join(out_left, f"{idx}.png"))

        fr = fit_single(src, flip=True, anchor_ground=True, base_scale=solo_scale)
        fr.save(os.path.join(out_right, f"{idx}.png"))

    print("  [+] Base sprites, icon, and 10-frame walk loops built successfully.")


def build_zip_pack():
    """Package assets/optimized/brachio into assets/packs/brachio.zip."""
    zip_path = os.path.join(PACKS_DIR, "brachio.zip")
    with zipfile.ZipFile(zip_path, "w", zipfile.ZIP_DEFLATED) as zf:
        for root, _dirs, files in os.walk(OUTPUT_DIR):
            for fname in sorted(files):
                full_path = os.path.join(root, fname)
                rel_path = os.path.relpath(full_path, OUTPUT_DIR)
                zf.write(full_path, rel_path)
    size_kb = os.path.getsize(zip_path) / 1024.0
    print(f"  [+] Packaged {zip_path} ({size_kb:.1f} KB)")


def main():
    print("=== Building Assets for Brachio (怪怪綠色恐龍 / JOGUMAN 布拉基歐) ===")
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
