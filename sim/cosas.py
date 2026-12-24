# imprime solo las cosas nuevas y los pozos, para bueno y lento: python cosas.py '{"precios": {...}}'
import sys, json, economia as E
sys.stdout.reconfigure(encoding='utf-8')
cfg = dict(E.BASE); cfg.update(json.loads(sys.argv[1]) if len(sys.argv) > 1 else {})
for k, v in cfg.get('unicas', {}).items(): E.UNICAS[k] = tuple(v)
if not cfg['nuevas']: E.UNICAS.pop('dron', None)
for nom in ('bueno', 'lento'):
    fins = []; pz = []
    for sd in range(1, 6):
        log, _, _ = E.jugar(cfg, E.PERFILES[nom], sd)
        fins.append(log[-1][0] / 60); pz.append(E.pozo(log))
    log, _, _ = E.jugar(cfg, E.PERFILES[nom], 1)
    print(f"{nom}: fin {min(fins):.1f}-{max(fins):.1f} min · pozo máx {max(p[0] for p in pz):.0f} s")
    prev = 0; linea = []
    for t, k, c, *_ in log:
        if E.es_cosa(k) or k == 'campo':
            linea.append(f"{E.mmss(t)} {k}(+{t-prev:.0f})"); prev = t
    print('   ' + ' · '.join(linea))
