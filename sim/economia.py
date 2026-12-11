"""Cosecha · simulación de economía con corrales, razas y venta por mayor.

Modelo de flujo: entre compra y compra el ingreso por segundo es constante, así que el reloj salta
directo a la próxima compra. Quién compra qué lo decide un jugador codicioso (repago más corto),
con un poco de ruido por seed. Ver LEEME.md.

    python economia.py                      # jugador bueno, seed 1
    python economia.py --perfil lento
    python economia.py --resumen            # bueno y lento, 5 seeds cada uno
    python economia.py --grafico            # PNG con la curva de plata y los hitos
"""
import argparse, json, math, random, sys, copy

# ---------------------------------------------------------------- parámetros propuestos
RAZAS = [
    # nombre,             valor $, rebrote s, distancia a la tolva m, precio de desbloqueo, precio base de planta
    ("Zorrino Default",    1.0,  15,  9,      0,    6),
    ("Dame Más Gasolina",  3.0,  22, 12,    100,   25),
    ("Mandarina Tóxica",   8.0,  28, 15,   1200,  160),
    ("Cof Cof Frutilla",  20.0,  32, 18,   5000,  650),
    ("Abuelo Sigma",      50.0,  36, 21,  18000, 2400),
    ("Volver al Mono",   120.0,  40, 24,  60000, 8000),
]

BASE = dict(
    plantas_inicio=8,        # el corral 1 arranca con 8 plantas
    plantas_desbloqueo=4,    # cada corral nuevo viene con 4
    plantas_max=16,          # tope por corral (6 × 16 = 96, el campo de hoy tiene 120)
    planta_mult=1.17,        # cada planta del mismo corral sale 17 % más cara
    # venta por mayor: (nombre, tamaño, multiplicador de precio, costo)
    mayor=[("De a uno", 1, 1.0, 0), ("Puñado", 5, 1.2, 150), ("Bolsita", 25, 1.5, 2500),
           ("Paquete", 100, 2.0, 20000), ("Frasco", 500, 3.0, 100000)],
    campo=500000,            # segunda zona = fin de la demo
    mayor_rapido=True,       # cada tiro a la tolva lleva un paquete entero
    justo_aspi=True,         # propuesta: el corte justo también vale con la aspiradora
    dorado_p=0.025, dorado_x=8.0,
    emp_periodo=3.0, dron_periodo=1.5,
)

# mejoras por niveles: costo base, multiplicador, máximo, requisito
NIVELES = dict(
    filo=(15, 1.6, 4, 'tijeras'),
    succion=(30, 1.6, 8, 'aspi'),
    tanque=(45, 1.7, 8, 'aspi'),
    zap=(25, 1.8, 5, None),
    fert=(60, 1.8, 6, None),
    rinde=(700, 4.0, 3, 'aspi'),
    emp=(1200, 1.7, 6, 'aspi'),
)
# compras únicas: costo, requisito
UNICAS = dict(
    guantes=(5, None), bolso=(12, None), tijeras=(25, None),
    podar=(60, 'tijeras'), justo=(40, 'tijeras'), carret=(90, 'tijeras'),
    aspi=(300, 'tijeras'), boq=(150, 'aspi'), carre=(1800, 'aspi'), moto=(4000, 'boq'),
    dron=(9000, 'emp1'),
)

# rendimiento medido (bot del prototipo web): plantas por aspirada efectivas, no las nominales
ASPI_N = dict(base=2.0, boq=2.6, moto=3.5)

PERFILES = dict(
    bueno=dict(eff=1.0, justo_p=0.6, ruido=0.10),
    lento=dict(eff=0.5, justo_p=0.3, ruido=0.35),
)

HITOS = ['tijeras', 'aspi', 'raza2', 'raza3', 'raza4', 'raza5', 'raza6',
         'mayor1', 'mayor2', 'mayor3', 'mayor4', 'moto', 'emp1', 'campo']
NOMBRE_HITO = dict(tijeras='Tijeras', aspi='Aspiradora', moto='Turbina', emp1='Primer empleado',
                   campo='Segunda zona (fin)', **{f'raza{i+1}': RAZAS[i][0] for i in range(6)},
                   **{f'mayor{i}': BASE['mayor'][i][0] for i in range(1, 5)})


class Estado:
    def __init__(s, cfg):
        s.lv = {k: 0 for k in NIVELES}
        s.tools = set()
        s.plantas = [cfg['plantas_inicio']] + [0] * 5
        s.mayor = 0

    def has(s, k):
        if k is None: return True
        if k == 'emp1': return s.lv['emp'] > 0
        return k in s.tools


def herramienta(s):
    return 'aspi' if 'aspi' in s.tools else 'tijeras' if 'tijeras' in s.tools else 'mano'


def ingreso(s, cfg, perf, detalle=False):
    """$ por segundo con el estado s, en régimen."""
    eff = perf['eff']
    spd = 4 * 1.1 ** s.lv['zap']
    y = 1 + s.lv['rinde']
    reg_mult = 0.85 ** s.lv['fert']
    h = herramienta(s)
    extra = 0.0
    if h == 'aspi':
        cut = 0.5 * 0.85 ** s.lv['succion']; mv = 0.3; un = 1 / 30
        cap = (40 + 10 * s.lv['tanque']) * (3 if 'carre' in s.tools else 1)
        AN = cfg.get('aspi_n', ASPI_N)
        n = AN['moto'] if 'moto' in s.tools else AN['boq'] if 'boq' in s.tools else AN['base']
        extra = perf['justo_p'] if 'justo' in s.tools and cfg['justo_aspi'] else 0.0
        clics = 1
    elif h == 'tijeras':
        cut = 0.5 * 0.85 ** s.lv['filo']; mv = 0.6; un = 1 / 16
        cap = 60 if 'carret' in s.tools else 30
        n = 1.7 if 'podar' in s.tools else 1.0
        extra = perf['justo_p'] if 'justo' in s.tools else 0.0
        clics = 1
    else:
        cut = 0.35 if 'guantes' in s.tools else 0.5; mv = 0.6; un = 1 / 16
        cap = 20 if 'bolso' in s.tools else 10
        n = 1.0; clics = y   # a mano se arranca cogollo por cogollo
    bpp = y + extra                       # cogollos por planta cosechada por el jugador

    # oferta de cada corral (cogollos/s si se cosecha todo lo que rebrota)
    corrales = []
    for i, (nom, val, reb, dist, _, _) in enumerate(RAZAS):
        p = s.plantas[i]
        if p <= 0: continue
        R = reb * reg_mult
        plantas_s = p / R
        # ritmo del jugador dedicado a este corral (cogollos/s), con el viaje a la tolva
        Np = cap / bpp
        tiros = cap / cfg['mayor'][s.mayor][1] if cfg['mayor_rapido'] else cap   # cada tiro lleva un paquete entero
        ciclo = Np / n * (cut * clics + mv) + 2 * dist / spd + max(1, tiros) * un
        thr = cap / ciclo * eff
        corrales.append(dict(i=i, val=val, plantas_s=plantas_s, thr=thr))

    # jugador primero: mochila fraccional por valor por segundo de su tiempo
    tiempo = 1.0; v_jug = 0.0; uso = {}; resto = {}
    for c in sorted(corrales, key=lambda c: -c['val'] * c['thr']):
        oferta = c['plantas_s'] * bpp           # cogollos/s disponibles
        t = min(tiempo, oferta / c['thr']); tiempo -= t
        v_jug += t * c['thr'] * c['val']; uso[c['i']] = t
        resto[c['i']] = c['plantas_s'] - t * c['thr'] / bpp
    # empleados: lo que el jugador no llega a cosechar, empezando por lo que más vale
    # (sin dorado ni corte justo)
    per = cfg['dron_periodo'] if 'dron' in s.tools else cfg['emp_periodo']
    emp_plantas = s.lv.get('emp', 0) / per
    v_emp = 0.0
    for c in sorted(corrales, key=lambda c: -c['val']):
        toma = min(emp_plantas, max(0.0, resto[c['i']])); emp_plantas -= toma
        v_emp += toma * y * c['val']
    dorado = 1 + cfg['dorado_p'] * (cfg['dorado_x'] - 1)
    W = cfg['mayor'][s.mayor][2]
    tot = (v_jug * dorado + v_emp) * W
    if detalle:
        return tot, dict(ocioso=tiempo, uso=uso, v_jug=v_jug, v_emp=v_emp)
    return tot


def candidatos(s, cfg):
    """(costo, clave, aplicar) de todo lo que se puede comprar ahora."""
    out = []
    h = herramienta(s)
    for k, (b, m, mx, req) in NIVELES.items():
        if s.lv[k] >= mx or not s.has(req): continue
        if k == 'filo' and h != 'tijeras': continue          # la tienda muestra solo lo de la herramienta actual
        out.append((round(b * m ** s.lv[k]), f'{k}{s.lv[k]+1}', ('lv', k)))
    for k, (c, req) in UNICAS.items():
        if k in s.tools or not s.has(req): continue
        if k in ('guantes', 'bolso') and h != 'mano': continue
        if k in ('podar', 'justo', 'carret') and h != 'tijeras': continue
        out.append((c, k, ('tool', k)))
    for i, r in enumerate(RAZAS):
        if s.plantas[i] == 0:
            if i > 0 and s.plantas[i - 1] > 0:
                out.append((r[4], f'raza{i+1}', ('raza', i)))
        elif s.plantas[i] < cfg['plantas_max']:
            comp = s.plantas[i] - (cfg['plantas_inicio'] if i == 0 else cfg['plantas_desbloqueo'])
            out.append((round(r[5] * cfg['planta_mult'] ** comp), f'planta{i+1}', ('planta', i)))
    if s.mayor + 1 < len(cfg['mayor']):
        out.append((cfg['mayor'][s.mayor + 1][3], f'mayor{s.mayor+1}', ('mayor', None)))
    return out


def aplicar(s, cfg, acc):
    t, k = acc
    if t == 'lv': s.lv[k] += 1
    elif t == 'tool': s.tools.add(k)
    elif t == 'raza': s.plantas[k] = cfg['plantas_desbloqueo']
    elif t == 'planta': s.plantas[k] += 1
    elif t == 'mayor': s.mayor += 1


def jugar(cfg, perf, seed=1, tmax=7200):
    rng = random.Random(seed)
    s = Estado(cfg); money = 0.0; t = 0.0; ganado = 0.0
    log = []                                 # (t, clave, costo, ingreso después)
    curva = [(0.0, 0.0, ingreso(s, cfg, perf), 0.0)]
    while t < tmax:
        I = ingreso(s, cfg, perf)
        best = None
        cands = []
        for c, k, acc in candidatos(s, cfg):
            s2 = copy.deepcopy(s); aplicar(s2, cfg, acc)
            cands.append((c, k, acc, s2, ingreso(s2, cfg, perf)))
        for c, k, acc, s2, I2 in cands:
            wait = max(0.0, (c - money) / I)
            d = I2 - I
            if k in ('tijeras', 'aspi') or k.startswith('raza'):
                d = max(d, I * 0.5)          # lo nuevo se compra con ganas
            sc = wait + c / d if d > 1e-9 else math.inf
            # mirar un paso más: dos compras que juntas rinden (más plantas + más ritmo)
            for c2, k2, acc2 in candidatos(s2, cfg):
                if c2 > 3 * c + 50: continue
                s3 = copy.deepcopy(s2); aplicar(s3, cfg, acc2)
                d2 = ingreso(s3, cfg, perf) - I
                if d2 > 1e-9:
                    sc = min(sc, max(0.0, (c + c2 - money) / I) + (c + c2) / d2)
            if sc == math.inf: continue
            score = sc * (1 + perf['ruido'] * rng.random())
            if best is None or score < best[0]: best = (score, c, k, acc)
        # la segunda zona: se compra apenas alcanza, o cuando ya no queda nada que valga la pena
        wait_campo = max(0.0, (cfg['campo'] - money) / I)
        if best is None or wait_campo <= max(0.0, (best[1] - money) / I):
            cs = [cc for cc, *_ in candidatos(s, cfg)]
            nada = min(wait_campo, max(0.0, (min(cs) - money) / I)) if cs else wait_campo
            t += wait_campo; money += wait_campo * I; ganado += wait_campo * I
            log.append((t, 'campo', cfg['campo'], I, 0.0, nada)); curva.append((t, money, I, ganado))
            break
        _, c, k, acc = best
        wait = max(0.0, (c - money) / I)
        cmin = min(cc for cc, *_ in candidatos(s, cfg))
        nada = min(wait, max(0.0, (cmin - money) / I))   # tiempo sin nada que se pueda pagar
        t += wait; money += wait * I; ganado += wait * I
        curva.append((t, money, I, ganado))
        money -= c; aplicar(s, cfg, acc)
        I2, det = ingreso(s, cfg, perf, True)
        log.append((t, k, c, I2, det['ocioso'], nada)); curva.append((t, money, I2, ganado))
    return log, curva, s


def huecos(log):
    """el hueco más largo entre compras y el más largo sin nada que se pueda pagar,
    en los primeros 10 min y después."""
    r = dict(g10=(0, '-'), gd=(0, '-'), n10=(0, '-'), nd=(0, '-')); prev = 0.0
    for t, k, _, _, _, nada in log:
        g = t - prev; temprano = prev < 600
        a, b = ('g10', 'n10') if temprano else ('gd', 'nd')
        if g > r[a][0]: r[a] = (g, k)
        if nada > r[b][0]: r[b] = (nada, k)
        prev = t
    return r


def hitos(log):
    return {k: t for t, k, *_ in log if k in HITOS}


def mmss(t):
    return f'{int(t // 60)}:{int(t % 60):02d}'


def imprimir(log, perf_nom, seed, verbose):
    h = hitos(log); r = huecos(log)
    print(f'perfil {perf_nom} · seed {seed} · fin {log[-1][0]/60:.1f} min · {len(log)} compras')
    print(f"  entre compras, máx: {r['g10'][0]:.0f} s antes del min 10 (antes de {r['g10'][1]}), {r['gd'][0]:.0f} s después (antes de {r['gd'][1]})")
    print(f"  sin nada pagable, máx: {r['n10'][0]:.0f} s antes del min 10, {r['nd'][0]:.0f} s después")
    for k, t in sorted(h.items(), key=lambda kv: kv[1]): print(f'  {mmss(t):>6}  {NOMBRE_HITO[k]}')
    if verbose:
        print('  -- todas las compras --')
        for t, k, c, I, oc, _ in log:
            print(f'  {mmss(t):>6}  {k:<10} ${c:>9,.0f}   → ${I:,.2f}/s   ocioso {oc*100:3.0f} %')


def resumen(cfg, seeds=5):
    for nom, perf in PERFILES.items():
        fins = []; h_all = {}; hs = []
        for sd in range(1, seeds + 1):
            log, _, _ = jugar(cfg, perf, sd)
            fins.append(log[-1][0] / 60)
            for k, t in hitos(log).items(): h_all.setdefault(k, []).append(t)
            hs.append(huecos(log))
        mx = lambda key: max(h[key][0] for h in hs)
        print(f"{nom}: fin {min(fins):.1f}-{max(fins):.1f} min · entre compras máx {mx('g10'):.0f} s (≤10 min) / {mx('gd'):.0f} s (después)"
              f" · sin nada pagable máx {mx('n10'):.0f} s / {mx('nd'):.0f} s")
        for k in HITOS:
            if k in h_all:
                v = h_all[k]; print(f'   {NOMBRE_HITO[k]:<22} {mmss(min(v))}–{mmss(max(v))}')


def grafico(cfg, ruta):
    import matplotlib; matplotlib.use('Agg')
    import matplotlib.pyplot as plt
    fig, (a1, a2) = plt.subplots(2, 1, figsize=(11, 7), sharex=True)
    for nom, col in (('bueno', '#3b7d2a'), ('lento', '#c0602a')):
        log, curva, _ = jugar(cfg, PERFILES[nom], 1)
        ts = [c[0] / 60 for c in curva]
        a1.plot(ts, [c[2] * 60 for c in curva], color=col, label=f'jugador {nom}', drawstyle='steps-post')
        a2.plot(ts, [max(c[3], 1) for c in curva], color=col)
        for t, k, *_ in log:
            if k in HITOS:
                a1.axvline(t / 60, color=col, alpha=0.18, lw=0.8)
                if nom == 'bueno':
                    a1.text(t / 60, 1.02, NOMBRE_HITO[k], rotation=60, fontsize=7, transform=a1.get_xaxis_transform(), color='#333')
    a1.set_yscale('log'); a1.set_ylabel('$ por minuto'); a1.legend(loc='lower right')
    a2.set_yscale('log'); a2.set_ylabel('plata ganada en total'); a2.set_xlabel('minutos')
    fig.tight_layout(); fig.savefig(ruta, dpi=130)
    print('gráfico:', ruta)


if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    ap = argparse.ArgumentParser()
    ap.add_argument('--perfil', default='bueno', choices=list(PERFILES))
    ap.add_argument('--seed', type=int, default=1)
    ap.add_argument('--campo', type=float)
    ap.add_argument('--sin-empleados', action='store_true')
    ap.add_argument('--cfg', help='JSON con claves de BASE para pisar')
    ap.add_argument('--todo', action='store_true', help='lista todas las compras')
    ap.add_argument('--resumen', action='store_true')
    ap.add_argument('--grafico', nargs='?', const='curva.png')
    a = ap.parse_args()
    cfg = dict(BASE)
    if a.cfg: cfg.update(json.loads(a.cfg))
    if a.campo: cfg['campo'] = a.campo
    if a.sin_empleados: NIVELES.pop('emp'); UNICAS.pop('dron')
    if a.resumen: resumen(cfg)
    elif a.grafico: grafico(cfg, a.grafico)
    else:
        log, _, _ = jugar(cfg, PERFILES[a.perfil], a.seed)
        imprimir(log, a.perfil, a.seed, a.todo)
