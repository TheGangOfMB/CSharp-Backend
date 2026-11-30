#!/usr/bin/env python3
"""
Загрузка и подготовка изображений товаров: удаление однотонного фона, обрезка по контуру,
квадратный холст с полями, единый размер 900×900, формат WebP с прозрачностью.
Источник каждого файла указан в IMAGES и в поле imageSource товара.
Запуск: python3 tools/process_images.py [кэш-папка]
"""
import io, os, sys, json, hashlib, ssl, urllib.request
from collections import deque
from PIL import Image, ImageFilter

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
OUT = os.path.join(ROOT, "data", "images")
CACHE = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, ".imgcache")
SIZE = 900

SH_V = "https://cdn.shopify.com/s/files/1/0703/9873/8521/files/"   # vaporesso.com (Shopify)
SH_W = "https://cdn.shopify.com/s/files/1/0527/5104/0704/files/"   # wizvape.co.uk (Shopify)
VP = "https://sen.voopoo.com.cn/www-voopoo/static/dist/images/"
GV = "https://www.geekvape.com/wp-content/uploads/2025/09/"
LV = "https://lostvape.com/wp-content/uploads/"

IMAGES = {
    "vaporesso-xros-6.webp": (SH_V + "xros_6-product.webp", None),
    "vaporesso-xros-6-mini.webp": (SH_V + "xros_6_mini-product.webp", None),
    "vaporesso-xros-5.webp": (SH_W + "vaporesso-xros-5-CosmicBlack-pod-kit.webp", None),
    "vaporesso-xros-5-mini.webp": (SH_W + "vaporesso_xros_5_mini_titanium_silver_pod_kit.webp", None),
    "vaporesso-xros-4-nano.webp": (SH_V + "xros-4-nano-colors.webp", ("strip", 0)),
    "vaporesso-xros-corex3-pod.webp": (SH_W + "vaporesso_xros_3_vape_pods.webp", None),
    "voopoo-vmate-max2.webp": (VP + "product/detail/vmate-max2/part11-pro.webp", None),
    "voopoo-vmate-pro2.webp": (VP + "product/detail/vmate-pro2/vmate-pro2.png", None),
    "voopoo-vmate-i3.webp": (VP + "product/detail/vmate-i3/vmate-i3.png", None),
    "voopoo-vmate-xtrem.webp": (VP + "product/detail/vmate-xtrem/webp/part15-pro.webp", ("dims", 0)),
    "voopoo-argus-g4.webp": (SH_W + "VooPoo-argus-G4-Pod-Vape-Kit-black.webp", None),
    "voopoo-vmate-cartridge-v4.webp": (VP + "icosm-code/core_14.png", None),
    "voopoo-vmate-cartridge-topfill.webp": (VP + "icosm-code/core_13.png", None),
    "voopoo-vmate-cartridge-v2.webp": (VP + "icosm-code/core_11.png", None),
    "voopoo-argus-top-fill-v2.webp": (SH_W + "voopoo_argus_top_fill_replacemnet_pods_0.4_ohm_3_pack.webp", None),
    "geekvape-b60.webp": (GV + "Geekvape-B60-list.webp", None),
    "geekvape-h45.webp": (GV + "Geekvape-H45.webp", None),
    "geekvape-aegis-boost-3.webp": (GV + "Aegis-Boost-III.webp", None),
    "geekvape-b-coil.webp": (GV + "B-Series-Coil-new.webp", None),
    "geekvape-sonder-q2.webp": (GV + "Sonder.webp", None),
    "geekvape-wenax-q2.webp": (GV + "Wenax-Q2.webp", None),
    "geekvape-q-pod.webp": (SH_W + "geekvape_q_replacement_pods.jpg", None),
    "smoant-pasito-3.webp": ("https://smoant.com/images/products/pasito-3/card.avif", None),
    "smoant-k-coil.webp": ("https://smoant.com/images/common/nav/K-SERIES-COILS.png", None),
    "brusko-minican-lite.webp": ("https://en.brusko.ru/imgs/catalog/minican_lite/main.png", None),
    "uwell-caliburn-g5.webp": (SH_W + "BlackCarbon.webp", None),
    "uwell-caliburn-g5-lite.webp": (SH_W + "uwell_caliburn_g5_lite_pod_kit_Candy_Pink.webp", None),
    "uwell-caliburn-g4.webp": (SH_W + "uwell_caliburn_g4_pod_kit_flamingo_red.webp", None),
    "uwell-caliburn-g3-pro.webp": (SH_W + "uwell_caliburn_g3_pro_pod_kit_Emerald-Green.webp", None),
    "uwell-caliburn-gpp-pod.webp": (SH_W + "uwell_caliburn_gpp_replacement_pods.webp", None),
    "oxva-xlim-4.webp": (SH_W + "AuroraPetalPink.webp", None),
    "oxva-xlim-pro-4.webp": (SH_W + "oxva-xlim-pro4-black-carbon-anti-burn-pod.webp", None),
    "oxva-xlim-pro-3.webp": (SH_W + "oxva_xlim_pro_3_black_carbon_pod_kit.webp", None),
    "oxva-xlim-3-ultra.webp": (SH_W + "oxva_xlim_3_ultra_ultra_carbon_pod_kit_1c78d14a-fbd3-4b63-a33d-2a7555f7592a.webp", None),
    "oxva-xlim-top-fill.webp": (SH_W + "oxva_xlim_v3_refillable_vape_pods_top_fill.jpg", None),
    "lostvape-ursa-nano-3.webp": (LV + "2024/10/Ursa-NANO-3-1.webp", None),
    "lostvape-ursa-baby-3.webp": (LV + "2024/11/Ursa-BABY-3-1-1.webp", None),
    "lostvape-ursa-cartridge-v3.webp": (LV + "2025/06/URSA-CARTRIDGE-V3B-TOP-FILL-1.webp", None),
    "suorin-fero.webp": ("https://suorin.com/wp-content/uploads/2025/04/kind-fero1.jpg", None),
    "suorin-fero-box.webp": ("https://suorin.com/wp-content/uploads/2025/04/kind-fero2.jpg", None),
    "suorin-fero-lite.webp": ("https://suorin.com/wp-content/uploads/2025/04/kind-fero3.jpg", None),
    "suorin-fero-cartridge.webp": ("https://suorin.com/wp-content/uploads/2025/04/kind-ferocartridge.jpg", None),
    "eleaf-icita-pro.webp": ("https://www.eleafworld.com/wp-content/uploads/2025/11/icita-pro-600.webp", None),
    "eleaf-icita.webp": ("https://www.eleafworld.com/wp-content/uploads/2024/08/iCita-600.png", None),
    "eleaf-iveni-air.webp": ("https://www.eleafworld.com/wp-content/uploads/2026/04/iVeni-Air-600.png", None),
    "joyetech-evio-c2.webp": ("https://www.joyetech.com/wp-content/uploads/2022/09/EVIOC2-300.png", None),
    "joyetech-ego-nexo.webp": ("https://www.joyetech.com/wp-content/uploads/2024/04/eGo-NexO-300.png", None),
    "joyetech-en-coil.webp": ("https://www.joyetech.com/wp-content/uploads/2024/03/en-series-coil-300.png", None),
    "smoant-pasito-2.webp": ("https://smoant.com/images/products/pasito-2/card.webp", None),
    "smoant-knight-aio.webp": ("https://smoant.com/images/products/knight-aio/card.avif", None),
    "smok-novo-6.webp": ("https://res.smoktech.com/www/files/v2/w/p/46k9n8kt_novo-6-kit/yyzyfj1w_800x800px.png", None),
    "smok-novo-5.webp": ("https://res.smoktech.com/www/files/v2/w/p/mtr5uhm1_novo-5-kit/tpp79j82_800x800px.png", None),
    "voopoo-argus-multi-ohm.webp": (VP + "product/detail/argus-multi-ohm-cartridge/part15-pro.png", ("dims", 0)),
    "voopoo-argus-g4-mini.webp": (VP + "product/detail/argus-g4-mini/part15-pro.png", ("dims", 0)),
    "geekvape-digi-q-vista.webp": (GV + "Digi-Q-Vista.webp", None),
    "minican-cartridge-04.webp": ("https://en.brusko.ru/imgs/cartridges/M5_big.png", None),
    "minican-cartridge-08.webp": ("https://en.brusko.ru/imgs/cartridges/M4_big.png", None),
    "brusko-minican-6.webp": ("https://en.brusko.ru/imgs/catalog/minican6/device-high.png", None),
    "brusko-minican-5.webp": ("https://en.brusko.ru/imgs/catalog/minican5/device-high.png", None),
    "brusko-minican-2.webp": ("https://en.brusko.ru/imgs/catalog/minican2/minican2.png", None),
    "geekvape-aegis-hero-5.webp": (GV + "Aegis-Hero-5.webp", None),
}

CTX = ssl.create_default_context(cafile="/root/.ccr/ca-bundle.crt") if os.path.exists("/root/.ccr/ca-bundle.crt") else ssl.create_default_context()

def fetch(url):
    os.makedirs(CACHE, exist_ok=True)
    fn = os.path.join(CACHE, hashlib.md5(url.encode()).hexdigest())
    alt = os.path.join("/tmp/claude-0/r/img/cache", hashlib.md5(url.encode()).hexdigest())
    for f in (fn, alt):
        if os.path.exists(f):
            return open(f, "rb").read()
    data = urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent": "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0 Safari/537.36", "Accept": "image/avif,image/webp,image/png,image/*,*/*;q=0.8"}), timeout=60, context=CTX).read()
    open(fn, "wb").write(data)
    return data

def has_real_alpha(im):
    if im.mode != "RGBA": return False
    a = im.getchannel("A")
    lo, hi = a.getextrema()
    if lo > 250: return False
    # прозрачность есть хотя бы по краям
    w, h = im.size
    border = [a.getpixel((x, 0)) for x in range(0, w, max(1, w // 50))] + [a.getpixel((0, y)) for y in range(0, h, max(1, h // 50))]
    return sum(1 for v in border if v < 20) > len(border) * 0.5

def remove_background(im, tol=24):
    """Заливка однотонного фона от краёв → прозрачность."""
    rgb = im.convert("RGB")
    w, h = rgb.size
    px = rgb.load()
    # цвет фона — медиана углов
    corners = [px[0, 0], px[w - 1, 0], px[0, h - 1], px[w - 1, h - 1], px[w // 2, 0], px[0, h // 2]]
    bg = tuple(sorted(c[i] for c in corners)[len(corners) // 2] for i in range(3))
    mask = Image.new("L", (w, h), 255)
    mp = mask.load()
    seen = bytearray(w * h)
    q = deque()
    for x in range(w):
        q.append((x, 0)); q.append((x, h - 1))
    for y in range(h):
        q.append((0, y)); q.append((w - 1, y))
    def close(c):
        return abs(c[0] - bg[0]) <= tol and abs(c[1] - bg[1]) <= tol and abs(c[2] - bg[2]) <= tol
    while q:
        x, y = q.popleft()
        i = y * w + x
        if seen[i]: continue
        seen[i] = 1
        if not close(px[x, y]): continue
        mp[x, y] = 0
        if x > 0: q.append((x - 1, y))
        if x < w - 1: q.append((x + 1, y))
        if y > 0: q.append((x, y - 1))
        if y < h - 1: q.append((x, y + 1))
    mask = mask.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(0.8))
    out = rgb.convert("RGBA")
    out.putalpha(mask)
    return out

def bbox_alpha(im, thr=12):
    a = im.getchannel("A").point(lambda v: 255 if v > thr else 0)
    return a.getbbox()

def strip_segment(im, index):
    """Из горизонтальной «линейки» цветов берём n-й предмет."""
    a = im.getchannel("A") if has_real_alpha(im) else remove_background(im).getchannel("A")
    w, h = a.size
    cols = [any(a.getpixel((x, y)) > 20 for y in range(0, h, 4)) for x in range(w)]
    segs, start = [], None
    for x, v in enumerate(cols + [False]):
        if v and start is None: start = x
        if not v and start is not None:
            if x - start > w * 0.01: segs.append((start, x))
            start = None
    s = segs[min(index, len(segs) - 1)]
    return im.crop((max(0, s[0] - 4), 0, min(w, s[1] + 4), h))

def largest_blob(im):
    """Оставляет самый крупный связный объект (убирает размерные линии и подписи)."""
    a = im.getchannel("A").point(lambda v: 255 if v > 40 else 0)
    w, h = a.size
    small = a.resize((max(1, w // 3), max(1, h // 3)))
    sw, sh = small.size
    sp = small.load()
    seen = bytearray(sw * sh)
    best = None
    for y0 in range(sh):
        for x0 in range(sw):
            if sp[x0, y0] == 0 or seen[y0 * sw + x0]: continue
            q = deque([(x0, y0)]); seen[y0 * sw + x0] = 1
            cnt = 0; minx = maxx = x0; miny = maxy = y0
            while q:
                x, y = q.popleft(); cnt += 1
                minx, maxx, miny, maxy = min(minx, x), max(maxx, x), min(miny, y), max(maxy, y)
                for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                    if 0 <= nx < sw and 0 <= ny < sh and sp[nx, ny] and not seen[ny * sw + nx]:
                        seen[ny * sw + nx] = 1; q.append((nx, ny))
            if best is None or cnt > best[0]: best = (cnt, (minx * 3, miny * 3, (maxx + 1) * 3, (maxy + 1) * 3))
    return im.crop(best[1]) if best else im

def normalize(im):
    bb = bbox_alpha(im)
    if bb: im = im.crop(bb)
    w, h = im.size
    side = int(max(w, h) * 1.12)
    canvas = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    canvas.alpha_composite(im, ((side - w) // 2, (side - h) // 2))
    if side > SIZE: canvas = canvas.resize((SIZE, SIZE), Image.LANCZOS)
    elif side < SIZE: canvas = canvas.resize((SIZE, SIZE), Image.LANCZOS)
    return canvas

def process(name, url, op):
    im = Image.open(io.BytesIO(fetch(url))); im.load()
    im = im.convert("RGBA")
    if op and op[0] == "strip":
        im = strip_segment(im, op[1])
    if not has_real_alpha(im):
        im = remove_background(im)
    if op and op[0] == "dims":
        im = largest_blob(im)
    out = normalize(im)
    out.save(os.path.join(OUT, name), "WEBP", quality=88, method=6)

def main():
    os.makedirs(OUT, exist_ok=True)
    ok, fail = [], []
    only = set(os.environ.get("ONLY", "").split(",")) - {""}
    for name, (url, op) in IMAGES.items():
        if only and name not in only: continue
        try:
            process(name, url, op); ok.append(name)
        except Exception as e:
            fail.append((name, str(e)))
    print("ok:", len(ok))
    for f in fail: print("FAIL", f)
    # убираем ссылки на отсутствующие изображения из каталога
    cat_path = os.path.join(ROOT, "data", "catalog.json")
    cat = json.load(open(cat_path, encoding="utf-8"))
    missing = 0
    for p in cat["products"]:
        if p["imageFile"] and not os.path.exists(os.path.join(OUT, p["imageFile"])):
            p["imageFile"] = ""; p["imageSource"] = ""; missing += 1
    json.dump(cat, open(cat_path, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("ссылок на отсутствующие фото очищено:", missing)

if __name__ == "__main__":
    main()
