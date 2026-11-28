#!/usr/bin/env python3
"""Repack a tightly-packed tile image into a tModLoader multitile sprite sheet.

tModLoader draws multitiles with a configurable padding between every 16x16
tile frame (TileObjectData.CoordinatePadding, default 2). A source image whose
cells sit flush against each other (e.g. a 2x3 object exported as 32x48) must be
re-spaced so each cell lands at `col*(cell+pad)` / `row*(cell+pad)`.

Usage:
    pad_tiles.py SRC DST [--cell 16] [--pad 2] [--cols N] [--rows N]
    pad_tiles.py --batch SRC1 DST1 SRC2 DST2 ...

If --cols/--rows are omitted they are inferred from the source size and cell.
"""
import argparse
import sys

try:
    from PIL import Image
except ImportError:
    sys.exit("This script needs Pillow (pip install Pillow).")


def repack(src_path, dst_path, cell=16, pad=2, cols=None, rows=None):
    src = Image.open(src_path).convert("RGBA")
    w, h = src.size

    if cols is None:
        if w % cell:
            raise SystemExit(f"{src_path}: width {w} is not a multiple of cell {cell}; pass --cols")
        cols = w // cell
    if rows is None:
        if h % cell:
            raise SystemExit(f"{src_path}: height {h} is not a multiple of cell {cell}; pass --rows")
        rows = h // cell

    expected = (cols * cell, rows * cell)
    if (w, h) != expected:
        raise SystemExit(f"{src_path}: expected {expected} for {cols}x{rows} cells of {cell}px, got {(w, h)}")

    step = cell + pad
    dst = Image.new("RGBA", (cols * step, rows * step), (0, 0, 0, 0))
    for r in range(rows):
        for c in range(cols):
            box = (c * cell, r * cell, c * cell + cell, r * cell + cell)
            dst.paste(src.crop(box), (c * step, r * step))
    dst.save(dst_path)
    print(f"{src_path} {(w, h)} -> {dst_path} {dst.size} ({cols}x{rows} cells, pad {pad})")


def main(argv=None):
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("paths", nargs="*", help="SRC DST, or SRC1 DST1 SRC2 DST2 ... with --batch")
    p.add_argument("--cell", type=int, default=16, help="tile cell size in px (default 16)")
    p.add_argument("--pad", type=int, default=2, help="padding between cells in px (default 2)")
    p.add_argument("--cols", type=int, default=None, help="columns (inferred from size if omitted)")
    p.add_argument("--rows", type=int, default=None, help="rows (inferred from size if omitted)")
    p.add_argument("--batch", action="store_true", help="treat paths as SRC/DST pairs")
    args = p.parse_args(argv)

    if args.batch:
        if len(args.paths) % 2:
            p.error("--batch needs an even number of paths (SRC DST pairs)")
        pairs = list(zip(args.paths[0::2], args.paths[1::2]))
    else:
        if len(args.paths) != 2:
            p.error("expected SRC DST (or use --batch)")
        pairs = [(args.paths[0], args.paths[1])]

    for src, dst in pairs:
        repack(src, dst, cell=args.cell, pad=args.pad, cols=args.cols, rows=args.rows)


if __name__ == "__main__":
    main()
