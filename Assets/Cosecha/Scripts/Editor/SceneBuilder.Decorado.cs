// Línea cueva (vuelta 2): el vestido de las dos galerías con el kit de arte (CuevaKit_*.fbx, cueva_kit.py), el piso
// repintado (tierra pisada en los senderos, humedad al lado de los charcos), las goteras y los murciélagos.
// Nada de esto cambia el juego: no toca la plata, las plantas ni los hongos.
// Las piezas se apoyan tirando rayos contra los triángulos de la roca (no contra la física, que en el editor sin
// jugar no es de fiar) y al final se funden por zona y por material: quedan pocas cosas para dibujar.
// Los lugares, con nombre: en las macetas, el paso apuntalado, el rincón de los cristales, el desvío viejo, la
// gotera grande y el rincón de los murciélagos; en los hongos, las raíces del pozo, los cristales celestes y las
// columnas. Las medidas van en metros desde el eje del pozo, como en cueva.py y en CuevaAdorno.cs.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cosecha.EditorTools
{
    public static partial class SceneBuilder
    {
        const string KitCueva = Models + "CuevaKit_";

        // Triángulos en el mundo, para tirar rayos.
        sealed class Triangulos
        {
            readonly List<Vector3> v = new List<Vector3>();
            public int N => v.Count / 3;
            // (Los trozos de roca se llaman Cueva_CuevaRoca_<i>: CreateAsset les pone el nombre del archivo, por eso se buscan con Contains.)
            // Solo los triángulos que tocan la franja de alturas y0..y1 (lo demás es el pozo, 60 m de roca que no hace falta).
            public void Sumar(Transform raiz, System.Func<Transform, bool> cual, float y0, float y1)
            {
                foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!mf.sharedMesh || !cual(mf.transform)) continue;
                    var vs = mf.sharedMesh.vertices; var ts = mf.sharedMesh.triangles; var m = mf.transform.localToWorldMatrix;
                    for (int i = 0; i + 2 < ts.Length; i += 3)
                    {
                        Vector3 a = m.MultiplyPoint3x4(vs[ts[i]]), b = m.MultiplyPoint3x4(vs[ts[i + 1]]), c = m.MultiplyPoint3x4(vs[ts[i + 2]]);
                        if (Mathf.Max(a.y, Mathf.Max(b.y, c.y)) < y0 || Mathf.Min(a.y, Mathf.Min(b.y, c.y)) > y1) continue;
                        v.Add(a); v.Add(b); v.Add(c);
                    }
                }
            }
            // El primer triángulo que toca el rayo (de cualquiera de las dos caras). n mira hacia de donde viene el rayo.
            public bool Rayo(Vector3 o, Vector3 d, float max, out Vector3 p, out Vector3 n)
            {
                float mejor = max; bool hay = false; n = -d;
                for (int i = 0; i < v.Count; i += 3)
                {
                    Vector3 a = v[i], e1 = v[i + 1] - a, e2 = v[i + 2] - a;
                    var h = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, h);
                    if (det > -1e-7f && det < 1e-7f) continue;
                    float f = 1f / det; var s = o - a; float u = f * Vector3.Dot(s, h);
                    if (u < 0 || u > 1) continue;
                    var q = Vector3.Cross(s, e1); float w = f * Vector3.Dot(d, q);
                    if (w < 0 || u + w > 1) continue;
                    float t = f * Vector3.Dot(e2, q);
                    if (t > 1e-4f && t < mejor) { mejor = t; hay = true; n = Vector3.Cross(e1, e2).normalized; }
                }
                p = o + d * mejor;
                if (hay && Vector3.Dot(n, d) > 0) n = -n;
                return hay;
            }
        }

        // El que pone las piezas en una galería.
        sealed class Vestidor
        {
            public string nombre;
            public Transform raiz;
            public Vector3 pozo;                       // el eje del pozo a la altura del piso de esta galería
            public Triangulos roca, cosas;             // la roca y el piso; lo que ya había apoyado
            public Via via;
            public readonly List<Vector3> evitar = new List<Vector3>();   // macetas: ni cerca
            public readonly List<Rect> vedado = new List<Rect>();         // canteros (x, z desde el pozo)
            public readonly List<Vector3> geodas = new List<Vector3>();   // en la pared: no taparlas
            public int puestas, salteadas;
            public readonly List<string> avisos = new List<string>();
            static readonly Vector2[] Cinco = { Vector2.zero, new Vector2(0.7f, 0), new Vector2(-0.7f, 0), new Vector2(0, 0.7f), new Vector2(0, -0.7f) };

            public Vector3 En(float x, float z, float alto = 0) => new Vector3(pozo.x + x, pozo.y + alto, pozo.z + z);
            public float Piso(float x, float z) => roca.Rayo(En(x, z, 2.0f), Vector3.down, 5f, out var p, out _) ? p.y : pozo.y;
            public bool Techo(float x, float z, out float y, float radio = 0)
            {
                y = float.MinValue; bool hay = false;
                foreach (var d in Cinco)
                {
                    if (roca.Rayo(En(x + d.x * radio, z + d.y * radio, 1.2f), Vector3.up, 16f, out var p, out _)) { hay = true; y = Mathf.Max(y, p.y); }
                    if (radio <= 0) break;
                }
                return hay;
            }
            GameObject Salta(string pieza, float x, float z, string por) { salteadas++; avisos.Add($"{pieza} en ({x:0.0}, {z:0.0}): {por}"); return null; }

            // Por qué no se puede apoyar ahí algo de radio r (null: se puede). duro: tiene choque, más lejos de la vía.
            public string Estorba(float x, float z, float r, bool duro)
            {
                var p = En(x, z);
                if (via != null && via.Distancia(p) < r + (duro ? 1.25f : 0.75f)) return "pisa la vía";
                foreach (var e in evitar) { float dx = e.x - p.x, dz = e.z - p.z; if (dx * dx + dz * dz < (r + 0.75f) * (r + 0.75f)) return "pisa una maceta"; }
                foreach (var q in vedado) if (x > q.xMin - r && x < q.xMax + r && z > q.yMin - r && z < q.yMax + r) return "pisa un cantero";
                if (cosas != null)
                    foreach (var d in Cinco)
                        if (cosas.Rayo(En(x + d.x * r, z + d.y * r, 2.3f), Vector3.down, 2.2f, out _, out _)) return "ya hay algo ahí";
                return null;
            }

            public GameObject Pone(string pieza, Vector3 donde, float giro, float esc, string modelo = null)
            {
                var go = Place(modelo ?? KitCueva + pieza + ".fbx", donde, giro, esc, raiz, "M_CuevaRoca");
                if (!go) { Salta(pieza, donde.x - pozo.x, donde.z - pozo.z, "falta el modelo"); return null; }
                if (PrefabUtility.IsPartOfPrefabInstance(go)) PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                go.name = pieza;
                puestas++;
                return go;
            }

            // Apoyado en el piso. tumba: lo inclina esos grados (hacia atrás de su giro).
            public GameObject Apoya(string pieza, float x, float z, float giro, float esc = 1, float radio = 0.4f, bool choque = false, bool mirar = true, float tumba = 0, float hundir = 0.03f, string modelo = null)
            {
                if (mirar) { var por = Estorba(x, z, radio * esc, choque); if (por != null) return Salta(pieza, x, z, por); }
                var go = Pone(pieza, new Vector3(pozo.x + x, Piso(x, z) - hundir, pozo.z + z), giro, esc, modelo);
                if (!go) return null;
                if (tumba != 0) go.transform.rotation = Quaternion.AngleAxis(tumba, Quaternion.Euler(0, giro, 0) * Vector3.right) * go.transform.rotation;
                if (choque) Choque(go);
                return go;
            }

            // Colgado del techo. largo: lo que baja la pieza a tamaño 1 (0: no importa); si queda a la altura de la cabeza, no va.
            public GameObject Cuelga(string pieza, float x, float z, float giro, float esc = 1, float largo = 0, float radio = 0.25f, float hundir = 0.05f)
            {
                if (!Techo(x, z, out float y, radio * esc)) return Salta(pieza, x, z, "no hay techo");
                if (largo > 0 && y - largo * esc < Piso(x, z) + 2.25f) return Salta(pieza, x, z, "cuelga muy bajo");
                return Pone(pieza, new Vector3(pozo.x + x, y + hundir, pozo.z + z), giro, esc);
            }

            // La pared que se encuentra saliendo de (x, z) hacia dir, a esa altura. sale: hacia la sala.
            public bool Pared(float x, float z, float alto, Vector2 dir, out Vector3 p, out Vector3 sale)
            {
                var d = new Vector3(dir.x, 0, dir.y).normalized;
                bool hay = roca.Rayo(En(x, z, alto), d, 30f, out p, out var n);
                sale = new Vector3(n.x, 0, n.z); sale = hay && sale.sqrMagnitude > 0.04f ? sale.normalized : -d;
                if (Vector3.Dot(sale, d) > 0) sale = -sale;
                return hay;
            }
            // Pegado a la pared (las piezas de pared salen hacia su +Z).
            public GameObject EnPared(string pieza, float x, float z, float alto, Vector2 dir, float esc = 1, float hundir = 0.04f)
            {
                if (!Pared(x, z, alto, dir, out var p, out var sale)) return Salta(pieza, x, z, "no hay pared");
                foreach (var g in geodas) if ((g - p).sqrMagnitude < 1.3f * 1.3f) return Salta(pieza, x, z, "taparía una geoda");
                return Pone(pieza, p - sale * (hundir * esc), Mathf.Atan2(sale.x, sale.z) * Mathf.Rad2Deg, esc);
            }
            // En el piso, a sep metros de la pared.
            public GameObject Junto(string pieza, float x, float z, Vector2 dir, float sep, float giro, float esc = 1, float radio = 0.4f, bool choque = false)
            {
                if (!Pared(x, z, 0.6f, dir, out var p, out var sale)) return Salta(pieza, x, z, "no hay pared");
                var q = p + sale * sep;
                return Apoya(pieza, q.x - pozo.x, q.z - pozo.z, giro, esc, radio, choque);
            }
            // Una columna de caliza del piso al techo, estirada a lo que haya de alto.
            public GameObject Columna(float x, float z, float giro, float esc = 0.8f)
            {
                if (!Techo(x, z, out float y, 0.3f)) return Salta("Columna", x, z, "no hay techo");
                float alto = y - Piso(x, z);
                if (alto < 2.4f || alto > 6.2f) return Salta("Columna", x, z, $"el techo queda a {alto:0.0} m");
                var go = Apoya("Columna", x, z, giro, esc, 0.6f, true);
                if (!go) return null;
                var eje = go.transform.InverseTransformDirection(Vector3.up);   // cuál de sus ejes es el alto (el FBX puede venir acostado)
                eje = new Vector3(Mathf.Abs(eje.x), Mathf.Abs(eje.y), Mathf.Abs(eje.z));
                float k = (alto + 0.15f) / (4.0f * esc);
                go.transform.localScale = Vector3.Scale(go.transform.localScale, Vector3.one + eje * (k - 1));
                return go;
            }

            public void Choque(GameObject go)
            {
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                    if (mf.sharedMesh && !mf.GetComponent<Collider>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }
            // Los dos postes de un pórtico: un choque finito cada uno (el pórtico entero taparía el paso).
            public void Postes(GameObject portico, float giro, float esc)
            {
                if (!portico) return;
                var lado = Quaternion.Euler(0, giro, 0) * Vector3.right;
                for (int s = -1; s <= 1; s += 2)
                {
                    var c = new GameObject("Poste").AddComponent<CapsuleCollider>(); c.transform.SetParent(raiz, false);
                    c.transform.position = portico.transform.position + lado * (s * 1.76f * esc);
                    c.radius = 0.17f; c.height = 3.0f * esc; c.center = new Vector3(0, 1.5f * esc, 0);
                }
            }
            public void Farol(GameObject portico, string gancho, float giro)
            {
                var g = portico ? PlantField.FindDeep(portico.transform, gancho) : null;
                if (g) Pone("Farol", g.position, giro, 1);
            }
            public static void Pintar(GameObject go, string de, string a)
            {
                var nuevo = MaterialLibrary.Get(a);
                if (!go || !nuevo) return;
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                {
                    var ms = r.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++) if (ms[i] && ms[i].name == de) ms[i] = nuevo;
                    r.sharedMaterials = ms;
                }
            }
        }

        // ------------------------------------------------------------------ todo junto
        static void BuildDecorado(Game game)
        {
            var cv = game.cueva;
            if (!cv) return;
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(KitCueva + "Roca_A.fbx")) { Debug.LogWarning("[Cosecha] Decorado: falta el kit de la cueva (CuevaKit_*.fbx): las galerías quedan peladas"); return; }
            var raiz = new GameObject("Decorado").transform; raiz.SetParent(cv.transform, false);
            raiz.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var vivos = new GameObject("Vivos").transform; vivos.SetParent(raiz, false);
            var gotas = new List<(Vector3 techo, Vector3 piso)>();
            var bichos = new List<(Vector3 percha, Vector3 centro, float radio)>();

            // ---------- las macetas ----------
            var hv = game.hongos;
            bool DeMacetas(Transform t) => (!hv || !t.IsChildOf(hv.transform)) && !t.IsChildOf(raiz);
            var m = new Vestidor { nombre = "Macetas", pozo = new Vector3(cv.Centro.x, cv.suelo - Cueva.Hondo, cv.Centro.z), roca = new Triangulos(), cosas = new Triangulos() };
            m.raiz = new GameObject("Macetas").transform; m.raiz.SetParent(raiz, false);
            m.roca.Sumar(cv.transform, t => DeMacetas(t) && (t.name.Contains("CuevaRoca_") || t.name.Contains("CuevaPiso_")), m.pozo.y - 2f, m.pozo.y + 18f);
            m.cosas.Sumar(cv.transform, t => DeMacetas(t) && !t.name.Contains("CuevaRoca_") && !t.name.Contains("CuevaPiso_"), m.pozo.y - 0.5f, m.pozo.y + 2.4f);
            if (game.vagoneta && game.vagoneta.marcas != null) m.via = new Via(game.vagoneta.marcas);
            if (cv.macetas != null) foreach (var t in cv.macetas) if (t) m.evitar.Add(t.position);
            if (game.geodas && game.geodas.enteras != null) foreach (var t in game.geodas.enteras) if (t) m.geodas.Add(t.position);
            var luzM = DecorarMacetas(m, gotas, bichos);
            PintarPiso(cv.transform, "CuevaPiso_", m, DeMacetas, CuevaAdorno.PisadoMacetas, CuevaAdorno.CharcosMacetas, CuevaAdorno.TintePisado, CuevaAdorno.TinteMojado);
            int fundidasM = Fundir(m.raiz, "Macetas");
            SumarLuces(ref cv.luces, ref cv.lucesBase, luzM);
            Informe(m, fundidasM);

            // ---------- los hongos ----------
            if (hv)
            {
                var h = new Vestidor { nombre = "Hongos", pozo = new Vector3(cv.Centro.x, hv.PisoY, cv.Centro.z), roca = new Triangulos(), cosas = new Triangulos() };
                h.raiz = new GameObject("Hongos").transform; h.raiz.SetParent(raiz, false);
                h.roca.Sumar(hv.transform, t => t.name.Contains("HongosRoca_") || t.name.Contains("HongosPiso_"), h.pozo.y - 2f, h.pozo.y + 18f);
                h.cosas.Sumar(hv.transform, t => !t.name.Contains("HongosRoca_") && !t.name.Contains("HongosPiso_"), h.pozo.y - 0.5f, h.pozo.y + 2.4f);
                foreach (var z in ZonaHongos) h.vedado.Add(new Rect(z.x - 4.1f, z.y - 2.6f, 8.2f, 5.2f));
                h.vedado.Add(new Rect(-2.4f, -2.4f, 4.8f, 7.6f));   // la parada y su tablero
                var viejos = new List<Vector3>();
                foreach (var t in Marcas(hv.transform, "LuzCharco")) viejos.Add(new Vector3(t.position.x - h.pozo.x, t.position.z - h.pozo.z, 2.0f));
                var luzH = DecorarHongos(h, viejos, gotas, bichos);
                var charcos = new List<Vector3>(viejos); charcos.AddRange(CuevaAdorno.CharcosHongos);
                PintarPiso(hv.transform, "HongosPiso_", h, t => true, CuevaAdorno.PisadoHongos, charcos.ToArray(), CuevaAdorno.TintePisadoHongos, CuevaAdorno.TinteMojadoHongos);
                int fundidasH = Fundir(h.raiz, "Hongos");
                SumarLuces(ref hv.luces, ref hv.lucesBase, luzH);
                Informe(h, fundidasH);
            }

            // ---------- lo que se mueve ----------
            var gv = vivos.gameObject.AddComponent<GoterasVista>();
            gv.techo = new Vector3[gotas.Count]; gv.piso = new Vector3[gotas.Count]; gv.gotas = new Transform[gotas.Count];
            var mGota = MaterialLibrary.Get("M_Gota");
            for (int i = 0; i < gotas.Count; i++)
            {
                gv.techo[i] = gotas[i].techo; gv.piso[i] = gotas[i].piso;
                var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); g.name = "Gota_" + i; g.transform.SetParent(vivos, false);
                Object.DestroyImmediate(g.GetComponent<Collider>());
                g.transform.position = gotas[i].techo; g.transform.localScale = new Vector3(0.05f, 0.11f, 0.05f);
                var r = g.GetComponent<MeshRenderer>(); if (mGota) r.sharedMaterial = mGota;
                r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off;
                g.SetActive(false);
                gv.gotas[i] = g.transform;
            }
            game.goteras = gv;

            var mv = vivos.gameObject.AddComponent<MurcielagosVista>();
            mv.alas = new[] { MallaMurcielago("Murcielago_Arriba", 48f), MallaMurcielago("Murcielago_Medio", 6f), MallaMurcielago("Murcielago_Abajo", -38f) };
            mv.colgado = MallaMurcielagoColgado();
            mv.bichos = new Transform[bichos.Count]; mv.percha = new Vector3[bichos.Count]; mv.centro = new Vector3[bichos.Count]; mv.radio = new float[bichos.Count];
            var mBicho = MaterialLibrary.Get("M_Murcielago");
            for (int i = 0; i < bichos.Count; i++)
            {
                var b = new GameObject("Murcielago_" + i); b.transform.SetParent(vivos, false);
                b.transform.SetPositionAndRotation(bichos[i].percha, Quaternion.Euler(0, i * 67f, 0));
                b.transform.localScale = Vector3.one * 1.5f;   // a siete metros, de tamaño real no se veían
                b.AddComponent<MeshFilter>().sharedMesh = mv.colgado;
                var r = b.AddComponent<MeshRenderer>(); r.sharedMaterial = mBicho;
                r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off;
                mv.bichos[i] = b.transform; mv.percha[i] = bichos[i].percha; mv.centro[i] = bichos[i].centro; mv.radio[i] = bichos[i].radio;
            }
            game.murcielagos = mv;
            Debug.Log($"[Cosecha] Decorado: {gotas.Count} goteras y {bichos.Count} murciélagos");
        }

        static void Informe(Vestidor v, int fundidas)
        {
            Debug.Log($"[Cosecha] Decorado de {v.nombre}: {v.puestas} piezas del kit en {fundidas} mallas fundidas, {v.salteadas} que no entraron; rayos contra {v.roca.N} triángulos de roca y {v.cosas.N} de cosas" +
                      (v.avisos.Count > 0 ? "\n  " + string.Join("\n  ", v.avisos) : ""));
        }

        static void SumarLuces(ref Light[] luces, ref float[] bases, List<Light> nuevas)
        {
            if (nuevas == null || nuevas.Count == 0) return;
            var l = new List<Light>(luces ?? new Light[0]); l.AddRange(nuevas);
            luces = l.ToArray(); bases = new float[luces.Length];
            for (int i = 0; i < luces.Length; i++) bases[i] = luces[i].intensity;
        }

        static Light LuzDeAdorno(Vestidor v, string nombre, Vector3 donde, Color c, float alcance, float fuerza)
        {
            var l = new GameObject(nombre).AddComponent<Light>(); l.transform.SetParent(v.raiz.parent, false); l.transform.position = donde;
            l.type = LightType.Point; l.color = c; l.range = alcance; l.intensity = fuerza; l.shadows = LightShadows.None; l.enabled = false;
            return l;
        }

        // Un charco del kit con su gotera: la estalactita de la que cae y dónde pega.
        static void CharcoConGotera(Vestidor v, Vector3 c, int i, List<(Vector3, Vector3)> gotas)
        {
            if (!v.Apoya("Charco", c.x, c.y, i * 47f, c.z, 0.8f, false, true, 0, -0.012f)) return;
            Gotera(v, c.x, c.y, i, gotas);
        }
        static void Gotera(Vestidor v, float x, float z, int i, List<(Vector3, Vector3)> gotas)
        {
            string pieza = i % 3 == 0 ? "Estalactita_C" : "Estalactita_B"; float largo = i % 3 == 0 ? 2.5f : 1.4f, esc = i % 3 == 0 ? 0.8f : 1f;
            var e = v.Cuelga(pieza, x, z, i * 71f, esc, largo, 0.3f);
            Vector3 desde;
            if (e) desde = new Vector3(e.transform.position.x, e.transform.position.y - 0.05f - largo * esc, e.transform.position.z);
            else if (v.Techo(x, z, out float y)) desde = new Vector3(v.pozo.x + x, y - 0.03f, v.pozo.z + z);
            else return;
            gotas.Add((desde, new Vector3(v.pozo.x + x, v.Piso(x, z) + 0.03f, v.pozo.z + z)));
        }

        // Una colonia: n murciélagos colgados cerca de (x, z), que dan vueltas a media altura.
        static void Colonia(Vestidor v, Vector3 c, float radio, float alto, List<(Vector3, Vector3, float)> bichos)
        {
            if (!v.Techo(c.x, c.y, out float techo)) { v.avisos.Add($"colonia en ({c.x:0.0}, {c.y:0.0}): no hay techo"); return; }
            float piso = v.Piso(c.x, c.y);
            var centro = new Vector3(v.pozo.x + c.x, Mathf.Max(piso + 2.9f, Mathf.Min(techo - 1.5f, piso + alto)), v.pozo.z + c.y);
            int n = Mathf.RoundToInt(c.z);
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.4f, r = 0.25f + 0.13f * i;
                float x = c.x + Mathf.Cos(a) * r, z = c.y + Mathf.Sin(a) * r;
                if (!v.Techo(x, z, out float y)) continue;
                bichos.Add((new Vector3(v.pozo.x + x, y - 0.02f, v.pozo.z + z), centro, radio * (0.75f + 0.25f * ((i * 0.37f) % 1f))));
            }
        }

        // Un abanico de piezas de pared alrededor de un rincón: de (x, z) hacia afuera, base ± apertura.
        static void Abanico(Vestidor v, float x, float z, float baseGrados, float paso, float[] altos, System.Func<int, string> pieza, System.Func<int, float> esc, System.Action<GameObject, int> despues = null)
        {
            for (int k = 0; k < altos.Length; k++)
            {
                float a = (baseGrados + (k - (altos.Length - 1) * 0.5f) * paso) * Mathf.Deg2Rad;
                var go = v.EnPared(pieza(k), x, z, altos[k], new Vector2(Mathf.Cos(a), Mathf.Sin(a)), esc(k));
                if (go) despues?.Invoke(go, k);
            }
        }

        // Rocas, estalagmitas y hongos de luz contra la pared, en un grupo.
        static void Monton(Vestidor v, float x, float z, Vector2 dir, int k, bool hongos)
        {
            var t = new Vector2(-dir.y, dir.x);
            v.Junto(k % 2 == 0 ? "Roca_C" : "Roca_B", x, z, dir, k % 2 == 0 ? 0.9f : 0.6f, k * 77f, 0.85f + 0.1f * (k % 3), k % 2 == 0 ? 0.9f : 0.5f, true);
            v.Junto("Roca_A", x + t.x * 1.5f, z + t.y * 1.5f, dir, 0.5f, k * 131f, 1.3f, 0.3f);
            v.Junto(k % 3 == 0 ? "Estalagmita_C" : "Estalagmita_B", x - t.x * 1.7f, z - t.y * 1.7f, dir, 0.9f, k * 53f, 0.9f, 0.45f, true);
            v.Junto("Estalagmita_A", x - t.x * 2.5f, z - t.y * 2.5f, dir, 1.3f, k * 29f, 1.2f, 0.25f);
            if (hongos) v.Junto("HongoLuz_B", x + t.x * 2.4f, z + t.y * 2.4f, dir, 0.7f, k * 97f, 1.6f, 0.25f);
        }

        // ------------------------------------------------------------------ las macetas
        static List<Light> DecorarMacetas(Vestidor v, List<(Vector3, Vector3)> gotas, List<(Vector3, Vector3, float)> bichos)
        {
            var luces = new List<Light>();
            Vector2 S = CuevaAdorno.Salon;

            // 1 · el paso apuntalado, de la parada al salón: tres pórticos, un farol, raíces que bajan del techo
            float[] zs = { 4.4f, 7.0f, 9.6f };
            for (int i = 0; i < zs.Length; i++)
            {
                var pu = v.Apoya("Puntal", 0.3f, zs[i], 0, 1.1f, 2f, false, false);
                v.Postes(pu, 0, 1.1f);
                if (i == 1) v.Farol(pu, "Gancho_0", 30);
            }
            v.Apoya("Viga", -1.7f, 8.3f, 90, 1f, 0.2f, false, false, -9f);
            v.Cuelga("Raiz_A", -1.1f, 5.7f, 20, 1.1f, 1.0f);
            v.Cuelga("Raiz_A", 1.7f, 8.3f, 200, 1.0f, 1.0f);
            v.Cuelga("Raiz_A", 0.9f, 10.6f, 110, 1.2f, 1.0f);
            v.EnPared("Raiz_C", 0.3f, 6.0f, 3.2f, new Vector2(-1, 0), 1.0f);
            v.EnPared("Raiz_C", 0.3f, 8.7f, 3.1f, new Vector2(1, 0), 0.9f);
            v.Cuelga("Raiz_B", -2.3f, 4.4f, 40, 1.0f, 2.0f);
            v.Cuelga("Raiz_B", 2.3f, 4.6f, 250, 0.9f, 2.0f);
            v.Cuelga("Raiz_A", -2.4f, -1.2f, 80, 1.2f, 1.0f);
            v.Cuelga("Raiz_A", 2.4f, -1.0f, 300, 1.1f, 1.0f);
            v.Cuelga("Raiz_A", -2.3f, 1.6f, 160, 1.0f, 1.0f);

            // 2 · el rincón de los cristales (el nicho del noroeste): violetas y rosas saliendo de la pared, una geoda
            //     abierta en el piso y una luz violeta que tiñe todo el rincón
            float b0 = Mathf.Atan2(9f - S.y, 18f - S.x) * Mathf.Rad2Deg;
            Abanico(v, 18f, 9.6f, b0, 16f, new[] { 1.3f, 0.6f, 2.1f, 1.0f, 2.7f, 0.7f, 1.7f, 1.1f, 2.3f },
                    k => k % 3 == 1 ? "Cristal_B" : "Cristal_A", k => 2.0f + 0.9f * ((k * 0.37f) % 1f));
            v.Apoya("Geoda_Abierta", 19.0f, 8.0f, 40, 1.7f, 0.5f);
            v.Apoya("Roca_B", 20.3f, 9.6f, 120, 1.0f, 0.6f, true);
            v.Apoya("Roca_A", 19.6f, 10.4f, 10, 1.3f, 0.3f);
            v.Apoya("HongoLuz_B", 17.6f, 6.0f, 0, 1.6f, 0.25f);
            v.Apoya("Estalagmita_B", 14.9f, 6.3f, 80, 1.1f, 0.4f, true);
            luces.Add(LuzDeAdorno(v, "LuzCristales", v.En(18.4f, 8.6f, 1.7f), new Color(0.66f, 0.42f, 1f), 7.5f, 2.4f));

            // 3 · el desvío viejo (el nicho del este): una vía muerta que termina en un derrumbe, con la vagoneta
            //     vieja cargada de piedras y el pórtico que no aguantó
            v.Apoya("Riel_Recto", -4.6f, 24f, 270, 1f, 0.4f, false, false);
            v.Apoya("Riel_Recto", -6.6f, 24f, 270, 1f, 0.4f, false, false);
            var vieja = v.Apoya("Vagoneta vieja", -7.3f, 24.05f, 262, 1f, 0.8f, false, false, 7f, 0f, Models + "Galeria_Vagoneta.fbx");
            if (vieja)
            {
                var caja = new GameObject("Vagoneta vieja (choque)").AddComponent<BoxCollider>(); caja.transform.SetParent(v.raiz, false);
                caja.transform.SetPositionAndRotation(vieja.transform.position, Quaternion.Euler(0, 262, 0));
                caja.center = new Vector3(0, 0.55f, 0); caja.size = new Vector3(1.0f, 1.0f, 1.7f);
                v.Pone("Roca_A", vieja.transform.position + new Vector3(0.1f, 0.62f, 0.15f), 40, 1.3f);
                v.Pone("Roca_A", vieja.transform.position + new Vector3(-0.25f, 0.66f, -0.2f), 170, 1.0f);
            }
            var derrumbe = v.Apoya("Puntal", -8.9f, 24f, 90, 1.0f, 2f, false, false, -6f);
            v.Farol(derrumbe, "Gancho_1", 80);
            v.Apoya("Roca_C", -9.6f, 24.2f, 200, 1.0f, 0.9f, true, false);
            v.Apoya("Roca_B", -9.2f, 22.8f, 60, 1.1f, 0.5f, true, false);
            v.Apoya("Roca_B", -9.4f, 25.4f, 310, 0.9f, 0.5f, true, false);
            v.Apoya("Roca_A", -8.4f, 23.3f, 15, 1.4f, 0.3f, false, false);
            v.Apoya("Roca_A", -8.3f, 25.1f, 220, 1.1f, 0.3f, false, false);
            v.Apoya("Viga", -8.5f, 25.0f, 20, 1f, 0.2f, false, false, 52f);
            v.Apoya("Viga", -5.2f, 26.3f, 100, 1f, 0.2f, false, true, 88f, -0.12f);

            // 4 · los charcos con su gotera; los dos primeros son la gotera grande del nicho del sur
            for (int i = 0; i < CuevaAdorno.CharcosMacetas.Length; i++) CharcoConGotera(v, CuevaAdorno.CharcosMacetas[i], i, gotas);
            v.Cuelga("Estalactita_B", 10.4f, 36.5f, 130, 1.0f, 1.4f);
            v.Cuelga("Estalactita_B", 7.8f, 36.6f, 250, 0.8f, 1.4f);
            v.Cuelga("Estalactita_A", 11.0f, 35.9f, 10, 1.3f, 0.6f);
            v.Apoya("Estalagmita_C", 6.3f, 36.1f, 115, 0.9f, 0.5f, true);
            v.Apoya("Estalagmita_B", 12.9f, 36.4f, 250, 0.9f, 0.4f, true);
            v.Apoya("Estalagmita_A", 10.6f, 37.2f, 20, 1.2f, 0.25f);
            v.Apoya("HongoLuz_B", 7.5f, 37.0f, 120, 1.5f, 0.25f);
            v.Apoya("HongoLuz_B", 10.3f, 36.9f, 40, 1.2f, 0.25f);
            v.Apoya("HongoLuz_B", 13.3f, 34.6f, 200, 1.7f, 0.25f);
            v.Columna(5.0f, 36.2f, 60);

            // 5 · el rincón de los murciélagos (el nicho del sudeste): hongos de luz en la pared y raíces
            float b1 = Mathf.Atan2(33f - S.y, -2.5f - S.x) * Mathf.Rad2Deg;
            Abanico(v, -2.9f, 33.6f, b1, 28f, new[] { 0.9f, 1.7f, 0.7f, 1.3f, 2.1f }, k => "HongoLuz_A", k => 2.0f + 0.6f * ((k * 0.41f) % 1f));
            float a1 = (b1 + 75f) * Mathf.Deg2Rad;
            v.EnPared("Raiz_C", -2.9f, 33.6f, 3.3f, new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)), 1.0f);
            v.Apoya("Roca_C", -4.8f, 35.2f, 80, 0.9f, 0.9f, true);
            v.Apoya("Roca_A", -3.6f, 36.0f, 200, 1.3f, 0.3f);
            v.Columna(-5.6f, 32.2f, 140);

            // 6 · la vía apuntalada: dos pares de pórticos donde la vía cruza los pasillos de entrada y del fondo
            if (v.via != null)
                foreach (float ang in new[] { 264f, 276f, 84f, 96f })
                {
                    float a = ang * Mathf.Deg2Rad;
                    float s = v.via.Cerca(v.En(S.x + Mathf.Cos(a) * 10.5f, S.y + Mathf.Sin(a) * 10.5f));
                    Vector3 p = v.via.Pos(s), d = v.via.Dir(s);
                    float giro = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; const float esc = 1.15f;
                    var lado = Quaternion.Euler(0, giro, 0) * Vector3.right; bool entra = true;
                    for (int sg = -1; sg <= 1; sg += 2)
                    {
                        var poste = p + lado * (sg * 1.76f * esc);
                        foreach (var e in v.evitar) if ((e.x - poste.x) * (e.x - poste.x) + (e.z - poste.z) * (e.z - poste.z) < 0.95f * 0.95f) entra = false;
                    }
                    if (!entra) { v.salteadas++; v.avisos.Add($"pórtico de la vía a {ang:0}°: un poste pisa una maceta"); continue; }
                    var pu = v.Apoya("Puntal", p.x - v.pozo.x, p.z - v.pozo.z, giro, esc, 2f, false, false);
                    v.Postes(pu, giro, esc);
                    if (ang == 264f || ang == 96f) v.Farol(pu, "Gancho_0", ang);
                }

            // 7 · contra las paredes del salón, donde no hay nicho: rocas, estalagmitas y algún hongo de luz
            int k7 = 0;
            foreach (float ang in new[] { 45f, 105f, 200f, 285f, 340f })
            {
                float a = ang * Mathf.Deg2Rad; var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Monton(v, S.x + dir.x * 11.9f, S.y + dir.y * 11.9f, dir, k7, k7 % 2 == 1);
                k7++;
            }
            // las vigas de repuesto, tiradas contra la pared cerca de donde duerme la vagoneta
            float av = 222f * Mathf.Deg2Rad; var dv = new Vector2(Mathf.Cos(av), Mathf.Sin(av));
            var apilada = v.Junto("Viga", S.x + dv.x * 11.9f, S.y + dv.y * 11.9f, dv, 0.5f, 222f + 90f, 1f, 0.3f);
            if (apilada) apilada.transform.rotation = Quaternion.AngleAxis(88f, Quaternion.Euler(0, 312f, 0) * Vector3.right) * apilada.transform.rotation;

            // los murciélagos
            float[] radios = { 2.4f, 2.4f, 1.7f };
            for (int i = 0; i < CuevaAdorno.ColoniasMacetas.Length; i++) Colonia(v, CuevaAdorno.ColoniasMacetas[i], radios[i], 3.7f, bichos);
            return luces;
        }

        // ------------------------------------------------------------------ los hongos
        static List<Light> DecorarHongos(Vestidor v, List<Vector3> charcosViejos, List<(Vector3, Vector3)> gotas, List<(Vector3, Vector3, float)> bichos)
        {
            var luces = new List<Light>();
            Vector2 S = CuevaAdorno.SalaHongos;

            // 1 · las raíces del pozo: bajan del techo alrededor de la parada y por la pared de los costados
            v.Cuelga("Raiz_B", -2.7f, 5.4f, 40, 1.6f);
            v.Cuelga("Raiz_B", 2.8f, 5.6f, 250, 1.4f);
            v.Cuelga("Raiz_A", -1.4f, 6.8f, 20, 1.8f);
            v.Cuelga("Raiz_A", 1.9f, 7.4f, 200, 1.6f);
            v.Cuelga("Raiz_B", 3.9f, 6.6f, 110, 1.2f);
            v.Cuelga("Raiz_A", -3.8f, 6.9f, 300, 1.5f);
            v.EnPared("Raiz_C", 0f, 6.2f, 3.6f, new Vector2(-1f, -0.35f), 1.3f);
            v.EnPared("Raiz_C", 0f, 6.2f, 3.4f, new Vector2(1f, -0.3f), 1.2f);
            v.EnPared("Raiz_C", 0f, 6.2f, 4.4f, new Vector2(-0.5f, -1f), 1.1f);

            // 2 · el rincón de los cristales celestes (el lóbulo del noreste): la otra luz que se suma
            float b0 = Mathf.Atan2(11f - S.y, 23f - S.x) * Mathf.Rad2Deg;
            Abanico(v, 22.4f, 11.4f, b0, 16f, new[] { 1.4f, 0.7f, 2.3f, 1.1f, 3.0f, 0.8f, 1.9f, 1.2f, 2.6f },
                    k => k % 3 == 1 ? "Cristal_B" : "Cristal_A", k => 2.4f + 1.0f * ((k * 0.37f) % 1f),
                    (go, k) => Vestidor.Pintar(go, "M_Glow_Violeta", "M_Glow_Celeste"));
            v.Apoya("Geoda_Abierta", 23.2f, 10.2f, 70, 1.9f, 0.5f);
            v.Apoya("Roca_B", 24.6f, 12.0f, 200, 1.1f, 0.6f, true);
            v.Apoya("Roca_A", 23.9f, 12.9f, 30, 1.4f, 0.3f);
            v.Apoya("Estalagmita_B", 21.2f, 8.4f, 140, 1.1f, 0.4f, true);
            luces.Add(LuzDeAdorno(v, "LuzCristalesHongos", v.En(22.8f, 10.8f, 1.9f), new Color(0.4f, 0.82f, 1f), 8f, 2.2f));

            // 3 · las columnas (el lóbulo del noroeste): caliza del piso al techo, donde el techo baja
            v.Columna(-8.8f, 11.2f, 30, 0.9f);
            v.Columna(-6.6f, 13.8f, 200, 0.8f);
            v.Columna(-10.4f, 13.6f, 110, 0.75f);
            v.Apoya("Estalagmita_C", -9.9f, 10.2f, 60, 0.9f, 0.5f, true);
            v.Apoya("Roca_B", -7.4f, 10.4f, 300, 1.0f, 0.5f, true);
            v.Apoya("HongoLuz_B", -8.0f, 12.6f, 0, 1.8f, 0.25f);

            // 4 · contra las paredes: rocas con hongos de luz
            int k4 = 0;
            foreach (float ang in new[] { 20f, 62f, 100f, 138f, 205f, 300f })
            {
                float a = ang * Mathf.Deg2Rad; var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float r = 0.8f / Mathf.Sqrt(dir.x * dir.x / (19f * 19f) + dir.y * dir.y / (17f * 17f));
                Monton(v, S.x + dir.x * r, S.y + dir.y * r, dir, k4, true);
                float ap = a + 0.22f;
                v.EnPared("HongoLuz_A", S.x + dir.x * r, S.y + dir.y * r, 1.0f + 0.4f * (k4 % 3), new Vector2(Mathf.Cos(ap), Mathf.Sin(ap)), 2.4f);
                k4++;
            }

            // 5 · las goteras: sobre los charcos que brillan, que ya estaban, y dos charcos nuevos cerca de la parada
            for (int i = 0; i < charcosViejos.Count; i++) Gotera(v, charcosViejos[i].x, charcosViejos[i].y, i + 1, gotas);
            for (int i = 0; i < CuevaAdorno.CharcosHongos.Length; i++) CharcoConGotera(v, CuevaAdorno.CharcosHongos[i], i + 4, gotas);

            float[] radios = { 2.8f, 2.8f };
            for (int i = 0; i < CuevaAdorno.ColoniasHongos.Length; i++) Colonia(v, CuevaAdorno.ColoniasHongos[i], radios[i], 4.3f, bichos);
            return luces;
        }

        // ------------------------------------------------------------------ el piso
        // Repinta el color de los trozos del piso: el tono de a manchas grandes, los senderos y lo mojado.
        static void PintarPiso(Transform raiz, string prefijo, Vestidor v, System.Func<Transform, bool> cual, System.Func<float, float, float> pisado, Vector3[] charcos, Color tintePisado, Color tinteMojado)
        {
            int trozos = 0, vertices = 0;
            foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh || !mf.name.Contains(prefijo) || !cual(mf.transform)) continue;
                var mesh = mf.sharedMesh; var vs = mesh.vertices; var cs = mesh.colors;
                if (cs.Length != vs.Length) { cs = new Color[vs.Length]; for (int i = 0; i < cs.Length; i++) cs[i] = Color.white; }
                var mx = mf.transform.localToWorldMatrix;
                for (int i = 0; i < vs.Length; i++)
                {
                    var w = mx.MultiplyPoint3x4(vs[i]); float x = w.x - v.pozo.x, z = w.z - v.pozo.z;
                    float mancha = (Mathf.PerlinNoise(x * 0.085f + 31.7f, z * 0.085f + 17.3f) * 2 - 1) * 0.75f + (Mathf.PerlinNoise(x * 0.33f + 5.1f, z * 0.33f + 9.4f) * 2 - 1) * 0.35f;
                    float p = pisado(x, z);
                    if (v.via != null) p = Mathf.Max(p, 0.8f * CuevaAdorno.Pisado(v.via.Distancia(w), 1.0f));   // el balasto bajo la vía
                    cs[i] = CuevaAdorno.Tinte(cs[i], p, CuevaAdorno.MojadoEn(x, z, charcos), mancha, tintePisado, tinteMojado);
                }
                mesh.colors = cs; EditorUtility.SetDirty(mesh);
                trozos++; vertices += vs.Length;
            }
            Debug.Log($"[Cosecha] Decorado de {v.nombre}: piso repintado en {trozos} trozos ({vertices} vértices)");
        }

        // ------------------------------------------------------------------ fundir
        // Junta todas las mallas de las piezas por zona (10 m) y por material. Lo que tenía choque queda como objeto
        // sin dibujo; lo demás se borra.
        static int Fundir(Transform raiz, string nombre, float celda = 10f)
        {
            var grupos = new Dictionary<(int, int, Material), List<(Mesh mesh, int sub, Matrix4x4 m)>>();
            var aMundo = raiz.worldToLocalMatrix;
            foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true))
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (!mr || !mf.sharedMesh) continue;
                var c = mr.bounds.center; var mats = mr.sharedMaterials;
                for (int s = 0; s < mf.sharedMesh.subMeshCount && s < mats.Length; s++)
                {
                    if (!mats[s]) continue;
                    var k = (Mathf.FloorToInt(c.x / celda), Mathf.FloorToInt(c.z / celda), mats[s]);
                    if (!grupos.TryGetValue(k, out var l)) grupos[k] = l = new List<(Mesh, int, Matrix4x4)>();
                    l.Add((mf.sharedMesh, s, aMundo * mf.transform.localToWorldMatrix));
                }
            }
            var viejos = new List<Transform>();
            foreach (Transform t in raiz) viejos.Add(t);
            int n = 0;
            foreach (var kv in grupos)
            {
                // a mano, vértice por vértice (como Trocear): solo lo que usa cada parte de cada pieza
                var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nc = new List<Color>(); var nt = new List<int>();
                foreach (var (pm, sub, mx) in kv.Value)
                {
                    var vs = pm.vertices; var ns = pm.normals; var cs = pm.colors; var ts = pm.GetTriangles(sub);
                    bool espejo = mx.determinant < 0; var mapa = new Dictionary<int, int>();
                    for (int i = 0; i + 2 < ts.Length; i += 3)
                        for (int j = 0; j < 3; j++)
                        {
                            int o = ts[i + (espejo ? 2 - j : j)];
                            if (!mapa.TryGetValue(o, out int q))
                            {
                                q = nv.Count; mapa[o] = q; nv.Add(mx.MultiplyPoint3x4(vs[o]));
                                nn.Add(ns.Length == vs.Length ? mx.MultiplyVector(ns[o]).normalized : Vector3.up);
                                nc.Add(cs.Length == vs.Length ? cs[o] : Color.white);
                            }
                            nt.Add(q);
                        }
                }
                var mesh = new Mesh { name = $"Decorado_{nombre}_{n}" };
                if (nv.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(nv); mesh.SetNormals(nn); mesh.SetColors(nc); mesh.SetTriangles(nt, 0);
                mesh.RecalculateBounds();
                SaveAsset(mesh, $"{Gen}/{mesh.name}.asset");
                var go = new GameObject(mesh.name); go.transform.SetParent(raiz, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = kv.Key.Item3;
                r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off;
                n++;
            }
            foreach (var t in viejos)
            {
                if (!t.GetComponentInChildren<Collider>()) { Object.DestroyImmediate(t.gameObject); continue; }
                foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true)) Object.DestroyImmediate(r);
                foreach (var f in t.GetComponentsInChildren<MeshFilter>(true)) Object.DestroyImmediate(f);
            }
            return n;
        }

        // ------------------------------------------------------------------ el murciélago
        static Mesh MallaDeCaras(string nombre, List<Vector3> v, List<Color> c)
        {
            var mesh = new Mesh { name = nombre };
            var t = new int[v.Count];
            for (int i = 0; i < t.Length; i++) t[i] = i;
            mesh.SetVertices(v); mesh.SetColors(c); mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            SaveAsset(mesh, $"{Gen}/{nombre}.asset");
            return mesh;
        }
        static readonly Color PeloBicho = new Color(0.26f, 0.20f, 0.29f), AlaBicho = new Color(0.46f, 0.33f, 0.47f);
        // Volando: mira a +Z, la panza hacia abajo. ala: cuánto levanta las alas, en grados.
        static Mesh MallaMurcielago(string nombre, float ala)
        {
            var v = new List<Vector3>(); var c = new List<Color>();
            void Cara(Vector3 a, Vector3 b, Vector3 d, Color col, bool doble = false)
            {
                v.Add(a); v.Add(b); v.Add(d); c.Add(col); c.Add(col); c.Add(col);
                if (doble) { v.Add(a); v.Add(d); v.Add(b); c.Add(col); c.Add(col); c.Add(col); }
            }
            Vector3 nariz = new Vector3(0, 0, 0.13f), cola = new Vector3(0, 0, -0.11f), arr = new Vector3(0, 0.05f, 0.01f), aba = new Vector3(0, -0.04f, 0), izq = new Vector3(-0.045f, 0, 0), der = new Vector3(0.045f, 0, 0);
            Cara(nariz, arr, der, PeloBicho); Cara(nariz, der, aba, PeloBicho); Cara(nariz, aba, izq, PeloBicho); Cara(nariz, izq, arr, PeloBicho);
            Cara(cola, der, arr, PeloBicho); Cara(cola, aba, der, PeloBicho); Cara(cola, izq, aba, PeloBicho); Cara(cola, arr, izq, PeloBicho);
            float a = ala * Mathf.Deg2Rad;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 P(float largo, float z, float dobla = 0) => new Vector3(s * largo * Mathf.Cos(a + dobla), largo * Mathf.Sin(a + dobla), z);
                Cara(new Vector3(s * 0.02f, 0.045f, 0.08f), new Vector3(s * 0.05f, 0.1f, 0.07f), new Vector3(s * 0.04f, 0.04f, 0.04f), PeloBicho, true);   // la oreja
                Vector3 h0 = new Vector3(s * 0.03f, 0.01f, 0.07f), h1 = new Vector3(s * 0.03f, 0, -0.08f);
                Vector3 codo = P(0.2f, 0.1f), punta = P(0.44f, 0.01f, -a * 0.35f), d1 = P(0.31f, -0.13f, -a * 0.25f), d2 = P(0.16f, -0.11f);
                Cara(h0, codo, h1, AlaBicho, true); Cara(codo, d2, h1, AlaBicho, true); Cara(codo, punta, d1, AlaBicho, true); Cara(codo, d1, d2, AlaBicho, true);
            }
            return MallaDeCaras(nombre, v, c);
        }
        // Colgado: el origen es de donde se agarra; el cuerpo cuelga cabeza abajo, envuelto en las alas.
        static Mesh MallaMurcielagoColgado()
        {
            var v = new List<Vector3>(); var c = new List<Color>();
            void Cara(Vector3 a, Vector3 b, Vector3 d, Color col) { v.Add(a); v.Add(b); v.Add(d); c.Add(col); c.Add(col); c.Add(col); v.Add(a); v.Add(d); v.Add(b); c.Add(col); c.Add(col); c.Add(col); }
            Vector3 pata = new Vector3(0, 0.01f, 0), cabeza = new Vector3(0, -0.27f, 0.01f);
            float y = -0.13f, r = 0.065f;
            var aro = new[] { new Vector3(r, y, 0), new Vector3(0, y, r * 1.1f), new Vector3(-r, y, 0), new Vector3(0, y, -r * 0.8f) };
            for (int i = 0; i < 4; i++)
            {
                var col = i < 2 ? AlaBicho : PeloBicho;
                Cara(pata, aro[i], aro[(i + 1) % 4], col); Cara(cabeza, aro[(i + 1) % 4], aro[i], col);
            }
            for (int s = -1; s <= 1; s += 2) Cara(new Vector3(s * 0.02f, -0.25f, 0), new Vector3(s * 0.05f, -0.32f, 0.01f), new Vector3(s * 0.045f, -0.24f, 0.02f), PeloBicho);   // las orejas
            return MallaDeCaras("Murcielago_Colgado", v, c);
        }
    }
}
