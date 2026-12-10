#!/usr/bin/env python3
"""Baixa miniaturas (480 px) de fotos de licença livre do Wikimedia Commons para as chaves do seed.

Uso (a partir de mocks/):  python3 tools/fetch_commons.py
Só acessa commons.wikimedia.org, upload.wikimedia.org e thumb.wikimedia.org; aceita CC0, domínio público, CC BY e CC BY-SA; valida que o
arquivo é JPEG; registra autor/licença/origem em ATTRIBUTION.md. Chaves sem foto adequada mantêm o placeholder.
"""
import json, re, sys, time, urllib.parse, urllib.request
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent))
import gen_placeholders as g

UA = "OpenChatAgentsLab/1.0 (demo de mocks; contato nao informado)"
API = "https://commons.wikimedia.org/w/api.php"
OK_LICENSE = re.compile(r"^(cc0|public domain|pd|cc[- ]by(-sa)?[- ]\d)", re.I)
used = set()

# consultas em inglês por produto (o Commons responde melhor)
PRODUCT_Q = {
 "Fone Bluetooth Pro ANC":"over-ear headphones","Fone Intra Esportivo":"wireless earbuds","Caixa de Som Portátil Boom":"portable bluetooth speaker",
 "Soundbar 2.1 Cinema":"soundbar","Fone com Fio Studio":"studio headphones","Microfone USB Podcast":"usb condenser microphone",
 "Smartphone Nova 12 128 GB":"smartphone","Smartphone Nova 12 Pro 256 GB":"smartphone android","Smartphone Lite A5":"budget smartphone",
 "Carregador Rápido 65 W":"usb-c charger","Capa Antichoque Nova 12":"smartphone case","Notebook Ultra 14 i5 16 GB":"laptop computer",
 "Monitor 27\" 144 Hz":"computer monitor","Teclado Mecânico Compacto":"mechanical keyboard","Mouse Sem Fio Ergonômico":"ergonomic vertical mouse",
 "SSD Externo 1 TB":"external ssd","Aspirador Robô Smart":"robot vacuum cleaner","Luminária de Mesa LED":"desk lamp",
 "Purificador de Ar HEPA":"air purifier","Jogo de Cama Queen 400 Fios":"bed linen bedroom","Ventilador de Torre Silencioso":"tower fan",
 "Fritadeira Elétrica Air 5L":"air fryer","Cafeteira Expresso Compacta":"espresso machine","Liquidificador Power 1200 W":"blender",
 "Jogo de Panelas Antiaderente 5 Peças":"cookware set pots","Garrafa Térmica 1 L":"thermos vacuum flask","Tênis de Corrida Aero":"running shoes",
 "Smartwatch Fit Band 2":"smartwatch","Tapete de Yoga 6 mm":"yoga mat","Halteres Ajustáveis 20 kg (par)":"dumbbells",
 "Bicicleta Ergométrica Dobrável":"exercise bike","Jaqueta Corta-Vento Leve":"windbreaker jacket","Mochila Urbana 25 L":"backpack",
 "Óculos de Sol Polarizado":"sunglasses","Camiseta Algodão Pima (3 un.)":"t-shirt","Relógio Analógico Clássico":"analog wristwatch",
}

def get(url):
    req = urllib.request.Request(url, headers={"User-Agent": UA})
    for attempt in range(6):
        try:
            with urllib.request.urlopen(req, timeout=30) as r:
                return r.read()
        except urllib.error.HTTPError as e:
            if e.code != 429 or attempt == 5: raise
            wait = int(e.headers.get("Retry-After") or 0) or 20 * (attempt + 1)
            print(f"  429, aguardando {wait}s", flush=True); time.sleep(min(wait, 120))

def strip(s):
    return re.sub(r"<[^>]+>", "", s or "").strip()

BAD = re.compile(r"accident|crash|wreck|btcc|drift|race|racing|rally|museum|engine|interior|dashboard|logo|badge|emblem|damaged|junk|scrap", re.I)

def title_ok(title, must):
    t = g.fold(title).lower()
    if BAD.search(t): return False
    return all(w in t for w in must)

def candidates(query, must=()):
    params = {"action": "query", "format": "json", "generator": "search", "gsrsearch": f"filetype:bitmap {query}",
              "gsrnamespace": 6, "gsrlimit": 12, "prop": "imageinfo", "iiprop": "url|mime|size|extmetadata", "iiurlwidth": 480}
    data = json.loads(get(API + "?" + urllib.parse.urlencode(params)))
    for page in sorted(data.get("query", {}).get("pages", {}).values(), key=lambda p: p.get("index", 0)):
        info = (page.get("imageinfo") or [None])[0]
        if not info or info.get("mime") != "image/jpeg" or info.get("width", 0) < 480: continue
        meta = info.get("extmetadata", {})
        lic = strip(meta.get("LicenseShortName", {}).get("value"))
        if not OK_LICENSE.match(lic): continue
        if not title_ok(page["title"], must): continue
        thumb = info.get("thumburl")
        if not thumb or not thumb.startswith(("https://upload.wikimedia.org/", "https://thumb.wikimedia.org/")) or thumb in used: continue
        yield {"thumb": thumb, "title": page["title"], "license": lic, "author": strip(meta.get("Artist", {}).get("value"))[:120] or "autor não informado",
               "page": info.get("descriptionurl", "")}

def fetch(query, out, must=()):
    for c in candidates(query, must):
        try:
            data = get(c["thumb"])
        except Exception as e:
            print("  falha no download:", e); continue
        if data[:3] != b"\xff\xd8\xff" or len(data) < 5000: continue
        out.parent.mkdir(parents=True, exist_ok=True)
        out.write_bytes(data); used.add(c["thumb"]); return c
    return None

def main():
    rows, missing = [], []
    jobs = []
    for key, brand, model, _ in g.read_cars():
        jobs.append((g.ROOT / "OpenChatAgents.Lab.Cars/assets" / key, f"{brand} {model}", key, [w for w in g.fold(f"{brand} {model}").lower().replace("-", " ").split() if len(w) > 1]))
    for key, name, cat, _ in g.read_products():
        q = PRODUCT_Q.get(name, name); jobs.append((g.ROOT / "OpenChatAgents.Lab.Shop/assets" / key, q, key, [q.split()[-1].rstrip("s").lower()]))
    for out, q, key, must in jobs:
        try:
            c = fetch(q, out, must)
        except Exception as e:
            print("erro", key, e); c = None
        if c:
            rows.append((key, c)); print("ok  ", key, "<-", c["title"])
        else:
            missing.append(key); print("sem foto:", key, f"({q})")
        time.sleep(3)
    lines = ["# Atribuição das imagens do laboratório\n", "Miniaturas do Wikimedia Commons (licenças livres). Arquivos com `placeholder` foram gerados localmente por `tools/gen_placeholders.py`.\n",
             "| Chave | Arquivo de origem | Autor | Licença |", "|---|---|---|---|"]
    for key, c in rows:
        lines.append(f"| `{key}` | [{c['title']}]({c['page']}) | {c['author'].replace('|','/')} | {c['license']} |")
    for key in missing:
        lines.append(f"| `{key}` | placeholder gerado localmente | - | sem direitos autorais (gerado) |")
    (g.ROOT / "ATTRIBUTION.md").write_text("\n".join(lines) + "\n")
    print(f"{len(rows)} fotos, {len(missing)} placeholders mantidos")

if __name__ == "__main__":
    main()
