"""把用户提供的立绘转成多尺寸 Windows 图标 (.ico)。

用法: python Tools/make_icon.py <源图> <输出.ico> [预览.png]
"""
import sys

from PIL import Image

SIZES = [16, 24, 32, 48, 64, 128, 256]


def main() -> int:
    src, dst = sys.argv[1], sys.argv[2]
    preview = sys.argv[3] if len(sys.argv) > 3 else None

    img = Image.open(src).convert("RGBA")
    if img.width != img.height:
        side = min(img.width, img.height)
        left = (img.width - side) // 2
        top = (img.height - side) // 2
        img = img.crop((left, top, left + side, top + side))
        print(f"非正方形，已居中裁成 {side}x{side}")

    img.save(dst, format="ICO", sizes=[(s, s) for s in SIZES])
    print(f"已写出 {dst}")

    # 回读校验：确认每个尺寸都真的进了 ico
    with Image.open(dst) as ico:
        got = sorted(ico.info.get("sizes", ()))
        print("内嵌尺寸:", ", ".join(f"{w}x{h}" for w, h in got))

    if preview:
        img.resize((256, 256), Image.LANCZOS).save(preview, format="PNG")
        print(f"预览图: {preview}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
