// Cosecha · la isla (ROADMAP §9.6, punto 3): el mar, las islas del horizonte y la caleta. Las cuentas están en Runtime/Isla.cs.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cosecha.EditorTools
{
    public static partial class SceneBuilder
    {
        static void BuildIsla(Transform padre)
        {
            BuildMar(padre);
            BuildVecinas(padre);
            BuildCaleta(padre);
            BuildPalmeras(padre);
        }

        // Un modelo de isla.py parado en un lugar, con el frente («Frente» en el FBX) hacia ese lado.
        static GameObject ModeloIsla(string fbx, Vector3 pos, Vector2 frente, Transform padre)
        {
            var go = Place(Models + fbx + ".fbx", pos, 0, 1, padre, "M_Local");
            if (!go) { Debug.LogWarning($"[Cosecha] Isla: falta {fbx}.fbx"); return null; }
            var f = PlantField.FindDeep(go.transform, "Frente");
            if (f)
            {
                Vector3 d = f.position - pos; d.y = 0;
                go.transform.RotateAround(pos, Vector3.up, Vector3.SignedAngle(d, new Vector3(frente.x, 0, frente.y), Vector3.up));
            }
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.lightProbeUsage = LightProbeUsage.Off;
            return go;
        }
        static void CajaChoque(Transform padre, string nombre, Vector3 centro, Vector3 tam, float yaw = 0)
        {
            var c = new GameObject(nombre); c.transform.SetParent(padre, false);
            c.transform.SetPositionAndRotation(centro, Quaternion.Euler(0, yaw, 0));
            c.AddComponent<BoxCollider>().size = tam;
        }

        // El sendero cruza el alambrado abajo del arco y termina en el muelle.
        const float MuelleHondo = 3.2f;   // de las tablas a la base de los postes (CUBIERTA en isla.py)
        static void BuildCaleta(Transform padre)
        {
            var g = new GameObject("Caleta").transform; g.SetParent(padre, false);
            Vector2 a = Isla.MuelleDesde, b = Isla.MuelleHasta;
            ModeloIsla("Muelle", new Vector3(a.x, Isla.MuelleAlto - MuelleHondo, a.y), Vector2.right, g);
            float x0 = a.x + 0.6f, x1 = b.x;
            CajaChoque(g, "ColMuelle", new Vector3((x0 + x1) / 2, Isla.MuelleAlto - 0.15f, a.y), new Vector3(x0 - x1, 0.3f, Isla.MuelleMedio * 2 + 0.3f));
            CajaChoque(g, "ColCajones", new Vector3(a.x - 18.3f, Isla.MuelleAlto + 0.35f, a.y - 0.72f), new Vector3(0.6f, 0.7f, 0.7f));

            Vector2 p = Isla.Sendero[1], q = Isla.Sendero[2], cruce = p; float R = GroundShape.PlayLim + GroundShape.AlambradoAfuera;
            for (float k = 0; k <= 1; k += 0.002f) { cruce = Vector2.Lerp(p, q, k); if (GroundShape.Radio(cruce.x, cruce.y) >= R) break; }
            Vector2 d = (p - q).normalized, l = new Vector2(d.y, -d.x);
            ModeloIsla("Arco_Sendero", new Vector3(cruce.x, GroundShape.Height(cruce.x, cruce.y) - 0.05f, cruce.y), d, g);
            foreach (int s in new[] { -1, 1 })
            {
                var c = cruce + l * (1.98f * s);
                CajaChoque(g, "ColArco", new Vector3(c.x, 1.4f, c.y), new Vector3(0.36f, 3.2f, 0.36f));
            }
        }

        // El bote, amarrado al muelle. Quieto choca; navegando lo mueve Game.Bote.cs.
        // El hilo y los anillos que larga el volcán, con el material de las partículas del juego.
        static void BuildVolcanFuma(Game game)
        {
            var c = Paisaje.Cerro; var go = new GameObject("VolcanFuma");
            go.transform.position = new Vector3(c.x, GroundShape.Height(c.x, c.y) + 3f, c.y);
            go.AddComponent<VolcanFuma>().material = game.fx ? game.fx.particleMaterial : null;
        }

        static BoteVista BuildBote()
        {
            var raiz = new GameObject("Bote"); var bv = raiz.AddComponent<BoteVista>();
            var pos = new Vector3(Bote.Amarra.x, Isla.Mar - Bote.Flota, Bote.Amarra.y);
            raiz.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, Bote.AmarraRumbo * Mathf.Rad2Deg, 0));
            var cuerpo = new GameObject("Cuerpo").transform; cuerpo.SetParent(raiz.transform, false);
            var v = raiz.AddComponent<VehiculoVista>(); v.tipo = Vehiculo.Cuatri; v.cuerpo = cuerpo;
            if (!MovilDesdeModelo(v, cuerpo, "Bote.fbx")) { Debug.LogWarning("[Cosecha] Isla: falta Bote.fbx"); Object.DestroyImmediate(raiz); return null; }
            foreach (var m in new[] { v.punoI, v.punoD }) if (m && v.manillar) m.SetParent(v.manillar, true);   // las manos doblan con el manubrio
            foreach (var r in raiz.GetComponentsInChildren<Renderer>()) r.lightProbeUsage = LightProbeUsage.Off;
            // la tapa invisible a la altura de la borda (Cosecha/Tapa), con el contorno de casco() en isla.py
            {
                var vs = new List<Vector3>(); var ts = new List<int>(); const int n = 20;
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n, b = 0.80f * (0.80f + 0.20f * Mathf.Sin(Mathf.Min(t / 0.45f, 1) * Mathf.PI / 2)) * (1 - Mathf.Pow(Mathf.Max(0, (t - 0.45f) / 0.55f), 2.3f));
                    float alto = 0.70f + 0.05f * (1 - t) + 0.34f * Mathf.Pow(Mathf.Max(0, (t - 0.25f) / 0.75f), 2) - 0.03f, z = (t - 0.5f) * Bote.Largo;
                    vs.Add(new Vector3(-b, alto, z)); vs.Add(new Vector3(b, alto, z));
                    if (i < n) { int k = i * 2; ts.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); }
                }
                var mesh = new Mesh { name = "TapaBote" }; mesh.SetVertices(vs); mesh.SetTriangles(ts, 0); mesh.RecalculateBounds(); SaveAsset(mesh, $"{Gen}/TapaBote.asset");
                var tapa = new GameObject("Tapa"); tapa.transform.SetParent(cuerpo, false); tapa.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = tapa.AddComponent<MeshRenderer>(); mr.sharedMaterial = Mat("TapaBote", "Cosecha/Tapa"); mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            }
            bv.puesto = v; bv.cuerpo = cuerpo; bv.helice = PlantField.FindDeep(cuerpo, "Helice");
            // los ojos del que va sentado quedan a la altura de siempre sobre estos pies
            var pies = new GameObject("Pies").transform; pies.SetParent(raiz.transform, false);
            var asiento = raiz.transform.InverseTransformPoint(v.asiento.position);
            pies.localPosition = new Vector3(0, asiento.y + OjoBote - 1.65f, asiento.z - 0.04f); bv.pies = pies;
            var bc = raiz.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.4f, 0); bc.size = new Vector3(Bote.Manga, 0.9f, Bote.Largo); bv.choque = bc;
            return bv;
        }
        const float OjoBote = 0.70f;   // de la cadera a los ojos, sentado

        // ------------------------------------------------------------------ palmeras
        // Van donde estaban los árboles del borde del lado del mar (BuildScatter las anota) y sueltas por la playa, en grupos de
        // dos o tres. Se funden por tramos de costa: cuánto se hamaca cada hoja va en la UV, así que el viento sigue andando.
        static readonly List<(Vector3 p, int modelo, float giro, float tam)> palmeras = new List<(Vector3, int, float, float)>();
        static void BuildPalmeras(Transform padre)
        {
            var rnd = new System.Random(29); float R() => (float)rnd.NextDouble();
            bool Libre(Vector2 q, float m) { foreach (var x in palmeras) if ((new Vector2(x.p.x, x.p.z) - q).sqrMagnitude < m * m) return false; return true; }
            void Plantar(Vector2 q)
            {
                float d = Isla.Tierra(q.x, q.y);
                if (d < 4.5f || GroundShape.Radio(q.x, q.y) < GroundShape.PlayR + 1f || Isla.AlSendero(q) < 2.6f || Vector2.Distance(q, Isla.Lote) < Isla.LoteR - 0.5f || !Libre(q, 1.9f)) return;
                if (GroundShape.Height(q.x, q.y) > 7f || Paisaje.EnElAgua(q.x, q.y, 1.5f) || Paisaje.EnClaro(Paisaje.Rumbo(q.x, q.y)) && GroundShape.Radio(q.x, q.y) < 46f) return;
                palmeras.Add((new Vector3(q.x, GroundShape.Height(q.x, q.y) - 0.12f, q.y), rnd.Next(3), R() * 360f, Mathf.Lerp(0.85f, 1.2f, R())));
            }
            for (int i = 0; i < 74; i++)
            {
                // a lo largo de toda la costa, entre la arena seca y el pasto; en la loma, la mitad
                float parte = (i + R() * 0.8f) / 74f; Vector2 q = Vector2.zero; bool hay = false; float busca = 5.5f + 7f * R();
                for (float r = 38f; r < 200f; r += 0.5f) { q = Mapa.Contorno(parte, r); if (Isla.Tierra(q.x, q.y) < busca) { hay = true; break; } }
                if (!hay || (Isla.Loma(q.x, q.y) > 0.5f && R() < 0.5f)) continue;
                int n = R() < 0.35f ? 1 : R() < 0.6f ? 2 : 3;
                for (int k = 0; k < n; k++) Plantar(q + new Vector2(R() - 0.5f, R() - 0.5f) * 6.5f);
            }
            // las de la caleta, puestas a mano: enmarcan el muelle sin taparlo
            foreach (var q in new[] { new Vector2(-39.6f, -11.8f), new Vector2(-41.2f, -13.4f), new Vector2(-38.4f, 0.4f), new Vector2(-40.6f, 2.2f), new Vector2(-37.2f, 3.6f), new Vector2(-33f, -22.4f) }) Plantar(q);

            var modelos = new GameObject[3]; for (int i = 0; i < 3; i++) modelos[i] = AssetDatabase.LoadAssetAtPath<GameObject>(Models + $"Palmera_{i + 1}.fbx");
            if (!modelos[0]) { Debug.LogWarning("[Cosecha] Isla: faltan las palmeras"); palmeras.Clear(); return; }
            var raiz = new GameObject("Palmeras").transform; raiz.SetParent(padre, false);
            const int tramos = 14; int mallas = 0;
            var piezas = new Dictionary<(int, string), List<CombineInstance>>(); var mats = new Dictionary<string, Material>();
            foreach (var x in palmeras)
            {
                var inst = (GameObject)Object.Instantiate(modelos[x.modelo] ? modelos[x.modelo] : modelos[0]);
                inst.transform.position = x.p; inst.transform.rotation = Quaternion.Euler(0, x.giro, 0) * inst.transform.localRotation; inst.transform.localScale *= x.tam;
                MaterialLibrary.Remap(inst, "M_Local");
                int tramo = Mathf.Min(tramos - 1, (int)(Mapa.Vuelta(x.p.x, x.p.z) / 360f * tramos));
                foreach (var mf in inst.GetComponentsInChildren<MeshFilter>())
                {
                    var ms = mf.GetComponent<MeshRenderer>().sharedMaterials;
                    for (int s = 0; s < mf.sharedMesh.subMeshCount; s++)
                    {
                        var m = ms[Mathf.Min(s, ms.Length - 1)]; var k = (tramo, m.name); mats[m.name] = m;
                        if (!piezas.TryGetValue(k, out var l)) piezas[k] = l = new List<CombineInstance>();
                        l.Add(new CombineInstance { mesh = mf.sharedMesh, subMeshIndex = s, transform = mf.transform.localToWorldMatrix });
                    }
                }
                Object.DestroyImmediate(inst);
                if (Isla.Afuera(new Vector2(x.p.x, x.p.z), out _) < 1.5f)
                {
                    var c = new GameObject("TroncoPalmera").AddComponent<CapsuleCollider>(); c.transform.SetParent(raiz, false); c.transform.position = x.p;
                    c.radius = 0.24f * x.tam; c.height = 4f; c.center = new Vector3(0, 1.8f, 0);
                }
            }
            foreach (var kv in piezas)
            {
                var mesh = new Mesh { name = $"Palmeras_{kv.Key.Item1}_{kv.Key.Item2}", indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(kv.Value.ToArray(), true, true); mesh.RecalculateBounds();
                SaveAsset(mesh, $"{Gen}/{mesh.name}.asset"); mallas++;
                var go = new GameObject(mesh.name); go.transform.SetParent(raiz, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mats[kv.Key.Item2]; mr.lightProbeUsage = LightProbeUsage.Off;
            }
            Debug.Log($"[Cosecha] Isla: {palmeras.Count} palmeras en {mallas} mallas");
            palmeras.Clear();
        }

        static Material MatMar()
        {
            var m = Mat("Mar", "Cosecha/Mar"); m.shader = Shader.Find("Cosecha/Mar");
            // el horizonte del mar se funde con el del cielo: los mismos colores que Cosecha/Sky
            var cielo = Mat("Cielo", "Cosecha/Sky");
            foreach (var c in new[] { "_TopColor", "_HorizonColor", "_SunGlow" }) m.SetColor(c, cielo.GetColor(c));
            m.SetFloat("_HorizonPower", cielo.GetFloat("_HorizonPower"));
            EditorUtility.SetDirty(m);
            return m;
        }

        // El mar: una sola malla a la altura del agua. Cerca de la isla va fina y cada vértice sabe a cuántos metros está la
        // orilla y qué tan hondo es (de ahí salen el color y la espuma); lejos, unos pocos cuadrados enormes hasta el horizonte.
        static void BuildMar(Transform padre)
        {
            const float paso = 2f;
            float[] lejos = { 12f, 40f, 110f, 260f, 600f, 1400f };
            List<float> Linea(float a, float b)
            {
                var l = new List<float>();
                for (int i = lejos.Length - 1; i >= 0; i--) l.Add(a - lejos[i]);
                for (float x = a; x < b; x += paso) l.Add(x);
                l.Add(b); foreach (float d in lejos) l.Add(b + d);
                return l;
            }
            var xs = Linea(TerrenoX0, TerrenoX1); var zs = Linea(TerrenoZ0, TerrenoZ1);
            int nx = xs.Count, nz = zs.Count;
            var tierra = new float[nx * nz];
            for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++) tierra[j * nx + i] = Isla.Tierra(xs[i], zs[j]);
            var nuevo = new int[nx * nz]; for (int i = 0; i < nuevo.Length; i++) nuevo[i] = -1;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            int V(int i, int j)
            {
                int k = j * nx + i; if (nuevo[k] >= 0) return nuevo[k];
                float x = xs[i], z = zs[j], d = Mathf.Clamp(tierra[k], -80f, 8f);
                bool adentro = x >= TerrenoX0 && x <= TerrenoX1 && z >= TerrenoZ0 && z <= TerrenoZ1;
                v.Add(new Vector3(x, Isla.Mar, z)); uv.Add(new Vector2(d, adentro ? Isla.Mar - GroundShape.Height(x, z) : Isla.HondoMax));
                return nuevo[k] = v.Count - 1;
            }
            for (int j = 0; j < nz - 1; j++)
                for (int i = 0; i < nx - 1; i++)
                {
                    int k = j * nx + i;
                    if (Mathf.Min(Mathf.Min(tierra[k], tierra[k + 1]), Mathf.Min(tierra[k + nx], tierra[k + nx + 1])) > 3f) continue;   // abajo de la isla no hace falta agua
                    int a = V(i, j), b = V(i + 1, j), c = V(i, j + 1), d = V(i + 1, j + 1);
                    t.AddRange(new[] { a, c, b, b, c, d });
                }
            var mesh = new Mesh { name = "Mar", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
            SaveAsset(mesh, $"{Gen}/Mar.asset");
            var go = new GameObject("Mar"); go.transform.SetParent(padre, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = MatMar();
            mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false; mr.lightProbeUsage = LightProbeUsage.Off;
            Debug.Log($"[Cosecha] Isla: el mar, {v.Count} vértices");
        }

        // Las islas del horizonte: lomas bajas con dos cerros. La niebla las va lavando; son la escala del mar.
        static void BuildVecinas(Transform padre)
        {
            Color pie = Hex("#5c8a5c"), cresta = Hex("#7fa468"), arena = Hex("#d9c79c");
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            const int tramos = 40, anillos = 9;
            for (int i = 0; i < Isla.Vecinas.Length; i++)
            {
                var w = Isla.Vecinas[i]; var giro = Quaternion.Euler(0, w.giro, 0); int i0 = v.Count;
                for (int r = 0; r <= anillos; r++)
                    for (int s = 0; s < tramos; s++)
                    {
                        float k = r / (float)anillos, a = s * Mathf.PI * 2 / tramos, h = Isla.PerfilVecina(i, k, a);
                        float borde = 0.86f + 0.28f * GroundShape.Noise(Mathf.Cos(a) * 2 + i * 5, Mathf.Sin(a) * 2);
                        Vector3 p = giro * new Vector3(Mathf.Cos(a) * k * borde * w.ancho, 0, Mathf.Sin(a) * k * borde * w.ancho * 0.55f);
                        v.Add(new Vector3(w.en.x + p.x, r == anillos ? Isla.Mar - 1f : Isla.Mar + 0.5f + h * w.alto, w.en.y + p.z));
                        var col = Color.Lerp(pie, cresta, h) * (0.9f + 0.2f * GroundShape.Noise(p.x * 0.09f, p.z * 0.09f));
                        if (r == anillos) col = arena; else if (r == anillos - 1) col = Color.Lerp(col, arena, 0.25f);
                        col.a = 1; c.Add(col);
                    }
                for (int r = 0; r < anillos; r++)
                    for (int s = 0; s < tramos; s++)
                    {
                        int a = i0 + r * tramos + s, b = i0 + r * tramos + (s + 1) % tramos, d = a + tramos, e = b + tramos;
                        t.AddRange(new[] { a, b, d, b, e, d });
                    }
            }
            var mesh = new Mesh { name = "IslasLejanas", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetColors(c); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            SaveAsset(mesh, $"{Gen}/IslasLejanas.asset");
            var go = new GameObject("IslasLejanas"); go.transform.SetParent(padre, false); go.isStatic = true;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = MaterialLibrary.Get("M_Paisaje_Sierra");
            mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false; mr.lightProbeUsage = LightProbeUsage.Off;
        }
    }
}
