// Cosecha · el paisaje de la chacra (línea chacra, vuelta 2, 25/12/26): el suelo con su shader, el pasto en matas, las capas
// de sierras del fondo, los hitos (molino y tanque australiano, tajamar, monte de eucaliptos, vacas), los charcos del
// camino y los árboles más livianos. Las cuentas puras están en Runtime/Paisaje.cs.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cosecha.EditorTools
{
    public static partial class SceneBuilder
    {
        const string PaisajeDir = "Assets/Cosecha/Paisaje/";   // fuera de Art: CosechaImport no le toca los ajustes a la textura de detalle

        // ------------------------------------------------------------------ suelo
        static Material MatSuelo()
        {
            string tp = PaisajeDir + "SueloDetalle.png";
            var ti = AssetImporter.GetAtPath(tp) as TextureImporter;
            if (ti && (ti.sRGBTexture || ti.anisoLevel != 8 || ti.textureCompression != TextureImporterCompression.Uncompressed))
            {
                // son datos, no color: lineal, sin comprimir (512 × 512), con mipmaps y filtrado de lejos
                ti.textureType = TextureImporterType.Default; ti.sRGBTexture = false; ti.alphaIsTransparency = false;
                ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Repeat; ti.filterMode = FilterMode.Trilinear; ti.anisoLevel = 8;
                ti.textureCompression = TextureImporterCompression.Uncompressed; ti.maxTextureSize = 512;
                ti.SaveAndReimport();
            }
            var m = Mat("Suelo", "Cosecha/Suelo");
            m.shader = Shader.Find("Cosecha/Suelo");
            m.SetTexture("_DetailMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tp));
            m.SetFloat("_DetailScale", 0.33f); m.SetFloat("_DetailStrength", 1f);
            m.SetColor("_DirtDry", Hex("#9a6f47")); m.SetColor("_DirtRidge", Hex("#6b4529")); m.SetColor("_DirtWet", Hex("#4a2e1b"));
            m.SetFloat("_WetRadius", 0.33f);
            m.SetColor("_PathColor", Hex("#b79a6c")); m.SetColor("_RutColor", Hex("#8a6c48"));
            m.SetFloat("_RutOffset", Paisaje.HuellaEje); m.SetFloat("_RutWidth", Paisaje.HuellaAncho); m.SetFloat("_CenterGrass", 0.7f);
            m.SetFloat("_RampCenter", 0.48f); m.SetFloat("_RampSoft", 0.12f); m.SetColor("_ShadowTint", Hex("#9ea8eb"));
            EditorUtility.SetDirty(m);
            return m;
        }
        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        // Al terreno que arma BuildGround le cambia el color de los vértices (solo pasto: la tierra y el camino los pinta el
        // shader) y le suma los datos que el shader necesita: la grilla de plantas y las huellas del camino.
        static void SueloPaisaje(GameObject ground)
        {
            var mesh = ground.GetComponent<MeshFilter>().sharedMesh;
            var v = mesh.vertices; int n = v.Length;
            var cols = new Color[n]; var grilla = new List<Vector4>(n); var camino = new List<Vector2>(n);
            for (int k = 0; k < n; k++)
            {
                float x = v[k].x, z = v[k].z;
                cols[k] = Paisaje.ColorPasto(x, z);
                Vector2 g = Paisaje.Grilla(x, z);
                grilla.Add(new Vector4(g.x, g.y, GroundShape.FieldMask(x, z, 0.9f), GroundShape.PathRaw(x, z)));
                camino.Add(Paisaje.Huella(x, z));
            }
            mesh.colors = cols; mesh.SetUVs(1, grilla); mesh.SetUVs(2, camino);
            EditorUtility.SetDirty(mesh);
            ground.GetComponent<MeshRenderer>().sharedMaterial = MatSuelo();
        }

        // ------------------------------------------------------------------ pasto
        // Matas en vez de hojas sueltas: 3 a 5 hojas anchas que salen del mismo pie y se abren, con la base del color del
        // suelo (se funde) y la punta más clara. Cambia por manchas: seco (pajizo, corto y ralo), lozano (alto y tupido),
        // trébol (bajo y redondo), flores en grupos, y más alto pegado a las vallas, donde no pisa nadie.
        static void BuildPasto()
        {
            foreach (var guid in AssetDatabase.FindAssets("Pasto_ t:Mesh", new[] { Gen })) AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
            var parent = new GameObject("Pasto").transform;
            var mat = MaterialLibrary.Get("GrassBlades");
            var rnd = new System.Random(3);
            float R() => (float)rnd.NextDouble();
            const float lado = 8f, alcance = GroundShape.PlayR + 6f;
            int matas = 0, hojas = 0, flores = 0, nb = 0;
            Color puntaVerde = new Color(0.82f, 0.86f, 0.48f), puntaSeca = new Color(0.90f, 0.82f, 0.52f);
            Color[] petalo = { Hex("#f6d13c"), Hex("#f7f3e6") }, centro = { Hex("#e08a1e"), Hex("#f1c232") };
            foreach (var esquina in Paisaje.BaldosasPasto(lado, alcance))
            {
                var v = new List<Vector3>(); var c = new List<Color>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
                float rc = GroundShape.Radio(esquina.x + lado / 2, esquina.y + lado / 2);
                int cuenta = Mathf.RoundToInt(PastoDensidad(rc, alcance, esquina.y) / 4f * lado * lado);   // matas por metro: un cuarto de las hojas de antes
                for (int b = 0; b < cuenta; b++)
                {
                    float x = esquina.x + R() * lado, z = esquina.y + R() * lado;
                    float suerte = R(), alto01 = R(), giro0 = R(), tinte = R(), cuantas = R(), flor = R();
                    if (Mathf.Abs(x - Cueva.Trampilla.x) < 1.9f && Mathf.Abs(z - Cueva.Trampilla.y) < 1.7f) continue;   // la trampilla
                    if (x > -6.4f && x < 6.4f && z < -6.8f && z > -16.5f) continue;                                       // el club y su vereda
                    if (GroundShape.Radio(x, z) > alcance) continue;
                    if (Paisaje.EnElAgua(x, z, 0.3f)) continue;
                    float campo = 1 - GroundShape.FieldMask(x, z, 0.9f);
                    float cam = GroundShape.PathRaw(x, z);
                    float m = campo * (1 - Paisaje.Escalon(0.30f, 0.66f, cam));      // el pasto le gana un poco al borde del camino
                    Vector2 hu = Paisaje.Huella(x, z);
                    bool lomo = cam > 0.9f && hu.y > 0.6f && Mathf.Abs(hu.x) < Paisaje.HuellaEje - Paisaje.HuellaAncho - 0.12f;
                    if (lomo) m = 0.16f;                                               // el lomo del medio del camino: alguna mata rala
                    float seco = Paisaje.Seco(x, z), lozano = Paisaje.Lozano(x, z), trebol = Paisaje.Trebol(x, z), valla = Paisaje.JuntoAValla(x, z);
                    float mancha = GroundShape.Fbm(x * 0.25f + 5, z * 0.25f, 3);
                    float prob = m * Mathf.Lerp(0.55f, 1f, Paisaje.Escalon(0.25f, 0.55f, mancha + 0.15f)) * Mathf.Lerp(1f, 0.5f, seco) * Mathf.Lerp(1f, 1.25f, Mathf.Max(lozano, valla));
                    if (suerte > prob) continue;
                    float y = GroundShape.Height(x, z);
                    Vector3 pie = new Vector3(x, y, z), gn = GroundShape.Normal(x, z);
                    Color gc = Paisaje.ColorPasto(x, z);
                    float k0 = 0.90f + tinte * 0.10f;
                    Color baseC = gc; baseC.a = 1;                                      // la base se funde con el suelo: nada de raíz oscura
                    Color punta = Color.Lerp(gc * 1.06f, Color.Lerp(puntaVerde, puntaSeca, seco), 0.06f + tinte * 0.10f) * k0; punta.a = 1;
                    bool esTrebol = trebol > 0.5f && !lomo;
                    float alto = esTrebol ? Mathf.Lerp(0.05f, 0.09f, alto01)
                        : Mathf.Lerp(0.13f, 0.31f, Mathf.Pow(alto01, 1.6f)) * Mathf.Lerp(0.75f, 1.15f, mancha) * (1 - 0.35f * seco) * (1 + 0.4f * lozano) * (1 + 0.85f * valla) * (lomo ? 0.6f : 1f);
                    int nh = esTrebol ? 4 : 3 + (int)(cuantas * 1.99f);
                    for (int hj = 0; hj < nh; hj++)
                    {
                        float yaw = (giro0 + (hj + R() * 0.7f) / nh) * Mathf.PI * 2;
                        float h = alto * Mathf.Lerp(0.7f, 1.12f, R());
                        float w = esTrebol ? Mathf.Lerp(0.09f, 0.13f, R()) : Mathf.Lerp(0.075f, 0.125f, R());
                        float bend = esTrebol ? Mathf.Lerp(0.5f, 0.8f, R()) : Mathf.Lerp(0.14f, 0.36f, R());
                        Vector3 fwd = new Vector3(Mathf.Cos(yaw), 0, Mathf.Sin(yaw)), right = new Vector3(-fwd.z, 0, fwd.x);
                        Vector3 p0 = pie + fwd * (esTrebol ? 0.02f : 0.035f);              // las hojas no salen todas del mismo punto
                        int i0 = v.Count;
                        // 5 vértices: dos pares y la punta, curvada hacia afuera de la mata
                        float[] hs = { 0, 0.45f, 1f };
                        float[] ws = { 1, esTrebol ? 1.15f : 0.82f, 0 };
                        for (int s = 0; s < 3; s++)
                        {
                            float k = hs[s];
                            Vector3 p = p0 + Vector3.up * h * k + fwd * bend * k * k * h * 2.2f;
                            Color cc = Color.Lerp(baseC, punta, Paisaje.Escalon(0f, 1f, k));
                            if (s < 2)
                            {
                                v.Add(p - right * w * ws[s] * 0.5f); v.Add(p + right * w * ws[s] * 0.5f);
                                c.Add(cc); c.Add(cc); n.Add(gn); n.Add(gn); uv.Add(new Vector2(0, k)); uv.Add(new Vector2(1, k));   // misma luz que el suelo: sin caras en sombra
                            }
                            else { v.Add(p); c.Add(cc); n.Add(gn); uv.Add(new Vector2(0.5f, 1)); }
                        }
                        t.AddRange(new[] { i0, i0 + 2, i0 + 1, i0 + 1, i0 + 2, i0 + 3, i0 + 2, i0 + 4, i0 + 3 });
                        hojas++;
                    }
                    matas++;
                    // flores: en los grupos, una cada tanto; un tallito y una corola chata de cuatro pétalos
                    int tipo = Paisaje.Flores(x, z, 0) > 0.5f ? 0 : Paisaje.Flores(x, z, 1) > 0.5f ? 1 : -1;
                    if (tipo >= 0 && !lomo && !esTrebol && flor < 0.42f)
                    {
                        float hf = alto * 1.15f + 0.05f, rf = Mathf.Lerp(0.035f, 0.055f, R()), yawF = R() * Mathf.PI;
                        Vector3 top = pie + Vector3.up * hf + new Vector3(R() - 0.5f, 0, R() - 0.5f) * 0.08f;
                        Vector3 a = new Vector3(Mathf.Cos(yawF), 0, Mathf.Sin(yawF)), bq = new Vector3(-a.z, 0, a.x);
                        int i0 = v.Count;
                        // tallo
                        Color tallo = gc * 0.9f; tallo.a = 1;
                        v.Add(pie - a * 0.008f); v.Add(pie + a * 0.008f); v.Add(top);
                        c.Add(tallo); c.Add(tallo); c.Add(tallo); n.Add(gn); n.Add(gn); n.Add(gn);
                        uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(0.5f, 0.9f));
                        t.AddRange(new[] { i0, i0 + 2, i0 + 1 });
                        // corola: centro apenas levantado y cuatro puntas
                        int j0 = v.Count;
                        v.Add(top + Vector3.up * 0.012f); c.Add(centro[tipo]); n.Add(Vector3.up); uv.Add(new Vector2(0.5f, 1));
                        Vector3[] puntas = { a, bq, -a, -bq };
                        foreach (var d in puntas) { v.Add(top + d * rf); c.Add(petalo[tipo]); n.Add(Vector3.up); uv.Add(new Vector2(0.5f, 1)); }
                        t.AddRange(new[] { j0, j0 + 2, j0 + 1, j0, j0 + 3, j0 + 2, j0, j0 + 4, j0 + 3, j0, j0 + 1, j0 + 4 });
                        flores++;
                    }
                }
                if (v.Count == 0) continue;
                var mesh = new Mesh { name = $"Pasto_{nb}", indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(v); mesh.SetColors(c); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
                mesh.RecalculateBounds();
                SaveAsset(mesh, $"{Gen}/Pasto_{nb}.asset"); nb++;
                var go = new GameObject(mesh.name) { layer = Lejania.CapaPasto }; go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off; mr.lightProbeUsage = LightProbeUsage.Off;
            }
            Debug.Log($"[Cosecha] Pasto: {matas} matas, {hojas} hojas y {flores} flores en {nb} baldosas");
        }

        // ------------------------------------------------------------------ fondo e hitos
        static bool EsArbol(Transform h) => h.name.StartsWith("CommonTree") || h.name.StartsWith("TwistedTree") || h.name.StartsWith("Pine");

        static void BuildPaisaje()
        {
            var padre = new GameObject("Paisaje").transform;
            LimpiarHitos();
            ArbolesLivianos();
            BuildSierrasLejanas(padre);
            BuildTajamar(padre);
            BuildMolino(padre);
            BuildMonte(padre);
            BuildVacas(padre);
        }

        // Saca lo que BuildScatter dejó donde van los hitos, y los árboles del borde que taparían el molino y el tajamar.
        static void LimpiarHitos()
        {
            var veg = GameObject.Find("Vegetacion"); var cols = GameObject.Find("Colisiones");
            if (!veg) return;
            var fuera = new List<GameObject>();
            foreach (Transform h in veg.transform)
            {
                float x = h.position.x, z = h.position.z; var p = new Vector2(x, z);
                float r = GroundShape.Radio(x, z);
                bool saco = Paisaje.EnElAgua(x, z, 2.5f)
                    || Vector2.Distance(p, Paisaje.Molino) < 6f || Vector2.Distance(p, Paisaje.Tanque) < 7f
                    || Vector2.Distance(p, Paisaje.Monte) < 20f
                    || (EsArbol(h) && r > GroundShape.PlayR - 2f && r < GroundShape.PlayR + 14f && Paisaje.EnClaro(Paisaje.Rumbo(x, z)))
                    // el monte del borde en grupos, con aire entre medio (y de paso menos árboles que dibujar)
                    || (EsArbol(h) && r > GroundShape.PlayR - 1f && r < GroundShape.PlayR + 14f && Paisaje.Aire(Mapa.Vuelta(x, z)));
                if (saco) fuera.Add(h.gameObject);
            }
            foreach (var go in fuera)
            {
                if (cols)
                    foreach (Transform c in cols.transform)
                        if (Mathf.Abs(c.position.x - go.transform.position.x) < 0.05f && Mathf.Abs(c.position.z - go.transform.position.z) < 0.05f) { Object.DestroyImmediate(c.gameObject); break; }
                Object.DestroyImmediate(go);
            }
            Debug.Log($"[Cosecha] Paisaje: {fuera.Count} cosas de la vegetación corridas para dejar ver los hitos");
        }

        // Los árboles son lo más pesado de la escena y casi todo es por la cantidad de triángulos (medido el 25/12: con la
        // malla más simple el cuadro baja 4,4 ms de los 4,8 que cuestan). Pedirles un nivel de detalle más simple NO sirve:
        // los niveles que arma Unity se comen las hojas y a un nivel de distancia ya quedan pelados (probado con
        // -autoshot-chacra-arboles). Queda el nivel que elige Unity solo. Lo que sí se hace: los de las sierras no tiran
        // sombra (cae afuera de donde se camina) y el monte del borde se raleó en LimpiarHitos.
        public const float ArbolNivel = 0f;
        public const float ArbolSinSombra = GroundShape.PlayR + 16f;   // desde este radio, sin sombra
        static void ArbolesLivianos()
        {
            var veg = GameObject.Find("Vegetacion");
            if (!veg) return;
            int n = 0, sinSombra = 0;
            foreach (Transform h in veg.transform)
            {
                if (!EsArbol(h)) continue;
                n++;
                bool lejos = GroundShape.Radio(h.position.x, h.position.z) >= ArbolSinSombra;
                if (lejos) sinSombra++;
                foreach (var r in h.GetComponentsInChildren<MeshRenderer>())
                {
                    r.meshLodSelectionBias = ArbolNivel;
                    if (lejos) r.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            Debug.Log($"[Cosecha] Paisaje: quedan {n} árboles, {sinSombra} de las sierras sin sombra");
        }

        // Tres anillos de sierras más allá del terreno. La niebla de la escena los va lavando: eso da los planos con bruma.
        static void BuildSierrasLejanas(Transform padre)
        {
            Color[] pie = { Hex("#4d7a48"), Hex("#567f66"), Hex("#64878a") }, cresta = { Hex("#6b9450"), Hex("#6f9a7c"), Hex("#7da0a6") };
            var mat = MaterialLibrary.Get("M_Paisaje_Sierra");
            for (int capa = 0; capa < Paisaje.Capas; capa++)
            {
                int tramos = Paisaje.CapaTramos; float R = Paisaje.CapaRadio[capa];
                const int filas = 3;                                            // pie, media ladera y cresta
                var v = new List<Vector3>(); var c = new List<Color>(); var n = new List<Vector3>(); var t = new List<int>();
                for (int i = 0; i <= tramos; i++)
                {
                    float g = i * 360f / tramos, a = g * Mathf.Deg2Rad, alto = Paisaje.Cresta(capa, g);
                    var pie2 = Mapa.Contorno(i / (float)tramos, R); var eje = GroundShape.Eje(pie2);
                    Vector3 dir = new Vector3(pie2.x - eje.x, 0, pie2.y - eje.y).normalized;
                    float tono = 0.92f + 0.16f * GroundShape.Noise(Mathf.Cos(a) * 3.1f + capa * 9, Mathf.Sin(a) * 3.1f + 4.4f + capa);
                    for (int f = 0; f < filas; f++)
                    {
                        float k = f / (filas - 1f);
                        // la ladera se echa para atrás al subir: no es una pared
                        Vector3 p = new Vector3(eje.x, 0, eje.y) + dir * (R - (1 - k) * (20f + capa * 6f)) + Vector3.up * Mathf.Lerp(-14f, alto, k);
                        v.Add(p);
                        Color col = Color.Lerp(pie[capa], cresta[capa], k * k) * tono; col.a = 1; c.Add(col);
                        n.Add((-dir * 0.55f + Vector3.up).normalized);
                    }
                    if (i == tramos) break;
                    for (int f = 0; f < filas - 1; f++)
                    {
                        int p0 = i * filas + f, p1 = p0 + filas;
                        t.AddRange(new[] { p0, p1, p0 + 1, p1, p1 + 1, p0 + 1 });   // la cara mira hacia adentro, que es de donde se la ve
                    }
                }
                var mesh = new Mesh { name = $"Sierras_{capa + 1}" };
                mesh.SetVertices(v); mesh.SetColors(c); mesh.SetNormals(n); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
                SaveAsset(mesh, $"{Gen}/Sierras_{capa + 1}.asset");
                var go = new GameObject(mesh.name); go.transform.SetParent(padre, false); go.isStatic = true;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false; mr.lightProbeUsage = LightProbeUsage.Off;
            }
        }

        // El tajamar: el espejo de agua (la hoya ya está en el terreno), juncos en la orilla y un par de piedras.
        static void BuildTajamar(Transform padre)
        {
            Vector2 T = Paisaje.Tajamar; float agua = GroundShape.AguaTajamar;
            const int tramos = 56;
            var v = new List<Vector3> { new Vector3(T.x, agua, T.y) }; var n = new List<Vector3> { Vector3.up }; var t = new List<int>();
            for (int i = 0; i < tramos; i++)
            {
                float g = i * 360f / tramos, a = g * Mathf.Deg2Rad, R = Paisaje.RadioTajamar(g);
                v.Add(new Vector3(T.x + Mathf.Cos(a) * R, agua, T.y + Mathf.Sin(a) * R)); n.Add(Vector3.up);
                t.AddRange(new[] { 0, 1 + (i + 1) % tramos, 1 + i });
            }
            var mesh = new Mesh { name = "Tajamar_Agua" };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
            SaveAsset(mesh, $"{Gen}/Tajamar_Agua.asset");
            var go = new GameObject("Tajamar"); go.transform.SetParent(padre, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = MaterialLibrary.Get("M_Paisaje_Agua");
            mr.shadowCastingMode = ShadowCastingMode.Off; mr.lightProbeUsage = LightProbeUsage.Off;

            var rnd = new System.Random(23);
            float R01() => (float)rnd.NextDouble();
            string[] juncos = { "Grass_Common_Tall", "Grass_Wispy_Tall", "Grass_Common_Tall" };
            for (int i = 0; i < 22; i++)
            {
                float g = R01() * 360f, a = g * Mathf.Deg2Rad, R = Paisaje.RadioTajamar(g) * Mathf.Lerp(0.93f, 1.12f, R01());
                float x = T.x + Mathf.Cos(a) * R, z = T.y + Mathf.Sin(a) * R;
                var j = Place(QModels + juncos[i % juncos.Length] + ".fbx", new Vector3(x, GroundShape.Height(x, z) - 0.05f, z), R01() * 360f, Mathf.Lerp(1.5f, 2.4f, R01()), go.transform);
                if (j) SinSombra(j);
            }
            for (int i = 0; i < 3; i++)
            {
                float g = 300f + i * 55f + R01() * 20f, a = g * Mathf.Deg2Rad, R = Paisaje.RadioTajamar(g) * 1.05f;
                float x = T.x + Mathf.Cos(a) * R, z = T.y + Mathf.Sin(a) * R;
                Place(QModels + "Rock_Medium_" + (1 + i) + ".fbx", new Vector3(x, GroundShape.Height(x, z) - 0.1f, z), R01() * 360f, Mathf.Lerp(0.9f, 1.5f, R01()), go.transform);
            }
        }

        static Transform Hijo(Transform t, string nombre)
        {
            foreach (var h in t.GetComponentsInChildren<Transform>(true)) if (h.name == nombre) return h;
            return null;
        }
        static Vector3 CentroVisto(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return t.position;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return b.center;
        }

        // El molino de viento con su tanque australiano (paisaje_campo.py): la rueda gira (Molino.cs).
        static void BuildMolino(Transform padre)
        {
            Vector2 M = Paisaje.Molino, Tq = Paisaje.Tanque;
            var pos = new Vector3(M.x, GroundShape.Height(M.x, M.y) - 0.12f, M.y);
            var go = Place(Models + "Molino.fbx", pos, 0, 1f, padre);
            if (!go) Debug.LogWarning("[Cosecha] Paisaje: falta Molino.fbx");
            else
            {
                var rueda = Hijo(go.transform, "Rueda"); var cola = Hijo(go.transform, "Cola");
                var mf = rueda ? rueda.GetComponent<MeshFilter>() : null;
                if (mf && mf.sharedMesh)
                {
                    // el eje de giro es el lado más finito de la rueda
                    Vector3 e = mf.sharedMesh.bounds.size;
                    Vector3 eje = e.x <= e.y && e.x <= e.z ? Vector3.right : e.y <= e.z ? Vector3.up : Vector3.forward;
                    Vector3 frente = rueda.TransformDirection(eje); frente.y = 0;
                    if (cola) { Vector3 d = CentroVisto(rueda) - CentroVisto(cola); d.y = 0; if (Vector3.Dot(d, frente) < 0) frente = -frente; }
                    // la rueda mira hacia la chacra, un poco de costado (se ve que gira y se ve la cola)
                    Vector3 quiero = Quaternion.Euler(0, 28f, 0) * new Vector3(GroundShape.PlayC.x - M.x, 0, GroundShape.PlayC.y + 6f - M.y);
                    if (frente.sqrMagnitude > 1e-4f) go.transform.rotation = Quaternion.Euler(0, Vector3.SignedAngle(frente, quiero, Vector3.up), 0) * go.transform.rotation;
                    var giro = go.AddComponent<Molino>(); giro.rueda = rueda; giro.eje = eje;
                }
                else Debug.LogWarning("[Cosecha] Paisaje: el molino no trae la rueda aparte (objeto «Rueda»)");
            }
            float piso = Mathf.Min(Mathf.Min(GroundShape.Height(Tq.x - 2.5f, Tq.y), GroundShape.Height(Tq.x + 2.5f, Tq.y)), Mathf.Min(GroundShape.Height(Tq.x, Tq.y - 2.5f), GroundShape.Height(Tq.x, Tq.y + 2.5f)));
            var tq = Place(Models + "TanqueAustraliano.fbx", new Vector3(Tq.x, piso - 0.08f, Tq.y), 35f, 1f, padre);
            if (!tq) Debug.LogWarning("[Cosecha] Paisaje: falta TanqueAustraliano.fbx");
        }

        // El monte de eucaliptos: plantado en hileras, como se plantan, en la ladera del noroeste. Cada árbol va a la altura
        // del terreno y al final se funden todos en una sola malla (son de fondo: ni sombra ni viento).
        static void BuildMonte(Transform padre)
        {
            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "Eucalipto.fbx");
            if (!modelo) { Debug.LogWarning("[Cosecha] Paisaje: falta Eucalipto.fbx"); return; }
            var rnd = new System.Random(41);
            float R01() => (float)rnd.NextDouble();
            Vector2 C = Paisaje.Monte, radial = (C - GroundShape.Eje(C)).normalized, tang = new Vector2(-radial.y, radial.x);
            const int hileras = 3, porHilera = 10;
            var piezas = new Dictionary<string, List<CombineInstance>>(); var mats = new Dictionary<string, Material>();
            int arboles = 0;
            void Sumar(Vector2 p, float escala)
            {
                var inst = (GameObject)Object.Instantiate(modelo);
                inst.transform.position = new Vector3(p.x, GroundShape.Height(p.x, p.y) - 0.25f, p.y);
                inst.transform.rotation = Quaternion.Euler(0, R01() * 360f, 0) * modelo.transform.localRotation;
                inst.transform.localScale = modelo.transform.localScale * escala;
                MaterialLibrary.Remap(inst, "M_Euca_Hoja");   // los materiales de la biblioteca, con el color que trae el FBX
                foreach (var mf in inst.GetComponentsInChildren<MeshFilter>())
                {
                    var mr = mf.GetComponent<MeshRenderer>();
                    for (int s = 0; s < mf.sharedMesh.subMeshCount; s++)
                    {
                        var mat = mr.sharedMaterials[Mathf.Min(s, mr.sharedMaterials.Length - 1)];
                        string nombre = mat.name;
                        if (!piezas.TryGetValue(nombre, out var l)) { piezas[nombre] = l = new List<CombineInstance>(); mats[nombre] = mat; }
                        l.Add(new CombineInstance { mesh = mf.sharedMesh, subMeshIndex = s, transform = mf.transform.localToWorldMatrix });
                    }
                }
                Object.DestroyImmediate(inst); arboles++;
            }
            for (int h = 0; h < hileras; h++)
                for (int i = 0; i < porHilera; i++)
                {
                    if (R01() < 0.08f) continue;                                  // alguna falla en la hilera
                    Vector2 p = C + tang * ((i - (porHilera - 1) * 0.5f) * 3.4f + (R01() - 0.5f) * 0.8f) + radial * ((h - 1) * 4.2f + (R01() - 0.5f) * 0.7f);
                    Sumar(p, Mathf.Lerp(0.92f, 1.3f, R01()) * (h == 2 ? 1.08f : 1f));
                }
            // dos sueltos junto al tajamar: sombra para las vacas
            Vector2 Tj = Paisaje.Tajamar, lado = new Vector2(-0.35f, 1f).normalized;
            Sumar(Tj + lado * (Paisaje.TajamarRadio + 4.5f), 1.05f);
            Sumar(Tj + lado * (Paisaje.TajamarRadio + 7.5f) + new Vector2(-2.5f, 0.5f), 0.85f);
            var go = new GameObject("Eucaliptos"); go.transform.SetParent(padre, false); go.isStatic = true;
            foreach (var kv in piezas)
            {
                var mesh = new Mesh { name = "Eucaliptos_" + kv.Key, indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(kv.Value.ToArray(), true, true); mesh.RecalculateBounds();
                SaveAsset(mesh, $"{Gen}/Eucaliptos_{kv.Key}.asset");
                var parte = new GameObject(kv.Key); parte.transform.SetParent(go.transform, false); parte.isStatic = true;
                parte.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = parte.AddComponent<MeshRenderer>(); mr.sharedMaterial = mats[kv.Key];
                mr.shadowCastingMode = ShadowCastingMode.Off; mr.lightProbeUsage = LightProbeUsage.Off;
            }
            Debug.Log($"[Cosecha] Paisaje: {arboles} eucaliptos en {piezas.Count} mallas");
        }

        // Vacas: unas tomando agua en el tajamar y otras al pie del tanque. Quietas: son de fondo.
        static void BuildVacas(Transform padre)
        {
            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "Vaca.fbx");
            if (!modelo) { Debug.Log("[Cosecha] Paisaje: sin Vaca.fbx, el campo queda sin vacas"); return; }
            var grupo = new GameObject("Vacas").transform; grupo.SetParent(padre, false);
            var rnd = new System.Random(77);
            float R01() => (float)rnd.NextDouble();
            void Vaca(Vector2 p, float mirando, bool pastando)
            {
                var inst = (GameObject)Object.Instantiate(modelo);
                var quiero = Hijo(inst.transform, pastando ? "Vaca_Pastando" : "Vaca_Parada");
                if (!quiero) quiero = Hijo(inst.transform, "Vaca_Parada");
                Transform vaca = quiero ? quiero : inst.transform;
                if (quiero) { quiero.SetParent(null, true); Object.DestroyImmediate(inst); }
                vaca.name = pastando ? "Vaca_Pastando" : "Vaca_Parada";
                MaterialLibrary.Remap(vaca.gameObject, null);
                vaca.rotation = Quaternion.Euler(0, mirando, 0) * vaca.rotation;
                vaca.localScale *= Mathf.Lerp(0.95f, 1.1f, R01());
                // el pie de la vaca al piso, centrada en el punto
                Vector3 c = CentroVisto(vaca); float piso = float.MaxValue;
                foreach (var r in vaca.GetComponentsInChildren<Renderer>()) piso = Mathf.Min(piso, r.bounds.min.y);
                vaca.position += new Vector3(p.x - c.x, GroundShape.Height(p.x, p.y) - 0.03f - piso, p.y - c.z);
                vaca.SetParent(grupo, true);
                foreach (var r in vaca.GetComponentsInChildren<Renderer>()) r.lightProbeUsage = LightProbeUsage.Off;
            }
            Vector2 T = Paisaje.Tajamar, haciaChacra = (GroundShape.PlayC - T).normalized, costado = new Vector2(-haciaChacra.y, haciaChacra.x);
            float Mira(Vector2 desde, Vector2 hacia) { Vector2 d = hacia - desde; return Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; }
            Vector2 v1 = T + haciaChacra * (Paisaje.TajamarRadio + 1.2f) + costado * 1.5f; Vaca(v1, Mira(v1, T), true);          // tomando agua
            Vector2 v2 = T + haciaChacra * (Paisaje.TajamarRadio + 2.6f) - costado * 3.5f; Vaca(v2, Mira(v2, T) + 70f, false);
            Vector2 v3 = T + haciaChacra * (Paisaje.TajamarRadio + 3.4f) + costado * 6.5f; Vaca(v3, Mira(v3, GroundShape.PlayC) + 25f, true);
            Vector2 Q = Paisaje.Tanque, alCentro = (GroundShape.PlayC - Q).normalized, deLado = new Vector2(-alCentro.y, alCentro.x);
            Vector2 v4 = Q + alCentro * 4.6f + deLado * 1.0f; Vaca(v4, Mira(v4, Q) + 15f, false);
            Vector2 v5 = Q + alCentro * 3.6f - deLado * 4.4f; Vaca(v5, Mira(v5, GroundShape.PlayC) - 60f, true);
        }

        // ------------------------------------------------------------------ charcos del camino
        // Charquitos en las huellas, frente a cada corral: aparecen al regar y se secan solos (Charcos.cs).
        static Charcos BuildCharcos(Game game)
        {
            // un charco: disco chato de borde irregular, de radio 1 (cada uno lo estira a su manera)
            const int tramos = 22;
            var v = new List<Vector3> { Vector3.zero }; var n = new List<Vector3> { Vector3.up }; var t = new List<int>();
            for (int i = 0; i < tramos; i++)
            {
                float a = i * Mathf.PI * 2 / tramos, r = 0.8f + 0.26f * GroundShape.Noise(i * 0.55f + 2.3f, 7.7f);
                v.Add(new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r)); n.Add(Vector3.up);
                t.AddRange(new[] { 0, 1 + (i + 1) % tramos, 1 + i });
            }
            var mesh = new Mesh { name = "CharcoCamino" };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
            SaveAsset(mesh, $"{Gen}/CharcoCamino.asset");
            var mat = MaterialLibrary.Get("M_Charco_Camino");
            var raiz = new GameObject("Charcos"); var ch = raiz.AddComponent<Charcos>();
            ch.game = game;
            int total = Razas.Count * Paisaje.CharcosPorCorral;
            ch.charcos = new Transform[total]; ch.tam = new Vector3[total];
            var rnd = new System.Random(19);
            float R01() => (float)rnd.NextDouble();
            for (int c = 0; c < Razas.Count; c++)
                for (int i = 0; i < Paisaje.CharcosPorCorral; i++)
                {
                    Vector2 p = Paisaje.Charco(c, i);
                    var go = new GameObject($"Charco_{c + 1}_{i + 1}"); go.transform.SetParent(raiz.transform, false);
                    go.transform.position = new Vector3(p.x, GroundShape.Height(p.x, p.y) + 0.012f, p.y);
                    go.transform.rotation = Quaternion.Euler(0, (R01() - 0.5f) * 24f, 0);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
                    mr.shadowCastingMode = ShadowCastingMode.Off; mr.lightProbeUsage = LightProbeUsage.Off;
                    int k = c * Paisaje.CharcosPorCorral + i;
                    ch.charcos[k] = go.transform;
                    ch.tam[k] = new Vector3(Mathf.Lerp(0.17f, 0.24f, R01()), 1, Mathf.Lerp(0.36f, 0.7f, R01()));   // angosto y largo: sigue la huella
                    go.transform.localScale = Vector3.zero; go.SetActive(false);
                }
            return ch;
        }
    }
}
