#!/usr/bin/env python3
"""
Генератор исходной базы Tobacco Assistant (data/catalog.json).

Все характеристики взяты со страниц, указанных в sources каждого товара (проверено 2026-11-30).
Поля, которых нет в источнике, оставлены пустыми (None) — ничего не додумывается.
Запуск:  python3 tools/build_catalog.py  →  data/catalog.json
"""
import json, os, datetime

VERIFIED = "2026-11-30"
P = []   # товары
L = []   # связи совместимости

def prod(id, name, brand, cat, platform, *, aliases="", r=None, rmin=None, rmax=None, rtext="",
         pmin=None, pmax=None, ml=None, mltext="", mah=None, fill="", coil="", pack=None,
         summary="", features=(), limits="", img="", img_src="", sources=(), kind="official"):
    P.append(dict(id=id, name=name, brand=brand, category=cat, platform=platform, aliases=aliases, barcodes="", zone="", shelf="", shelfPhoto="",
        resistanceOhm=r, resistanceMinOhm=rmin, resistanceMaxOhm=rmax, resistanceText=rtext,
        powerMinW=pmin, powerMaxW=pmax, capacityMl=ml, capacityText=mltext, batteryMah=mah,
        fillType=fill, coilType=coil, packQty=pack, summary=summary, features="\n".join(features),
        limitations=limits, notes="", imageFile=img, imageSource=img_src, sourceUrls="\n".join(sources),
        verifiedOn=VERIFIED, sourceKind=kind, inStock=False, quantity=0, purchasePrice=None,
        retailPrice=None, isFavorite=False,
        createdAt=VERIFIED + "T00:00:00Z", updatedAt=VERIFIED + "T00:00:00Z"))

def link(dev, cons, level="Confirmed", note="", src=""):
    L.append(dict(deviceId=dev, consumableId=cons, level=level, note=note, sourceUrl=src))

D, C, K = "Device", "Cartridge", "Coil"

# =====================================================================================
# VAPORESSO — XROS
# =====================================================================================
VX = "https://www.vaporesso.com/series-product/xros-series/"
XA = "иксрос; хрос; эксрос; xros pod"
prod("vaporesso-xros-6", "Vaporesso XROS 6", "Vaporesso", D, "XROS", aliases=XA + "; иксрос 6",
     pmax=30, mah=1800, mltext="3 мл / 2 мл (TPD)", ml=3,
     summary="Флагман линейки XROS: аккумулятор 1800 мА·ч, быстрая зарядка 3A, до 30 Вт.",
     features=["Аккумулятор 1800 мА·ч (версия XROS 6 R — 1700 мА·ч)", "Выходная мощность до 30 Вт",
               "Зарядка Type-C 3A (5V/3A, 9V/2A): ~50% за 10 минут", "Функция 60s Smart Prime — быстрое пропитывание нового картриджа",
               "Обдув VENTURI, нагрев COREX 3.0, защита от протечек SSS 2.0",
               "С картриджем 0,4 Ом мощность регулируется с шагом 0,5 Вт", "Размер 122 × 24,5 × 14,5 мм, 65 г"],
     limits="Совместим со всей серией картриджей XROS (по заявлению производителя).",
     img="vaporesso-xros-6.webp", img_src="https://www.vaporesso.com (официальное фото)", sources=[VX + "xros6"])
prod("vaporesso-xros-6-mini", "Vaporesso XROS 6 Mini", "Vaporesso", D, "XROS", aliases=XA + "; иксрос 6 мини",
     pmax=30, mah=1600, mltext="3 мл / 2 мл (TPD)", ml=3,
     summary="Компактный XROS: 1600 мА·ч, до 30 Вт, регулировка обдува.",
     features=["Аккумулятор 1600 мА·ч (до 4 дней)", "Выходная мощность до 30 Вт", "Зарядка Type-C 5V/2A",
               "60s Smart Prime, обдув VENTURI, COREX 3.0, SSS 2.0", "Боковая регулировка обдува: от тугой MTL до свободной затяжки",
               "Размер 110,7 × 24,55 × 14,65 мм, 55,2 г"],
     limits="В комплекте картридж 0,6 Ом; с картриджем 0,4 Ом доступна точная регулировка мощности.",
     img="vaporesso-xros-6-mini.webp", img_src="https://www.vaporesso.com (официальное фото)", sources=[VX + "xros6-mini"])
prod("vaporesso-xros-5", "Vaporesso XROS 5", "Vaporesso", D, "XROS", aliases=XA + "; иксрос 5",
     mah=1500, rmin=0.4, rmax=1.2, mltext="3 мл / 2 мл (TPD, CRC)", ml=3,
     summary="XROS 5: 1500 мА·ч, зарядка 3A, поддержка картриджей 0,4–1,2 Ом.",
     features=["Аккумулятор 1500 мА·ч", "Зарядка Type-C 3A", "Нагрев COREX 3.0", "Размер 120 × 24,5 × 14,5 мм, 73,7 г"],
     limits="Производитель указывает поддерживаемые картриджи XROS 0,4 / 0,6 / 0,8 / 1,0 / 1,2 Ом. Максимальная мощность на странице не указана.",
     img="vaporesso-xros-5.webp", img_src="https://www.vaporesso.com (официальное фото)", sources=[VX + "xros5"])
prod("vaporesso-xros-5-mini", "Vaporesso XROS 5 Mini", "Vaporesso", D, "XROS", aliases=XA + "; иксрос 5 мини",
     mah=1500, rmin=0.4, rmax=1.2, mltext="3 мл / 2 мл (TPD, CRC)", ml=3,
     summary="Простой XROS начального уровня: 1500 мА·ч, зарядка 2A, регулируемый обдув.",
     features=["Аккумулятор 1500 мА·ч", "Зарядка Type-C 2A", "Регулируемый обдув", "Световая индикация заряда",
               "Вес: 65,2 г (SMT) / 50,2 г (алюминий)"],
     limits="Поддерживаемые картриджи XROS 0,4–1,2 Ом. Максимальная мощность на странице не указана.",
     img="vaporesso-xros-5-mini.webp", img_src="https://www.vaporesso.com (официальное фото)", sources=[VX + "xros5-mini"])
prod("vaporesso-xros-4-nano", "Vaporesso XROS 4 Nano", "Vaporesso", D, "XROS", aliases=XA + "; иксрос 4 нано",
     mah=1350, rmin=0.4, rmax=1.2, mltext="3 мл / 2 мл (TPD, CRC)", ml=3,
     summary="XROS в формате «коробочки» с цветным экраном 1,3\" и кнопкой.",
     features=["Аккумулятор 1350 мА·ч", "Цветной TFT-экран 1,3\"", "Зарядка Type-C 2A (полная ~30 мин)",
               "Кнопочное управление, регулируемый обдув", "Размер 55,25 × 20,9 × 56,5 мм, 90 г"],
     limits="Полностью совместим с картриджами XROS 0,4–1,2 Ом.",
     img="vaporesso-xros-4-nano.webp", img_src="https://www.vaporesso.com (официальное фото)", sources=[VX + "xros4-nano"])

XROS_DEVICES = ["vaporesso-xros-6", "vaporesso-xros-6-mini", "vaporesso-xros-5", "vaporesso-xros-5-mini", "vaporesso-xros-4-nano"]
XPODS = []
for (r, ml) in [(0.4, 3), (0.6, 3), (0.8, 3), (0.4, 2), (0.6, 2), (0.8, 2), (1.0, 2), (1.2, 2)]:
    rs = f"{r:.1f}".replace(".", ",")
    pid = f"vaporesso-xros-corex3-{str(r).replace('.', '')}-{ml}ml"
    prod(pid, f"Vaporesso XROS COREX 3.0 {rs} Ом {ml} мл", "Vaporesso", C, "XROS",
         aliases=XA + f"; картридж иксрос {rs}; xros pod {r}; corex; корекс",
         r=r, ml=ml, fill="Верхняя заправка", coil="Сетчатый (Mesh), COREX 3.0", pack=4,
         summary=f"Сменный картридж серии XROS {rs} Ом, объём {ml} мл, технология COREX 3.0.",
         features=["Сетка Hive Mesh, нановолокно и термостойкий хлопок (COREX 3.0)", "Защита от протечек SSS 2.0",
                   "Подходит ко всей линейке XROS (по заявлению Vaporesso для XROS 6)"],
         limits=("Картриджи 0,4 Ом рассчитаны на новые XROS (XROS Pro, 4, 5, 6 и их Mini-версии); в старых моделях без поддержки 0,4 Ом работа не гарантируется." if r == 0.4 else ""),
         img="vaporesso-xros-corex3-pod.webp", img_src="https://wizvape.co.uk (фото продавца)",
         sources=[VX + "xros6", "https://www.vaporesso.com/tech/corex-3.0", "https://wizvape.co.uk/products/vaporesso-corex-3-0-replacement-pods"],
         kind="mixed")
    XPODS.append(pid)
for d in XROS_DEVICES:
    for c in XPODS:
        link(d, c, note="Vaporesso: «XROS is compatible with the entire XROS pod series».", src=VX + d.replace("vaporesso-", "").replace("xros-6-mini", "xros6-mini").replace("xros-6", "xros6").replace("xros-5-mini", "xros5-mini").replace("xros-5", "xros5").replace("xros-4-nano", "xros4-nano"))

# =====================================================================================
# VOOPOO — VMATE / ARGUS
# =====================================================================================
VP = "https://www.voopoo.com/"
ICOSM = VP + "icosm-code"
VA = "вупу; вмейт; vmate pod; ви мейт"
prod("voopoo-vmate-max2", "VOOPOO VMATE MAX2", "VOOPOO", D, "VMATE", aliases=VA + "; вмейт макс 2; max 2",
     pmin=5, pmax=30, rmin=0.4, rmax=3.0, mah=2100, ml=3,
     summary="VMATE с аккумулятором 2100 мА·ч, экраном 0,85\" и мощностью 5–30 Вт.",
     features=["Аккумулятор 2100 мА·ч", "Выходная мощность 5–30 Вт, напряжение 3,2–4,35 В", "Экран 0,85\" HD",
               "Поддержка сопротивления 0,4–3,0 Ом", "В комплекте VMATE Cartridge V4 0,4 и 0,7 Ом (3 мл)"],
     img="voopoo-vmate-max2.webp", img_src="https://www.voopoo.com (официальное фото)", sources=[VP + "vmate-series/vmate-max2", ICOSM])
prod("voopoo-vmate-pro2", "VOOPOO VMATE PRO 2", "VOOPOO", D, "VMATE", aliases=VA + "; вмейт про 2; pro 2",
     pmin=5, pmax=30, mah=1500, ml=3,
     summary="VMATE PRO 2 с интеллектуальным режимом ECO и выходом до 30 Вт.",
     features=["Аккумулятор 1500 мА·ч (есть версия 900 мА·ч)", "Мощность 5–30 Вт, напряжение 3,2–4,2 В",
               "Режим ECO с умной динамической мощностью", "Чип GENE AI 2.0",
               "До 30 Вт с VMATE Top Fill Cartridge 0,4 Ом"],
     img="voopoo-vmate-pro2.webp", img_src="https://www.voopoo.com (официальное фото)", sources=[VP + "vmate-series/vmate-pro2", ICOSM])
prod("voopoo-vmate-i3", "VOOPOO VMATE i3", "VOOPOO", D, "VMATE", aliases=VA + "; вмейт ай 3; i 3",
     pmin=5, pmax=30, rmin=0.4, mah=1500, ml=3,
     summary="Простой VMATE с затяжкой: 1500 мА·ч, верхнезаправляемый картридж.",
     features=["Аккумулятор 1500 мА·ч", "Мощность 5–30 Вт (по параметрам картриджа)", "Минимальное сопротивление 0,4 Ом",
               "Можно заправлять, не снимая картридж"],
     img="voopoo-vmate-i3.webp", img_src="https://www.voopoo.com (официальное фото)", sources=[VP + "vmate-series/vmate-i3", ICOSM])
prod("voopoo-vmate-xtrem", "VOOPOO VMATE Xtrem", "VOOPOO", D, "VMATE Xtrem", aliases=VA + "; вмейт экстрим; xtreme",
     pmin=5, pmax=30, mah=2600, ml=5,
     summary="VMATE с увеличенным картриджем 5 мл и аккумулятором 2600 мА·ч.",
     features=["Аккумулятор 2600 мА·ч", "Мощность 5–30 Вт, напряжение 3,2–4,35 В", "Картридж VMATE Xtrem Pod 5 мл",
               "Чип GENE AI 2.0", "Размер 41 × 21 × 98 мм"],
     limits="Использует собственные картриджи VMATE Xtrem Pod. В официальном списке семейства VMATE Pod устройство не указано — совместимость с обычными картриджами VMATE не подтверждена.",
     img="voopoo-vmate-xtrem.webp", img_src="https://www.voopoo.com (официальное фото)", sources=[VP + "vmate-series/vmate-xtrem"])
prod("voopoo-argus-g4", "VOOPOO ARGUS G4", "VOOPOO", D, "ARGUS", aliases="вупу; аргус; аргус г4; argus pod",
     mah=1650,
     summary="ARGUS G4 с поддержкой мульти-омного картриджа (переключение 0,4/0,7/1,0 Ом).",
     features=["Аккумулятор 1650 мА·ч", "Переключение сопротивления ARGUS Multi-Ohm Cartridge двойным нажатием: 0,4 / 0,7 / 1,0 Ом",
               "Совместим со всеми картриджами семейства ARGUS"],
     img="voopoo-argus-g4.webp", img_src="https://wizvape.co.uk (фото продавца)", sources=[VP + "argus-series/argus-g4", ICOSM], kind="official")
prod("voopoo-argus-g4-mini", "VOOPOO ARGUS G4 mini", "VOOPOO", D, "ARGUS", aliases="вупу; аргус; аргус г4 мини; argus pod",
     mah=1650,
     summary="Компактный ARGUS: мульти-омный картридж с переключением 0,7 / 1,0 Ом.",
     features=["Аккумулятор 1650 мА·ч", "ARGUS Multi-Ohm Cartridge: переключение 0,7 / 1,0 Ом (переворотом картриджа)",
               "Совместим со всеми картриджами семейства ARGUS"],
     limits="Режим 0,4 Ом мульти-омного картриджа на G4 mini не поддерживается (только G4 и более новые модели).",
     img="voopoo-argus-g4-mini.webp", img_src="https://www.voopoo.com (официальное фото)", sources=[VP + "argus-series/argus-g4-mini", ICOSM])

VMATE_DEV = ["voopoo-vmate-max2", "voopoo-vmate-pro2", "voopoo-vmate-i3"]
def vm(id, name, r, style, img, extra_sources=()):
    rs = f"{r:.1f}".replace(".", ",")
    prod(id, name, "VOOPOO", C, "VMATE", aliases=VA + f"; картридж вмейт {rs}; vmate cartridge",
         r=r, ml=3, coil=f"{style}", fill="Верхняя заправка" if "Top Fill" in name or "V4" in name else "Боковая заправка",
         summary=f"Картридж семейства VMATE Pod, {rs} Ом, 3 мл ({style}).",
         features=["Технология iCOSM CODE", "Подходит ко всем устройствам семейства VMATE Pod (по заявлению VOOPOO)"],
         limits=("Картриджу 0,4 Ом требуется устройство с выходом не менее 30 Вт." if r == 0.4 else ""),
         pmin=(30 if r == 0.4 else None),
         img=img, img_src="https://www.voopoo.com (официальное фото)",
         sources=[ICOSM, *extra_sources])
    for d in VMATE_DEV:
        link(d, id, note=("VOOPOO: «VMATE cartridges are compatible with devices of the VMATE Pod Family». " + ("Для 0,4 Ом нужно не менее 30 Вт — устройство выдаёт до 30 Вт." if r == 0.4 else "")).strip(), src=ICOSM)
    link("voopoo-vmate-xtrem", id, level="Unknown",
         note="VMATE Xtrem отсутствует в официальном списке совместимости семейства VMATE Pod; производитель указывает для него только VMATE Xtrem Pod.", src=ICOSM)

vm("voopoo-vmate-cartridge-v4-04", "VOOPOO VMATE Cartridge V4 0,4 Ом 3 мл", 0.4, "RDL", "voopoo-vmate-cartridge-v4.webp", [VP + "vmate-series/vmate-max2"])
vm("voopoo-vmate-cartridge-v4-07", "VOOPOO VMATE Cartridge V4 0,7 Ом 3 мл", 0.7, "MTL-RDL", "voopoo-vmate-cartridge-v4.webp", [VP + "vmate-series/vmate-max2"])
vm("voopoo-vmate-cartridge-v4-10", "VOOPOO VMATE Cartridge V4 1,0 Ом 3 мл", 1.0, "MTL", "voopoo-vmate-cartridge-v4.webp", [VP + "vmate-series/vmate-max2"])
vm("voopoo-vmate-top-fill-04", "VOOPOO VMATE Top Fill Cartridge 0,4 Ом 3 мл", 0.4, "RDL", "voopoo-vmate-cartridge-topfill.webp", [VP + "vmate-series/vmate-pro2"])
vm("voopoo-vmate-top-fill-07", "VOOPOO VMATE Top Fill Cartridge 0,7 Ом 3 мл", 0.7, "MTL-RDL", "voopoo-vmate-cartridge-topfill.webp", [VP + "vmate-series/vmate-i3"])
vm("voopoo-vmate-top-fill-10", "VOOPOO VMATE Top Fill Cartridge 1,0 Ом 3 мл", 1.0, "MTL", "voopoo-vmate-cartridge-topfill.webp")
vm("voopoo-vmate-cartridge-v2-07", "VOOPOO VMATE Cartridge V2 0,7 Ом 3 мл", 0.7, "MTL", "voopoo-vmate-cartridge-v2.webp", ["https://wizvape.co.uk/products/voopoo-vmate-v2-replacement-pods"])
vm("voopoo-vmate-cartridge-v2-12", "VOOPOO VMATE Cartridge V2 1,2 Ом 3 мл", 1.2, "MTL", "voopoo-vmate-cartridge-v2.webp", ["https://wizvape.co.uk/products/voopoo-vmate-v2-replacement-pods"])
# примечание о V4
for p in P:
    if p["id"].startswith("voopoo-vmate-cartridge-v4"):
        p["limitations"] = (p["limitations"] + " " if p["limitations"] else "") + \
            "Маркировку сопротивления сверяйте по дну картриджа: V4 выпускается в вариантах 0,4 / 0,7 / 1,0 Ом (официальные данные VOOPOO)."

for r in (0.6, 1.0):
    rs = f"{r:.1f}".replace(".", ",")
    pid = f"voopoo-vmate-xtrem-pod-{str(r).replace('.', '')}"
    prod(pid, f"VOOPOO VMATE Xtrem Pod {rs} Ом 5 мл", "VOOPOO", C, "VMATE Xtrem", aliases=VA + "; xtrem pod; экстрим",
         r=r, ml=5, summary=f"Картридж увеличенного объёма 5 мл для VMATE Xtrem, {rs} Ом.",
         features=["Объём 5 мл", "Предназначен для VMATE Xtrem"],
         img="", sources=[VP + "vmate-series/vmate-xtrem"])
    link("voopoo-vmate-xtrem", pid, note="Штатный картридж VMATE Xtrem (входит в комплект).", src=VP + "vmate-series/vmate-xtrem")

ARGUS_DEV = ["voopoo-argus-g4", "voopoo-argus-g4-mini"]
for ml in (3.5, 2):
    mls = str(ml).replace(".", ",")
    pid = f"voopoo-argus-multi-ohm-{str(ml).replace('.', '')}ml"
    prod(pid, f"VOOPOO ARGUS Multi-Ohm Cartridge {mls} мл", "VOOPOO", C, "ARGUS", aliases="аргус; мульти ом; multi ohm; argus cartridge",
         rtext="0,4 / 0,7 / 1,0 Ом (переключаемое)", ml=ml,
         summary="Первый мульти-омный картридж: одно изделие — три сопротивления.",
         features=["Переворот картриджа: 0,7 ↔ 1,0 Ом", "Двойное нажатие кнопки на ARGUS G4: режим 0,4 Ом", "Ресурс до 100 мл жидкости, хлопок Golden Cotton"],
         limits="Режим 0,4 Ом доступен только на ARGUS G4 и более новых устройствах; на остальных ARGUS — только 0,7 / 1,0 Ом.",
         img="voopoo-argus-multi-ohm.webp", img_src="https://www.voopoo.com (официальное фото)", sources=[VP + "tanks-pods/argus-multi-ohm-cartridge", ICOSM])
    link("voopoo-argus-g4", pid, note="Поддерживаются все три режима: 0,4 / 0,7 / 1,0 Ом.", src=VP + "argus-series/argus-g4")
    link("voopoo-argus-g4-mini", pid, level="Limited", note="На ARGUS G4 mini доступны только режимы 0,7 и 1,0 Ом; режим 0,4 Ом не поддерживается.", src=VP + "argus-series/argus-g4-mini")
for r in (0.4, 0.7, 1.0):
    rs = f"{r:.1f}".replace(".", ",")
    pid = f"voopoo-argus-top-fill-v2-{str(r).replace('.', '')}"
    prod(pid, f"VOOPOO ARGUS Top Fill Cartridge V2 {rs} Ом 3 мл", "VOOPOO", C, "ARGUS", aliases="аргус; argus cartridge; топ филл",
         r=r, ml=3, mltext="3 мл (есть версия 2 мл)", fill="Верхняя заправка", coil="MTL-RDL",
         summary=f"Верхнезаправляемый картридж семейства ARGUS, {rs} Ом.",
         features=["Совместим со всеми устройствами семейства ARGUS Pod (по заявлению VOOPOO)", "Выпускается также в версии CRC"],
         img="voopoo-argus-top-fill-v2.webp", img_src="https://wizvape.co.uk (фото продавца)", sources=[ICOSM, "https://wizvape.co.uk/products/voopoo-argus-top-fill-v2-pods"], kind="mixed")
    for d in ARGUS_DEV:
        link(d, pid, note="VOOPOO: «ARGUS cartridges are compatible with devices of all ARGUS Pod Family».", src=ICOSM)

# =====================================================================================
# GEEKVAPE — B Series / Q Pod
# =====================================================================================
GV = "https://www.geekvape.com/product/"
GB = GV + "b-series-coil/"
GA = "гиквейп; гик; geek vape; б коил; би коил"
prod("geekvape-b60", "Geekvape B60 (Aegis Boost 2)", "Geekvape", D, "Geekvape B", aliases=GA + "; аегис буст 2; boost 2",
     pmin=5, pmax=60, rmin=0.2, rmax=2.0, mah=2000, ml=5, mltext="5 мл (TPD: 2 мл)",
     summary="Защищённый pod-мод IP68: 2000 мА·ч, 5–60 Вт, испарители B Series.",
     features=["Аккумулятор 2000 мА·ч", "Мощность 5–60 Вт, ток до 20 A", "Сопротивление картриджа 0,2–2 Ом",
               "Защита IP68, блокировка A-Lock", "Экран 0,96\" TFT", "Режимы SMART / BOOST", "Верхний обдув, защита от протечек"],
     limits="Испарители ниже 0,2 Ом (например, B 0,15 Ом) вне допустимого диапазона устройства.",
     img="geekvape-b60.webp", img_src="https://www.geekvape.com (официальное фото)", sources=[GV + "geekvape-b60/"])
prod("geekvape-h45", "Geekvape H45 (Aegis Hero 2)", "Geekvape", D, "Geekvape B", aliases=GA + "; аегис херо 2; hero 2",
     mah=1400, ml=4,
     summary="Компактный защищённый pod: 1400 мА·ч, картридж 4 мл, испарители B Series.",
     features=["Аккумулятор 1400 мА·ч", "Картридж 4 мл с верхней заправкой", "Защита (tri-proof), металлический корпус", "Испарители Geekvape B Series"],
     limits="Максимальная мощность на странице производителя не указана.",
     img="geekvape-h45.webp", img_src="https://www.geekvape.com (официальное фото)", sources=[GV + "geekvape-h45/"])
prod("geekvape-aegis-boost-3", "Geekvape Aegis Boost III", "Geekvape", D, "Geekvape B", aliases=GA + "; аегис буст 3; boost 3",
     pmax=60, mah=3000,
     summary="Aegis Boost III: аккумулятор 3000 мА·ч, до 60 Вт, IP68.",
     features=["Аккумулятор 3000 мА·ч", "Мощность до 60 Вт", "Чип AS 4.0, режим Eco", "Защита IP68", "Верхний обдув, защита от протечек"],
     limits="Совместимость с испарителями B Series указана продавцами; на официальной странице модели список испарителей не приведён.",
     img="geekvape-aegis-boost-3.webp", img_src="https://www.geekvape.com (официальное фото)", sources=[GV + "aegis-boost-iii/", "https://wizvape.co.uk/products/geekvape-aegis-boost-replacement-coils"], kind="mixed")
B_DEV = ["geekvape-b60", "geekvape-h45", "geekvape-aegis-boost-3"]
for (r, pmin, pmax, boost) in [(0.15, 60, 75, True), (0.2, 50, 58, True), (0.3, 30, 38, True), (0.4, 25, 35, True), (0.6, 15, 25, True), (0.8, 12, 16, False), (1.2, 8, 12, False)]:
    rs = f"{r:g}".replace(".", ",")
    code = f"B{r:g}"
    pid = f"geekvape-b-coil-{str(r).replace('.', '')}" + ("-boost" if boost else "")
    nm = f"Geekvape {code} Coil" + (" (Boost Version)" if boost else "")
    prod(pid, nm, "Geekvape", K, "Geekvape B", aliases=GA + f"; испаритель гиквейп {rs}; b series; {code.lower()}; б{rs}",
         r=r, pmin=pmin, pmax=pmax, pack=5, coil=("Сетчатый, Boost Version" if boost else "MTL"),
         summary=f"Испаритель Geekvape B Series {rs} Ом, рекомендуемая мощность {pmin}–{pmax} Вт.",
         features=(["Boost Version: ресурс примерно на 100% больше прежнего B Coil (около 50–60 мл жидкости)",
                    "Подходит к любому устройству с поддержкой B Coil"] if boost else ["MTL-испаритель B Series: ресурс около 20–30 мл жидкости"]),
         img="geekvape-b-coil.webp", img_src="https://www.geekvape.com (официальное фото)", sources=[GB])
    for d in B_DEV:
        src = GB if d != "geekvape-aegis-boost-3" else "https://wizvape.co.uk/products/geekvape-aegis-boost-replacement-coils"
        if d == "geekvape-b60" and r == 0.15:
            link(d, pid, level="Incompatible", note="Сопротивление 0,15 Ом ниже допустимого для B60 (0,2–2 Ом по паспорту устройства), а рекомендуемые 60–75 Вт выше максимума устройства (60 Вт).", src=GV + "geekvape-b60/")
            continue
        if d == "geekvape-h45" and r == 0.15:
            link(d, pid, level="Unknown", note="Допустимое сопротивление и мощность H45 на официальной странице не указаны — для 0,15 Ом (60–75 Вт) проверенных данных нет.", src=GV + "geekvape-h45/")
            continue
        note = "Geekvape: «Any device that supports the B Coil can seamlessly use the B Coil (Boost Version)»." if boost else "Испаритель B Series."
        if d == "geekvape-aegis-boost-3":
            note = "Совместимость указана продавцом (список устройств для B Series включает Aegis Boost 3)."
        link(d, pid, note=note, src=src)

GQ = "https://wizvape.co.uk/products/geekvape-q-replacement-pod-cartridges"
prod("geekvape-sonder-q2", "Geekvape Sonder Q 2", "Geekvape", D, "Geekvape Q", aliases=GA + "; сондер ку 2; sonder q2; q pod",
     pmax=30, mah=1350,
     summary="Sonder Q 2: 1350 мА·ч, до 30 Вт, картриджи Q Pod 0,4–1,2 Ом.",
     features=["Аккумулятор 1350 мА·ч (у Sonder Q — 1000 мА·ч)", "Мощность до 30 Вт", "Поддержка Q Pod 0,4 / 0,6 / 0,8 / 1,2 Ом"],
     img="geekvape-sonder-q2.webp", img_src="https://www.geekvape.com (официальное фото)", sources=[GV + "sonder-q-2/"])
prod("geekvape-wenax-q2", "Geekvape Wenax Q2", "Geekvape", D, "Geekvape Q", aliases=GA + "; венакс ку 2; q pod",
     mah=1250,
     summary="Wenax Q2 в корпусе из кожи и металла, 1250 мА·ч, совместим с Q Pod.",
     features=["Аккумулятор 1250 мА·ч, зарядка 5V/2A", "Совместим с картриджами Q Pod", "Отделка: матовая кожа и полированный металл"],
     limits="Максимальная мощность на официальной странице не указана.",
     img="geekvape-wenax-q2.webp", img_src="https://www.geekvape.com (официальное фото)", sources=[GV + "wenax-q2/"])
prod("geekvape-digi-q-vista", "Geekvape Digi-Q Vista", "Geekvape", D, "Geekvape Q", aliases=GA + "; диджи ку виста; digi q",
     pmax=35, mah=1600,
     summary="Digi-Q Vista: сенсорный экран, 1600 мА·ч, до 35 Вт (с Q Pod 0,4 Ом).",
     features=["Аккумулятор 1600 мА·ч", "Максимум 35 Вт достигается с Q Pod 0,4 Ом", "Корпус с плёнкой IML", "Совместим с картриджами Q Pod"],
     img="geekvape-digi-q-vista.webp", img_src="https://www.geekvape.com (официальное фото)", sources=[GV + "digi-q-vista/"])
Q_DEV = ["geekvape-sonder-q2", "geekvape-wenax-q2", "geekvape-digi-q-vista"]
for r in (0.4, 0.6, 0.8, 1.2):
    rs = f"{r:.1f}".replace(".", ",")
    pid = f"geekvape-q-pod-{str(r).replace('.', '')}"
    prod(pid, f"Geekvape Q Pod {rs} Ом", "Geekvape", C, "Geekvape Q", aliases=GA + f"; ку под; q cartridge; картридж гиквейп {rs}",
         r=r, summary=f"Картридж Geekvape Q Pod {rs} Ом для устройств линейки Sonder Q / Wenax Q / Digi-Q.",
         features=["Совместим с устройствами Geekvape на платформе Q Pod"],
         img="geekvape-q-pod.webp", img_src="https://wizvape.co.uk (фото продавца)", sources=[GV + "sonder-q-2/", GQ], kind="mixed")
    link("geekvape-sonder-q2", pid, note="Sonder Q 2: «Q Pod 0.4/0.6/0.8/1.2Ω — Compatible».", src=GV + "sonder-q-2/")
    link("geekvape-digi-q-vista", pid, note=("35 Вт достигаются именно с Q Pod 0,4 Ом." if r == 0.4 else "Digi-Q Vista: «Compatible with Q Pod»."), src=GV + "digi-q-vista/")
    if r == 0.4:
        link("geekvape-wenax-q2", pid, level="Unknown", note="Wenax Q2 совместим с Q Pod, но мощность устройства не указана — пригодность для 0,4 Ом не подтверждена.", src=GV + "wenax-q2/")
    else:
        link("geekvape-wenax-q2", pid, note="Wenax Q2: «Compatible with Q Pod».", src=GV + "wenax-q2/")

# =====================================================================================
# SMOANT — K Series
# =====================================================================================
SM = "https://smoant.com/"
SA = "смоант; k coil; к коил; к серия"
prod("smoant-pasito-3", "Smoant Pasito III", "Smoant", D, "Smoant K", aliases=SA + "; пасито 3; pasito 3",
     pmin=5, pmax=100, mah=2800, ml=7,
     summary="Pod-мод Pasito III: 2800 мА·ч, 5–100 Вт, картридж 7 мл, испарители K-серии.",
     features=["Аккумулятор 2800 мА·ч, быстрая зарядка 4A", "Мощность 5–100 Вт, 4 режима вывода", "Картридж 7 мл",
               "Совместим с испарителями K-серии (0,15 / 0,2 / 0,3 / 0,4 / 0,6 Ом)", "В комплекте K-4 0,2 Ом и K-5 0,15 Ом"],
     img="smoant-pasito-3.webp", img_src="https://smoant.com (официальное фото)", sources=[SM + "pod-systems/s052-pasito-3/"])
prod("smoant-knight-aio", "Smoant Knight AIO", "Smoant", D, "Smoant K", aliases=SA + "; найт аио; knight",
     pmin=5, pmax=90, rmin=0.05, rmax=3.0, ml=5,
     summary="AIO под сменный аккумулятор 18650: 5–90 Вт, картридж 5 мл, K-серия.",
     features=["Сменный аккумулятор 18650", "Мощность 5–90 Вт, режимы VW/TC (Ni/Ti/SS/TCR)", "Сопротивление 0,05–3,0 Ом",
               "Картридж 5 мл, два заправочных отверстия", "В комплекте K-2 0,4 Ом и K-5 0,15 Ом"],
     img="smoant-knight-aio.webp", img_src="https://smoant.com (официальное фото)", sources=[SM + "product/knight-series/knight-aio/"])
prod("smoant-pasito-2", "Smoant Pasito II", "Smoant", D, "Smoant K", aliases=SA + "; пасито 2; pasito 2",
     pmin=1, pmax=80, mah=2500, ml=6,
     summary="Pasito II: 2500 мА·ч, 1–80 Вт, картридж 6 мл; совместим с испарителями Pasito и Knight 80.",
     features=["Аккумулятор 2500 мА·ч", "Мощность 1–80 Вт", "Картридж 6 мл",
               "Совместим со всеми испарителями Pasito и Knight 80 (K-1, K-2, K-3, RBA)"],
     limits="Совместимость с испарителями K-4 и K-5 (вышли позже) производитель для Pasito II не указывает.",
     img="smoant-pasito-2.webp", img_src="https://smoant.com (официальное фото)", sources=[SM + "pod-systems/pasito-2-pod-kit/"])
K_ALL = ["smoant-pasito-3", "smoant-knight-aio"]
for (code, r, desc, pmin, pmax) in [("K-1", 0.3, "Mesh", None, None), ("K-2", 0.4, "Dual Mesh", None, None), ("K-3", 0.6, "Mesh, Half-DTL", None, None),
                                    ("K-4", 0.2, "Dual Mesh", 55, 65), ("K-5", 0.15, "Mesh", None, None)]:
    rs = f"{r:g}".replace(".", ",")
    pid = f"smoant-{code.lower()}-coil"
    srcs = [SM + "pod-systems/s052-pasito-3/", SM + "product/knight-series/knight-aio/"]
    if code == "K-4": srcs.append("https://ecigone.co.uk/products/smoant-k-series-coils")
    if code in ("K-1", "K-2", "K-3"): srcs.append(SM + "pod-systems/pasito-2-pod-kit/")
    prod(pid, f"Smoant {code} {desc} Coil {rs} Ом", "Smoant", K, "Smoant K", aliases=SA + f"; {code.lower()}; к{code[-1]}; испаритель смоант {rs}",
         r=r, pmin=pmin, pmax=pmax, coil=desc,
         summary=f"Испаритель Smoant K-серии {code}: {rs} Ом, {desc}." + (" Рекомендуемая мощность 55–65 Вт." if code == "K-4" else ""),
         features=["K-серия: Pasito III, Knight AIO" + (", Pasito II / Knight 80" if code in ("K-1", "K-2", "K-3") else "")],
         limits=("Диапазон 55–65 Вт — по маркировке упаковки и данным продавцов; на официальной странице Smoant мощность не указана." if code == "K-4" else ""),
         img=("smoant-k-coil.webp"), img_src="https://smoant.com (официальное фото)",
         sources=srcs, kind=("mixed" if code == "K-4" else "official"))
    for d in K_ALL:
        link(d, pid, note="Smoant: устройство «fully compatible with K series coils».", src=srcs[0] if d == "smoant-pasito-3" else srcs[1])
    if code in ("K-1", "K-2", "K-3"):
        link("smoant-pasito-2", pid, note="Smoant: «Pasito II is compatible with all Pasito and Knight 80 coils».", src=SM + "pod-systems/pasito-2-pod-kit/")
    else:
        link("smoant-pasito-2", pid, level="Unknown", note="Продавцы указывают K-серию для Pasito II, но производитель подтверждает " + code + " только для Pasito III и Knight AIO.", src=SM + "pod-systems/pasito-2-pod-kit/")

# =====================================================================================
# ASPIRE + BRUSKO — Minican
# =====================================================================================
AS = "https://www.aspirecig.com/minican-series/"
BR = "https://en.brusko.ru/catalog/"
MA = "аспаер; миникан; minican pod; бруско"
prod("aspire-minican-4", "Aspire Minican 4", "Aspire", D, "Minican", aliases=MA + "; миникан 4",
     mah=700, mltext="3 мл / 2 мл (TPD)", ml=3,
     summary="Minican 4: три уровня постоянного напряжения, регулируемый обдув.",
     features=["Аккумулятор 700 мА·ч, зарядка Type-C 1A", "3 уровня постоянного напряжения: 3,2 / 3,3 / 3,4 В",
               "Боковая регулировка обдува", "Верхняя заправка (стандарт), нижняя (TPD)"],
     limits="«The Minican 4 device seamlessly pairs with all current Minican pods». Режим — постоянное напряжение, мощность в Вт не указана.",
     img="", sources=[AS + "minican-4/"])
prod("aspire-minican-4-plus", "Aspire Minican 4+", "Aspire", D, "Minican", aliases=MA + "; миникан 4 плюс; minican 4 plus",
     pmin=5, pmax=20, mah=1000, mltext="3 мл / 2 мл (TPD)", ml=3,
     summary="Minican 4+: экран OLED 0,69\", регулировка 5–20 Вт, зарядка 2A.",
     features=["Аккумулятор 1000 мА·ч, зарядка 2A", "Мощность 5–20 Вт", "OLED-экран 0,69\"", "Защита от низкого сопротивления"],
     img="", sources=[AS + "minican-4plus/"])
prod("aspire-minican-3-pro", "Aspire Minican 3 Pro", "Aspire", D, "Minican", aliases=MA + "; миникан 3 про",
     pmin=5, pmax=20, mah=900, ml=3,
     summary="Minican 3 Pro: OLED-экран, 5–20 Вт, сменный испаритель 0,8 Ом.",
     features=["Аккумулятор 900 мА·ч", "Мощность 5–20 Вт", "OLED-экран 0,69\"", "Сменный сетчатый испаритель 0,8 Ом (13–15 Вт)"],
     img="", sources=[AS + "minican-3-pro/"])
prod("aspire-minican-3", "Aspire Minican 3", "Aspire", D, "Minican", aliases=MA + "; миникан 3",
     mah=700, ml=3,
     summary="Minican 3: постоянное напряжение 3,7 В, 700 мА·ч.",
     features=["Аккумулятор 700 мА·ч", "Постоянное напряжение 3,7 В", "Совместим со всеми картриджами Minican"],
     img="", sources=[AS + "minican-3/"])
prod("brusko-minican-6", "BRUSKO Minican 6", "Brusko", D, "Minican", aliases=MA + "; бруско миникан 6",
     pmax=30, mah=1800, ml=3,
     summary="Minican 6: до 30 Вт, 1800 мА·ч, автоматическая подстройка мощности под картридж.",
     features=["Аккумулятор 1800 мА·ч", "Мощность до 30 Вт", "Автоподстройка мощности под сопротивление картриджа",
               "Слайдер регулировки обдува", "В комплекте картридж 0,4 Ом 3 мл"],
     limits="Производитель: «Up to 30W of power supports any Minican cartridge resistance, with no exceptions».",
     img="brusko-minican-6.webp", img_src="https://en.brusko.ru (официальное фото)", sources=[BR + "minican6"])
prod("brusko-minican-5", "BRUSKO Minican 5", "Brusko", D, "Minican", aliases=MA + "; бруско миникан 5",
     pmax=30, mah=1100, ml=3,
     summary="Minican 5: чипсет ASP 5-го поколения, до 30 Вт, режимы SMART и WATT.",
     features=["Аккумулятор 1100 мА·ч", "Мощность до 30 Вт, шаг 0,5 Вт в режиме WATT", "Режим SMART — автоподбор мощности под картридж",
               "В комплекте картридж 0,6 Ом 3 мл"],
     img="brusko-minican-5.webp", img_src="https://en.brusko.ru (официальное фото)", sources=[BR + "minican5"])
prod("brusko-minican-lite", "BRUSKO Minican Lite", "Brusko", D, "Minican", aliases=MA + "; бруско миникан лайт",
     pmax=25, mah=1200, ml=3,
     summary="Minican Lite: до 25 Вт, 1200 мА·ч, автоподстройка под картридж.",
     features=["Аккумулятор 1200 мА·ч", "Мощность до 25 Вт", "Слайдер обдува", "В комплекте картридж 0,4 Ом 3 мл"],
     limits="Производитель: «Fully compatible with all Minican family cartridges thanks to its powerful 25W output».",
     img="brusko-minican-lite.webp", img_src="https://en.brusko.ru (официальное фото)", sources=[BR + "minican_lite"])
MINI_DEV = ["aspire-minican-4", "aspire-minican-4-plus", "aspire-minican-3-pro", "aspire-minican-3", "brusko-minican-6", "brusko-minican-5", "brusko-minican-lite"]
for r in (0.4, 0.6, 0.8, 1.0, 1.2):
    rs = f"{r:.1f}".replace(".", ",")
    pid = f"aspire-minican-cartridge-{str(r).replace('.', '')}"
    srcs = {0.4: [BR + "minican_lite", BR + "minican6"], 0.6: [AS + "minican-lite/", BR + "minican5"], 0.8: [AS + "minican-4/", AS + "minican-4plus/"],
            1.0: [AS + "minican-lite/", BR + "minican_lite"], 1.2: [BR + "minican5"]}[r]
    prod(pid, f"Aspire Minican Cartridge {rs} Ом 3 мл" + (" (BRUSKO)" if r == 0.4 else ""), "Aspire", C, "Minican", aliases=MA + f"; картридж миникан {rs}; minican pod {r}",
         r=r, ml=3, mltext="3 мл (TPD-версия 2 мл)", coil="Сетчатый, несменный",
         summary=f"Картридж семейства Minican {rs} Ом, 3 мл. В России продаётся также как BRUSKO Minican Pod.",
         features=["Встроенный сетчатый испаритель", "Подходит ко всем устройствам серии Minican (по заявлению Aspire для верхнезаправляемого картриджа)",
                   "Производится Aspire; линейка BRUSKO Minican — совместная разработка BRUSKO и Aspire"],
         limits=("Вариант 0,4 Ом указан на официальном сайте BRUSKO (Minican Lite, Minican 6). Для устройств с мощностью до 20 Вт или постоянным напряжением производитель его не подтверждает." if r == 0.4 else ""),
         img={0.4: "minican-cartridge-04.webp", 0.8: "minican-cartridge-08.webp"}.get(r, ""),
         img_src="https://en.brusko.ru (официальное фото картриджа BRUSKO Minican)" if r in (0.4, 0.8) else "", sources=srcs)
    for d in MINI_DEV:
        if r == 0.4:
            if d in ("brusko-minican-6", "brusko-minican-lite"):
                link(d, pid, note="BRUSKO: картридж 0,4 Ом идёт в комплекте; мощности устройства достаточно для любого картриджа Minican.", src=BR + ("minican6" if d.endswith("6") else "minican_lite"))
            elif d in ("aspire-minican-4-plus", "aspire-minican-3-pro"):
                link(d, pid, level="Limited", note="Посадка подходит (семейство Minican), но мощность устройства ограничена 20 Вт, а BRUSKO рекомендует для 0,4 Ом устройства 25–30 Вт. Возможно срабатывание защиты от низкого сопротивления и слабая подача.", src=AS + ("minican-4plus/" if "4" in d else "minican-3-pro/"))
            else:
                link(d, pid, level="Unknown", note="Посадка подходит, но устройство работает с постоянным напряжением; поддержка 0,4 Ом производителем не подтверждена.", src=AS + ("minican-4/" if d == "aspire-minican-4" else ("minican-3/" if d == "aspire-minican-3" else "")) if d.startswith("aspire") else BR + "minican5")
        else:
            src = AS + "minican-4/" if d.startswith("aspire") else BR + {"brusko-minican-6": "minican6", "brusko-minican-5": "minican5", "brusko-minican-lite": "minican_lite"}[d]
            link(d, pid, note="Aspire: «The top-filling Minican pod offers compatibility with all Minican series devices».", src=src)

# =====================================================================================
# UWELL — Caliburn GPP
# =====================================================================================
UW = "https://www.myuwell.com/caliburn/"
UA = "ювелл; калибурн; калик; caliburn gpp; гпп"
prod("uwell-caliburn-g5", "Uwell Caliburn G5", "Uwell", D, "Caliburn GPP", aliases=UA + "; калибурн г5",
     mah=1600,
     summary="Caliburn G5: 1600 мА·ч (до 6 дней), в наборе 3 картриджа GPP Alpha.",
     features=["Аккумулятор 1600 мА·ч", "В комплекте 3 картриджа GPP Alpha (технология AlphaCore)", "Совместим со всеми картриджами G Pod Platform (GPP)"],
     img="uwell-caliburn-g5.webp", img_src="https://wizvape.co.uk (фото продавца)", sources=[UW + "caliburn-g5"])
prod("uwell-caliburn-g5-lite", "Uwell Caliburn G5 Lite", "Uwell", D, "Caliburn GPP", aliases=UA + "; калибурн г5 лайт",
     pmax=35, mah=1600,
     summary="Caliburn G5 Lite: 1600 мА·ч; с картриджем 0,4 Ом — до 35 Вт.",
     features=["Аккумулятор 1600 мА·ч (до 6 дней)", "С картриджем 0,4 Ом — 35 Вт", "Совместим со всеми картриджами GPP"],
     img="uwell-caliburn-g5-lite.webp", img_src="https://wizvape.co.uk (фото продавца)", sources=[UW + "caliburn-g5-lite-g5-lite-se"])
prod("uwell-caliburn-g4", "Uwell Caliburn G4", "Uwell", D, "Caliburn GPP", aliases=UA + "; калибурн г4",
     mah=1300,
     summary="Caliburn G4: 1300 мА·ч, совместим с прежними и обновлёнными картриджами GPP.",
     features=["Аккумулятор 1300 мА·ч", "Совместим с прежними и обновлёнными картриджами Caliburn GPP"],
     img="uwell-caliburn-g4.webp", img_src="https://wizvape.co.uk (фото продавца)", sources=[UW + "caliburn-g4"])
prod("uwell-caliburn-g3-pro", "Uwell Caliburn G3 Pro", "Uwell", D, "Caliburn GPP", aliases=UA + "; калибурн г3 про",
     pmax=35,
     summary="Caliburn G3 Pro — первый полноэкранный pod Uwell, платформа GPP.",
     features=["Полноэкранный дисплей", "Совместим со всеми картриджами Caliburn G3 / GPP", "Мощность до 35 Вт (по данным продавцов)"],
     img="uwell-caliburn-g3-pro.webp", img_src="https://wizvape.co.uk (фото продавца)",
     sources=[UW + "caliburn-g3-pro", "https://www.vapestore.co.uk/products/uwell-caliburn-g3-pro-vape-kit-35w"], kind="mixed")
GPP_DEV = ["uwell-caliburn-g5", "uwell-caliburn-g5-lite", "uwell-caliburn-g4", "uwell-caliburn-g3-pro"]
for (r, pmin, pmax) in [(0.4, 19, 35), (0.6, 13, 25), (0.9, 9, 15), (1.2, 6, 11)]:
    rs = f"{r:.1f}".replace(".", ",")
    pid = f"uwell-caliburn-gpp-pod-{str(r).replace('.', '')}"
    prod(pid, f"Uwell Caliburn GPP Pod {rs} Ом 3 мл", "Uwell", C, "Caliburn GPP", aliases=UA + f"; картридж калибурн {rs}; g3 pod; g4 pod; g5 pod",
         r=r, pmin=pmin, pmax=pmax, ml=3, mltext="3 мл (есть версия 2 мл)",
         summary=f"Картридж платформы Caliburn GPP {rs} Ом, рекомендуемая мощность {pmin}–{pmax} Вт.",
         features=["Платформа G Pod Platform: подходит ко всем устройствам Caliburn GPP", "Версии с боковой и верхней заправкой"],
         img="uwell-caliburn-gpp-pod.webp", img_src="https://wizvape.co.uk (фото продавца)",
         sources=[UW + "caliburn-g5-koko", "https://wizvape.co.uk/products/uwell-caliburn-gpp-replacement-pods"], kind="mixed")
    for d in GPP_DEV:
        link(d, pid, note="Uwell: «All cartridges in G Pod Platform (GPP) are compatible with CALIBURN GPP series devices».", src=UW + "caliburn-g5")

# =====================================================================================
# OXVA — XLIM
# =====================================================================================
OX = "https://www.oxva.com/pages/"
OA = "оксва; икслим; хлим; xlim pod"
for (id, name, mah, extra, page, img) in [
    ("oxva-xlim-4", "OXVA XLIM 4", 1600, ["3 уровня мощности (двойное нажатие)", "Зарядка 5V/2A", "Корпус: цинковый сплав + IML/PU"], "xlim-4", "oxva-xlim-4.webp"),
    ("oxva-xlim-pro-4", "OXVA XLIM PRO 4", 1800, ["Защита от пригара Anti-Burn (с картриджами ABT)", "Цветной HD-экран", "Зарядка 5V/3A"], "xlim-pro-4", "oxva-xlim-pro-4.webp"),
    ("oxva-xlim-pro-3", "OXVA XLIM PRO 3", 1500, ["Цветной экран 1,05\" HD", "Pulse System — импульсная стабилизация", "Зарядка за 30 минут"], "xlim-pro-3", "oxva-xlim-pro-3.webp"),
    ("oxva-xlim-3-ultra", "OXVA XLIM 3 ULTRA", 1500, ["Полностью сенсорный экран", "Super Pulse System", "Зарядка 2A: 80% за 30 минут"], "xlim-3-ultra", "oxva-xlim-3-ultra.webp")]:
    prod(id, name, "OXVA", D, "XLIM", aliases=OA + "; " + name.lower().replace("oxva ", ""),
         pmin=5, pmax=30, mah=mah, ml=3, summary=f"{name}: {mah} мА·ч, 5–30 Вт, все картриджи XLIM.",
         features=[f"Аккумулятор {mah} мА·ч", "Мощность 5–30 Вт", *extra, "Совместим со всеми картриджами XLIM"],
         img=img, img_src="https://wizvape.co.uk (фото продавца)", sources=[OX + page])
XLIM_DEV = ["oxva-xlim-4", "oxva-xlim-pro-4", "oxva-xlim-pro-3", "oxva-xlim-3-ultra"]
for r in (0.4, 0.6, 0.8, 1.2):
    rs = f"{r:.1f}".replace(".", ",")
    pid = f"oxva-xlim-top-fill-{str(r).replace('.', '')}"
    prod(pid, f"OXVA XLIM Top Fill Cartridge {rs} Ом 3 мл", "OXVA", C, "XLIM", aliases=OA + f"; картридж икслим {rs}; xlim v3; unitech",
         r=r, ml=3, mltext="3 мл / 2 мл", fill="Верхняя заправка", coil="UNITECH 3.0",
         summary=f"Картридж XLIM Top Fill (UNITECH 3.0) {rs} Ом.",
         features=["UNITECH 3.0: пропитка за 30 секунд, улучшенная защита от протечек", "Подходит ко всем устройствам XLIM"],
         img="oxva-xlim-top-fill.webp", img_src="https://wizvape.co.uk (фото продавца)", sources=[OX + "xlim-4", OX + "xlim-pro-3"], kind="official")
    for d in XLIM_DEV:
        link(d, pid, note="OXVA: «XLIM Series All Compatible».", src=OX + ("xlim-4" if d == "oxva-xlim-4" else d.replace("oxva-", "")))
prod("oxva-xlim-abt-cartridge", "OXVA XLIM ABT Cartridge", "OXVA", C, "XLIM", aliases=OA + "; абт; anti burn; антипригар",
     mltext="3 мл / 2 мл", ml=3, coil="UNITECH 3.0, Anti-Burn",
     summary="Картридж XLIM с технологией Anti-Burn и определением уровня жидкости.",
     features=["Четыре контакта на дне, маркировка «ABT», красное кольцо на мундштуке", "Защита от пригара — только в паре с ABT-устройством (XLIM PRO 4)"],
     limits="Работает во всех текущих устройствах XLIM, но защита Anti-Burn активна только в устройствах с поддержкой ABT.",
     img="oxva-xlim-abt.webp", img_src="https://wizvape.co.uk (фото продавца)", sources=[OX + "xlim-pro-4"])
for d in XLIM_DEV:
    if d == "oxva-xlim-pro-4":
        link(d, "oxva-xlim-abt-cartridge", note="Полная поддержка: защита Anti-Burn с определением уровня жидкости.", src=OX + "xlim-pro-4")
    else:
        link(d, "oxva-xlim-abt-cartridge", level="Limited", note="OXVA: картридж работает в обычном режиме, но защита Anti-Burn активируется только с ABT-устройством (например, XLIM PRO 4).", src=OX + "xlim-pro-4")

# =====================================================================================
# LOST VAPE — URSA
# =====================================================================================
LV = "https://lostvape.com/product/"
LA = "лост вейп; урса; ursa pod"
prod("lostvape-ursa-nano-3", "Lost Vape Ursa Nano 3", "Lost Vape", D, "URSA", aliases=LA + "; урса нано 3",
     mah=1200, rmin=0.3, rmax=2.0,
     summary="Ursa Nano 3: 1200 мА·ч, сопротивление 0,3–2,0 Ом, картриджи URSA.",
     features=["Аккумулятор 1200 мА·ч", "Диапазон сопротивления 0,3–2,0 Ом", "Совместим с картриджами URSA"],
     img="lostvape-ursa-nano-3.webp", img_src="https://lostvape.com (официальное фото)", sources=[LV + "ursa-nano-3"])
prod("lostvape-ursa-baby-3", "Lost Vape Ursa Baby 3", "Lost Vape", D, "URSA", aliases=LA + "; урса беби 3",
     mah=1200, rmin=0.5, rmax=2.0,
     summary="Ursa Baby 3: экран, 1200 мА·ч, сопротивление 0,5–2,0 Ом.",
     features=["Аккумулятор 1200 мА·ч", "Диапазон сопротивления 0,5–2,0 Ом", "Совместим с картриджами URSA"],
     img="lostvape-ursa-baby-3.webp", img_src="https://lostvape.com (официальное фото)", sources=[LV + "ursa-baby-3"])
prod("lostvape-ursa-nano-s3", "Lost Vape Ursa Nano S 3", "Lost Vape", D, "URSA", aliases=LA + "; урса нано с3",
     pmin=11, pmax=30, mah=1600, rmin=0.3, rmax=2.0, ml=2.5, mltext="2,5 мл (TPD: 2 мл)",
     summary="Ursa Nano S 3: 11–30 Вт, сопротивление 0,3–2 Ом, картридж 2,5 мл.",
     features=["Мощность 11–30 Вт", "Диапазон сопротивления 0,3–2 Ом", "Картридж URSA Cartridge V3 2,5 мл"],
     img="", sources=[LV + "ursa-nano-s-3"])
URSA_DEV = ["lostvape-ursa-nano-3", "lostvape-ursa-baby-3", "lostvape-ursa-nano-s3"]
for r in (0.6, 0.8, 1.0):
    rs = f"{r:.1f}".replace(".", ",")
    pid = f"lostvape-ursa-cartridge-v3-{str(r).replace('.', '')}"
    prod(pid, f"Lost Vape URSA Cartridge V3 {rs} Ом", "Lost Vape", C, "URSA", aliases=LA + f"; картридж урса {rs}; ursa v3",
         r=r, fill="Верхняя заправка", summary=f"Верхнезаправляемый картридж URSA V3 {rs} Ом.",
         features=["Верхняя заправка, улучшенная защита от протечек", "Подходит ко всем устройствам серии URSA (по заявлению Lost Vape)"],
         img="lostvape-ursa-cartridge-v3.webp", img_src="https://lostvape.com (официальное фото)", sources=[LV + "top-fill-ursa-cartridge-v3"])
    for d in URSA_DEV:
        link(d, pid, note="Lost Vape: «Compatible with all URSA series devices».", src=LV + "top-fill-ursa-cartridge-v3")

# =====================================================================================
# SMOK — NOVO
# =====================================================================================
SK = "https://www.smoktech.com/product/pod/"
KA = "смок; ново; novo pod"
prod("smok-novo-6", "SMOK NOVO 6", "SMOK", D, "NOVO 5", aliases=KA + "; ново 6",
     mah=1700, rmin=0.45, rmax=2.5,
     summary="NOVO 6: 1700 мА·ч, регулировка мощности, картриджи NOVO 5.",
     features=["Аккумулятор 1700 мА·ч", "Диапазон сопротивления 0,45–2,5 Ом (±0,1)", "Регулировка мощности",
               "Совместим с картриджами NOVO 5", "В комплекте NOVO 5 Pod Meshed 0,6 Ом (3 мл)"],
     img="smok-novo-6.webp", img_src="https://www.smoktech.com (официальное фото)", sources=[SK + "novo-6-kit"])
prod("smok-novo-5", "SMOK NOVO 5", "SMOK", D, "NOVO 5", aliases=KA + "; ново 5",
     summary="NOVO 5 с экраном и быстрой зарядкой Type-C, два сетчатых картриджа.",
     features=["Экран и быстрая зарядка Type-C", "Сетчатые картриджи NOVO 5"],
     limits="Подробные характеристики на официальной странице не приведены.",
     img="smok-novo-5.webp", img_src="https://www.smoktech.com (официальное фото)", sources=[SK + "novo5", SK + "novo-6-kit"])
for (r, name) in [(0.6, "NOVO 5 Pod Meshed 0,6 Ом"), (0.8, "NOVO 5 Pod 0,8 Ом")]:
    pid = f"smok-novo-5-pod-{str(r).replace('.', '')}"
    prod(pid, f"SMOK {name}", "SMOK", C, "NOVO 5", aliases=KA + f"; картридж ново {r}",
         r=r, mltext="3 мл / 2 мл", ml=3, coil=("Сетчатый (Mesh)" if r == 0.6 else ""),
         summary=f"Картридж серии NOVO 5, {str(r).replace('.', ',')} Ом.",
         features=["Расширенная серия картриджей NOVO 5 совместима с NOVO 6 и NOVO 5"],
         img="", sources=[SK + "novo-6-kit"])
    for d in ("smok-novo-6", "smok-novo-5"):
        link(d, pid, note="SMOK: «The expanded NOVO 5 Pod series is compatible with NOVO 6 and NOVO 5».", src=SK + "novo-6-kit")

# =====================================================================================
# SUORIN — FERO
# =====================================================================================
SU = "https://suorin.com/"
FA = "суорин; феро; fero pod"
prod("suorin-fero", "Suorin Fero", "Suorin", D, "FERO", aliases=FA, pmax=25, mah=1000, mltext="3 мл / 2 мл", ml=3,
     summary="Suorin Fero: 1000 мА·ч, 25 Вт, вся серия картриджей FERO.",
     features=["Аккумулятор 1000 мА·ч", "Мощность до 25 Вт", "Совместим со всеми картриджами FERO"],
     img="suorin-fero.webp", img_src="https://suorin.com (официальное фото)", sources=[SU + "fero/"])
prod("suorin-fero-box", "Suorin Fero Box", "Suorin", D, "FERO", aliases=FA + "; феро бокс", pmax=30, mah=1300, mltext="3 мл / 2 мл", ml=3, rmin=0.4, rmax=1.0,
     summary="Fero Box: алюминиевый корпус, 1300 мА·ч, до 30 Вт, картриджи 0,4–1,0 Ом.",
     features=["Аккумулятор 1300 мА·ч", "Мощность до 30 Вт", "Поддержка картриджей 0,4–1,0 Ом", "Корпус из алюминиевого сплава", "Автоактивация затяжкой"],
     img="suorin-fero-box.webp", img_src="https://suorin.com (официальное фото)", sources=[SU + "fero-box/"])
prod("suorin-fero-lite", "Suorin Fero Lite", "Suorin", D, "FERO", aliases=FA + "; феро лайт", mah=1000, mltext="3 мл / 2 мл", ml=3,
     summary="Fero Lite: 1000 мА·ч, режимы Passion/Normal, RGB-подсветка.",
     features=["Аккумулятор 1000 мА·ч, зарядка 2A", "Переключатель режимов Passion / Normal", "Совместим со всеми картриджами FERO (0,4–1,0 Ом)"],
     img="suorin-fero-lite.webp", img_src="https://suorin.com (официальное фото)", sources=[SU + "ferolite/"])
for (r, pmin, pmax) in [(0.4, 24, 28), (0.6, 18, 23), (0.8, None, None), (1.0, None, None)]:
    rs = f"{r:.1f}".replace(".", ",")
    pid = f"suorin-fero-cartridge-{str(r).replace('.', '')}"
    prod(pid, f"Suorin Fero Cartridge {rs} Ом 3 мл", "Suorin", C, "FERO", aliases=FA + f"; картридж феро {rs}",
         r=r, pmin=pmin, pmax=pmax, ml=3, mltext="3 мл / 2 мл (TPD)", coil="Сетчатый, система BPC",
         summary=f"Картридж FERO {rs} Ом." + (f" Рекомендуемая мощность {pmin}–{pmax} Вт (по данным Fero Box)." if pmin else ""),
         features=["Двухканальный обдув", "Можно перезаправлять до 10 раз", "Картриджи 0,4–1,0 Ом подходят ко всей серии FERO"],
         img="suorin-fero-cartridge.webp", img_src="https://suorin.com (официальное фото)", sources=[SU + "fero-cartridge/", SU + "fero-box/"])
    for d in ("suorin-fero", "suorin-fero-box", "suorin-fero-lite"):
        link(d, pid, note="Suorin: «FERO cartridges from 0.4Ω to 1.0Ω resistance can be applied for all FERO Series».", src=SU + "fero-cartridge/")

# =====================================================================================
# ELEAF — iCita / iVeni
# =====================================================================================
EL = "https://www.eleafworld.com/"
EA = "элиф; илиф; айсита; icita pod"
prod("eleaf-icita-pro", "Eleaf iCita Pro", "Eleaf", D, "iCita", aliases=EA + "; айсита про",
     pmax=50, mah=1600, mltext="4 мл / 2 мл", ml=4,
     summary="iCita Pro: до 50 Вт, 1600 мА·ч, картриджи iCita 4 мл / 2 мл.",
     features=["Аккумулятор 1600 мА·ч", "Регулировка мощности до 50 Вт", "Регулируемый обдув", "Полная совместимость с прежними картриджами iCita Single Mesh",
               "Размер 38,9 × 18 × 110 мм (4 мл)"],
     img="eleaf-icita-pro.webp", img_src="https://www.eleafworld.com (официальное фото)", sources=[EL + "icita-pro/"])
prod("eleaf-icita", "Eleaf iCita", "Eleaf", D, "iCita", aliases=EA,
     mah=1600, mltext="3 мл / 2 мл", ml=3,
     summary="iCita: 1600 мА·ч, зарядка 5V/2A, картриджи 0,3 / 0,6 / 0,8 Ом.",
     features=["Аккумулятор 1600 мА·ч, зарядка 5V/2A", "Картриджи iCita 0,3 / 0,6 / 0,8 Ом"],
     img="eleaf-icita.webp", img_src="https://www.eleafworld.com (официальное фото)", sources=[EL + "icita/"])
for (r, pmin, pmax) in [(0.3, 30, 40), (0.6, 15, 25), (0.8, 13, 20)]:
    rs = f"{r:.1f}".replace(".", ",")
    pid = f"eleaf-icita-pod-{str(r).replace('.', '')}"
    prod(pid, f"Eleaf iCita Pod {rs} Ом", "Eleaf", C, "iCita", aliases=EA + f"; картридж айсита {rs}",
         r=r, pmin=pmin, pmax=pmax, mltext="3 мл / 2 мл", ml=3,
         summary=f"Картридж iCita {rs} Ом, рекомендуемая мощность {pmin}–{pmax} Вт.",
         features=["Совместим с iCita и iCita Pro"], img="", sources=[EL + "icita-pro/", EL + "icita/"])
    link("eleaf-icita-pro", pid, note="Eleaf iCita Pro: совместим с картриджами iCita.", src=EL + "icita-pro/")
    link("eleaf-icita", pid, note="Штатный картридж iCita.", src=EL + "icita/")
prod("eleaf-iveni-air", "Eleaf iVeni Air", "Eleaf", D, "iVeni", aliases="элиф; айвени эйр; iveni",
     mah=1300, mltext="3 мл / 2 мл", ml=3,
     summary="iVeni Air: DuoCore, режимы ECO и POWER, 1300 мА·ч.",
     features=["Аккумулятор 1300 мА·ч", "Режимы ECO / POWER", "Сдвоенная сетка (Dual Mesh), технология DuoCore", "Совместим со всеми картриджами iVeni"],
     img="eleaf-iveni-air.webp", img_src="https://www.eleafworld.com (официальное фото)", sources=[EL + "iveni-air/"])
for (r, ml) in [(0.4, 3), (0.6, 2), (0.8, 2), (1.2, 2)]:
    rs = f"{r:.1f}".replace(".", ",")
    pid = f"eleaf-iveni-pod-{str(r).replace('.', '')}"
    prod(pid, f"Eleaf iVeni Cartridge {rs} Ом {ml} мл", "Eleaf", C, "iVeni", aliases=f"элиф; айвени; картридж айвени {rs}",
         r=r, ml=ml, coil="Dual Mesh", summary=f"Картридж серии iVeni {rs} Ом, {ml} мл.",
         features=["Подходит ко всем устройствам серии iVeni"], img="", sources=[EL + "iveni-air/"])
    link("eleaf-iveni-air", pid, note="Eleaf: «All iVeni Series Pods Compatible».", src=EL + "iveni-air/")

# =====================================================================================
# JOYETECH — EN coils
# =====================================================================================
JT = "https://www.joyetech.com/product/"
JA = "джойтек; joye; en coil; ен"
prod("joyetech-evio-c2", "Joyetech EVIO C2", "Joyetech", D, "Joyetech EN", aliases=JA + "; эвио с2; evio",
     pmax=18, mah=800, ml=2,
     summary="EVIO C2: 800 мА·ч, до 18 Вт, картридж 2 мл с испарителями EN.",
     features=["Аккумулятор 800 мА·ч, зарядка Type-C 2A (менее 30 минут)", "Мощность до 18 Вт", "Картридж 2 мл",
               "В комплекте 2 испарителя EN 0,8 Ом Mesh", "Совместим с ранним EVIO C"],
     img="joyetech-evio-c2.webp", img_src="https://www.joyetech.com (официальное фото)", sources=[JT + "evio-c2/"])
prod("joyetech-ego-nexo", "Joyetech eGo NexO", "Joyetech", D, "Joyetech EN", aliases=JA + "; эго нексо",
     mah=1500, ml=2,
     summary="eGo NexO: 1500 мА·ч, картридж 2 мл, испарители EN.",
     features=["Аккумулятор 1500 мА·ч", "Картридж 2 мл", "В комплекте испаритель EN 0,6 Ом", "Совместим с испарителями EN"],
     img="joyetech-ego-nexo.webp", img_src="https://www.joyetech.com (официальное фото)", sources=[JT + "ego-nexo/"])
for r in (0.6, 0.8, 1.2):
    rs = f"{r:.1f}".replace(".", ",")
    pid = f"joyetech-en-coil-{str(r).replace('.', '')}"
    prod(pid, f"Joyetech EN {rs} Ом Coil", "Joyetech", K, "Joyetech EN", aliases=JA + f"; испаритель ен {rs}",
         r=r, coil=("Mesh" if r == 0.8 else ""), summary=f"Сменный испаритель Joyetech EN {rs} Ом.",
         features=["Серия EN — для EVIO C2, eGo NexO и других устройств Joyetech"], img="joyetech-en-coil.webp", img_src="https://www.joyetech.com (официальное фото)",
         sources=[JT + "ego-nexo/", JT + "evio-c2/", "https://www.eleafworld.com/compatibility/"])
    if r == 0.8:
        link("joyetech-evio-c2", pid, note="Штатный испаритель EVIO C2 (EN 0,8 Ом Mesh в комплекте).", src=JT + "evio-c2/")
    else:
        link("joyetech-evio-c2", pid, level="Unknown", note="На странице EVIO C2 упоминается только EN 0,8 Ом; совместимость других EN производитель явно не подтверждает.", src=JT + "evio-c2/")
    link("joyetech-ego-nexo", pid, note="eGo NexO: «EN 0.6ohm Coil (Compatible with EN Coil)»; на странице перечислены EN 0,6 / 0,8 / 1,2 Ом.", src=JT + "ego-nexo/")

# =====================================================================================
# RINCOE — Jellybox Nano 3 (официальный сайт недоступен; данные продавцов)
# =====================================================================================
RA = "ринко; джеллибокс; jelly box"
RS = ["https://vapesourcing.uk/rincoe-jellybox-nano-3-kit.html", "https://www.healthcabin.net/rincoe-jellybox-nano-iii-pod-system-kit-p/29584.html"]
prod("rincoe-jellybox-nano-3", "Rincoe Jellybox Nano III", "Rincoe", D, "Jellybox Nano", aliases=RA + "; джеллибокс нано 3",
     pmin=1, pmax=30, rmin=0.5, rmax=3.0, mah=900, ml=2.8,
     summary="Jellybox Nano III: 900 мА·ч, 1–30 Вт, картридж 2,8 мл со сменными испарителями.",
     features=["Аккумулятор 900 мА·ч, зарядка Type-C 5V/1A", "Мощность 1–30 Вт", "Сопротивление 0,5–3 Ом", "Активация затяжкой",
               "В комплекте испарители Mesh 1,0 Ом (MTL) и Mesh 0,5 Ом (RDL)"],
     limits="Официальный сайт Rincoe был недоступен при проверке — характеристики сверены по данным нескольких продавцов.",
     img="", sources=RS, kind="retailer")
for (r, style) in [(0.5, "Mesh, RDL"), (1.0, "Mesh, MTL")]:
    rs = f"{r:.1f}".replace(".", ",")
    pid = f"rincoe-jellybox-nano-coil-{str(r).replace('.', '')}"
    prod(pid, f"Rincoe Jellybox Nano Coil {rs} Ом", "Rincoe", K, "Jellybox Nano", aliases=RA + f"; испаритель джеллибокс {rs}",
         r=r, coil=style, summary=f"Испаритель Jellybox Nano {rs} Ом ({style}).",
         features=["Для Jellybox Nano III и других устройств на испарителях Jellybox Nano"],
         limits="Данные продавцов (официальный сайт недоступен).", img="", sources=RS, kind="retailer")
    link("rincoe-jellybox-nano-3", pid, note="Входит в комплект Jellybox Nano III (данные продавцов: «compatible with Jellybox Nano Coil»).", src=RS[0])


# =====================================================================================
# НОВЫЕ POD-ПОЗИЦИИ С ПОЛОК МАГАЗИНА
# =====================================================================================
prod("brusko-minican-2", "BRUSKO Minican 2", "Brusko", D, "Minican", aliases=MA + "; бруско миникан 2; minican2",
     pmax=12, mah=400, ml=3,
     summary="Простой Minican: до 12 Вт, 400 мА·ч, картридж 1,0 Ом 3 мл в комплекте.",
     features=["Аккумулятор 400 мА·ч, зарядка Type-C", "Мощность до 12 Вт", "Сетчатый испаритель", "Совместим с картриджами всего семейства Minican (по заявлению BRUSKO)"],
     limits="Мощности до 12 Вт мало для картриджей 0,4 и 0,6 Ом — для них берите Minican Lite / 5 / 6.",
     img="brusko-minican-2.webp", img_src="https://en.brusko.ru (официальное фото)", sources=[BR + "minican2"])
for r in (0.4, 0.6, 0.8, 1.0, 1.2):
    pid = f"aspire-minican-cartridge-{str(r).replace('.', '')}"
    if r in (0.4, 0.6):
        link("brusko-minican-2", pid, level="Limited", note=f"Посадка подходит (семейство Minican), но устройство выдаёт максимум 12 Вт — для {str(r).replace('.', ',')} Ом этого мало: слабый пар и вкус.", src=BR + "minican2")
    else:
        link("brusko-minican-2", pid, note="BRUSKO: картриджи «compatible with devices of the whole MINICAN family»; в комплекте — картридж 1,0 Ом.", src=BR + "minican2")

prod("geekvape-aegis-hero-5", "Geekvape Aegis Hero 5", "Geekvape", D, "Geekvape B", aliases=GA + "; аегис херо 5; hero 5; херо",
     pmax=50, mah=2000, ml=6.5,
     summary="Aegis Hero 5: 50 Вт, 2000 мА·ч, картридж 6,5 мл, испарители B Series (Boost Version).",
     features=["Аккумулятор 2000 мА·ч (на 40% больше, чем у H45)", "Мощность до 50 Вт (у H45 — 45 Вт)", "Новый картридж HERO 6,5 мл", "Испарители B Coil (Boost Version): ресурс 40 мл вместо 20 мл"],
     img="geekvape-aegis-hero-5.webp", img_src="https://www.geekvape.com (официальное фото)", sources=[GV + "aegis-hero-5/"])
for p in P:
    if p["id"] == "geekvape-h45":
        p["powerMaxW"] = 45
        p["features"] += "\nМощность до 45 Вт (по данным страницы Aegis Hero 5)"
        p["limitations"] = ""
        p["sourceUrls"] += "\n" + GV + "aegis-hero-5/"

# обычные (не Boost) B-испарители в старой упаковке — стоят на витрине
prod("geekvape-b-coil-06", "Geekvape B0.6 Coil", "Geekvape", K, "Geekvape B", aliases=GA + "; б0.6; b0.6; испаритель гиквейп 0.6",
     r=0.6, pmin=15, pmax=25, pack=5, coil="Сетчатый (Mesh)",
     summary="Испаритель Geekvape B Series 0,6 Ом (обычная версия, не Boost), 15–25 Вт.",
     features=["Обычная версия B Coil (оранжевая упаковка без «Boost Version»)", "Подходит к устройствам на испарителях B Series"],
     img="geekvape-b-coil.webp", img_src="https://www.geekvape.com (официальное фото)", sources=[GB])
prod("geekvape-b-coil-04", "Geekvape B0.4 Coil", "Geekvape", K, "Geekvape B", aliases=GA + "; б0.4; b0.4; испаритель гиквейп 0.4",
     r=0.4, pack=5,
     summary="Испаритель Geekvape B Series 0,4 Ом (обычная версия, не Boost).",
     features=["Обычная версия B Coil (оранжевая упаковка без «Boost Version»)", "Подходит к устройствам на испарителях B Series"],
     limits="Рекомендуемую мощность для обычной (не Boost) версии 0,4 Ом смотрите на упаковке; на текущем сайте Geekvape указана только Boost-версия (25–35 Вт).",
     img="geekvape-b-coil.webp", img_src="https://www.geekvape.com (официальное фото)", sources=[GB])
for d in B_DEV + ["geekvape-aegis-hero-5"]:
    for c in ("geekvape-b-coil-06", "geekvape-b-coil-04"):
        link(d, c, note="Испаритель B Series — та же посадка.", src=GB)
for p in [x for x in P if x["id"].startswith("geekvape-b-coil")]:
    if p["id"] in ("geekvape-b-coil-06", "geekvape-b-coil-04"): continue
    r = p["resistanceOhm"]
    note = "Geekvape: Hero 5 комплектуется B Coil (Boost Version)." if "boost" in p["id"] else "Испаритель B Series — та же посадка."
    link("geekvape-aegis-hero-5", p["id"], note=note, src=GV + "aegis-hero-5/")

# =====================================================================================
# АССОРТИМЕНТ МАГАЗИНА: ГДЕ ЛЕЖИТ (по фото витрин, 2026-11-30)
# Нумерация сигаретных шкафов 1–3 — слева направо (по общему фото).
# =====================================================================================
SHOP_NOTE = "Место и цена — по фото витрины магазина"
def shop(id, name, brand, cat, zone, shelf, photo, price=None, aliases="", summary="", features=()):
    P.append(dict(id=id, name=name, brand=brand, category=cat, platform="", aliases=aliases, barcodes="",
        zone=zone, shelf=shelf, shelfPhoto=photo + ".jpg",
        resistanceOhm=None, resistanceMinOhm=None, resistanceMaxOhm=None, resistanceText="",
        powerMinW=None, powerMaxW=None, capacityMl=None, capacityText="", batteryMah=None,
        fillType="", coilType="", packQty=None, summary=summary, features="\n".join(features),
        limitations="", notes="", imageFile="", imageSource="", sourceUrls="",
        verifiedOn=VERIFIED, sourceKind="shop", inStock=True, quantity=0, purchasePrice=None,
        retailPrice=price, isFavorite=False, createdAt=VERIFIED + "T00:00:00Z", updatedAt=VERIFIED + "T00:00:00Z"))

def place(pid, zone, shelf, photo, price=None, pack=None):
    for p in P:
        if p["id"] == pid:
            p["zone"], p["shelf"], p["shelfPhoto"] = zone, shelf, photo + ".jpg"
            p["inStock"] = True
            if price is not None: p["retailPrice"] = price
            if pack is not None: p["packQty"] = pack
            return
    raise KeyError(pid)

CIG, STK, DSP, LIQ, PCH, HKH, CGL, OTH = "Cigarettes", "HeatSticks", "Disposable", "Liquid", "Pouches", "Hookah", "Cigarillos", "Other"
C1, C2, C3 = "Шкаф 1", "Шкаф 2", "Шкаф 3"
C1L = "Шкаф 1 — левая секция (стики)"
VIT = "Витрина-прилавок"
GLS = "Стеклянный шкаф (жвачка, папиросы)"
DIS = "Шкаф с одноразками (стеклянные дверцы)"
S4, S5, S6, S7 = "Стеллаж 4 (POD-системы, жидкости)", "Стеллаж 5 (Plonq, HQD, Pafos)", "Стеллаж 6 (Waka, Escobar, Elf Bar)", "Стеллаж 7 (Ignite, Waka, Elf Bar)"
def sh(n, extra=""): return f"{n}-я полка сверху" + (f" ({extra})" if extra else "")

# --- Шкаф 1 ---
shop("shop-kent", "Kent (сигареты)", "Kent", CIG, C1, sh(1) + " и " + sh(2) + "; Kent Switch / White — нижний ящик", "shelf-cab1-top", aliases="кент; kent; кэнт; арома миксолоджи")
shop("shop-dunhill", "Dunhill (сигареты)", "Dunhill", CIG, C1, sh(3, "«Лучшая цена на полке»"), "shelf-cab1-top", aliases="данхилл; данхил; dunhill")
shop("shop-lucky-strike", "Lucky Strike (сигареты)", "Lucky Strike", CIG, C1, sh(4), "shelf-cab1-top", aliases="лаки страйк; лаки; lucky; арома", summary="Арома — от 185 ₽ (по ценнику на полке)")
shop("shop-rothmans", "Rothmans (сигареты)", "Rothmans", CIG, C1, sh(5) + " и " + sh(6), "shelf-cab1-bottom", aliases="ротманс; ротмантс; rothmans; деми; роялс", summary="От 180 ₽ (по ценнику на полке)")
shop("shop-vogue", "Vogue (сигареты)", "Vogue", CIG, C1, sh(7), "shelf-cab1-bottom", aliases="вог; вогue; vogue; моментс; la cigarette", summary="От 190 ₽ (по ценнику на полке)")
shop("shop-yava", "Ява (сигареты)", "Ява", CIG, C1, sh(8, "нижняя подсвеченная"), "shelf-cab1-bottom", aliases="ява; yava; золотая; белое золото")
shop("shop-camel", "Camel (сигареты)", "Camel", CIG, C1, "нижний ящик под шкафом", "shelf-cab1-drawer", aliases="кэмел; кемел; camel; кэмэл; компакт")
shop("shop-chesterfield", "Chesterfield (сигареты)", "Chesterfield", CIG, C1, "нижний ящик, 2-й ряд", "shelf-cab1-drawer", aliases="честерфилд; честер; chesterfield")
shop("shop-neo", "neo — стики для glo", "neo", STK, C1L, "1–5-я полки; neo Creamy / Bright Tobacco — нижний ящик", "shelf-cab1-sticks", aliases="нео; neo; стики; гло; glo", summary="От 210 ₽ (по ценнику на полке)")
shop("shop-neo-asia", "neo Asia Mix (Tokyo Pop, Seoul Beat, Bangkok Rave)", "neo", STK, C1L, sh(5), "shelf-cab1-sticks", aliases="нео азия микс; neo asia; стики", summary="От 230 ₽ (по ценнику на полке)")
shop("shop-neo-mix", "neo Mix Collection", "neo", STK, C1L, "нижняя часть секции", "shelf-cab1-sticks-lower", aliases="нео микс коллекшн; neo mix; стики", summary="От 230 ₽ (по ценнику на полке)")
shop("shop-kent-sticks", "Kent Sticks для glo", "Kent", STK, C1L, "6-я полка и самая нижняя («Стики для glo»)", "shelf-cab1-sticks-lower", aliases="кент стики; kent sticks; стики гло", summary="От 210 ₽ (по ценнику на полке)")
# --- Шкаф 2 ---
shop("shop-esse", "ESSE (сигареты)", "ESSE", CIG, C2, sh(1, "Арома коллекция") + ", " + sh(3, "Exchange, Sense") + ", " + sh(4), "shelf-cab2", aliases="эссе; есе; esse; эсе; exchange; sense; golden leaf")
shop("shop-bohem", "Bohem (сигареты)", "Bohem", CIG, C2, sh(2, "Cavana") + " и " + sh(5, "Libre, Classy"), "shelf-cab2", aliases="бохем; богем; bohem; кавана; cavana; либре")
shop("shop-simple", "Simple (сигареты)", "Simple", CIG, C2, sh(5, "справа"), "shelf-cab2", aliases="симпл; simple")
shop("shop-chapman", "Chapman (сигареты)", "Chapman", CIG, C2, sh(6) + " и " + sh(7), "shelf-cab2", aliases="чапман; чепмен; chapman")
shop("shop-davidoff", "Davidoff (сигареты)", "Davidoff", CIG, C2, sh(8, "под Chapman"), "shelf-cab2-lower", aliases="давидофф; давыдов; давидов; davidoff")
shop("shop-jade", "Jadé (сигареты)", "Jadé", CIG, C2, sh(8), "shelf-cab2-lower", aliases="жаде; жадэ; jade")
shop("shop-philip-morris", "Philip Morris (сигареты)", "Philip Morris", CIG, C2, sh(8), "shelf-cab2-lower", aliases="филип моррис; филип; pm; philip morris")
shop("shop-captain-jack", "Captain Jack (сигареты)", "Captain Jack", CIG, C2, sh(8, "справа"), "shelf-cab2-lower", aliases="капитан джек; captain jack")
shop("shop-blooming", "Blooming (сигареты)", "Blooming", CIG, C2, sh(9, "нижняя"), "shelf-cab2-lower", aliases="блуминг; blooming")
shop("shop-garage", "Гараж (сигареты)", "Гараж", CIG, C2, sh(9, "нижняя"), "shelf-cab2-lower", aliases="гараж; garage")
# --- Шкаф 3 ---
shop("shop-milano", "Milano (сигареты)", "Milano", CIG, C3, sh(1) + ", " + sh(2) + ", " + sh(3, "Eject"), "shelf-cab3-top", aliases="милано; milano")
shop("shop-cavallo", "Cavallo (сигареты)", "Cavallo", CIG, C3, sh(1, "справа"), "shelf-cab3-top", aliases="кавалло; кавало; cavallo")
shop("shop-sobranie", "Sobranie (сигареты)", "Sobranie", CIG, C3, sh(3, "справа"), "shelf-cab3-top", aliases="собрание; sobranie")
shop("shop-winston", "Winston (сигареты)", "Winston", CIG, C3, sh(4, "слева") + " и " + sh(5), "shelf-cab3-top", aliases="винстон; уинстон; winston; xstyle; xs")
shop("shop-marlboro", "Marlboro (сигареты)", "Marlboro", CIG, C3, sh(4, "справа"), "shelf-cab3-top", aliases="мальборо; марлборо; marlboro")
shop("shop-heets", "HEETS (стики)", "HEETS", STK, C3, sh(6) + " и " + sh(7, "слева"), "shelf-cab3-lower", aliases="хитс; хиитс; heets; стики; айкос")
shop("shop-fiit", "Fiit (стики)", "Fiit", STK, C3, sh(7, "справа"), "shelf-cab3-lower", aliases="фиит; фит; fiit; стики")
shop("shop-lm", "L&M (сигареты)", "L&M", CIG, C3, sh(8, "слева"), "shelf-cab3-lower", aliases="лм; эл энд эм; элэм; l&m; lm")
shop("shop-ld", "LD (сигареты)", "LD", CIG, C3, sh(8, "справа"), "shelf-cab3-lower", aliases="лд; элди; ld")
shop("shop-richmond", "Richmond (сигареты)", "Richmond", CIG, C3, sh(9, "слева"), "shelf-cab3-lower", aliases="ричмонд; richmond")
shop("shop-parliament", "Parliament (сигареты)", "Parliament", CIG, C3, sh(9, "справа"), "shelf-cab3-lower", aliases="парламент; parliament")
# --- Витрина-прилавок и стеклянный шкаф ---
shop("shop-captain-black", "Captain Black — сигариллы (Cherise, Double Apple, Dark, Dark Crema)", "Captain Black", CGL, VIT, "верхняя деревянная полка", "shelf-vitrina-top-cigarillos", aliases="капитан блэк; капитан блек; captain black; сигариллы")
shop("shop-cigaronne", "Cigaronne (Menthol, Super Slims)", "Cigaronne", CGL, VIT, "верхняя деревянная полка", "shelf-vitrina-top-cigaronne", aliases="сигарон; сигаронне; cigaronne")
shop("shop-bogatyri", "Богатыри — папиросы", "Богатыри", CIG, GLS, "полка под жвачкой Orbit", "shelf-glass-papirosy", price=450, aliases="богатыри; папиросы", summary="Цена 450 ₽ — по ценнику на одной из пачек")
shop("shop-papirosy-putina", "Папиросы Путина", "Папиросы Путина", CIG, GLS, "справа, рядом с «Богатырями»", "shelf-glass-papirosy", aliases="папиросы путина; путина")
# --- Шкаф с одноразками ---
shop("shop-puffmi-dura-halo", "Puffmi Dura Halo 20K (набор и сменный под)", "Puffmi", DSP, DIS, sh(1), "shelf-disposables-puffmi", price=1450, aliases="пуфми; пафми; puffmi; дура хало", summary="Набор (KIT) — 1450 ₽, сменный под 20K — 690 ₽ (по ценникам)")
shop("shop-puffmi-9000", "Puffmi 9000", "Puffmi", DSP, DIS, sh(2, "слева"), "shelf-disposables-puffmi", price=1290, aliases="пуфми 9000; puffmi 9000")
shop("shop-puffmi-viva", "Puffmi Viva 17K", "Puffmi", DSP, DIS, sh(2, "по центру"), "shelf-disposables-puffmi", price=990, aliases="пуфми вива; puffmi viva")
shop("shop-puffmi-lora", "Puffmi Lora", "Puffmi", DSP, DIS, sh(2, "справа"), "shelf-disposables-puffmi", price=1450, aliases="пуфми лора; puffmi lora")
shop("shop-lost-mary-bm16000", "Lost Mary BM16000 / MO20000", "Lost Mary", DSP, DIS, sh(3), "shelf-disposables-puffmi", aliases="лост мэри; лост мери; lost mary; bm16000")
shop("shop-lost-mary-puffball", "Lost Mary PuffBall", "Lost Mary", DSP, DIS, sh(4, "слева"), "shelf-disposables-lostmary-hqd", price=1390, aliases="лост мэри пафбол; puffball")
shop("shop-lost-mary-xlink", "Lost Mary X-Link", "Lost Mary", DSP, DIS, sh(4, "по центру"), "shelf-disposables-lostmary-hqd", price=1290, aliases="лост мэри икс линк; x-link")
shop("shop-lost-mary-xclassic", "Lost Mary X-Classic / X-Sweet Pod", "Lost Mary", DSP, DIS, sh(4, "справа"), "shelf-disposables-lostmary-hqd", aliases="лост мэри икс классик; x-classic; x-sweet")
shop("shop-hqd-glaze", "HQD Glaze Plus 16000", "HQD", DSP, DIS, sh(5, "нижняя, слева"), "shelf-disposables-lostmary-hqd", price=1490, aliases="хкд; хкюди; hqd; глейз")
shop("shop-ultima", "Ultima Pro 10000", "Ultima", DSP, DIS, sh(5, "нижняя, справа"), "shelf-disposables-lostmary-hqd", aliases="ультима; ultima")
# --- Стеллаж 4 ---
shop("shop-inflave-liquid", "Inflave — жидкость", "Inflave", LIQ, S4, sh(2, "слева"), "shelf-stand4-pod-liquids", price=650, aliases="инфлейв; инфлэйв; inflave; жижа")
shop("shop-fumo-girls", "Fumo Girls — жидкость", "Fumo", LIQ, S4, sh(2, "по центру"), "shelf-stand4-pod-liquids", price=650, aliases="фумо; fumo; гёрлс")
shop("shop-fumo-premium", "Fumo Premium / Aqua — жидкость", "Fumo", LIQ, S4, sh(2, "справа"), "shelf-stand4-pod-liquids", price=690, aliases="фумо премиум; фумо аква; fumo aqua")
shop("shop-zlaya-monashka", "Злая Монашка — жидкость", "Злая Монашка", LIQ, S4, sh(3), "shelf-stand4-liquids", price=450, aliases="злая монашка; монашка")
shop("shop-dobraya-monashka", "Добрая Монашка — жидкость", "Добрая Монашка", LIQ, S4, sh(4, "слева"), "shelf-stand4-liquids", price=450, aliases="добрая монашка; монашка")
shop("shop-catswill", "Catswill — жидкость", "Catswill", LIQ, S4, sh(4), "shelf-stand4-liquids", price=450, aliases="кэтсвилл; катсвил; catswill")
shop("shop-ice-fox", "Ice Fox Extra Hard — жидкость", "Ice Fox", LIQ, S4, sh(4, "справа"), "shelf-stand4-liquids", price=450, aliases="айс фокс; ice fox")
shop("shop-ylaga", "Ylaga — жидкость", "Ylaga", LIQ, S4, sh(4, "крайняя справа"), "shelf-stand4-liquids", price=690, aliases="ялага; ylaga")
shop("shop-zlaya-milfa", "Злая Милфа — жидкость", "Злая Милфа", LIQ, S4, sh(5, "слева"), "shelf-stand4-liquids-loop", price=390, aliases="злая милфа; милфа")
shop("shop-monstervapor", "Monstervapor — жидкость", "Monstervapor", LIQ, S4, sh(5), "shelf-stand4-liquids-loop", aliases="монстервейпор; monstervapor")
shop("shop-narcoz", "Narcoz — жидкость", "Narcoz", LIQ, S4, sh(5), "shelf-stand4-liquids-loop", price=370, aliases="наркоз; narcoz")
shop("shop-skala", "Skala Cooler — жидкость", "Skala", LIQ, S4, sh(5, "по центру"), "shelf-stand4-liquids-loop", price=390, aliases="скала; skala")
shop("shop-duall", "Duall Salt — жидкость", "Duall", LIQ, S4, sh(5, "справа"), "shelf-stand4-liquids-loop", price=340, aliases="дуал; дуалл; duall")
shop("shop-loop", "Loop Energy — никотиновые паучи", "Loop", PCH, S4, "нижняя полка", "shelf-stand4-liquids-loop", price=399, aliases="луп; loop; снюс; паучи")
# --- Стеллаж 5 ---
shop("shop-hqd-cuvie", "HQD Cuvie Plus", "HQD", DSP, S5, sh(1, "слева и справа"), "shelf-stand5-hqd-pafos", price=1100, aliases="хкд кьюви; hqd cuvie; куви")
shop("shop-glo-ultra", "glo Ultra — система нагревания", "glo", STK, S5, sh(1, "по центру"), "shelf-stand5-hqd-pafos", price=1990, aliases="гло ультра; glo ultra; нагреватель")
shop("shop-pafos", "Pafos 20000", "Pafos", DSP, S5, sh(2), "shelf-stand5-hqd-pafos", price=1990, aliases="пафос; pafos")
shop("shop-plonq-12000", "Plonq 12000 / 15000", "Plonq", DSP, S5, sh(3, "слева"), "shelf-stand5-plonq-roqy", price=2290, aliases="плонк; плонq; plonq")
shop("shop-roqy-10000", "Roqy 10000", "Plonq", DSP, S5, sh(3, "по центру"), "shelf-stand5-plonq-roqy", price=990, aliases="роки; рокки; roqy")
shop("shop-roqy-20000", "Roqy 20000", "Plonq", DSP, S5, sh(3, "справа"), "shelf-stand5-plonq-roqy", price=1490, aliases="роки 20000; roqy 20000")
shop("shop-plonq-6000", "Plonq 6000", "Plonq", DSP, S5, sh(4, "слева"), "shelf-stand5-plonq-roqy", price=1750, aliases="плонк 6000; plonq 6000")
shop("shop-plonq-8000", "Plonq 8000 / 10000", "Plonq", DSP, S5, sh(4, "по центру и справа"), "shelf-stand5-plonq-roqy", price=1990, aliases="плонк 8000; плонк 10000; plonq 8000")
shop("shop-plonq-4000", "Plonq 4000", "Plonq", DSP, S5, sh(5, "слева"), "shelf-stand5-plonq-musthave", price=1490, aliases="плонк 4000; plonq 4000")
shop("shop-plonq-1500", "Plonq 1500", "Plonq", DSP, S5, sh(5, "по центру"), "shelf-stand5-plonq-musthave", price=990, aliases="плонк 1500; plonq 1500")
shop("shop-plonq-600", "Plonq 600", "Plonq", DSP, S5, sh(5, "справа"), "shelf-stand5-plonq-musthave", price=750, aliases="плонк 600; plonq 600")
shop("shop-musthave", "Musthave — табак для кальяна", "Musthave", HKH, S5, "нижняя полка", "shelf-stand5-plonq-musthave", price=275, aliases="мастхэв; мастхев; musthave; кальян")
# --- Стеллаж 6 ---
shop("shop-waka-5000", "Waka 5000", "Waka", DSP, S6, sh(1, "слева"), "shelf-stand6-escobar-waka", price=1100, aliases="вака; waka")
shop("shop-escobar", "Escobar 15000 / 20000", "Escobar", DSP, S6, sh(1, "по центру и справа"), "shelf-stand6-escobar-waka", price=1990, aliases="эскобар; escobar")
shop("shop-waka-38000", "Waka 38000 Extra", "Waka", DSP, S6, sh(2), "shelf-stand6-escobar-waka", price=1990, aliases="вака 38000; waka 38000")
shop("shop-waka-30000", "Waka 30000", "Waka", DSP, S6, sh(3, "слева и по центру"), "shelf-stand6-waka-elfbar", price=1900, aliases="вака 30000; waka 30000; юпитер")
shop("shop-waka-25000", "Waka 25000 Creator", "Waka", DSP, S6, sh(3, "справа"), "shelf-stand6-waka-elfbar", aliases="вака 25000; waka creator")
shop("shop-elfbar-gh33000", "Elf Bar GH33000 Pro", "Elf Bar", DSP, S6, sh(4, "слева"), "shelf-stand6-waka-elfbar", price=1490, aliases="эльф бар; элф бар; эльфбар; elfbar; elf bar")
shop("shop-vozol-rave", "Vozol Rave 56000", "Vozol", DSP, S6, sh(4, "справа"), "shelf-stand6-waka-elfbar", price=1290, aliases="возол; vozol; рейв")
shop("shop-elfbar-duke", "Elf Bar Duke", "Elf Bar", DSP, S6, sh(5, "слева"), "shelf-stand6-elfbar-brusko", price=1350, aliases="эльф бар дюк; elfbar duke")
shop("shop-elfbar-lush-king", "Elf Bar Lush King Pro", "Elf Bar", DSP, S6, sh(5, "по центру"), "shelf-stand6-elfbar-brusko", price=1290, aliases="эльф бар лаш кинг; lush king")
shop("shop-elfbar-gh23000", "Elf Bar GH23000", "Elf Bar", DSP, S6, sh(5, "справа") + "; ещё — Стеллаж 7, 5-я полка", "shelf-stand6-gh23000-blackburn", price=1470, aliases="эльф бар 23000; elfbar gh23000")
shop("shop-brusko-hookah", "BRUSKO — бестабачная смесь для кальяна", "Brusko", HKH, S6, "нижняя полка", "shelf-stand6-elfbar-brusko", aliases="бруско смесь; brusko кальян; кальян")
# --- Стеллаж 7 ---
shop("shop-ignite", "Ignite V350 / V250", "Ignite", DSP, S7, sh(1), "shelf-stand6-ignite-waka", price=1690, aliases="игнайт; ignite", summary="V350 — 1690 ₽, V250 — 1790 ₽ (по ценникам)")
shop("shop-waka-20000", "Waka 20000", "Waka", DSP, S7, sh(2), "shelf-stand6-ignite-waka", price=1690, aliases="вака 20000; waka 20000")
shop("shop-waka-10000", "Waka 10000", "Waka", DSP, S7, sh(3), "shelf-stand6-waka10000-icking", price=1690, aliases="вака 10000; waka 10000")
shop("shop-elfbar-ice-king", "Elf Bar Ice King", "Elf Bar", DSP, S7, sh(4, "слева"), "shelf-stand6-waka10000-icking", price=1290, aliases="эльф бар айс кинг; ice king")
shop("shop-inflave-flex", "Inflave Flex 12000", "Inflave", DSP, S7, sh(4, "по центру"), "shelf-stand6-waka10000-icking", price=1190, aliases="инфлейв флекс; inflave flex")
shop("shop-inflave-zero", "Inflave Zero 2200 (без никотина)", "Inflave", DSP, S7, sh(4, "справа"), "shelf-stand6-waka10000-icking", aliases="инфлейв зеро; inflave zero")
shop("shop-blackburn", "Blackburn — табак для кальяна", "Blackburn", HKH, S7, "нижняя полка", "shelf-stand6-gh23000-blackburn", aliases="блэкберн; блекберн; blackburn; кальян")

# --- POD-расходники и устройства, которые стоят на полках ---
place("aspire-minican-cartridge-04", VIT, "под стеклом, слева (верхняя коробка)", "shelf-vitrina-left", 320)
place("aspire-minican-cartridge-10", VIT, "под стеклом, слева", "shelf-vitrina-left", 320)
place("smoant-k-4-coil", VIT, "под стеклом, слева (K-Coil)", "shelf-vitrina-left", 250, pack=3)
place("smoant-k-1-coil", VIT, "под стеклом, слева", "shelf-vitrina-left", 220)
place("geekvape-b-coil-06", VIT, "под стеклом, по центру", "shelf-vitrina-left")
place("geekvape-b-coil-03-boost", VIT, "под стеклом, по центру", "shelf-vitrina-left")
place("geekvape-b-coil-04", VIT, "под стеклом, по центру", "shelf-vitrina-middle", 275)
place("geekvape-b-coil-02-boost", VIT, "под стеклом, по центру", "shelf-vitrina-middle")
place("voopoo-vmate-cartridge-v4-04", VIT, "под стеклом, по центру (жёлтые коробки)", "shelf-vitrina-middle", 290, pack=3)
place("voopoo-vmate-cartridge-v4-07", VIT, "под стеклом, по центру (жёлтые коробки)", "shelf-vitrina-middle", 290, pack=3)
place("vaporesso-xros-corex3-04-3ml", VIT, "под стеклом, справа (зелёные коробки)", "shelf-vitrina-right")
place("vaporesso-xros-corex3-06-2ml", VIT, "под стеклом, справа (зелёные коробки)", "shelf-vitrina-right")
place("vaporesso-xros-corex3-08-2ml", VIT, "под стеклом, справа (зелёные коробки)", "shelf-vitrina-middle")
place("vaporesso-xros-corex3-08-3ml", VIT, "под стеклом, справа (зелёные коробки)", "shelf-vitrina-right")
place("brusko-minican-2", S4, sh(1, "слева"), "shelf-stand4-pod-liquids", 1190)
place("vaporesso-xros-6-mini", S4, sh(1, "по центру"), "shelf-stand4-pod-liquids", 2490)
place("vaporesso-xros-6", S4, sh(1, "по центру"), "shelf-stand4-pod-liquids", 2890)
place("geekvape-aegis-hero-5", S4, sh(1, "справа"), "shelf-stand4-pod-liquids", 3890)

# ------------------------------------------------------------------------------------
out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "data", "catalog.json")
os.makedirs(os.path.dirname(out), exist_ok=True)
ids = [p["id"] for p in P]
assert len(ids) == len(set(ids)), "дубликаты id"
idset = set(ids)
for l in L:
    assert l["deviceId"] in idset and l["consumableId"] in idset, l
pkg = dict(formatVersion=1, app="Tobacco Assistant", exportedAt=VERIFIED + "T00:00:00Z",
           note=f"Исходная база Tobacco Assistant. Данные проверены {VERIFIED} по официальным сайтам производителей (источники — в каждом товаре).",
           products=P, compatibility=L)
with open(out, "w", encoding="utf-8") as f:
    json.dump(pkg, f, ensure_ascii=False, indent=1)
from collections import Counter
print(f"products={len(P)} links={len(L)} brands={len(set(p['brand'] for p in P))}", dict(Counter(p['category'] for p in P)))
print("в наличии:", sum(1 for p in P if p["inStock"]), "с местом:", sum(1 for p in P if p["zone"]))
print("без фото (POD):", sum(1 for p in P if not p["imageFile"] and p["category"] in (D, C, K)))
