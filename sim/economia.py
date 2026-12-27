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
# 26/12/26 (mapa grande): corrales de 16 × 16 = 256 plantas, que se compran de a dos surcos (32), uno cada 36 m de camino.
# Ver ECONOMIA.md, al final. Las distancias salen de las mismas cuentas que Corrales.cs.
LADO, CADA, ARRANQUE, MEDIO_CAMINO = 21.3, 36.0, 0.4, 2.0
def _centro(c):
    return ((-1 if c % 2 == 0 else 1) * (MEDIO_CAMINO + LADO / 2), ARRANQUE + LADO / 2 + c * CADA)
def _dist(c, x, z):
    p = _centro(c); return math.hypot(p[0] - x, p[1] - z)
DIST_CLUB = [_dist(c, 0, -8.45) for c in range(6)]
DIST_FONDO = [_dist(c, 3.4, ARRANQUE + LADO / 2 + 3.5 * CADA) for c in range(6)]   # el pistaccio dormido (Tolvas.Fondo)
RAZAS = [
    # nombre,             valor $, rebrote s, distancia al club m, precio de desbloqueo, precio de los primeros dos surcos
    ("Zorrino Default",    1.0,  15, DIST_CLUB[0],      0,    20),
    ("Dame Más Gasolina",  3.0,  22, DIST_CLUB[1],    100,   130),
    ("Mandarina Tóxica",   8.0,  28, DIST_CLUB[2],   4000,  2000),
    ("Cof Cof Frutilla",  20.0,  32, DIST_CLUB[3],  45000, 16000),
    ("Abuelo Sigma",      50.0,  36, DIST_CLUB[4], 400000, 100000),
    ("Mono con Navaja",  120.0,  40, DIST_CLUB[5], 1500000, 400000),
]
PASO_PLANTAS = 1.3           # metros entre plantas (Corrales.Paso)
# Peones.Plantel: desde cuántos metros de la tolva remata cada uno (inf = Curri, desde donde esté) y su paso
ALCANCE = [math.inf, 16, 20, 12, 0, 0, 24]
PASO_MULT = [1, 1, 1, 1, 1, 1.4, 1]
# Lo que tarda cada uno en el remate, festejo incluido (s por viaje; Curri, por planta que tira). Medido el 26/12 en el build
# (-autoshot-mapa-peones). Hasta ese día se contaban 0,62 para Curri y 0,7 para todos los demás.
REMATE = [3.2, 3.7, 3.7, 3.2, 3.1, 5.8, 3.4]
NOMBRES_EMP = ['Chef Curri', 'Lionel Pesci', 'Diego Porlán', 'Edinson Canabbani', 'Lebrote James', 'Usain Bong', 'Novak Porrovic']

BASE = dict(
    surco=32,                # las plantas se compran de a dos surcos enteros (Economy.Compra)
    plantas_inicio=128,      # el corral 1 arranca con la mitad
    plantas_desbloqueo=64,   # cada corral nuevo viene con un cuarto
    plantas_max=256,         # tope por corral (6 × 256 = 1.536)
    planta_mult=1.37,        # cada par de surcos del mismo corral sale 37 % más caro
    # venta por mayor: (nombre, tamaño, multiplicador de precio, costo)
    mayor=[("Cogollo", 1, 1.0, 0), ("Bolsita", 5, 1.2, 300), ("Paquete", 25, 1.5, 7500),
           ("Ladrillo", 100, 2.0, 75000), ("Fardo", 500, 3.0, 450000)],
    campo=4000000,           # la deuda entera = fin de la chacra (750.000 hasta v0.3.1)
    mayor_rapido=True,       # cada tiro a la tolva lleva un paquete entero
    justo_aspi=True,         # propuesta: el corte justo también vale con la aspiradora
    dorado_p=0.025, dorado_x=8.0,
    emp_periodo=3.0, dron_periodo=1.5,
    peon_carga=24, peon_vel=2.4, peon_paso_planta=1.25,  # Peones.cs: plantas por viaje, m/s, caminata entre paradas (medida: 1,25 s; antes 0,8)
    peon_manojo=6.0,                                    # plantas por parada: el manojo es de 8, pero no siempre están todas maduras
    tost_paso=0.10,
    tolva2=7500,             # arreglo de la tolva del fondo (fijado el 14/12; probado de 1.500 a 9.000)
    curri_vel=3.2,
    ritmo_base=250, ritmo_mult=2.2, ritmo_max=5, ritmo_cosecha=0.8, ritmo_paso=1.08,          # Tostadero: cada nivel sube el precio de todos los pistachos
    resorte_atajo=0.85,      # Zapatillas con resorte: saltando vallas, el viaje a la tolva se acorta
    # ---- progresión del medio (PROGRESION.md, 15/12): cosas nuevas entre la aspiradora y el final
    nuevas=True,
    manguera_reb=0.8, manguera_tiempo=0.04,  # regás: el corral rebrota más rápido, pero te lleva un rato
    aspersor_reb=0.75,                       # por corral, para siempre
    aspersor_base=300, aspersor_mult=3.0,    # el del corral i cuesta base × mult^i
    bici_vel=1.7, cuatri_vel=2.5, cuatri_tanque=1.5,
    # Lo que un viaje de ida y vuelta tarda de más que la distancia en línea recta (s): salir por la entrada, frenar, dar la
    # vuelta y, en bici, ir a buscarla a la entrada. Medido el 26/12 con un bot en el build (-autoshot-mapa).
    man_pie=3.0, man_bici=6.3, man_cuatri=5.4,
    cotorras_desde=2,        # bajan cuando abre el corral 3 (Mandarina)
    cotorras_pierde=0.15, gomera_pierde=0.02, plumas=0.015,
    aco_cap=5000, aco_dist=16.0, aco_maniobra=13.5, aco_premio=1.2,   # Acoplado.cs: cuánto lleva, del centro del corral a su lugar (m), estacionar + volcar (s; medido el 26/12, antes se suponían 8) y lo que paga de más
    precios={},
    cano_dist=13.0,          # con el caño de vacío descargás en la boca del corral (del centro a la tranquera)
    tanque_base=160, tanque_paso=40,   # Economy.Capacity con la aspiradora (antes 40 + 10 por nivel)
    canasto=(60, 150),       # tijeras: canasto y carretilla (antes 30 y 60)
)

# mejoras por niveles: costo base, multiplicador, máximo, requisito
NIVELES = dict(
    filo=(15, 2.0, 4, 'tijeras'),
    succion=(35, 1.8, 8, 'aspi'),
    tanque=(70, 1.85, 8, 'aspi'),
    zap=(25, 2.25, 5, None),
    fert=(120, 1.95, 6, None),
    rinde=(2000, 4.3, 3, 'aspi'),
    emp=(600, 2.1, 7, 'aspi'),
    tost=(1500, 3.5, 5, None),
)
# compras únicas: costo, requisito
UNICAS = dict(
    guantes=(5, None), bolso=(12, None), tijeras=(25, None),
    podar=(120, 'tijeras'), justo=(60, 'tijeras'), carret=(180, 'tijeras'),
    aspi=(750, 'tijeras'), boq=(300, 'aspi'), carre=(5000, 'aspi'), moto=(12000, 'boq'),
    guadana=(150, 'podar'), ciclon=(100000, 'moto'),   # nuevas (25/12): el abanico de las tijeras y el último escalón de la aspiradora
    dron=(30000, 'emp1'), resorte=(1200, 'zap1'), tolva2=(7500, None),
    # nuevas (15/12)
    manguera=(300, 'tijeras'), bici=(2000, 'aspi'), gomera=(4500, 'raza3'), cano=(30000, 'raza4'), cuatri=(20000, 'bici'), acoplado=(50000, 'cuatri'),   # 26/12: el cuatri bajó de 100.000 para que llegue antes que el caño
)
NUEVAS_K = ('manguera', 'bici', 'gomera', 'cano', 'cuatri', 'acoplado')
# lo que cuenta como «cosa nueva» (cambia cómo se juega o se ve en el mundo), para medir el pozo del medio
COSAS = ('tijeras', 'podar', 'guadana', 'aspi', 'boq', 'moto', 'ciclon', 'carre', 'resorte', 'tolva2', 'emp1', 'dron', 'manguera', 'bici', 'gomera', 'cano', 'cuatri', 'acoplado')
def es_cosa(k):
    return k in COSAS or k.startswith('raza') or k.startswith('mayor') or k.startswith('aspersor') or k == 'tost1'

# Cosechar de a muchas (25/12, tanda 2): plantas nominales por corte de cada escalón (Economy.GetReach) y qué parte
# entra de verdad. Las tijeras cortan la planta apuntada y sus vecinas (a 1,3 m siempre hay): casi lo nominal. La
# guadaña y la aspiradora cortan lo que entra en el abanico, y no todo lo que entra está maduro ni bien parado.
# Medido el 25/12 en el build (-autoshot-barrido: un bot que cruza un corral lleno caminando derecho, sin girar):
# podar 3,2 plantas/s, guadaña 4,7, aspiradora 3,7, boquilla 5,3, turbina 10,4, ciclón 18. Eso es entre 0,5 y 0,85 de
# lo que da este modelo con las fracciones de abajo en 0,6; un jugador que barre girando saca más que el bot. Las
# fracciones quedan en un punto intermedio. Supuestos: falta medir con gente.
CORTE_N = dict(mano=1, tijeras=2, podar=4, guadana=8, aspi=8, boq=16, moto=32, ciclon=64)
CORTE_EF = dict(mano=1.0, tijeras=0.9, podar=0.8, guadana=0.65, aspi=0.5, boq=0.5, moto=0.55, ciclon=0.6)
def plantas_por_corte(k):
    return max(1.0, CORTE_N[k] * CORTE_EF[k])

# barre: de las pasadas del jugador por un corral, cuántas lo dejan limpio (Barrido.Limpio). Supuesto, sin medir con gente.
PERFILES = dict(
    bueno=dict(eff=1.0, justo_p=0.6, ruido=0.10, barre=0.5),
    lento=dict(eff=0.5, justo_p=0.3, ruido=0.35, barre=0.15),
)

# Tierra curtida (vuelta 2, 25/12): cada corral barrido suma; al pasar cada umbral los cogollos de ese corral valen un
# poco más, para siempre. Los mismos números que Barrido.CurtidoUmbral y Barrido.CurtidoPaso. PROVISORIO.
CURTIDO_UMBRAL = [4, 10, 20, 35, 55]
CURTIDO_PASO = 0.04
MINIMO_LIMPIO = 64          # Barrido.MinimoLimpio: con menos plantas el corral no cuenta
def curtido_nivel(barridos):
    return sum(1 for u in CURTIDO_UMBRAL if barridos >= u)

# Metas de cogollos vendidos (Metas.cs, 26/12): 100, 250, 500, 1.000, 2.500… Cada una paga una parte de todo lo que
# ganaste hasta ahí. PROVISORIO.
METAS_PARTE = 0.10
def meta(i):
    return (100, 250, 500)[i % 3] * 10 ** (i // 3)

HITOS = ['tijeras', 'manguera', 'aspi', 'bici', 'gomera', 'cano', 'cuatri', 'acoplado', 'aspersor1', 'aspersor3', 'aspersor6', 'resorte', 'tost1', 'tost3', 'tost5', 'raza2', 'raza3', 'raza4', 'raza5', 'raza6',
         'mayor1', 'mayor2', 'mayor3', 'mayor4', 'moto', 'tolva2', 'emp1', 'emp2', 'emp4', 'emp7', 'campo']
NOMBRE_HITO = dict(tijeras='Tijeras', aspi='Aspiradora', resorte='Zapatillas con resorte', tost1='Tostadero 1', tost3='Tostadero 3', tost5='Tostadero 5', moto='Turbina',
                   tolva2='Tolva del fondo', emp1='Chef Curri (empleado 1)', emp2='Lionel Pesci (2)', emp4='Lebrote James (4)', emp7='Novak Porrovic (7)',
                   campo='Segunda zona (fin)', manguera='Manguera', bici='Bici', gomera='Gomera', cano='Caño de vacío', cuatri='Cuatriciclo', acoplado='Acoplado',
                   aspersor1='Aspersor 1', aspersor3='Aspersor 3', aspersor6='Aspersor 6', **{f'raza{i+1}': RAZAS[i][0] for i in range(6)},
                   **{f'mayor{i}': BASE['mayor'][i][0] for i in range(1, 5)})


class Estado:
    def __init__(s, cfg):
        s.lv = {k: 0 for k in NIVELES}
        s.tools = set()
        s.plantas = [cfg['plantas_inicio']] + [0] * 5
        s.mayor = 0
        s.ritmo = [0] * 7
        s.aspersor = [False] * 6
        s.barridos = [0.0] * 6     # corrales barridos, por corral (tierra curtida)
        s.vendidos = 0.0           # cogollos vendidos (Metas.cs)
        s.metas = []               # (segundo, meta, premio) de las cumplidas

    def has(s, k):
        if k is None: return True
        if k == 'emp1': return s.lv['emp'] > 0
        if k == 'emp2': return s.lv['emp'] >= 2
        if k == 'zap1': return s.lv['zap'] > 0
        if k.startswith('raza'): return s.plantas[int(k[4:]) - 1] > 0
        return k in s.tools


def herramienta(s):
    return 'aspi' if 'aspi' in s.tools else 'tijeras' if 'tijeras' in s.tools else 'mano'


def ida_y_vuelta(s, cfg, d, spd):
    """Segundos de un viaje del medio del corral a la boca y de vuelta, en lo que convenga: a pie, en bici, en cuatri o al caño."""
    op = [2 * d * (cfg['resorte_atajo'] if 'resorte' in s.tools else 1.0) / spd + cfg['man_pie']]   # las vallas se saltan solo a pie
    if 'bici' in s.tools: op.append(2 * d / (spd * cfg['bici_vel']) + cfg['man_bici'])
    if 'cuatri' in s.tools: op.append(2 * d / (spd * cfg['cuatri_vel']) + cfg['man_cuatri'])
    if 'cano' in s.tools: op.append(2 * cfg['cano_dist'] / spd)   # derecho a la entrada, sin salir del corral
    return min(op)


def seg_por_planta(e, d, per, ritmo, cfg):
    """Segundos por planta del empleado e con la boca a d metros del medio del corral."""
    cos = (per * cfg['ritmo_cosecha'] ** ritmo + cfg['peon_paso_planta']) / cfg['peon_manojo']   # cada parada corta un manojo
    if e == 0: return cos + REMATE[0] / cfg['peon_manojo']
    vel = cfg['peon_vel'] * PASO_MULT[e] * cfg['ritmo_paso'] ** ritmo
    return cos + (2 * max(0.0, d - ALCANCE[e]) / vel + REMATE[e]) / cfg['peon_carga']


def ingreso(s, cfg, perf, detalle=False):
    """$ por segundo con el estado s, en régimen."""
    if 'acoplado' not in s.tools: return _ingreso(s, cfg, perf, detalle)
    # El acoplado (Acoplado.cs): estacionado al lado de un corral, los empleados descargan ahí en vez de caminar hasta un
    # pistaccio. A cambio, lo que juntan lo tenés que llevar vos: cada acoplado lleno es un viaje en el cuatri y el volcado.
    # Va en el corral donde más rinde; llevarlo sale del tiempo del jugador.
    mejor = _ingreso(s, cfg, perf, detalle)
    valor = lambda r: r[0] if detalle else r
    vel = 4 * 1.1 ** s.lv['zap'] * cfg['cuatri_vel']
    for i in range(len(RAZAS)):
        if s.plantas[i] <= 0: continue
        d = min(DIST_CLUB[i], DIST_FONDO[i] if 'tolva2' in s.tools else math.inf)
        _, det = _ingreso(s, cfg, perf, True, i)
        viaje = det['por_corral'].get(i, 0.0) / cfg['aco_cap'] * (2 * d / vel + cfg['aco_maniobra']) / perf['eff']
        r = _ingreso(s, cfg, perf, detalle, i, min(0.9, viaje))
        if valor(r) > valor(mejor): mejor = r
    return mejor


def _ingreso(s, cfg, perf, detalle=False, aco=-1, manejando=0.0):
    eff = perf['eff']
    spd = 4 * 1.1 ** s.lv['zap']
    if 'manguera' in s.tools: reg_mult_m = cfg['manguera_reb']
    else: reg_mult_m = 1.0
    y = 1 + s.lv['rinde']
    reg_mult = 0.85 ** s.lv['fert']
    h = herramienta(s)
    extra = 0.0
    if h == 'aspi':
        cut = 0.5 * 0.85 ** s.lv['succion']; mv = 0.3; un = 1 / 30
        cap = (cfg['tanque_base'] + cfg['tanque_paso'] * s.lv['tanque']) * (3 if 'carre' in s.tools else 1) * (cfg['cuatri_tanque'] if 'cuatri' in s.tools else 1)
        n = plantas_por_corte('ciclon' if 'ciclon' in s.tools else 'moto' if 'moto' in s.tools else 'boq' if 'boq' in s.tools else 'aspi')
        extra = perf['justo_p'] if 'justo' in s.tools and cfg['justo_aspi'] else 0.0
        clics = 1
    elif h == 'tijeras':
        cut = 0.5 * 0.85 ** s.lv['filo']; mv = 0.6; un = 1 / 16
        cap = cfg['canasto'][1] if 'carret' in s.tools else cfg['canasto'][0]
        n = plantas_por_corte('guadana' if 'guadana' in s.tools else 'podar' if 'podar' in s.tools else 'tijeras')
        extra = perf['justo_p'] if 'justo' in s.tools else 0.0
        clics = 1
    else:
        cut = 0.35 if 'guantes' in s.tools else 0.5; mv = 0.6; un = 1 / 16
        cap = 20 if 'bolso' in s.tools else 10
        n = 1.0; clics = y   # a mano se arranca cogollo por cogollo
    bpp = y + extra                       # cogollos por planta cosechada por el jugador
    # entre un corte y el siguiente hay que caminar hasta plantas maduras: lo que cortaste ocupa un cuadrado de raíz(n) plantas de lado
    mv = max(mv, PASO_PLANTAS * math.sqrt(n) / spd)

    # oferta de cada corral (cogollos/s si se cosecha todo lo que rebrota)
    corrales = []; premio = {}
    for i, (nom, val, reb, dist, _, _) in enumerate(RAZAS):
        p = s.plantas[i]
        if p <= 0: continue
        R = reb * reg_mult * reg_mult_m * (cfg['aspersor_reb'] if s.aspersor[i] else 1.0)
        if 'tolva2' in s.tools: dist = min(dist, DIST_FONDO[i])
        plantas_s = p / R
        if cfg['nuevas'] and s.plantas[cfg['cotorras_desde']] > 0:
            plantas_s *= 1 - (cfg['gomera_pierde'] if 'gomera' in s.tools else cfg['cotorras_pierde'])
        # ritmo del jugador dedicado a este corral (cogollos/s), con el viaje a la tolva
        Np = cap / bpp
        tiros = cap / cfg['mayor'][s.mayor][1] if cfg['mayor_rapido'] else cap   # cada tiro lleva un paquete entero
        ciclo = Np / n * (cut * clics + mv) + ida_y_vuelta(s, cfg, dist, spd) + max(1, tiros) * un
        thr = cap / ciclo * eff
        # arriba del cuatri con el acoplado: lo que no entra en el tanque pasa atrás; un viaje largo cada tanto y paga más
        if 'acoplado' in s.tools:
            NpA = cfg['aco_cap'] / bpp; d0 = min(RAZAS[i][3], DIST_FONDO[i] if 'tolva2' in s.tools else math.inf)
            cicloA = NpA / n * (cut * clics + mv) + 2 * d0 / (spd * cfg['cuatri_vel']) + cfg['aco_maniobra']
            thrA = cfg['aco_cap'] / cicloA * eff
            if thrA * cfg['aco_premio'] > thr: thr = thrA; premio[i] = cfg['aco_premio']
        if cfg.get('curtido', True): val = val * (1 + CURTIDO_PASO * curtido_nivel(s.barridos[i]))
        val_emp = val * (cfg['aco_premio'] if i == aco else 1.0); val = val * premio.get(i, 1.0)
        corrales.append(dict(i=i, val=val, val_emp=val_emp, plantas_s=plantas_s, thr=thr, plantas=p, reb=R))

    # jugador primero: mochila fraccional por valor por segundo de su tiempo
    tiempo = 1.0 - manejando - (cfg['manguera_tiempo'] if 'manguera' in s.tools else 0.0); v_jug = 0.0; cog = 0.0; uso = {}; resto = {}; barre = {}
    for c in sorted(corrales, key=lambda c: -c['val'] * c['thr']):
        oferta = c['plantas_s'] * bpp           # cogollos/s disponibles
        t = min(tiempo, oferta / c['thr']); tiempo -= t
        v_jug += t * c['thr'] * c['val']; cog += t * c['thr']; uso[c['i']] = t
        resto[c['i']] = c['plantas_s'] - t * c['thr'] / bpp
        # corrales barridos por segundo: las pasadas enteras del jugador (como mucho una por rebrote), si el corral ya
        # cuenta y si la mitad o más la corta él (Barrido.ParteLimpio)
        suyas = t * c['thr'] / bpp
        if c['plantas'] >= MINIMO_LIMPIO and suyas >= 0.5 * c['plantas_s']:
            barre[c['i']] = min(1.0 / c['reb'], suyas / c['plantas']) * perf.get('barre', 0.0)
    # empleados: lo que el jugador no llega a cosechar, empezando por lo que más vale
    # (sin dorado ni corte justo)
    # Como en Cuadrilla.cs y Peones.cs (12/12): uno por nivel de Empleados, el primero es Curri.
    # Curri tira cada planta desde donde está; los demás juntan 3 plantas y caminan hasta el alcance de su remate.
    per = cfg['dron_periodo'] if 'dron' in s.tools else cfg['emp_periodo']
    v_emp = 0.0; por_corral = {}      # cogollos/s de los empleados en cada corral
    dist = {}
    for i in range(len(RAZAS)):
        d = RAZAS[i][3]
        if 'tolva2' in s.tools: d = min(d, DIST_FONDO[i])
        # el caño es solo tuyo (y del dron): hasta el 26/12 acá se les contaba también a los empleados, y no lo usan
        if cfg.get('cano_empleados', False) and 'cano' in s.tools: d = min(d, cfg['cano_dist'])
        if i == aco: d = min(d, cfg['aco_dist'])
        dist[i] = d
    def cuadrilla(horas, tarda):
        nonlocal v_emp, cog
        for c in sorted(corrales, key=lambda c: -c['val_emp']):
            if horas <= 0: break
            sp = tarda(dist[c['i']])
            toma = min(horas / sp, max(0.0, resto[c['i']]))
            horas -= toma * sp; resto[c['i']] -= toma
            v_emp += toma * y * c['val_emp']; cog += toma * y
            por_corral[c['i']] = por_corral.get(c['i'], 0.0) + toma * y
    for e in range(s.lv.get('emp', 0)):
        r = s.ritmo[e]
        cuadrilla(1.0, lambda d, e=e, r=r: seg_por_planta(e, d, per, r, cfg))
    dorado = 1 + cfg['dorado_p'] * (cfg['dorado_x'] - 1)
    W = cfg['mayor'][s.mayor][2] * (1 + cfg['tost_paso']) ** s.lv['tost']
    plumas = 1 + (cfg['plumas'] if 'gomera' in s.tools else 0.0)
    tot = (v_jug * dorado + v_emp) * W * plumas
    if detalle:
        return tot, dict(ocioso=tiempo, uso=uso, v_jug=v_jug, v_emp=v_emp, barre=barre, cogollos=cog, por_corral=por_corral, aco=aco, manejando=manejando, granel=sorted(premio))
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
        if k == 'tolva2': c = cfg['tolva2']
        if k in NUEVAS_K and not cfg['nuevas']: continue
        if k in cfg['precios']: c = cfg['precios'][k]     # --cfg '{"precios": {"cuatri": 50000}}' para probar otros
        if k in ('guantes', 'bolso') and h != 'mano': continue
        if k in ('podar', 'justo', 'carret', 'guadana') and h != 'tijeras': continue
        out.append((c, k, ('tool', k)))
    for i, r in enumerate(RAZAS):
        if s.plantas[i] == 0:
            if i > 0 and s.plantas[i - 1] > 0:
                out.append((r[4], f'raza{i+1}', ('raza', i)))
        elif s.plantas[i] < cfg['plantas_max']:
            comp = (s.plantas[i] - (cfg['plantas_inicio'] if i == 0 else cfg['plantas_desbloqueo'])) // cfg['surco']
            out.append((round(r[5] * cfg['planta_mult'] ** comp), f'planta{i+1}', ('planta', i)))
    if cfg['nuevas']:
        for i in range(6):
            if s.plantas[i] > 0 and not s.aspersor[i] and 'manguera' in s.tools:
                out.append((round(cfg['aspersor_base'] * cfg['aspersor_mult'] ** i), f'aspersor{i+1}', ('aspersor', i)))
    if s.mayor + 1 < len(cfg['mayor']):
        out.append((cfg['mayor'][s.mayor + 1][3], f'mayor{s.mayor+1}', ('mayor', None)))
    for e in range(s.lv.get('emp', 0)):
        if s.ritmo[e] < cfg['ritmo_max']:
            out.append((round(cfg['ritmo_base'] * 2 ** e * cfg['ritmo_mult'] ** s.ritmo[e]), f'ritmo{e}', ('ritmo', e)))
    return out


def aplicar(s, cfg, acc):
    t, k = acc
    if t == 'lv': s.lv[k] += 1
    elif t == 'tool': s.tools.add(k)
    elif t == 'raza': s.plantas[k] = cfg['plantas_desbloqueo']
    elif t == 'planta': s.plantas[k] = min(cfg['plantas_max'], s.plantas[k] + cfg['surco'])
    elif t == 'mayor': s.mayor += 1
    elif t == 'ritmo': s.ritmo[k] += 1
    elif t == 'aspersor': s.aspersor[k] = True


def esperar(s, cfg, perf, t, seg, ganado):
    """pasan seg segundos vendiendo: suma lo barrido y lo vendido, y devuelve la plata de las metas que se cumplieron."""
    I, det = ingreso(s, cfg, perf, True)
    for i, b in det['barre'].items(): s.barridos[i] += b * seg
    antes = s.vendidos; s.vendidos += det['cogollos'] * seg; plata = 0.0
    while cfg.get('metas', True) and s.vendidos >= meta(len(s.metas)):
        n = len(s.metas); dt = (meta(n) - antes) / max(1e-9, det['cogollos'])
        p = cfg.get('metas_parte', METAS_PARTE) * (ganado + dt * I + plata); plata += p
        s.metas.append((t + dt, meta(n), p))
    return plata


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
            if k in ('tijeras', 'aspi') or k.startswith('raza') or k in NUEVAS_K or (k.startswith('aspersor') and not any(s.aspersor)):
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
            extra = esperar(s, cfg, perf, t, wait_campo, ganado)
            t += wait_campo; money += wait_campo * I + extra; ganado += wait_campo * I + extra
            log.append((t, 'campo', cfg['campo'], I, 0.0, nada)); curva.append((t, money, I, ganado))
            break
        _, c, k, acc = best
        wait = max(0.0, (c - money) / I)
        cmin = min(cc for cc, *_ in candidatos(s, cfg))
        nada = min(wait, max(0.0, (cmin - money) / I))   # tiempo sin nada que se pueda pagar
        extra = esperar(s, cfg, perf, t, wait, ganado)   # el premio de una meta llega al final del tramo: a lo sumo una compra tarde
        t += wait; money += wait * I + extra; ganado += wait * I + extra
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


def pozo(log):
    """el rato más largo sin ninguna cosa nueva, desde el min 5 hasta el final"""
    ts = [t for t, k, *_ in log if es_cosa(k) or k == 'campo']
    best = (0, '-', 0); prev = None
    for t, k, *_ in log:
        if not (es_cosa(k) or k == 'campo'): continue
        if prev is not None and prev >= 300 and t - prev > best[0]: best = (t - prev, k, prev)
        prev = t
    return best


def hitos(log):
    return {k: t for t, k, *_ in log if k in HITOS}


def mmss(t):
    return f'{int(t // 60)}:{int(t % 60):02d}'


def imprimir(log, perf_nom, seed, verbose):
    h = hitos(log); r = huecos(log)
    print(f'perfil {perf_nom} · seed {seed} · fin {log[-1][0]/60:.1f} min · {len(log)} compras')
    print(f"  entre compras, máx: {r['g10'][0]:.0f} s antes del min 10 (antes de {r['g10'][1]}), {r['gd'][0]:.0f} s después (antes de {r['gd'][1]})")
    print(f"  sin nada pagable, máx: {r['n10'][0]:.0f} s antes del min 10, {r['nd'][0]:.0f} s después")
    pz = pozo(log); print(f"  pozo sin cosas nuevas (desde el min 5): {pz[0]:.0f} s, de {mmss(pz[2])} hasta {pz[1]}")
    for k, t in sorted(h.items(), key=lambda kv: kv[1]): print(f'  {mmss(t):>6}  {NOMBRE_HITO[k]}')
    if verbose:
        print('  -- todas las compras --')
        for t, k, c, I, oc, _ in log:
            print(f'  {mmss(t):>6}  {k:<10} ${c:>9,.0f}   → ${I:,.2f}/s   ocioso {oc*100:3.0f} %')


def resumen(cfg, seeds=5):
    for nom, perf in PERFILES.items():
        fins = []; h_all = {}; hs = []; pzs = []
        for sd in range(1, seeds + 1):
            log, _, _ = jugar(cfg, perf, sd)
            fins.append(log[-1][0] / 60)
            for k, t in hitos(log).items(): h_all.setdefault(k, []).append(t)
            hs.append(huecos(log)); pzs.append(pozo(log)[0])
        mx = lambda key: max(h[key][0] for h in hs)
        print(f"{nom}: fin {min(fins):.1f}-{max(fins):.1f} min · entre compras máx {mx('g10'):.0f} s (≤10 min) / {mx('gd'):.0f} s (después)"
              f" · sin nada pagable máx {mx('n10'):.0f} s / {mx('nd'):.0f} s · pozo sin cosas nuevas máx {max(pzs):.0f} s")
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
    if not cfg['nuevas']: UNICAS.pop('dron')   # antes del 15/12 quedaba fuera de la demo (Tienda.ChacraDemo)
    if a.sin_empleados: NIVELES.pop('emp')
    if a.resumen: resumen(cfg)
    elif a.grafico: grafico(cfg, a.grafico)
    else:
        log, _, fin = jugar(cfg, PERFILES[a.perfil], a.seed)
        imprimir(log, a.perfil, a.seed, a.todo)
        print(f'  metas ({fin.vendidos:,.0f} cogollos vendidos): ' + ' · '.join(f'{n:,} a los {mmss(t)} (${p:,.0f})' for t, n, p in fin.metas))
        print('  tierra curtida al final (nivel · barridos): ' + ' · '.join(f'{RAZAS[i][0].split()[0]} {curtido_nivel(b)} ({b:.0f})' for i, b in enumerate(fin.barridos)))
