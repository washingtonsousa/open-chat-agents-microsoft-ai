#!/usr/bin/env python3
"""Gera imagens ilustrativas (placeholders) para o seed dos mocks, sem baixar nada.

Uso (a partir de mocks/):  python3 tools/gen_placeholders.py
Lê as chaves dos seeds, desenha um degradê por marca/categoria com as iniciais e converte para JPG com `sips` (macOS).
Para usar fotos reais, basta substituir os arquivos mantendo o mesmo nome (a chave do seed).
"""
import colorsys, hashlib, re, struct, subprocess, sys, tempfile, unicodedata, zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
W, H = 480, 320

FONT = {
"A":["01110","10001","10001","11111","10001","10001","10001"],"B":["11110","10001","10001","11110","10001","10001","11110"],
"C":["01110","10001","10000","10000","10000","10001","01110"],"D":["11110","10001","10001","10001","10001","10001","11110"],
"E":["11111","10000","10000","11110","10000","10000","11111"],"F":["11111","10000","10000","11110","10000","10000","10000"],
"G":["01110","10001","10000","10111","10001","10001","01111"],"H":["10001","10001","10001","11111","10001","10001","10001"],
"I":["01110","00100","00100","00100","00100","00100","01110"],"J":["00111","00010","00010","00010","00010","10010","01100"],
"K":["10001","10010","10100","11000","10100","10010","10001"],"L":["10000","10000","10000","10000","10000","10000","11111"],
"M":["10001","11011","10101","10101","10001","10001","10001"],"N":["10001","11001","10101","10011","10001","10001","10001"],
"O":["01110","10001","10001","10001","10001","10001","01110"],"P":["11110","10001","10001","11110","10000","10000","10000"],
"Q":["01110","10001","10001","10001","10101","10010","01101"],"R":["11110","10001","10001","11110","10100","10010","10001"],
"S":["01111","10000","10000","01110","00001","00001","11110"],"T":["11111","00100","00100","00100","00100","00100","00100"],
"U":["10001","10001","10001","10001","10001","10001","01110"],"V":["10001","10001","10001","10001","10001","01010","00100"],
"W":["10001","10001","10001","10101","10101","11011","10001"],"X":["10001","10001","01010","00100","01010","10001","10001"],
"Y":["10001","10001","01010","00100","00100","00100","00100"],"Z":["11111","00001","00010","00100","01000","10000","11111"],
"0":["01110","10001","10011","10101","11001","10001","01110"],"1":["00100","01100","00100","00100","00100","00100","01110"],
"2":["01110","10001","00001","00010","00100","01000","11111"],"3":["11110","00001","00001","01110","00001","00001","11110"],
"4":["00010","00110","01010","10010","11111","00010","00010"],"5":["11111","10000","11110","00001","00001","10001","01110"],
"6":["00110","01000","10000","11110","10001","10001","01110"],"7":["11111","00001","00010","00100","01000","01000","01000"],
"8":["01110","10001","10001","01110","10001","10001","01110"],"9":["01110","10001","10001","01111","00001","00010","01100"],
}

def fold(s):
    return "".join(c for c in unicodedata.normalize("NFD", s) if unicodedata.category(c) != "Mn")

def car_slug(brand, model, trim, year):
    return f"{brand}-{model}-{trim}-{year}".lower().replace(" ", "-").replace(".", "")

def product_slug(brand, name):
    s = fold(f"{brand}-{name}".lower())
    s = "".join(c if (c.isascii() and c.isalnum()) else "-" for c in s)
    return "-".join(p for p in s.split("-") if p)

def read_cars():
    text = (ROOT / "OpenChatAgents.Lab.Cars/CarSeed.cs").read_text()
    for m in re.finditer(r'C\("([^"]+)", "([^"]+)", "([^"]+)", (\d{4}),', text):
        b, mo, t, y = m.groups()
        yield f"cars/{car_slug(b, mo, t, y)}.jpg", b, mo, hash_hue(b)

def read_products():
    text = (ROOT / "OpenChatAgents.Lab.Shop/ProductSeed.cs").read_text()
    for m in re.finditer(r'P\("([^"]+)", "((?:[^"\\]|\\.)*)", "([^"]+)",', text):
        cat, name, brand = m.groups()
        name = name.replace('\\"', '"')
        yield f"products/{product_slug(brand, name)}.jpg", name, cat, hash_hue(cat)

def hash_hue(s):
    return int(hashlib.sha1(s.encode()).hexdigest()[:6], 16) % 360 / 360

def draw(label1, label2, hue):
    top = [int(c * 255) for c in colorsys.hls_to_rgb(hue, 0.42, 0.55)]
    bot = [int(c * 255) for c in colorsys.hls_to_rgb((hue + 0.06) % 1, 0.22, 0.55)]
    rows = []
    for y in range(H):
        t = y / (H - 1)
        c = bytes(int(top[i] + (bot[i] - top[i]) * t) for i in range(3))
        rows.append(bytearray(c * W))
    def text(s, scale, y0):
        s = fold(s).upper()
        s = "".join(ch for ch in s if ch in FONT or ch == " ")[:14]
        width = len(s) * 6 * scale - scale
        x0 = (W - width) // 2
        for i, ch in enumerate(s):
            if ch == " ": continue
            for ry, line in enumerate(FONT[ch]):
                for rx, bit in enumerate(line):
                    if bit == "1":
                        for dy in range(scale):
                            row = rows[y0 + ry * scale + dy]
                            for dx in range(scale):
                                px = (x0 + (i * 6 + rx) * scale + dx) * 3
                                row[px:px + 3] = b"\xff\xff\xff"
    text(label1, 6, 90)
    text(label2, 3, 190)
    raw = b"".join(b"\x00" + bytes(r) for r in rows)
    def chunk(t, d):
        c = struct.pack(">I", len(d)) + t + d
        return c + struct.pack(">I", zlib.crc32(t + d) & 0xffffffff)
    return b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", W, H, 8, 2, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")

def main():
    jobs = []
    for key, brand, model, hue in read_cars():
        jobs.append((ROOT / "OpenChatAgents.Lab.Cars/assets" / key, brand, model, hue))
    for key, name, cat, hue in read_products():
        jobs.append((ROOT / "OpenChatAgents.Lab.Shop/assets" / key, name.split()[0], cat, hue))
    with tempfile.TemporaryDirectory() as tmp:
        for out, l1, l2, hue in jobs:
            out.parent.mkdir(parents=True, exist_ok=True)
            png = Path(tmp) / (out.stem + ".png")
            png.write_bytes(draw(l1, l2, hue))
            subprocess.run(["sips", "-s", "format", "jpeg", "-s", "formatOptions", "80", str(png), "--out", str(out)], check=True, capture_output=True)
    print(f"{len(jobs)} imagens geradas")

if __name__ == "__main__":
    main()
