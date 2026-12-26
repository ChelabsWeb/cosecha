#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Cosecha · simulación de la economía de abajo (nivel 2): macetas, geodas, vagoneta y galería de hongos.

Línea cueva, vuelta 2. Hermano de economia.py (que simula la chacra y no se toca): arranca donde aquel termina, con
la chacra entera comprada y la trampilla recién abierta, y juega hasta tener todo lo de abajo.

    python cueva.py                     # jugador bueno con los números de ahora: hitos, huecos y reparto
    python cueva.py --todo              # cada compra, con el ingreso y la ronda que hace el jugador
    python cueva.py --perfil lento
    python cueva.py --cfg antes         # los números de la v0.4, para comparar
    python cueva.py --resumen           # antes y ahora, bueno y lento, en una tabla
    python cueva.py --cfg '{"desvelo": 0}'   # los de ahora con algo cambiado (JSON)

Cómo funciona
- El jugador hace una RONDA que repite: un rato en la chacra (o nada), una pasada por las macetas, una por los
  hongos, con los viajes de montacargas entre medio. Cada lugar le da lo que haya madurado desde la visita
  anterior, nunca más de una cosecha entera: cosecha × min(1, período / rebrote).
- De todas las rondas posibles hace la que más plata por segundo le deja. Arriba, mientras tanto, los empleados
  siguen cosechando solos (el ingreso pasivo).
- Compra lo que antes se paga solo (espera + costo / aumento de ingreso). Para lo que solo sirve acompañado (abrir
  la galería de hongos, el primer cantero de una especie) mira una cadena de hasta cuatro compras seguidas.
- Los tiempos del jugador (viajes, vuelta en vagoneta, cantero por cantero) son SUPUESTOS medidos a ojo en el
  juego: están en TIEMPOS. Si el juego cambia, cambiarlos acá.
Los números de AHORA son los de Macetas.cs, Humedad.cs, Geodas.cs, Hongos.cs y Rancho.cs: si se toca uno, el otro.
"""
import argparse, copy, json, math, sys
from functools import lru_cache

# ---------------------------------------------------------------- la chacra terminada (medido con economia.py)
CHACRA = {
    "bueno": dict(activo=34362.0, pasivo=3266.0),   # $/s cosechando él, y lo que dejan los empleados solos
    "lento": dict(activo=28510.0, pasivo=3266.0),
}
W = 4.83            # lo que multiplica cada cogollo con todo lo de arriba: fardo ×3 y tostadero 1,1^5
RINDE = 4           # cogollos por planta con el rinde al máximo
ESPECIAL = 0.82     # cogollos de más por planta, en promedio, por dorados y multicolores (abono al máximo)
FERT = 0.85 ** 6    # el fertilizante de arriba, que en la v0.4 también apuraba las macetas
GRUPOS, POR_GRUPO, ESPECIES, CANTEROS, POR_CANTERO = 6, 16, 6, 4, 12

# ---------------------------------------------------------------- los tiempos del jugador (supuestos)
TIEMPOS = dict(
    mont_am=8.5, mont_mh=6.5, mont_ah=11.0,   # montacargas: campo-macetas, macetas-hongos, campo-hongos (con subirse)
    salon=4.0,              # caminar de la parada al salón, o volver
    vuelta=11.0, subir=4.0, # una vuelta de vagoneta aspirando, y subirse y bajarse
    grupo=5.0,              # cosechar un grupo a pie
    descarga=3.0,           # volcar el tanque en la jaula y mandarla
    jaula=13.0,             # lo que tarda la jaula en ir, vender y volver, si hay que esperarla
    h_entrada=4.0, cantero=[2.2, 1.7, 1.3, 1.0], h_especie=1.5,   # hongos: llegar, pasar un cantero (según el abanico), cambiar de zona
    canasta=9.0,            # ir a vaciar la canasta a la jaula y volver
    geoda=5.0,              # caminar hasta una geoda y partirla
    cama=12.5,              # ir al rancho, dormir y volver
    arranque=5.0,           # lo que se pierde al llegar a la chacra antes de cosechar a ritmo
)
PERFILES = {
    "bueno": dict(eff=1.0, acierto=1.0, duerme=True, demora=0.0, geodas=True),
    "lento": dict(eff=0.6, acierto=0.85, duerme=False, demora=10.0, geodas=True),
}

# ---------------------------------------------------------------- los números
ANTES = dict(
    nombre="antes (v0.4)",
    valor=[180, 300, 500, 850, 1400, 2400], rebrote=[40, 44, 48, 52, 56, 60], abono_abajo=True,
    semilla=[0, 400e3, 1.5e6, 5e6, 15e6, 45e6],
    luz=[[60e3, 400e3, 2e6], [120e3, 700e3, 3e6], [240e3, 1.1e6, 4.5e6], [480e3, 1.8e6, 7e6], [900e3, 3e6, 11e6], [1.6e6, 5e6, 18e6]],
    vel=[0, 1, 2, 3.5], extra=[0, 0, 1, 2],
    capacidad=[80, 240, 600, 1600], carga=[150e3, 600e3, 2e6], nivel=12e6,
    sube=[0, .004, .006, .009], seca=[.005, .012, .03], umbral=0.6, moho_max=0.6, moho_mult=0.5,
    vent=[[90e3, 600e3], [160e3, 950e3], [300e3, 1.5e6], [520e3, 2.4e6], [900e3, 3.8e6], [1.5e6, 6e6]],
    geo_min=20, geo_max=60, geo_cada=8, geo_dorada=6, geo_vuelve=150, geo_por_luz=0.0, geo_n=17,
    h_valor=[4000, 7000, 11000, 18000, 30000, 55000], h_crece=[20, 24, 28, 34, 40, 50],
    cantero=[[0, 300e3, 600e3, 1.2e6], [1.2e6, 1.5e6, 2e6, 2.5e6], [3e6, 3.5e6, 4e6, 5e6], [6e6, 7e6, 8e6, 9e6],
             [12e6, 13e6, 15e6, 17e6], [25e6, 28e6, 32e6, 36e6]],
    riego_vel=[1, 1.4, 1.9, 2.5], riego=[1.5e6, 8e6, 30e6],
    canasta_cap=[60, 150, 400, 1000], canasta=[400e3, 2.5e6, 10e6], abanico=[600e3, 4e6, 15e6],
    gigante=(0.03, 4), dorado=(0.006, 20),
    noche=300, desvelo=0, pedido_extra=1.5, pedido_cosechas=2,
)
# Los de ahora (vuelta 2). El porqué de cada uno, en ECONOMIA_CUEVA.md.
AHORA = dict(
    nombre="ahora (vuelta 2)",
    valor=[3000, 3900, 5000, 6200, 7600, 9200], rebrote=[90, 92, 94, 96, 98, 100], abono_abajo=False,
    semilla=[0, 8e6, 16e6, 28e6, 44e6, 64e6],
    luz=[[400e3, 6e6, 24e6], [1.2e6, 8e6, 28e6], [2e6, 10e6, 32e6], [3e6, 12e6, 36e6], [4e6, 14e6, 40e6], [5e6, 16e6, 44e6]],
    vel=[0, 1, 1.1, 1.2], extra=[0, 0, 2, 4],
    capacidad=[80, 240, 600, 1600], carga=[600e3, 4e6, 12e6], nivel=20e6,
    sube=[0, .004, .006, .009], seca=[.005, .012, .03], umbral=0.6, moho_max=0.6, moho_mult=0.5,
    vent=[[1.5e6, 6e6], [2e6, 7e6], [2.5e6, 8e6], [3e6, 9e6], [3.5e6, 10e6], [4e6, 11e6]],
    geo_min=6, geo_max=16, geo_cada=8, geo_dorada=6, geo_vuelve=150, geo_por_luz=0.5, geo_n=17,
    h_valor=[60000, 78000, 100000, 130000, 170000, 220000], h_crece=[84, 88, 92, 96, 100, 104],
    cantero=[[0, 3e6, 3.5e6, 4e6], [8e6, 8.5e6, 9e6, 10e6], [13e6, 13.5e6, 14e6, 16e6], [20e6, 21e6, 22e6, 24e6],
             [28e6, 29e6, 31e6, 34e6], [38e6, 40e6, 42e6, 46e6]],
    riego_vel=[1, 1.1, 1.2, 1.3], riego=[12e6, 24e6, 45e6],
    canasta_cap=[60, 150, 400, 1000], canasta=[2e6, 8e6, 18e6], abanico=[5e6, 12e6, 24e6],
    gigante=(0.03, 4), dorado=(0.006, 20),
    noche=300, desvelo=300, pedido_extra=1.5, pedido_cosechas=2,
)
CONFIGS = {"antes": ANTES, "ahora": AHORA}


def plata(v):
    return "$" + f"{v:,.0f}".replace(",", ".")


def reloj(t):
    return f"{int(t // 60):2d}:{int(t % 60):02d}"


# ---------------------------------------------------------------- el estado
class Estado:
    __slots__ = ("luz", "sem", "carga", "vent", "nivel", "cant", "riego", "canasta", "abanico")

    def __init__(self):
        self.luz = [0] * GRUPOS; self.vent = [0] * GRUPOS; self.cant = [0] * ESPECIES
        self.sem = 0; self.carga = 0; self.nivel = 0; self.riego = 0; self.canasta = 0; self.abanico = 0

    def clave(self):
        return (tuple(self.luz), self.sem, self.carga, tuple(self.vent), self.nivel, tuple(self.cant), self.riego, self.canasta, self.abanico)

    def copia(self):
        e = Estado()
        e.luz, e.vent, e.cant = self.luz[:], self.vent[:], self.cant[:]
        e.sem, e.carga, e.nivel, e.riego, e.canasta, e.abanico = self.sem, self.carga, self.nivel, self.riego, self.canasta, self.abanico
        return e

    def canteros(self, e):
        return 0 if not self.nivel else min(CANTEROS, self.cant[e] + (1 if e == 0 else 0))


def compras(cfg, e):
    """Lo que se puede comprar ahora: (clave, nombre, costo)."""
    c = []
    for g in range(GRUPOS):
        if e.luz[g] < 3 and (g == 0 or e.luz[g - 1] > 0):
            c.append((("luz", g), f"lámpara {e.luz[g] + 1} del grupo {g + 1}", cfg["luz"][g][e.luz[g]]))
        if e.luz[g] > 0 and e.vent[g] < 2:
            c.append((("vent", g), f"ventilación {e.vent[g] + 1} del grupo {g + 1}", cfg["vent"][g][e.vent[g]]))
    if e.sem < 5:
        c.append((("sem",), f"semillas de la raza {e.sem + 2}", cfg["semilla"][e.sem + 1]))
    if e.carga < 3:
        c.append((("carga",), f"jaula de {cfg['capacidad'][e.carga + 1]}", cfg["carga"][e.carga]))
    if not e.nivel:
        c.append((("nivel",), "la galería de hongos", cfg["nivel"]))
    else:
        for h in range(ESPECIES):
            n = e.canteros(h)
            if n < CANTEROS and (h == 0 or e.canteros(h - 1) > 0):
                c.append((("cant", h), f"cantero {n + 1} de la especie {h + 1}", cfg["cantero"][h][n]))
        if e.riego < 3: c.append((("riego",), f"riego {e.riego + 1}", cfg["riego"][e.riego]))
        if e.canasta < 3: c.append((("canasta",), f"canasta de {cfg['canasta_cap'][e.canasta + 1]}", cfg["canasta"][e.canasta]))
        if e.abanico < 3: c.append((("abanico",), f"abanico {e.abanico + 1}", cfg["abanico"][e.abanico]))
    return c


def aplicar(e, clave):
    e = e.copia()
    k = clave[0]
    if k == "luz": e.luz[clave[1]] += 1
    elif k == "vent": e.vent[clave[1]] += 1
    elif k == "cant": e.cant[clave[1]] += 1
    elif k == "sem": e.sem += 1
    elif k == "carga": e.carga += 1
    elif k == "nivel": e.nivel = 1
    elif k == "riego": e.riego += 1
    elif k == "canasta": e.canasta += 1
    elif k == "abanico": e.abanico += 1
    return e


# ---------------------------------------------------------------- lo que da cada lugar
def macetas(cfg, e):
    """Por grupo prendido: (cogollos de una cosecha entera, contando especiales; rebrote; $ por cogollo)."""
    v = cfg["valor"][e.sem] * W
    out = []
    for g in range(GRUPOS):
        l = e.luz[g]
        if l == 0: continue
        reb = cfg["rebrote"][e.sem] * (FERT if cfg["abono_abajo"] else 1.0) / cfg["vel"][l]
        # la humedad del grupo se queda en sube / seca (Humedad.Equilibrio); por encima del umbral, parte sale con moho
        eq = min(1.0, cfg["sube"][l] / cfg["seca"][e.vent[g]])
        prob = cfg["moho_max"] * max(0.0, (eq - cfg["umbral"]) / (1 - cfg["umbral"]))
        out.append((POR_GRUPO * (RINDE + cfg["extra"][l] + ESPECIAL), reb, v * (1 - prob * (1 - cfg["moho_mult"]))))
    return out


def hongos(cfg, e):
    """Por especie plantada: (hongos de una cosecha entera, lo que tardan, $ por hongo contando gigantes y dorados)."""
    raro = 1 + cfg["gigante"][0] * (cfg["gigante"][1] - 1) + cfg["dorado"][0] * (cfg["dorado"][1] - 1)
    out = []
    for h in range(ESPECIES):
        n = e.canteros(h)
        if n: out.append((n * POR_CANTERO, cfg["h_crece"][h] / cfg["riego_vel"][e.riego], cfg["h_valor"][h] * raro, n))
    return out


def premio_geoda(cfg, e):
    """Lo que paga una geoda en promedio."""
    cog = (cfg["geo_min"] + cfg["geo_max"]) / 2 * (1 + cfg["geo_por_luz"] * sum(e.luz))
    return cog * cfg["valor"][e.sem] * W * (1 + (cfg["geo_dorada"] - 1) / cfg["geo_cada"])


def premio_pedido(cfg, e):
    """El premio de un pedido del pizarrón (aparte de lo que la jaula paga por esos cogollos)."""
    if max(e.luz) == 0: return 0.0
    n = cfg["pedido_cosechas"] * POR_GRUPO * (RINDE + cfg["extra"][max(e.luz)])
    medio = sum(cfg["valor"][:e.sem + 1]) / (e.sem + 1)        # pide una raza cualquiera de las abiertas
    return cfg["pedido_extra"] * n * medio * W


# ---------------------------------------------------------------- la ronda
_cache = {}


def ronda(cfg_id, cfg, e, pf_nombre, sin=""):
    """La mejor ronda del jugador en este estado. sin: lugares que no puede usar ("M", "H", "C", "G" geodas)."""
    k = (cfg_id, e.clave(), pf_nombre, sin)
    if k in _cache: return _cache[k]
    pf, ch, T0 = PERFILES[pf_nombre], CHACRA[pf_nombre], TIEMPOS
    eff, ac = pf["eff"], pf["acierto"]
    gm, hs = macetas(cfg, e), hongos(cfg, e)
    hayM, hayH = bool(gm) and "M" not in sin, bool(hs) and "H" not in sin
    cap = cfg["capacidad"][e.carga]; can = cfg["canasta_cap"][e.canasta]
    pg = premio_geoda(cfg, e); tg = T0["geoda"] / eff
    mejor = dict(ingreso=ch["activo"] + ch["pasivo"] if "C" not in sin else ch["pasivo"], T=0, que="chacra" if "C" not in sin else "nada",
                 partes=dict(chacra=ch["activo"] if "C" not in sin else 0.0, pasivo=ch["pasivo"], macetas=0.0, hongos=0.0, geodas=0.0, pizarron=0.0))
    esperas = (0, 10, 20, 30, 45, 60, 90, 120)
    for usaC in ((0, 1) if "C" not in sin else (0,)):
        for usaM in ((0, 1) if hayM else (0,)):
            for usaH in ((0, 1) if hayH else (0,)):
                if not (usaM or usaH): continue
                for d in ((20, 40, 60, 90, 120, 180, 240) if usaC else (0,)):
                    for w in (esperas if not usaC else (0,)):
                        for geo in ((0, 1) if usaM and pf["geodas"] and "G" not in sin else (0,)):
                            for dm in ((0, 1) if usaM and pf["duerme"] else (0,)):
                                # --- el tiempo fijo
                                viaje = 0.0
                                if usaC and usaM and usaH: viaje = T0["mont_am"] + T0["mont_mh"] + T0["mont_ah"] + 2 * T0["salon"]
                                elif usaC and usaM: viaje = 2 * T0["mont_am"] + 2 * T0["salon"]
                                elif usaC and usaH: viaje = 2 * T0["mont_ah"]
                                elif usaM and usaH: viaje = 2 * T0["mont_mh"] + 2 * T0["salon"]
                                elif usaM: viaje = 1.2 * T0["salon"]
                                tM = (min(T0["vuelta"] + T0["subir"], T0["grupo"] * len(gm)) / eff + T0["descarga"]) if usaM else 0.0
                                tH = 0.0
                                if usaH:
                                    tH = T0["h_entrada"] + sum(n for (_, _, _, n) in hs) * T0["cantero"][e.abanico] / eff + len(hs) * T0["h_especie"]
                                fijo = d + w + viaje + tM + tH
                                T = fijo
                                for _ in range(3):                      # el período depende de las esperas, que dependen de lo cosechado
                                    cogM = sum(c * min(1, T / r) for (c, r, _) in gm) * ac if usaM else 0.0
                                    nH = sum(c * min(1, T / r) for (c, r, _, _) in hs) * ac if usaH else 0.0
                                    extra = 0.0
                                    if usaM: extra += T0["jaula"] * max(0, math.ceil(cogM / cap - 1e-9) - 1)
                                    if usaH: extra += T0["canasta"] * max(0, math.ceil(nH / can - 1e-9) - 1)
                                    ngeo = min(T / cfg["geo_vuelve"], 3.0) if geo else 0.0
                                    extra += ngeo * tg
                                    # dormir: una cosecha entera de más de las macetas y el pedido del pizarrón
                                    sig = 0.0
                                    if dm: sig = 1.0 if cfg["desvelo"] <= 0 else min(1.0, T / cfg["desvelo"])
                                    extra += sig * (T0["cama"] + tM)
                                    T = fijo + extra
                                pM = sum(c * min(1, T / r) * v for (c, r, v) in gm) * ac if usaM else 0.0
                                pH = sum(c * min(1, T / r) * v for (c, r, v, _) in hs) * ac if usaH else 0.0
                                pS = sig * sum(c * v for (c, r, v) in gm) * ac if dm else 0.0
                                # la jaula también frena la cosecha de más del sueño: otra tanda de esperas
                                if dm and sig > 0:
                                    T += sig * T0["jaula"] * max(0, math.ceil(sum(c for (c, _, _) in gm) * ac / cap - 1e-9) - 1)
                                pP = sig * premio_pedido(cfg, e) if dm else 0.0
                                pG = ngeo * pg
                                pC = ch["activo"] * max(0.0, d - T0["arranque"]) if usaC else 0.0
                                ing = (pC + pM + pH + pS + pP + pG) / T + ch["pasivo"]
                                if ing > mejor["ingreso"]:
                                    que = "+".join(x for x, u in (("chacra %ds" % d, usaC), ("macetas", usaM), ("hongos", usaH), ("geodas", geo), ("cama", dm), ("espera %ds" % w, w)) if u)
                                    mejor = dict(ingreso=ing, T=T, que=que,
                                                 partes=dict(chacra=pC / T, pasivo=ch["pasivo"], macetas=(pM + pS) / T, hongos=pH / T, geodas=pG / T, pizarron=pP / T))
    _cache[k] = mejor
    return mejor


# ---------------------------------------------------------------- jugar
def jugar(cfg_id, cfg, perfil, todo=False, tope=6 * 3600):
    pf = PERFILES[perfil]
    e = Estado(); t = 0.0; money = 0.0
    hist = []; huecos = []; hitos = {}
    r = ronda(cfg_id, cfg, e, perfil)
    # las geodas que ya estaban en la pared al bajar por primera vez
    pg = premio_geoda(cfg, e); tg = TIEMPOS["geoda"] / pf["eff"]
    if pf["geodas"] and pg / tg > r["ingreso"]:
        dt = cfg["geo_n"] * tg + 2 * TIEMPOS["mont_am"]
        money += cfg["geo_n"] * pg + CHACRA[perfil]["pasivo"] * dt   # mientras tanto arriba solo cosechan los empleados
        t += dt
        hitos["geodas de bienvenida"] = (t, cfg["geo_n"] * pg)
    ultimo = t
    while t < tope:
        cands = compras(cfg, e)
        if not cands: break
        base = ronda(cfg_id, cfg, e, perfil)
        mejor = None
        for (clave, nombre, costo) in cands:
            e2 = aplicar(e, clave)
            delta = ronda(cfg_id, cfg, e2, perfil)["ingreso"] - base["ingreso"]
            repago = costo / delta if delta > 1 else float("inf")
            # lo que solo rinde acompañado: una cadena de hasta cuatro compras más, las que mejor repagan
            if clave[0] in ("nivel", "cant", "sem", "luz") and repago > 240:
                ec, ct = e2, costo
                for _ in range(4):
                    b2 = None
                    for (k2, _n2, c2) in compras(cfg, ec):
                        d2 = ronda(cfg_id, cfg, aplicar(ec, k2), perfil)["ingreso"] - base["ingreso"]
                        if d2 > 1 and (b2 is None or (ct + c2) / d2 < b2[0]): b2 = ((ct + c2) / d2, k2, c2)
                    if b2 is None: break
                    repago = min(repago, b2[0]); ec = aplicar(ec, b2[1]); ct += b2[2]
            espera = max(0.0, costo - money) / base["ingreso"]
            nota = (espera + repago, costo) if repago < float("inf") else (1e12 + costo, costo)
            if mejor is None or nota < mejor[0]: mejor = (nota, clave, nombre, costo, espera)
        _, clave, nombre, costo, espera = mejor
        espera += pf["demora"]
        t += espera; money += base["ingreso"] * espera - costo
        e = aplicar(e, clave)
        r = ronda(cfg_id, cfg, e, perfil)
        huecos.append((t - ultimo, t, nombre)); ultimo = t
        hist.append((t, nombre, costo, r["ingreso"], r["que"]))
        if clave[0] == "luz" and "primera lámpara" not in hitos: hitos["primera lámpara"] = (t, costo)
        if "chacra" not in r["que"] and "deja la chacra" not in hitos: hitos["deja la chacra"] = (t, r["ingreso"])
        if clave[0] == "nivel": hitos["abre los hongos"] = (t, costo)
        if all(l == 3 for l in e.luz) and "todas las lámparas al máximo" not in hitos: hitos["todas las lámparas al máximo"] = (t, 0)
        if todo: print(f"  {reloj(t)}  {nombre:34s} {plata(costo):>13s}   ingreso {plata(r['ingreso']):>10s}/s   {r['que']}")
    fin = ronda(cfg_id, cfg, e, perfil)
    sinM = ronda(cfg_id, cfg, e, perfil, "M"); sinH = ronda(cfg_id, cfg, e, perfil, "H"); sinG = ronda(cfg_id, cfg, e, perfil, "G")
    gastado = sum(h[2] for h in hist)
    return dict(t=t, hist=hist, huecos=huecos, hitos=hitos, fin=fin, sinM=sinM, sinH=sinH, sinG=sinG, gastado=gastado, completo=not compras(cfg, e))


def informe(cfg, perfil, res):
    print(f"\n=== {cfg['nombre']} · jugador {perfil} ===")
    if not res["completo"]: print("  NO TERMINA en 6 horas de juego.")
    print(f"  Todo lo de abajo comprado a los {reloj(res['t'])} ({res['t'] / 60:.1f} min), gastando {plata(res['gastado'])} en {len(res['hist'])} compras.")
    for nombre, (t, v) in res["hitos"].items():
        print(f"  · {nombre}: {reloj(t)}" + (f" ({plata(v)})" if v else ""))
    peores = sorted(res["huecos"], reverse=True)[:5]
    print("  Los cinco huecos más largos ahorrando: " + "; ".join(f"{h / 60:.1f} min antes de {n} ({reloj(t)})" for h, t, n in peores))
    mas3 = [h for h in res["huecos"] if h[0] > 180]
    print(f"  Huecos de más de 3 minutos: {len(mas3)}")
    f = res["fin"]; p = f["partes"]; tot = f["ingreso"]
    print(f"  Al final gana {plata(tot)}/s con la ronda «{f['que']}» de {f['T']:.0f} s: " +
          ", ".join(f"{k} {100 * v / tot:.0f} %" for k, v in p.items() if v > 0))
    print(f"  Sin las macetas ganaría {plata(res['sinM']['ingreso'])}/s ({100 * (1 - res['sinM']['ingreso'] / tot):.0f} % menos); " +
          f"sin los hongos, {plata(res['sinH']['ingreso'])}/s ({100 * (1 - res['sinH']['ingreso'] / tot):.0f} % menos); " +
          f"sin las geodas, {100 * (1 - res['sinG']['ingreso'] / tot):.0f} % menos.")


def main():
    ap = argparse.ArgumentParser(description="Simula la economía de abajo (nivel 2) de Cosecha.")
    ap.add_argument("--perfil", default="bueno", choices=list(PERFILES))
    ap.add_argument("--cfg", default="ahora", help="antes, ahora, o un JSON con lo que cambia sobre ahora")
    ap.add_argument("--tiempos", default="", help='un JSON con los tiempos del jugador que cambian, p. ej. \'{"vuelta": 20}\'')
    ap.add_argument("--todo", action="store_true", help="cada compra")
    ap.add_argument("--resumen", action="store_true", help="antes y ahora, bueno y lento")
    a = ap.parse_args()
    if a.tiempos: TIEMPOS.update(json.loads(a.tiempos))
    if a.resumen:
        print(f"{'':22s}{'perfil':8s}{'termina':>10s}{'gastado':>16s}{'hueco más largo':>18s}{'> 3 min':>9s}{'ingreso final':>16s}{'sin macetas':>13s}{'sin hongos':>12s}{'geodas':>8s}")
        for cid in ("antes", "ahora"):
            for pf in ("bueno", "lento"):
                r = jugar(cid, CONFIGS[cid], pf)
                tot = r["fin"]["ingreso"]
                print(f"{CONFIGS[cid]['nombre']:22s}{pf:8s}{(reloj(r['t']) if r['completo'] else 'no'):>10s}{plata(r['gastado']):>16s}"
                      f"{max(h[0] for h in r['huecos']) / 60:>14.1f} min{sum(1 for h in r['huecos'] if h[0] > 180):>9d}{plata(tot) + '/s':>16s}"
                      f"{-100 * (1 - r['sinM']['ingreso'] / tot):>12.0f}%{-100 * (1 - r['sinH']['ingreso'] / tot):>11.0f}%{100 * r['fin']['partes']['geodas'] / tot:>7.0f}%")
        return
    if a.cfg in CONFIGS: cid, cfg = a.cfg, CONFIGS[a.cfg]
    else:
        cfg = copy.deepcopy(AHORA); cfg.update(json.loads(a.cfg)); cfg["nombre"] = "ahora con cambios"; cid = a.cfg
    if a.todo: print(f"--- {cfg['nombre']} · jugador {a.perfil}: cada compra ---")
    informe(cfg, a.perfil, jugar(cid, cfg, a.perfil, a.todo))


if __name__ == "__main__":
    main()
