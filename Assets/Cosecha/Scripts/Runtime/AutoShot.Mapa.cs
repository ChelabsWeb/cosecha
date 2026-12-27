// Las mediciones del mapa grande (ROADMAP §9, tanda G5). Tres corridas; cada una deja un .csv en la carpeta.
//  · -autoshot-mapa C:/carpeta: un bot de punta a punta y del medio de cada corral al pistaccio más cercano, ida y vuelta, a
//    pie, en bici y en cuatri; el circuito del acoplado (salir, volcar, volver a estacionar); y el plano visto de arriba.
//  · -autoshot-mapa-peones: cuántas plantas por segundo corta cada empleado en cada corral y en qué se le va el tiempo.
//  · -autoshot-mapa-fps: los cuadros por segundo a lo largo de todo el camino, con todo comprado, para encontrar el peor lugar.
// Las dos primeras corren con paso de tiempo fijo y sin dibujar: tardan menos y dan siempre lo mismo.
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Cosecha
{
    public sealed partial class AutoShot
    {
        const float MapaPaso = 1f / 40f;
        static string N(float v) => v.ToString("0.000", CultureInfo.InvariantCulture);
        static Vector2 Pies(Game g) { var p = g.player.transform.position; return new Vector2(p.x, p.z); }

        // Reloj fijo y cámaras apagadas (o todo como siempre).
        static void Rapido(Game g, bool si)
        {
            Time.captureDeltaTime = si ? MapaPaso : 0;
            foreach (var c in g.player.cam.GetComponentsInChildren<Camera>(true)) c.enabled = !si;
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
        }

        // Una partida por la mitad, sin deuda ni avisos que frenen el juego.
        static void MapaPartida(Game g)
        {
            var S = g.S; S.tutoFuera = true;
            foreach (var k in new[] { "guantes", "bolso", "tijeras", "podar", "justo", "carret", "aspi", "boq", "carre", Vehiculos.Bici, Vehiculos.Cuatri }) S.Give(k);
            S.cuotas = Deuda.Cuotas; S.sold = 9000; S.earned = 90000; S.metas = Metas.Cuantas; S.mayor = 2; S.SetLv("rinde", 1);
            for (int c = 0; c < Razas.Count; c++) S.plantas[c] = Economy.PlantasMax;
            g.AdminMadurar(); g.AdminPlata(0);
        }

        // Va punto por punto apretando W y mirando al que sigue. 'pasa' es a cuánto da por pasado uno del medio; al último
        // llega a 'cerca'. Devuelve los segundos, o -1 si no llegó.
        IEnumerator Andar(Game g, Vector2[] ruta, float pasa, float cerca, float tope, System.Action<float> listo)
        {
            float t = 0, trabado = 0, desvio = 0, lado = 1; int i = 0; var antes = Pies(g);
            while (t < tope)
            {
                if (g.Paused) g.SetPaused(false);
                var d = ruta[i] - Pies(g);
                if (d.magnitude < (i == ruta.Length - 1 ? cerca : pasa))
                {
                    if (++i == ruta.Length) { g.player.forzarPaso = Vector2.zero; listo(t); yield break; }
                    continue;
                }
                g.player.yaw = Mathf.Atan2(d.x, d.y); g.player.pitch = -0.1f;
                // rodando afloja donde aflojaría cualquiera: antes de una curva cerrada, al llegar y con la trompa para otro lado
                float w = 1;
                if (g.Rodando)
                {
                    float v = Economy.Speed(g.S.Lv("zap")) * Vehiculos.VelMult(g.EnVehiculo), curva = 1;
                    if (i < ruta.Length - 1) curva = Mathf.Clamp01(Vector2.Angle(d, ruta[i + 1] - ruta[i]) / 90f);
                    float torcido = Mathf.Abs(Mathf.DeltaAngle(g.player.marcha.rumbo * Mathf.Rad2Deg, g.player.yaw * Mathf.Rad2Deg));
                    w = Mathf.Lerp(1, Mathf.Clamp(d.magnitude / (v * 0.9f), 0.25f, 1f), curva);
                    if (torcido > 35f) w = Mathf.Min(w, 0.4f);
                }
                // de a pie, si algo lo frena (un pilar, el pizarrón, el cuatri estacionado) lo esquiva de costado
                bool pie = !g.Rodando;
                g.player.forzarPaso = desvio > 0 ? new Vector2(lado, 0.15f) : new Vector2(0, w);
                yield return null; t += Time.deltaTime;
                var ahora = Pies(g); float real = (ahora - antes).magnitude / Mathf.Max(Time.deltaTime, 1e-4f); antes = ahora;
                if (desvio > 0) desvio -= Time.deltaTime;
                else { trabado = pie && real < 1.2f ? trabado + Time.deltaTime : 0; if (trabado > 0.3f) { trabado = 0; desvio = 0.5f; lado = -lado; } }
            }
            g.player.forzarPaso = Vector2.zero; listo(-1);
        }

        void MapaParar(Game g, Vehiculo v, Vector2 p, float rumbo)
        {
            if (g.Rodando) g.Bajarse();
            // los que no se usan, lejos: uno estacionado en el medio del camino o de la entrada no deja pasar
            if (v != Vehiculo.Bici) g.vehiculos.Estacionar(Vehiculo.Bici, new Vector2(29f, -3f), 0, false);
            if (v != Vehiculo.Cuatri) g.vehiculos.Estacionar(Vehiculo.Cuatri, new Vector2(29f, 8f), 0, false);
            if (v != Vehiculo.Ninguno) { g.vehiculos.Estacionar(v, p, rumbo, false); g.Subirse(v); }
            g.player.Teleport(new Vector3(p.x, GroundShape.Height(p.x, p.y) + 0.05f, p.y), rumbo, 0);
            g.player.marcha.rumbo = rumbo; g.player.marcha.rapidez = 0; g.player.forzarPaso = Vector2.zero;
            if (v == Vehiculo.Cuatri && g.HayAcoplado) g.vehiculos.acoplado.Enderezar(g.vehiculos.cuatri);
        }

        static string NombreDe(Vehiculo v) => v == Vehiculo.Ninguno ? "a pie" : v == Vehiculo.Bici ? "bici" : "cuatri";
        // La boca más cercana al corral y el punto del camino a su altura.
        static Vector2 BocaDe(Game g, int c)
        {
            var q = Corrales.CentroDe(c); var b = g.TolvaPara(new Vector3(q.x, 0, q.y)); return new Vector2(b.x, b.z);
        }

        IEnumerator MapaViajes(Game g)
        {
            void Roto(string que) => Debug.LogError("[Cosecha] RECORRIDO ROTO autoshot-mapa: " + que);
            var S = g.S; var vv = g.vehiculos; var sb = new StringBuilder("que,corral,como,boca,metros,segundos,simulador\n");
            void L(string que, int c, string como, string boca, float m, float seg, float sim)
            {
                sb.AppendLine($"{que},{c + 1},{como},{boca},{N(m)},{N(seg)},{N(sim)}");
                Debug.Log($"[Cosecha] Mapa: {que} · corral {c + 1} · {como} · {boca}: {m:0} m en {seg:0.0} s (el simulador cuenta {sim:0.0})");
                if (seg < 0) Roto($"{que}, corral {c + 1}, {como}: no llegó, quedó en {g.player.transform.position:F1}");
            }
            g.SetPaused(false); MapaPartida(g);
            yield return new WaitForSeconds(1.5f);
            Rapido(g, true);
            var modos = new[] { Vehiculo.Ninguno, Vehiculo.Bici, Vehiculo.Cuatri };

            // 1) de punta a punta, con las primeras zapatillas y con las mejores
            foreach (int zap in new[] { 0, 5 })
            {
                S.SetLv("zap", zap);
                foreach (var v in modos)
                {
                    var a = new Vector2(0, -5.5f); var b = Mapa.Final;
                    MapaParar(g, v, a, 0);
                    float seg = -1; yield return Andar(g, new[] { b }, 1, 1.2f, 90, t => seg = t);
                    float m = Vector2.Distance(a, b);
                    L("punta a punta zap " + zap, 0, NombreDe(v), "-", m, seg, m / (Economy.Speed(zap) * Vehiculos.VelMult(v)));
                }
            }

            // 2) del medio del corral al pistaccio y de vuelta, con el tanque lleno para tirar
            S.SetLv("zap", 2);
            float vel = Economy.Speed(2);
            foreach (bool fondo in new[] { false, true })
            {
                if (fondo) S.Give(Tolvas.Item);
                for (int c = 0; c < Razas.Count; c++)
                {
                    if (fondo && c < 2) continue;
                    var q = Corrales.CentroDe(c); var bo = BocaDe(g, c); var tr = Corrales.Tranquera(c); float h = Corrales.HaciaCamino(c);
                    var afuera = tr + new Vector2(h * 1.6f, 0); var previo = new Vector2(0, bo.y + Mathf.Sign(q.y - bo.y) * 5f); var frente = bo + (previo - bo).normalized * 2.4f;
                    foreach (var v in modos)
                    {
                        float ida = 0, vuelta = 0, tiro = 0, uno = 0;
                        MapaParar(g, Vehiculo.Ninguno, q, 0);
                        g.VaciarTanque(); g.LimpiarSueltos();
                        // la bici espera en la tranquera: hasta ahí, a pie
                        if (v == Vehiculo.Bici)
                        {
                            float rumbo = bo.y > tr.y ? 0 : Mathf.PI;
                            var dondeBici = afuera;
                            vv.Estacionar(Vehiculo.Bici, dondeBici, rumbo, false);
                            yield return Andar(g, new[] { tr - new Vector2(h * 0.6f, 0), afuera }, 0.8f, 1.6f, 40, t => ida = t);
                            g.Subirse(v);
                            if (ida >= 0) { yield return Andar(g, new[] { previo, frente }, 2, 1f, 90, t => uno = t); ida = uno < 0 ? -1 : ida + uno; }
                        }
                        else
                        {
                            if (v == Vehiculo.Cuatri) MapaParar(g, v, q, Mathf.Atan2(h, 0));
                            yield return Andar(g, new[] { tr - new Vector2(h * 1.5f, 0), afuera, previo, frente }, v == Vehiculo.Cuatri ? 1.6f : 0.7f, 1f, 60 + 60 * (v == 0 ? 1 : 0), t => ida = t);
                        }
                        // el tiro: mirando la boca hasta quedar sin nada
                        g.TankAdd(c, Economy.Capacity(S));
                        var hop = g.TolvaPara(g.player.transform.position); var ojo = g.player.transform.position + Vector3.up * g.player.eyeHeight;
                        var dd = hop + Vector3.up * 0.5f - ojo; g.player.yaw = Mathf.Atan2(dd.x, dd.z); g.player.pitch = Mathf.Atan2(dd.y, new Vector2(dd.x, dd.z).magnitude);
                        g.forzarTiro = true;
                        while (S.bag > 0 && tiro < 30) { yield return null; tiro += Time.deltaTime; }
                        g.forzarTiro = false;
                        if (S.bag > 0) Roto($"corral {c + 1} {NombreDe(v)}: no pudo tirar, quedan {S.bag}");
                        if (v == Vehiculo.Bici)
                        {
                            yield return Andar(g, new[] { previo, afuera }, 2, 1.5f, 90, t => vuelta = t);
                            g.Bajarse(); yield return null;
                            if (vuelta >= 0) { yield return Andar(g, new[] { afuera, tr - new Vector2(h * 0.6f, 0), q }, 1.2f, 1f, 40, t => uno = t); vuelta = uno < 0 ? -1 : vuelta + uno; }
                        }
                        else yield return Andar(g, new[] { previo, new Vector2(0, tr.y + Mathf.Sign(bo.y - tr.y) * 3f), tr, q }, 1.8f, 1.4f, 120, t => vuelta = t);
                        float m = Vector2.Distance(q, bo);
                        L("ida y vuelta", c, NombreDe(v), bo.y > 0 ? "camino" : "club", 2 * m, ida < 0 || vuelta < 0 ? -1 : ida + vuelta, 2 * m / (vel * Vehiculos.VelMult(v)));
                        L("tirar el tanque", c, NombreDe(v), bo.y > 0 ? "camino" : "club", 0, tiro, Mathf.Ceil(Economy.Capacity(S) / (float)Economy.Junta(S)) / 30f);
                    }
                }
            }

            // 3) el circuito del acoplado: del medio del corral al cuatri, a volcar 5.000 y otra vez al medio del corral
            S.Give(Acoplado.Item); vv.Sync(S, false, false);
            for (int c = Bahias.Primera; c < Razas.Count; c++)
            {
                var q = Corrales.CentroDe(c); var tr = Corrales.Tranquera(c); float h = Corrales.HaciaCamino(c); var bo = BocaDe(g, c);
                var lugar = Bahias.Lugar(c, Vehiculo.Cuatri); float rumbo = Bahias.Rumbo(c), partes = 0; bool mal = false; var detalle = new StringBuilder();
                IEnumerator Tramo(string n, Vector2[] ruta, float pasa, float cerca)
                {
                    float seg = -1; yield return Andar(g, ruta, pasa, cerca, 90, t => seg = t);
                    if (seg < 0) { mal = true; Roto($"acoplado, corral {c + 1}, {n}: no llegó, quedó en {g.player.transform.position:F1}"); }
                    partes += Mathf.Max(0, seg); detalle.Append($"{n} {seg:0.0} · ");
                }
                if (g.Rodando) g.Bajarse();
                MapaParar(g, Vehiculo.Ninguno, q, 0); g.LimpiarSueltos();
                Acoplado.Vaciar(S); vv.Estacionar(Vehiculo.Cuatri, lugar, rumbo, false); g.AcopladoPoner(c, Acoplado.Cap);
                yield return Tramo("hasta el cuatri", new[] { tr, lugar }, 1f, Vehiculos.Alcance - 0.2f);
                g.Subirse(Vehiculo.Cuatri);
                // para volcar hay que quedar con la caja a menos de 7,5 m de la boca: pasa por al lado
                float dz = Mathf.Sign(bo.y - lugar.y);
                yield return Tramo("ir", new[] { new Vector2(0, lugar.y + dz * 7), new Vector2(Mathf.Clamp(bo.x, -1, 1) * 0.5f, bo.y - dz * 2.5f) }, 2.5f, 1.8f);
                float espera = 0, volcar = 0;
                while (!g.PuedeVolcar && espera < 4) { yield return null; espera += Time.deltaTime; }
                if (!g.PuedeVolcar) { mal = true; Roto($"acoplado, corral {c + 1}: no puede volcar desde {g.player.transform.position:F1}"); }
                g.forzarTiro = true; yield return null; yield return null; g.forzarTiro = false;
                while ((S.acoN > 0 || g.VolcadoAhora.Activo) && volcar < 20) { yield return null; volcar += Time.deltaTime; }
                partes += volcar + espera; detalle.Append($"volcar {volcar + espera:0.0} · ");
                // vuelve, da la vuelta por el camino y lo deja mirando otra vez para el pistaccio
                yield return Tramo("volver", new[] { new Vector2(-h * 1.2f, bo.y - dz * 9f), new Vector2(-h * 1.2f, lugar.y - dz * 6.5f), new Vector2(lugar.x, lugar.y - dz * 3.6f), lugar }, 2.2f, 1.2f);
                float torcido = Mathf.Abs(Mathf.DeltaAngle(g.player.marcha.rumbo * Mathf.Rad2Deg, rumbo * Mathf.Rad2Deg));
                g.Bajarse(); yield return null;
                yield return Tramo("al corral", new[] { tr, q }, 1f, 1f);
                float m = Vector2.Distance(q, bo);
                L("acoplado", c, "cuatri", bo.y > 0 ? "camino" : "club", 2 * m, mal ? -1 : partes, 2 * m / (vel * Vehiculos.VelCuatri) + 8f);
                Debug.Log($"[Cosecha] Mapa: acoplado, corral {c + 1}: {detalle}quedó torcido {torcido:0}°");
            }
            if (g.Rodando) g.Bajarse();
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "viajes.csv"), sb.ToString());

            // 4) el plano: el mapa entero acostado (el norte a la derecha) y en tres partes
            Rapido(g, false);
            ChacraMirar(g, new Vector2(0, 100), new Vector2(0, 120));
            {
                var c = g.player.cam; var cam = c.transform; var padre = cam.parent;
                cam.SetParent(null, true);
                foreach (var otra in FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (otra != c) otra.enabled = false;
                if (g.viewModel) g.viewModel.gameObject.SetActive(false);
                if (g.hud) g.hud.gameObject.SetActive(false);
                bool niebla = RenderSettings.fog; RenderSettings.fog = false; c.orthographic = true; c.farClipPlane = 400;
                IEnumerator Plano(string n, float z, float alto, float mitad)
                {
                    c.orthographicSize = mitad; cam.position = new Vector3(0, alto, z); cam.rotation = Quaternion.LookRotation(Vector3.down, Vector3.left);
                    yield return new WaitForSeconds(0.8f); yield return Shot(n);
                }
                float ancho = (float)Screen.width / Screen.height;
                yield return Plano("mapa_01_entero", 106f, 120f, 262f / 2 / ancho);
                yield return Plano("mapa_02_sur", 22f, 90f, 88f / 2 / ancho);
                yield return Plano("mapa_03_medio", 106f, 90f, 88f / 2 / ancho);
                yield return Plano("mapa_04_norte", 190f, 90f, 88f / 2 / ancho);
                c.orthographic = false; RenderSettings.fog = niebla;
                cam.position = new Vector3(-46f, 46f, -34f); cam.rotation = Quaternion.LookRotation(new Vector3(0, 0, 70f) - cam.position);
                yield return new WaitForSeconds(0.8f); yield return Shot("mapa_05_vuelo_desde_el_sur");
                cam.position = new Vector3(42f, 40f, 250f); cam.rotation = Quaternion.LookRotation(new Vector3(0, 0, 150f) - cam.position);
                yield return new WaitForSeconds(0.8f); yield return Shot("mapa_06_vuelo_desde_el_norte");
                cam.SetParent(padre, false); cam.localPosition = Vector3.zero; cam.localRotation = Quaternion.identity;
            }
            Application.Quit();
        }

        // Los siete empleados, todos en el mismo corral, con el rebrote al máximo para que no les falten plantas.
        IEnumerator MapaPeones(Game g)
        {
            const float Calienta = 15f, Mide = 120f;
            var S = g.S; var vv = g.vehiculos; var sb = new StringBuilder("corral,boca,metros,empleado,plantas,viajes,segundos");
            int fases = 0;
            g.SetPaused(false); MapaPartida(g);
            S.SetLv("fert", 6); S.SetLv("emp", Peones.Plantel.Length); g.cuadrilla.Sync(g, false);
            fases = g.cuadrilla.De(0).EnFase.Length;
            for (int f = 0; f < fases; f++) sb.Append("," + Peon.FaseNombre(f));
            sb.AppendLine();
            yield return new WaitForSeconds(1f);
            ChacraMirar(g, new Vector2(0, -5.5f), new Vector2(0, 20));
            Rapido(g, true);
            var casos = new List<(int c, int boca)>();   // boca: 0 = solo el club, 1 = también el del camino, 2 = el acoplado al lado
            foreach (int c in new[] { 0, 1, 2, 3, 4, 5 }) casos.Add((c, 0));
            foreach (int c in new[] { 2, 3, 4, 5 }) casos.Add((c, 1));
            foreach (int c in new[] { 2, 5 }) casos.Add((c, 2));
            foreach (var (c, boca) in casos)
            {
                if (boca >= 1) S.Give(Tolvas.Item);
                if (boca == 2) { S.Give(Acoplado.Item); vv.Sync(S, false, false); vv.Estacionar(Vehiculo.Cuatri, Bahias.Lugar(c, Vehiculo.Cuatri), Bahias.Rumbo(c), false); }
                Acoplado.Vaciar(S); g.AdminMadurar();
                int n = g.cuadrilla.Contratados;
                for (int i = 0; i < n; i++)
                {
                    var p = g.cuadrilla.De(i); Peones.Asignar(S, i, c);
                    var q = Corrales.CentroDe(c) + new Vector2(i * 2 - 6, 0);
                    p.Posar(new Vector3(q.x, GroundShape.Height(q.x, q.y), q.y), Vector3.zero); p.Seguir();
                }
                var antes = new (int cortadas, int viajes, float[] f)[n];
                for (float t = 0; t < Calienta; t += Time.deltaTime) { if (g.Paused) g.SetPaused(false); yield return null; }
                for (int i = 0; i < n; i++) { var p = g.cuadrilla.De(i); antes[i] = (p.Cortadas, p.Viajes + p.Tiros, (float[])p.EnFase.Clone()); }
                float seg = 0;
                while (seg < Mide)
                {
                    if (g.Paused) g.SetPaused(false);
                    if (Acoplado.Carga(S) > Acoplado.Cap - 800) Acoplado.Vaciar(S);
                    yield return null; seg += Time.deltaTime;
                }
                var desde = Corrales.CentroDe(c); var b = g.DescargaPara(new Vector3(desde.x, 0, desde.y));
                float m = Vector2.Distance(desde, new Vector2(b.x, b.z)); int total = 0;
                string como = boca == 2 ? "acoplado" : b.z > 0 ? "camino" : "club";
                for (int i = 0; i < n; i++)
                {
                    var p = g.cuadrilla.De(i); int k = p.Cortadas - antes[i].cortadas; total += k;
                    sb.Append($"{c + 1},{como},{N(m)},{p.Nombre},{k},{p.Viajes + p.Tiros - antes[i].viajes},{N(seg)}");
                    for (int f = 0; f < fases; f++) sb.Append("," + N(p.EnFase[f] - antes[i].f[f]));
                    sb.AppendLine();
                }
                Debug.Log($"[Cosecha] Mapa: empleados en el corral {c + 1} ({como}, {m:0} m): {total / seg:0.00} plantas por segundo entre los {n}");
                if (total == 0) Debug.LogError($"[Cosecha] RECORRIDO ROTO autoshot-mapa-peones: nadie cortó nada en el corral {c + 1}");
            }
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "peones.csv"), sb.ToString());
            Application.Quit();
        }

        // El camino entero mirando al norte y al sur, los seis corrales y la plaza, con todo comprado y los siete empleados.
        IEnumerator MapaFps(Game g)
        {
            g.SetPaused(false); ChacraLlena(g);
            var S = g.S; S.cuotas = Deuda.Cuotas; S.metas = Metas.Cuantas;
            foreach (var k in new[] { Vehiculos.Bici, Vehiculos.Cuatri, Acoplado.Item, Tolvas.Item, "dron" }) S.Give(k);
            S.SetLv("emp", Peones.Plantel.Length); g.cuadrilla.Sync(g, false); g.vehiculos.Sync(S, false, false);
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            yield return new WaitForSeconds(2f);
            var lugares = new List<(string n, Vector2 desde, Vector2 hacia)>();
            for (float z = -5; z <= 216; z += 13)
            {
                lugares.Add(($"camino z {z:0} al norte", new Vector2(0, z), new Vector2(0, z + 50)));
                lugares.Add(($"camino z {z:0} al sur", new Vector2(0, z), new Vector2(0, z - 50)));
            }
            for (int c = 0; c < Razas.Count; c++)
            {
                var q = Corrales.CentroDe(c); float h = Corrales.HaciaCamino(c), s = c < 3 ? 1 : -1;
                lugares.Add(($"corral {c + 1} cruzado", q + new Vector2(-h * 9f, -s * 9f), q + new Vector2(h * 30f, s * 60f)));
            }
            lugares.Add(("plaza al norte", new Vector2(13f, 2f), new Vector2(0, 60f)));
            lugares.Add(("plaza al club", new Vector2(8f, 26f), new Vector2(0, -9f)));
            lugares.Add(("borde al corral 3", new Vector2(28f, 60f), Corrales.CentroDe(2)));
            var medido = new List<(string n, float fps, float bajo, float ms, Vector2 desde, Vector2 hacia)>();
            foreach (var (n, desde, hacia) in lugares)
            {
                ChacraMirar(g, desde, hacia);
                yield return new WaitForSeconds(1f);
                if (g.Paused) g.SetPaused(false);
                float fps = 0, bajo = 0, ms = 0; yield return Medir(1.6f, (a, b, x) => { fps = a; bajo = b; ms = x; });
                medido.Add((n, fps, bajo, ms, desde, hacia));
            }
            var sb = new StringBuilder("lugar,x,z,fps,bajo,ms\n"); float suma = 0;
            foreach (var m in medido) { sb.AppendLine($"{m.n},{N(m.desde.x)},{N(m.desde.y)},{N(m.fps)},{N(m.bajo)},{N(m.ms)}"); suma += m.fps; }
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "fps.csv"), sb.ToString());
            medido.Sort((a, b) => a.fps.CompareTo(b.fps));
            Debug.Log($"[Cosecha] Mapa: {medido.Count} lugares, promedio {suma / medido.Count:0.0} cuadros por segundo");
            // los tres peores, otra vez y más largo, con su foto
            for (int i = 0; i < 3; i++)
            {
                var m = medido[i]; ChacraMirar(g, m.desde, m.hacia); yield return new WaitForSeconds(1.5f);
                float fps = 0, bajo = 0; yield return Medir(5f, (a, b, x) => { fps = a; bajo = b; });
                Debug.Log($"[Cosecha] Mapa: peor {i + 1}: {m.n}, {fps:0.0} cuadros por segundo (el 1 % más lento {bajo:0.0}; en la primera vuelta {m.fps:0.0})");
                yield return Shot($"fps_peor_{i + 1}");
            }
            Application.Quit();
        }
    }
}
