import math
import struct
import zlib
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT / "src/Ultron.Desktop/Assets/ultron.ico"
SIZES = (16, 24, 32, 48, 64, 128, 256)
SAMPLES = 3


def distance_to_segment(x, y, ax, ay, bx, by):
    dx, dy = bx - ax, by - ay
    length_squared = dx * dx + dy * dy
    projection = max(0.0, min(1.0, ((x - ax) * dx + (y - ay) * dy) / length_squared))
    return math.hypot(x - (ax + projection * dx), y - (ay + projection * dy))


def pixel(x, y):
    radius = math.hypot(x, y)
    rounded_box = (
        math.hypot(max(abs(x) - 0.68, 0), max(abs(y) - 0.68, 0))
        + min(max(abs(x) - 0.68, abs(y) - 0.68), 0)
        - 0.24
    )
    if rounded_box > 0:
        return (0, 0, 0, 0)

    edge_glow = max(0.0, 1.0 - abs(radius - 0.55) / 0.18)
    color = [13 + int(edge_glow * 14), 15 + int(edge_glow * 3), 21 + int(edge_glow * 5), 255]

    def mix(target, amount):
        for channel in range(3):
            color[channel] = int(color[channel] * (1 - amount) + target[channel] * amount)

    for center, width, tone in (
        (0.80, 0.013, (65, 73, 84)),
        (0.65, 0.011, (99, 107, 119)),
        (0.49, 0.018, (228, 61, 72)),
    ):
        if abs(radius - center) < width:
            mix(tone, 0.95)

    angle = math.atan2(y, x)
    segment = ((angle + math.pi) / (2 * math.pi) * 12) % 1
    if abs(radius - 0.68) < 0.035 and segment < 0.58:
        mix((239, 103, 112), 0.95)

    core = max(0.0, min(1.0, (0.43 - radius) / 0.13))
    if core:
        mix((230, 48, 60), core * 0.86)

    stroke = min(
        distance_to_segment(x, y, -0.18, -0.28, -0.18, 0.13),
        distance_to_segment(x, y, -0.18, 0.13, -0.13, 0.22),
        distance_to_segment(x, y, -0.13, 0.22, 0.13, 0.22),
        distance_to_segment(x, y, 0.13, 0.22, 0.18, 0.13),
        distance_to_segment(x, y, 0.18, 0.13, 0.18, -0.28),
    )
    if stroke < 0.035:
        mix((255, 232, 233), 0.98)
    return tuple(color)


def png(size):
    rows = bytearray()
    subpixel_count = SAMPLES * SAMPLES
    for py in range(size):
        rows.append(0)
        for px in range(size):
            sums = [0, 0, 0, 0]
            for sy in range(SAMPLES):
                y = 1.0 - 2.0 * (py + (sy + 0.5) / SAMPLES) / size
                for sx in range(SAMPLES):
                    x = 2.0 * (px + (sx + 0.5) / SAMPLES) / size - 1.0
                    color = pixel(x, y)
                    for index, channel in enumerate(color):
                        sums[index] += channel
            rows.extend(channel // subpixel_count for channel in sums)

    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))

    header = struct.pack(">IIBBBBB", size, size, 8, 6, 0, 0, 0)
    return b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + chunk(b"IDAT", zlib.compress(rows, 9)) + chunk(b"IEND", b"")


images = [png(size) for size in SIZES]
directory_size = 6 + 16 * len(images)
entries = bytearray()
image_data = bytearray()
for size, data in zip(SIZES, images):
    entries.extend(struct.pack(
        "<BBBBHHII",
        0 if size == 256 else size,
        0 if size == 256 else size,
        0,
        0,
        1,
        32,
        len(data),
        directory_size + len(image_data),
    ))
    image_data.extend(data)

OUTPUT.parent.mkdir(parents=True, exist_ok=True)
OUTPUT.write_bytes(struct.pack("<HHH", 0, 1, len(images)) + entries + image_data)
print(f"Created {OUTPUT}")
