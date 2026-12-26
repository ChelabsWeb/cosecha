// Cosecha · arma la escena de la rebanada vertical entera por código (reproducible).
// Menú: Cosecha → Construir escena. Batch: -executeMethod Cosecha.EditorTools.SceneBuilder.BuildBatch
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Cosecha.EditorTools
{
    public static partial class SceneBuilder
    {
        public const string ScenePath = "Assets/Cosecha/Scenes/Chacra.unity";
        const string Gen = "Assets/Cosecha/Generated";
        const string Prefabs = "Assets/Cosecha/Prefabs";
        const string Models = "Assets/Cosecha/Art/Models/";
        const string QModels = "Assets/Cosecha/Art/Quaternius/Nature/Models/";
        public const int ViewModelLayer = 6;

        [MenuItem("Cosecha/Construir escena")]
        public static void Build()
        {
            Directory.CreateDirectory(Gen); Directory.CreateDirectory(Prefabs); Directory.CreateDirectory("Assets/Cosecha/Scenes");
            EnsureLayer(ViewModelLayer, "ViewModel");
            PrepararChacra();   // SceneBuilder.Chacra.cs: niveles de detalle de las plantas y los árboles
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sun = BuildLighting();
            BuildPost();
            var ground = BuildGround();
            SueloPaisaje(ground);   // SceneBuilder.Paisaje.cs: el shader del suelo y sus datos
            BuildPasto();           // SceneBuilder.Paisaje.cs: el pasto en matas (antes BuildGrass)
            var rnd = new System.Random(11);
            BuildScatter(rnd);
            BuildPaisaje();     // SceneBuilder.Paisaje.cs: sierras del fondo, hitos y árboles más livianos
            BuildAlambrado();   // SceneBuilder.Chacra.cs
            var corrales = BuildCorrales(rnd);
            var club = BuildClub(out var hopper, out var shopSpot, out var cashierSpot);
            BuildGordo(club.transform, cashierSpot, shopSpot);
            var field = BuildField();
            var player = BuildPlayer(out var cam, out var vm);
            var game = BuildGame(player, cam, field, vm, hopper, shopSpot);
            game.corrales = corrales;
            BuildCharcos(game);   // SceneBuilder.Paisaje.cs: charcos del camino después del riego
            game.tolvaFondo = BuildTolvaFondo();
            game.aspiRota = BuildAspiRota(hopper);
            game.riego = BuildRiego();
            game.cotorras = BuildCotorras();
            game.autoGomera = BuildAutoGomera();
            game.cano = BuildCano();
            game.dron = BuildDron();
            game.deuda = BuildDeuda();
            game.casa = BuildCasa(club.transform);
            BuildRadio(club.transform, game, hopper);   // la radio del mostrador (SceneBuilder.Radio.cs)
            game.cueva = BuildCueva();
            BuildGaleria(game, field);   // línea cueva: faroles, razas de cueva, vía y geodas (SceneBuilder.Galeria.cs)
            game.rancho = BuildRancho(game.cueva);
            game.hongos = BuildHongos(game.cueva, game);   // línea hongos (SceneBuilder.Hongos.cs)
            BuildDecorado(game);   // línea cueva: el kit, el piso, las goteras y los murciélagos (SceneBuilder.Decorado.cs)
            game.vehiculos = BuildVehiculos(hopper);
            game.cuerpo = BuildCuerpo();
            BuildHerramientas(game, vm, game.cuerpo, club.transform);   // línea chacra: guadaña y ciclón con modelo propio (SceneBuilder.Chacra.cs)
            game.pistaccio = BuildPistaccio(hopper);   // línea mascota (SceneBuilder.Pistaccio.cs)

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[Cosecha] Escena construida: " + ScenePath);
        }

        public static void BuildBatch()
        {
            try { Build(); EditorApplication.Exit(0); }
            catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        // ------------------------------------------------------------------ luz
        static Light BuildLighting()
        {
            var go = new GameObject("Sol");
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = new Color(1f, 0.87f, 0.70f);
            l.intensity = 1.65f;
            l.shadows = LightShadows.Soft; l.shadowStrength = 0.82f; l.shadowBias = 0.04f; l.shadowNormalBias = 0.35f;
            SolBarato(l);   // SceneBuilder.Chacra.cs
            Vector3 toSun = new Vector3(0.55f, 0.33f, 0.77f).normalized;          // hora dorada, de frente-derecha mirando al campo
            go.transform.rotation = Quaternion.LookRotation(-toSun, Vector3.up);
            RenderSettings.sun = l;

            var sky = Mat("Cielo", "Cosecha/Sky");
            RenderSettings.skybox = sky;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = Paisaje.NieblaDesde; RenderSettings.fogEndDistance = Paisaje.NieblaHasta;
            RenderSettings.fogColor = new Color(0.80f, 0.82f, 0.86f);   // perspectiva aérea fría: contrasta con el frente cálido
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;

            var amb = new GameObject("Ambiente").AddComponent<AmbientSetup>();
            amb.Apply();
            return l;
        }

        static Material Mat(string name, string shader)
        {
            string path = $"{MaterialLibrary.Dir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { Directory.CreateDirectory(MaterialLibrary.Dir); m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
            return m;
        }

        // ------------------------------------------------------------------ posproceso
        static void BuildPost()
        {
            string path = "Assets/Cosecha/Settings/Posproceso.asset";
            Directory.CreateDirectory("Assets/Cosecha/Settings");
            AssetDatabase.DeleteAsset(path);
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, path);

            var tm = Add<Tonemapping>(p); tm.mode.Override(TonemappingMode.Neutral);
            var ca = Add<ColorAdjustments>(p); ca.postExposure.Override(0f); ca.contrast.Override(12f); ca.saturation.Override(8f);
            var wb = Add<WhiteBalance>(p); wb.temperature.Override(3f); wb.tint.Override(-2f);
            var smh = Add<ShadowsMidtonesHighlights>(p);
            smh.shadows.Override(new Vector4(0.93f, 0.96f, 1.12f, 0f));
            smh.highlights.Override(new Vector4(1.04f, 1.0f, 0.93f, 0f));
            var bl = Add<Bloom>(p); bl.threshold.Override(0.95f); bl.intensity.Override(0.45f); bl.scatter.Override(0.65f); bl.tint.Override(new Color(1f, 0.9f, 0.75f));
            var vg = Add<Vignette>(p); vg.intensity.Override(0.2f); vg.smoothness.Override(0.45f); vg.color.Override(new Color(0.25f, 0.13f, 0.05f));
            EditorUtility.SetDirty(p);

            var go = new GameObject("Posproceso");
            var v = go.AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = p; v.priority = 1;
        }

        static T Add<T>(VolumeProfile p) where T : VolumeComponent
        {
            var c = p.Add<T>(true);
            c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(c, p);
            return c;
        }

        // ------------------------------------------------------------------ terreno
        static GameObject BuildGround()
        {
            // a lo ancho: fina en el camino y el club, media hasta el borde de los corrales y gruesa afuera
            var xs = new List<float>(); float bx = Corrales.MedioCamino + Corrales.Ancho + 1.5f;
            for (float x = -110; x < 110;) { xs.Add(x); float ax = Mathf.Abs(x + 0.01f); x += ax < 9 ? 0.25f : ax < bx ? 0.35f : 1.6f; }
            xs.Add(110);
            // a lo largo: fina en el club y en cada corral (los camellones), pareja en el camino y gruesa en las sierras
            var zs = new List<float>();
            for (float z = -110; z < GroundShape.Norte.y + 114.5f;)
            {
                zs.Add(z);
                bool fina = z >= -18 && z < Corrales.Valla(0).yMax + 1;
                for (int c = 1; c < Razas.Count; c++) fina |= z >= Corrales.Valla(c).yMin - 1 && z < Corrales.Valla(c).yMax + 1;
                z += fina ? 0.2f : z >= -18 && z < Mapa.CaminoHasta + 10 ? 0.55f : 1.6f;
            }
            // refinamiento intermedio
            int nx = xs.Count, nz = zs.Count;
            var verts = new Vector3[nx * nz]; var cols = new Color[nx * nz]; var nrm = new Vector3[nx * nz]; var uvs = new Vector2[nx * nz];
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    float x = xs[i], z = zs[j]; int k = j * nx + i;
                    verts[k] = new Vector3(x, GroundShape.Height(x, z), z);
                    cols[k] = GroundShape.GroundColor(x, z);
                    nrm[k] = GroundShape.Normal(x, z);
                    uvs[k] = new Vector2(x, z) * 0.25f;
                }
            var tris = new List<int>((nx - 1) * (nz - 1) * 6);
            for (int j = 0; j < nz - 1; j++)
                for (int i = 0; i < nx - 1; i++)
                {
                    int a = j * nx + i, b = a + 1, c = a + nx, d = c + 1;
                    // la boca del pozo de la cueva (ROADMAP §8.17): sin suelo adentro del cuadrado de la trampilla
                    float cx = (xs[i] + xs[i + 1]) * 0.5f - Cueva.Trampilla.x, cz = (zs[j] + zs[j + 1]) * 0.5f - Cueva.Trampilla.y;
                    if (Mathf.Abs(cx) < Cueva.Lado * 0.5f && Mathf.Abs(cz) < Cueva.Lado * 0.5f) continue;
                    tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(b); tris.Add(c); tris.Add(d);
                }
            var mesh = new Mesh { name = "Terreno", indexFormat = IndexFormat.UInt32 };
            mesh.vertices = verts; mesh.colors = cols; mesh.normals = nrm; mesh.uv = uvs; mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            SaveAsset(mesh, $"{Gen}/Terreno.asset");

            var go = new GameObject("Terreno");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = MaterialLibrary.Get("Ground");
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            Debug.Log($"[Cosecha] Terreno {nx}×{nz} = {verts.Length} vértices");
            return go;
        }

        static void SaveAsset(Object o, string path)
        {
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(o, path);
        }

        // ------------------------------------------------------------------ pasto
        static void BuildGrass()
        {
            var parent = new GameObject("Pasto").transform;
            var mat = MaterialLibrary.Get("GrassBlades");
            var rnd = new System.Random(3);
            float R() => (float)rnd.NextDouble();
            const float tile = 8f, reach = GroundShape.PlayR + 6f;
            int total = 0;
            for (float tz = -reach; tz < reach; tz += tile)
                for (float tx = -reach; tx < reach; tx += tile)
                {
                    var v = new List<Vector3>(); var c = new List<Color>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
                    Vector3 center = new Vector3(tx + tile / 2, 0, tz + tile / 2);
                    float rc = GroundShape.Radio(center.x, center.z);
                    if (rc > reach + 4) continue;
                    float density = PastoDensidad(rc, reach, center.z);   // SceneBuilder.Chacra.cs
                    int count = Mathf.RoundToInt(density * tile * tile);
                    for (int b = 0; b < count; b++)
                    {
                        float x = tx + R() * tile, z = tz + R() * tile;
                        if (Mathf.Abs(x - Cueva.Trampilla.x) < 1.9f && Mathf.Abs(z - Cueva.Trampilla.y) < 1.7f) continue;   // la trampilla
                        float m = GroundShape.GrassMask(x, z);
                        float patch = GroundShape.Fbm(x * 0.25f + 5, z * 0.25f, 3);
                        if (R() > m * Mathf.SmoothStep(0.25f, 0.55f, patch + 0.15f)) continue;
                        float y = GroundShape.Height(x, z);
                        float h = Mathf.Lerp(0.12f, 0.30f, Mathf.Pow(R(), 1.6f)) * Mathf.Lerp(0.75f, 1.15f, patch);
                        float w = Mathf.Lerp(0.06f, 0.10f, R());
                        float yaw = R() * Mathf.PI * 2, bend = Mathf.Lerp(0.12f, 0.3f, R());
                        Vector3 right = new Vector3(Mathf.Cos(yaw), 0, Mathf.Sin(yaw)), fwd = new Vector3(-right.z, 0, right.x);
                        Color gc = GroundShape.GroundColor(x, z);
                        Color baseC = gc; baseC.a = 1;                                   // la base se funde con el suelo: nada de raíz oscura
                        Color tipC = Color.Lerp(gc * 1.18f, new Color(0.82f, 0.86f, 0.48f), 0.12f + R() * 0.12f); tipC.a = 1;
                        Vector3 gn = GroundShape.Normal(x, z);
                        int i0 = v.Count;
                        // 5 vértices: dos pares + punta, curvado hacia adelante
                        float[] hs = { 0, 0.45f, 1f };
                        float[] ws = { 1, 0.8f, 0 };
                        for (int s = 0; s < 3; s++)
                        {
                            float k = hs[s];
                            Vector3 p = new Vector3(x, y, z) + Vector3.up * h * k + fwd * bend * k * k * h * 2.2f;
                            Color cc = Color.Lerp(baseC, tipC, k);
                            Vector3 nn = gn;                                                  // misma luz que el suelo: sin caras en sombra
                            if (s < 2)
                            {
                                v.Add(p - right * w * ws[s] * 0.5f); v.Add(p + right * w * ws[s] * 0.5f);
                                c.Add(cc); c.Add(cc); n.Add(nn); n.Add(nn); uv.Add(new Vector2(0, k)); uv.Add(new Vector2(1, k));
                            }
                            else { v.Add(p); c.Add(cc); n.Add(nn); uv.Add(new Vector2(0.5f, 1)); }
                        }
                        t.AddRange(new[] { i0, i0 + 2, i0 + 1, i0 + 1, i0 + 2, i0 + 3, i0 + 2, i0 + 4, i0 + 3 });
                        total++;
                    }
                    if (v.Count == 0) continue;
                    var mesh = new Mesh { name = $"Pasto_{tx}_{tz}", indexFormat = IndexFormat.UInt32 };
                    mesh.SetVertices(v); mesh.SetColors(c); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
                    mesh.RecalculateBounds();
                    SaveAsset(mesh, $"{Gen}/Pasto_{(int)tx}_{(int)tz}.asset");
                    var go = new GameObject(mesh.name); go.transform.SetParent(parent, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                }
            Debug.Log($"[Cosecha] Pasto: {total} hojas");
        }

        // ------------------------------------------------------------------ Quaternius
        static readonly Dictionary<string, GameObject> prefabCache = new Dictionary<string, GameObject>();

        // Crea (una vez) un prefab con los materiales de la biblioteca
        public static GameObject Prefab(string modelPath, string fallbackMat = null)
        {
            if (prefabCache.TryGetValue(modelPath, out var cached) && cached) return cached;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (!model) return null;
            string name = Path.GetFileNameWithoutExtension(modelPath);
            var inst = (GameObject)Object.Instantiate(model);
            inst.name = name;
            MaterialLibrary.Remap(inst, fallbackMat);
            foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.lightProbeUsage = LightProbeUsage.Off;
            string path = $"{Prefabs}/{name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(inst, path);
            Object.DestroyImmediate(inst);
            prefabCache[modelPath] = prefab;
            return prefab;
        }

        static GameObject Place(string model, Vector3 pos, float yawDeg, float scale, Transform parent, string fallback = null)
        {
            var pf = Prefab(model, fallback);
            if (!pf) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            // Los FBX de Quaternius traen la raíz con escala 100 y -90° en X: se compone, no se pisa.
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yawDeg, 0) * pf.transform.localRotation;
            go.transform.localScale = pf.transform.localScale * scale;
            return go;
        }

        static bool Blocked(float x, float z, float pad)
        {
            if (Corrales.En(new Vector2(x, z), pad) >= 0) return true;
            // el camino con lugar a los costados, el pistaccio del camino y el claro del final
            if (Mathf.Abs(x) < Corrales.MedioCamino + pad * 0.6f && z > Mapa.CaminoDesde && z < Mapa.CaminoHasta) return true;
            if (Vector2.Distance(new Vector2(x, z), Tolvas.Fondo) < 2.6f + pad || Vector2.Distance(new Vector2(x, z), Mapa.Final) < Mapa.ClaroFinal + pad) return true;
            if (x > -7 - pad && x < 7 + pad && z < -5.5f + pad && z > -17 - pad) return true;   // club
            if (Mathf.Abs(x - Cueva.Trampilla.x) < 2.6f + pad && Mathf.Abs(z - Cueva.Trampilla.y) < 2.1f + pad) return true;   // trampilla y castillete
            if (GroundShape.PathMask(x, z) > 0.2f) return true;
            return false;
        }

        static void BuildScatter(System.Random rnd)
        {
            var parent = new GameObject("Vegetacion").transform;
            var cols = new GameObject("Colisiones").transform;
            float R() => (float)rnd.NextDouble();
            string[] trees = { "CommonTree_1", "CommonTree_2", "CommonTree_3", "CommonTree_4", "CommonTree_5" };
            string[] twisted = { "TwistedTree_1", "TwistedTree_2", "TwistedTree_3", "TwistedTree_4", "TwistedTree_5" };
            string[] pines = { "Pine_1", "Pine_2", "Pine_3", "Pine_4", "Pine_5" };
            var placed = new List<Vector3>();
            bool Free(Vector3 p, float d) { foreach (var q in placed) if ((q - p).sqrMagnitude < d * d) return false; return true; }
            float PR = GroundShape.PlayR;
            // ang: 0..2π alrededor del contorno; r: metros al eje del camino. Las cantidades crecen con el mapa.
            float VC = Mapa.VecesContorno, VS = Mapa.VecesSuperficie * 0.6f;
            Vector3 AtPolar(float ang, float r) { var q = Mapa.Contorno(ang / (2 * Mathf.PI), r); return new Vector3(q.x, GroundShape.Height(q.x, q.y), q.y); }

            void Tree(Vector3 p, string m, float scale, bool sombra = true)
            {
                var go = Place(QModels + m + ".fbx", p - Vector3.up * 0.1f, R() * 360, scale, parent);
                if (!go) return;
                if (!sombra) SinSombra(go);
                placed.Add(p);
                // tronco: cápsula vertical en el pie del árbol (los FBX vienen con escala 100, por eso va en un objeto aparte)
                var c = new GameObject("Tronco_" + m).AddComponent<CapsuleCollider>();
                c.transform.SetParent(cols, false); c.transform.position = p;
                c.radius = 0.38f * scale; c.height = 6f; c.center = new Vector3(0, 3f, 0);
            }
            string Pick(float r) => r > PR + 14 && R() < 0.5f ? pines[(int)(R() * 5)] : (R() < 0.3f ? twisted[(int)(R() * 5)] : trees[(int)(R() * 5)]);

            // 1) borde: manchas de monte que cierran la zona de juego, con claros entre ellas para ver las sierras
            float K = PR / 26f;   // los radios de adentro se pensaron para una zona de 26 m: crecen con ella
            int clumps = Mathf.RoundToInt(17 * VC);
            for (int c = 0; c < clumps; c++)
            {
                float a0 = (c + 0.2f + R() * 0.5f) / clumps * Mathf.PI * 2;
                int n = 2 + (int)(R() * 3);
                for (int k = 0, tries = 0; k < n && tries < 40; tries++)
                {
                    float ang = a0 + (R() - 0.5f) * 0.22f / VC, r = PR + 0.5f + R() * 6f;
                    var p = AtPolar(ang, r);
                    if (Blocked(p.x, p.z, 3) || !Free(p, 3.6f)) continue;
                    Tree(p, Pick(r), Mathf.Lerp(0.95f, 1.35f, R())); k++;
                }
            }
            // 2) adentro: pocos árboles sueltos que dan sombra y referencia
            for (int i = 0, done = 0; i < 900 && done < 22; i++)
            {
                float ang = R() * Mathf.PI * 2, r = Mathf.Lerp(15 * K, PR - 4, R());
                var p = AtPolar(ang, r);
                if (Blocked(p.x, p.z, 4) || !Free(p, 8f)) continue;
                Tree(p, trees[(int)(R() * 5)], Mathf.Lerp(0.95f, 1.2f, R())); done++;
            }
            // 3) lejos: árboles sueltos en las sierras
            for (int i = 0, done = 0; i < 1200 && done < 32 * VC; i++)
            {
                float ang = R() * Mathf.PI * 2, r = Mathf.Lerp(PR + 9, PR + 44, Mathf.Pow(R(), 0.8f));
                var p = AtPolar(ang, r);
                if (!Free(p, 7f)) continue;
                Tree(p, Pick(r), Mathf.Lerp(0.85f, 1.3f, R()), sombra: false); done++;   // en las sierras: su sombra no se llega a ver
            }

            // arbustos, piedras, flores y matas: en manchas chicas, con aire entre ellas
            void Clumps(string[] models, int clumpCount, Vector2 perClump, float rMin, float rMax, float pad, Vector2 scale, float spread, float minDist, bool rock = false, bool sombra = true)
            {
                clumpCount = Mathf.RoundToInt(clumpCount * VS);
                for (int c = 0, tries = 0; c < clumpCount && tries < clumpCount * 40; tries++)
                {
                    var center = AtPolar(R() * Mathf.PI * 2, Mathf.Lerp(rMin, rMax, R()));
                    if (Blocked(center.x, center.z, pad + spread)) continue;
                    c++;
                    int n = Mathf.RoundToInt(Mathf.Lerp(perClump.x, perClump.y, R()));
                    for (int k = 0, t2 = 0; k < n && t2 < n * 12; t2++)
                    {
                        float a = R() * Mathf.PI * 2, d = spread * Mathf.Sqrt(R());
                        float x = center.x + Mathf.Cos(a) * d, z = center.z + Mathf.Sin(a) * d;
                        if (Blocked(x, z, pad)) continue;
                        var p = new Vector3(x, GroundShape.Height(x, z) - 0.03f, z);
                        if (!Free(p, minDist)) continue;
                        var go = Place(QModels + models[(int)(R() * models.Length)] + ".fbx", p, R() * 360, Mathf.Lerp(scale.x, scale.y, R()), parent);
                        placed.Add(p); k++;
                        if (rock && go) RockCollider(go, cols);
                        if (!sombra && go) SinSombra(go);
                    }
                }
            }
            Clumps(new[] { "Bush_Common", "Bush_Common_Flowers" }, 10, new Vector2(2, 3), 12 * K, PR + 2, 1.2f, new Vector2(0.8f, 1.3f), 2.5f, 1.8f);
            Clumps(new[] { "Rock_Medium_1", "Rock_Medium_2", "Rock_Medium_3" }, 7, new Vector2(1, 3), 14 * K, PR + 1, 2f, new Vector2(0.7f, 1.6f), 2.2f, 2.2f, rock: true);
            Clumps(new[] { "Fern_1", "Plant_1", "Plant_7" }, 9, new Vector2(2, 3), 10 * K, PR, 0.8f, new Vector2(0.7f, 1.0f), 1.6f, 1.1f);
            Clumps(new[] { "Flower_3_Group", "Flower_4_Group", "Flower_3_Single", "Flower_4_Single", "Clover_1", "Clover_2" }, 12, new Vector2(3, 5), 7 * K, PR - 2, 0.6f, new Vector2(0.8f, 1.2f), 1.8f, 0.6f, sombra: false);
            Clumps(new[] { "Grass_Common_Short", "Grass_Wispy_Short", "Grass_Common_Tall" }, 18, new Vector2(3, 5), 8 * K, PR, 0.5f, new Vector2(0.8f, 1.2f), 1.5f, 0.45f, sombra: false);
            Clumps(new[] { "Mushroom_Common" }, 3, new Vector2(2, 3), 16 * K, PR, 2, new Vector2(0.8f, 1.1f), 0.8f, 0.5f, sombra: false);
            Clumps(new[] { "Pebble_Round_1", "Pebble_Round_2", "Pebble_Round_3" }, 9, new Vector2(2, 3), 6 * K, PR - 2, 0.3f, new Vector2(0.7f, 1.2f), 1.2f, 0.6f, sombra: false);
        }

        // Piedra: cápsula vertical del tamaño de su caja en el mundo (los FBX traen escala 100; así no se depende de la malla)
        static void RockCollider(GameObject rock, Transform cols)
        {
            var rs = rock.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            var c = new GameObject("Piedra_" + rock.name).AddComponent<CapsuleCollider>();
            c.transform.SetParent(cols, false);
            c.transform.position = new Vector3(b.center.x, b.min.y, b.center.z);
            c.radius = Mathf.Max(0.2f, 0.42f * (b.extents.x + b.extents.z));
            c.height = Mathf.Max(b.size.y + 0.4f, c.radius * 2); c.center = new Vector3(0, c.height * 0.5f, 0);
        }

        // ------------------------------------------------------------------ corrales
        // Cómo se arma cada valla: alturas de los rieles, paso del relleno y su variación de alto, distancia entre postes.
        // Tiene que coincidir con lo que dibuja vallas.py en su lámina (cosecha-assets/previews/vallas_lamina.png).
        sealed class VallaKit
        {
            public float[] rieles; public float paso = 0.2f, altMin = 1, altMax = 1, espacio = 2.1f, margen = 0.12f; public bool giraPoste;
            static readonly Dictionary<string, VallaKit> todos = new Dictionary<string, VallaKit>
            {
                ["zorrino"] = new VallaKit { rieles = new[] { 0.42f, 0.88f }, espacio = 2.1f, giraPoste = true },
                ["gasolina"] = new VallaKit { rieles = new[] { 0.62f, 1.0f }, espacio = 2.0f, giraPoste = true },
                ["mandarina"] = new VallaKit { rieles = new[] { 0.3f, 0.78f }, paso = 0.17f, altMin = 0.9f, altMax = 1.05f, espacio = 2.1f },
                ["frutilla"] = new VallaKit { rieles = new[] { 0.25f, 0.7f }, paso = 0.165f, espacio = 2.1f },
                ["abuelo"] = new VallaKit { rieles = new[] { 0.14f, 0.9f }, paso = 0.14f, espacio = 2.0f, margen = 0.24f },
                ["mono"] = new VallaKit { rieles = new[] { 0.42f, 0.86f }, paso = 0.085f, altMin = 0.82f, altMax = 1.16f, espacio = 2.1f, giraPoste = true },
            };
            public static VallaKit De(string key) => todos[key];
        }
        struct Pieza { public Mesh mesh; public Material[] mats; public Matrix4x4 local; }
        struct Kit { public Pieza poste, riel, relleno, deco; }

        // Las piezas del FBX con los materiales de la biblioteca; local = cómo quedó la pieza al importarla (ejes de Unity).
        static Kit CargarKit(string key)
        {
            var pf = Prefab(Models + "Valla_" + key + ".fbx", "Placeholder");
            if (!pf) { Debug.LogWarning("[Cosecha] Falta Valla_" + key + ".fbx"); return default; }
            Pieza P(string n)
            {
                var t = PlantField.FindDeep(pf.transform, key + "_" + n);
                if (!t) return default;
                var mf = t.GetComponent<MeshFilter>(); var mr = t.GetComponent<MeshRenderer>();
                if (!mf || !mr) return default;
                return new Pieza { mesh = mf.sharedMesh, mats = mr.sharedMaterials, local = t.localToWorldMatrix };
            }
            return new Kit { poste = P("Poste"), riel = P("Riel"), relleno = P("Relleno"), deco = P("Deco") };
        }

        // Vallas con onda (una por raza), tranquera de madera sobre el camino y cartel pintado con el color de la raza.
        static CorralesVista BuildCorrales(System.Random rnd)
        {
            var parent = new GameObject("Corrales").transform;
            var vista = parent.gameObject.AddComponent<CorralesVista>();
            vista.hojas = new Transform[Razas.Count];
            var textos = new List<TextMesh>();
            float R() => (float)rnd.NextDouble();
            var wood = MaterialLibrary.Get("M_Tranquera");
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Cosecha/UI/Baloo2-800.ttf");
            const float hueco = 1.7f;   // ancho de la tranquera

            Vector3 G(Vector2 q) => new Vector3(q.x, GroundShape.Height(q.x, q.y), q.y);
            GameObject Prim(PrimitiveType t, string name, Transform par, Material m)
            {
                var go = GameObject.CreatePrimitive(t); Object.DestroyImmediate(go.GetComponent<Collider>());
                go.name = name; go.transform.SetParent(par, false); go.GetComponent<Renderer>().sharedMaterial = m; return go;
            }
            // Valla con onda por raza (cosecha-assets/blender/vallas.py): poste, riel estirable, relleno que se repite y,
            // a veces, un adorno por tramo. Todo lo de un corral se combina en una malla por material.
            var porMat = new Dictionary<Material, List<CombineInstance>>();
            var postes = new HashSet<Vector2Int>();
            VallaKit kit = null; Kit piezas = default;
            void Poner(Pieza p, Matrix4x4 m)
            {
                if (p.mesh == null) return;
                for (int s = 0; s < p.mesh.subMeshCount && s < p.mats.Length; s++)
                {
                    if (!porMat.TryGetValue(p.mats[s], out var l)) porMat[p.mats[s]] = l = new List<CombineInstance>();
                    l.Add(new CombineInstance { mesh = p.mesh, subMeshIndex = s, transform = m * p.local });
                }
            }
            Vector3 Poste(Vector2 q)
            {
                var p = G(q);
                if (postes.Add(Vector2Int.RoundToInt(q * 20)))
                    Poner(piezas.poste, Matrix4x4.TRS(p, Quaternion.Euler(R() * 3 - 1.5f, kit.giraPoste ? R() * 360 : (R() * 6 - 3), R() * 3 - 1.5f), Vector3.one));
                return p;
            }
            void Pared(Transform par, Vector2 a, Vector2 b)
            {
                var col = new GameObject("Choque").AddComponent<BoxCollider>(); col.transform.SetParent(par, false);
                var m = (a + b) * 0.5f; var d = b - a;
                col.transform.position = G(m) + Vector3.up * 0.7f;
                col.transform.rotation = Quaternion.LookRotation(new Vector3(d.x, 0, d.y));
                col.size = new Vector3(0.2f, 1.4f, d.magnitude);
            }
            // un tramo de valla de a hasta b: postes cada ~2 m, rieles y relleno entre ellos, adorno y un collider
            void Tramo(Transform par, Vector2 a, Vector2 b, Vector2 centro)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / kit.espacio));
                for (int i = 0; i < n; i++)
                {
                    Vector2 qa = Vector2.Lerp(a, b, i / (float)n), qb = Vector2.Lerp(a, b, (i + 1) / (float)n);
                    Vector3 pa = Poste(qa), pb = Poste(qb);
                    var dir = pb - pa; float len = dir.magnitude;
                    var rot = Quaternion.LookRotation(dir / len) * Quaternion.Euler(0, -90, 0);   // X local → a lo largo del tramo
                    foreach (var h in kit.rieles)
                        Poner(piezas.riel, Matrix4x4.TRS((pa + pb) * 0.5f + Vector3.up * h, rot, new Vector3(len, 1, 1)));
                    if (piezas.relleno.mesh != null)
                    {
                        float libre = len - 2 * kit.margen;
                        int k = Mathf.Max(1, Mathf.FloorToInt(libre / kit.paso) + 1);
                        for (int j = 0; j < k; j++)
                        {
                            float t = (kit.margen + (libre - (k - 1) * kit.paso) * 0.5f + j * kit.paso) / len;
                            var q = Vector2.Lerp(qa, qb, t);
                            Poner(piezas.relleno, Matrix4x4.TRS(G(q), rot, new Vector3(1, Mathf.Lerp(kit.altMin, kit.altMax, R()), 1)));
                        }
                    }
                    if (piezas.deco.mesh != null && R() < 0.6f)
                    {
                        var mid = Vector2.Lerp(qa, qb, 0.35f + 0.3f * R());
                        var afuera = (mid - centro).normalized;
                        var q = mid + afuera * 0.38f;
                        Poner(piezas.deco, Matrix4x4.TRS(G(q), Quaternion.Euler(0, R() * 360, 0), Vector3.one));
                    }
                }
                Pared(par, a, b);
            }

            for (int c = 0; c < Razas.Count; c++)
            {
                var cg = new GameObject("Corral_" + (c + 1) + "_" + Razas.Keys[c]).transform; cg.SetParent(parent, false);
                var r = Corrales.Valla(c); var t = Corrales.Tranquera(c); float d = Corrales.HaciaCamino(c);
                float xCamino = d > 0 ? r.xMax : r.xMin, xAfuera = d > 0 ? r.xMin : r.xMax;
                kit = VallaKit.De(Razas.Keys[c]); piezas = CargarKit(Razas.Keys[c]); porMat.Clear(); postes.Clear();
                var centro = Corrales.CentroDe(c);
                // tres lados enteros y el del camino partido por la tranquera
                Tramo(cg, new Vector2(xAfuera, r.yMin), new Vector2(xCamino, r.yMin), centro);
                Tramo(cg, new Vector2(xAfuera, r.yMax), new Vector2(xCamino, r.yMax), centro);
                Tramo(cg, new Vector2(xAfuera, r.yMin), new Vector2(xAfuera, r.yMax), centro);
                Tramo(cg, new Vector2(xCamino, r.yMin), new Vector2(xCamino, t.y - hueco / 2), centro);
                Tramo(cg, new Vector2(xCamino, t.y + hueco / 2), new Vector2(xCamino, r.yMax), centro);
                foreach (var kv in porMat)
                {
                    var mesh = new Mesh { name = "Valla_" + Razas.Keys[c] + "_" + kv.Key.name, indexFormat = IndexFormat.UInt32 };
                    mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                    mesh.RecalculateBounds();
                    var vg = new GameObject("Valla_" + kv.Key.name); vg.transform.SetParent(cg, false); vg.isStatic = true;
                    vg.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = vg.AddComponent<MeshRenderer>(); mr.sharedMaterial = kv.Key; mr.lightProbeUsage = LightProbeUsage.Off;
                }

                // tranquera: bisagra en el poste norte, la hoja cuelga hacia -z
                var bis = G(new Vector2(xCamino, t.y + hueco / 2));
                var hoja = new GameObject("Tranquera").transform; hoja.SetParent(cg, false); hoja.position = bis;
                float L = hueco - 0.08f;
                foreach (var y in new[] { 0.35f, 0.7f, 1.02f })
                {
                    var tabla = Prim(PrimitiveType.Cube, "Tabla", hoja, wood);
                    tabla.transform.localPosition = new Vector3(0, y, -L / 2); tabla.transform.localScale = new Vector3(0.05f, 0.11f, L);
                }
                foreach (var z in new[] { -0.04f, -L + 0.04f })
                {
                    var p = Prim(PrimitiveType.Cube, "Larguero", hoja, wood);
                    p.transform.localPosition = new Vector3(0, 0.6f, z); p.transform.localScale = new Vector3(0.06f, 1.0f, 0.08f);
                }
                var diag = Prim(PrimitiveType.Cube, "Diagonal", hoja, wood);
                diag.transform.localPosition = new Vector3(0, 0.68f, -L / 2); diag.transform.localScale = new Vector3(0.045f, 0.09f, Mathf.Sqrt(L * L + 0.45f));
                diag.transform.localRotation = Quaternion.Euler(Mathf.Atan2(0.67f, L) * Mathf.Rad2Deg, 0, 0);
                var hc = hoja.gameObject.AddComponent<BoxCollider>(); hc.center = new Vector3(0, 0.7f, -L / 2); hc.size = new Vector3(0.15f, 1.4f, L);
                vista.hojas[c] = hoja;

                // cartel: poste y tabla pintada con el color de la raza, paralela a la valla y mirando al camino.
                // La cara de frente es la -z local: se gira para que -z apunte a CartelFrente.
                var cq = Corrales.Cartel(c); var cp = G(cq); var fr = Corrales.CartelFrente(c);
                var cartel = new GameObject("Cartel").transform; cartel.SetParent(cg, false); cartel.position = cp;
                var pata = Prim(PrimitiveType.Cube, "Pata", cartel, wood);
                pata.transform.localPosition = new Vector3(0, 0.6f, 0.03f); pata.transform.localScale = new Vector3(0.09f, 1.2f, 0.09f);
                var tabla2 = Prim(PrimitiveType.Cube, "Tabla", cartel, MaterialLibrary.Get("M_Cartel_" + Razas.Keys[c]));
                tabla2.transform.localPosition = new Vector3(0, 1.25f, -0.03f); tabla2.transform.localScale = new Vector3(1.25f, 0.5f, 0.05f);
                var cc = cartel.gameObject.AddComponent<BoxCollider>(); cc.center = new Vector3(0, 0.8f, 0); cc.size = new Vector3(0.3f, 1.6f, 0.3f);
                if (font)
                {
                    // un texto por cara: de frente (mira al camino) y de espaldas (mira al corral)
                    foreach (var (z, giro) in new[] { (-0.062f, 0f), (0.062f, 180f) })
                    {
                        var tx = new GameObject("Nombre"); tx.transform.SetParent(cartel, false);
                        tx.transform.localPosition = new Vector3(0, 1.25f, z); tx.transform.localRotation = Quaternion.Euler(0, giro, 0);
                        var tm = tx.AddComponent<TextMesh>();
                        tm.font = font; tm.text = Razas.Nombres[c]; tm.fontSize = 64; tm.characterSize = 0.022f;
                        tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
                        tm.color = new Color(0.045f, 0.025f, 0.01f);   // los colores de vértice no pasan a lineal: un marrón casi negro se ve tinta
                        tx.GetComponent<MeshRenderer>().sharedMaterial = vista.textoMat = TextoMaterial(font);
                        textos.Add(tm);
                        tx.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                        var b = tx.GetComponent<MeshRenderer>().bounds; if (b.size.x > 1.1f) tm.characterSize *= 1.1f / b.size.x;
                    }
                }
                cartel.rotation = Quaternion.LookRotation(new Vector3(-fr.x, 0, -fr.y));   // después de medir el texto en ejes del mundo
            }
            vista.textos = textos.ToArray();
            return vista;
        }

        static Material TextoMaterial(Font font, string nombre = "M_TextoCartel")
        {
            string path = $"Assets/Cosecha/Materials/{nombre}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("Cosecha/Texto")); AssetDatabase.CreateAsset(m, path); }
            m.mainTexture = font.material.mainTexture; EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ club
        static GameObject BuildClub(out Transform hopper, out Transform shopSpot, out Transform cashierSpot)
        {
            var root = new GameObject("Club").transform;
            root.position = new Vector3(0, 0, -9.3f);
            var pf = Prefab(Models + "Club.fbx", "Placeholder");
            GameObject club = null;
            if (pf)
            {
                club = (GameObject)PrefabUtility.InstantiatePrefab(pf, root);
                club.transform.localPosition = Vector3.zero;
                var hm = PlantField.FindDeep(club.transform, "HopperMouth");
                // el frente tiene que mirar al campo (+Z): si la tolva quedó detrás, girar
                if (hm && root.InverseTransformPoint(hm.position).z < 0) club.transform.localRotation = Quaternion.Euler(0, 180, 0);
            }
            else
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube); b.name = "Edificio"; b.transform.SetParent(root, false);
                b.transform.localPosition = new Vector3(0, 1.5f, -3.1f); b.transform.localScale = new Vector3(10.3f, 3f, 6.2f);
                b.GetComponent<Renderer>().sharedMaterial = MaterialLibrary.Get("Placeholder");
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube); c.name = "Mostrador"; c.transform.SetParent(root, false);
                c.transform.localPosition = new Vector3(0, 0.54f, 0.9f); c.transform.localScale = new Vector3(6.3f, 1.08f, 1.8f);
                c.GetComponent<Renderer>().sharedMaterial = MaterialLibrary.Get("M_Wood") ?? MaterialLibrary.Get("Placeholder");
            }
            // colisiones simples
            Box(root, "ColEdificio", new Vector3(0, 1.75f, -3.1f), new Vector3(10.3f, 3.5f, 6.2f));
            Box(root, "ColMostrador", new Vector3(0, 0.54f, 0.9f), new Vector3(6.3f, 1.08f, 1.8f));

            hopper = club ? PlantField.FindDeep(club.transform, "HopperMouth") : null;
            if (!hopper)
            {
                hopper = new GameObject("HopperMouth").transform; hopper.SetParent(root, false); hopper.localPosition = new Vector3(4.4f, 1.4f, 1.5f);
            }
            else
            {
                // en el lugar de la tolva va Pistaccio en su cajón (SceneBuilder.Pistaccio.cs), con su propio choque
                var tolva = PlantField.FindDeep(club.transform, "Hopper");
                if (tolva && tolva != hopper) tolva.gameObject.SetActive(false); else Debug.LogWarning("[Cosecha] No se encontró la malla de la tolva del club");
            }
            shopSpot = club ? PlantField.FindDeep(club.transform, "ShopSpot") : null;
            if (!shopSpot) { shopSpot = new GameObject("ShopSpot").transform; shopSpot.SetParent(root, false); shopSpot.localPosition = new Vector3(0, 0, 2.6f); }
            cashierSpot = club ? PlantField.FindDeep(club.transform, "CashierSpot") : null;
            return root.gameObject;
        }

        // El pistaccio del camino: al costado, entre el cuarto corral y el quinto, mirando al club. Duerme hasta que lo despertás (Tolvas.cs).
        static TolvaFondo BuildTolvaFondo()
        {
            var f = Tolvas.Fondo; float piso = GroundShape.Height(f.x, f.y);
            var root = new GameObject("TolvaFondo").transform;
            root.position = new Vector3(f.x, piso, f.y);
            var tf = root.gameObject.AddComponent<TolvaFondo>();
            tf.boca = new GameObject("HopperMouth").transform; tf.boca.SetParent(root, false); tf.boca.localPosition = Vector3.up * 1.4f;
            tf.vista = PistaGrande("PistaccioFondo", PistaLugar.Fondo, tf.boca.position, 180f, piso, PistaRopaFondo);
            return tf;
        }

        // El banco de la aspiradora rota (AspiradoraRota.fbx), delante del club del lado opuesto a la tolva, mirando al campo.
        // Encima va la misma Aspiradora.fbx de la primera persona: acostada con el tanque arriba, vacía y sin la boquilla,
        // que queda suelta al lado.
        const float AspiEscala = 1.5f;
        static AspiRotaVista BuildAspiRota(Transform hopper)
        {
            var l = AspiRota.Lugar(hopper ? hopper.position.x : 4.4f);
            var root = new GameObject("AspiRota").transform;
            root.position = new Vector3(l.x, GroundShape.Height(l.x, l.y), l.y);
            var vista = root.gameObject.AddComponent<AspiRotaVista>();
            var pf = Prefab(Models + "AspiradoraRota.fbx", "M_Wood");
            if (!pf) { Debug.LogWarning("[Cosecha] Falta AspiradoraRota.fbx"); return vista; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, root);
            go.transform.localPosition = Vector3.zero;
            var frente = PlantField.FindDeep(go.transform, "Frente");
            if (frente)
            {
                Vector3 d = frente.position - root.position; d.y = 0;
                go.transform.RotateAround(root.position, Vector3.up, Vector3.SignedAngle(d, Vector3.forward, Vector3.up));
            }
            vista.cartel = PlantField.FindDeep(go.transform, "Cartel")?.gameObject;
            var apoyo = PlantField.FindDeep(go.transform, "Apoyo");
            var boqSpot = PlantField.FindDeep(go.transform, "Boquilla");
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
            Box(root, "ColBanco", new Vector3(0, 0.4f, 0), new Vector3(1.4f, 0.8f, 0.6f));

            var vc = Prefab(Models + "Aspiradora.fbx", "M_Casing");
            if (vc && apoyo)
            {
                var v = (GameObject)PrefabUtility.InstantiatePrefab(vc, root);
                PrefabUtility.UnpackPrefabInstance(v, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);   // para poder soltar la boquilla
                v.name = "AspiradoraRota";
                v.transform.localScale = Vector3.one * AspiEscala;
                v.transform.SetPositionAndRotation(apoyo.position, Quaternion.identity);
                var noz = PlantField.FindDeep(v.transform, "Nozzle"); var fill = PlantField.FindDeep(v.transform, "TankFill");
                if (fill) fill.gameObject.SetActive(false);   // vacía
                {
                    // acostada de costado: el largo (Z del modelo) a lo largo del banco, un poco cruzado; el tanque (arriba en el
                    // modelo) mira al que llega por el frente y el mango queda atrás, acostado sobre el tablón
                    Vector3 eje = Quaternion.AngleAxis(-14f, Vector3.up) * -go.transform.right;
                    v.transform.rotation = Quaternion.LookRotation(eje, Vector3.ProjectOnPlane(Vector3.forward, eje));
                }
                if (noz)
                {
                    noz.SetParent(root, true);
                    noz.rotation = Quaternion.Euler(0, 125f, 0);   // caída en el piso, acostada
                    vista.boquilla = noz.gameObject;
                }
                Apoyar(v.transform, apoyo.position);
                if (noz && boqSpot) Apoyar(noz, boqSpot.position);
                foreach (var r in v.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
                if (noz) foreach (var r in noz.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
                vista.aspi = v;
            }
            Debug.Log($"[Cosecha] Banco de la aspiradora en {root.position}");
            return vista;
        }

        // ------------------------------------------------------------------ riego (riego.py, PROGRESION.md tanda 1)
        // La canilla en su poste al lado del corral 1, con la misma Manguera.fbx de la primera persona colgada del gancho,
        // y un aspersor de impacto en el medio de cada corral, apagado hasta que lo comprás.
        const float CanillaEscala = 1.3f, PistolaEscala = 1.7f, AspersorEscala = 1.25f;
        static RiegoVista BuildRiego()
        {
            var root = new GameObject("Riego").transform;
            var vista = root.gameObject.AddComponent<RiegoVista>();
            var c = Riego.Canilla;
            var can = new GameObject("Canilla").transform; can.SetParent(root, false);
            can.position = new Vector3(c.x, GroundShape.Height(c.x, c.y), c.y);
            vista.canilla = can;
            var pf = Prefab(Models + "Canilla.fbx", "M_Metal");
            if (pf)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, can);
                go.transform.localPosition = Vector3.zero; go.transform.localScale = Vector3.one * CanillaEscala;
                // de frente a la tolva: el que viene a vender la ve de frente
                var frente = PlantField.FindDeep(go.transform, "Frente");
                Vector3 quiero = new Vector3(Corrales.Tolva.x - c.x, 0, Corrales.Tolva.y * 0.5f - c.y);
                if (frente)
                {
                    Vector3 d = frente.position - can.position; d.y = 0;
                    go.transform.RotateAround(can.position, Vector3.up, Vector3.SignedAngle(d, quiero, Vector3.up));
                }
                vista.rollo = PlantField.FindDeep(go.transform, "Rollo")?.gameObject;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
                Box(can, "ColCanilla", new Vector3(0, 0.6f, 0), new Vector3(0.4f, 1.2f, 0.4f));
                var spot = PlantField.FindDeep(go.transform, "Pistola");
                var mg = Prefab(Models + "Manguera.fbx", "M_MangueraCuerpo");
                if (mg && spot)
                {
                    var m = (GameObject)PrefabUtility.InstantiatePrefab(mg, can);
                    PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    m.name = "MangueraColgada";
                    PlantField.FindDeep(m.transform, "Hose")?.gameObject.SetActive(false);   // la manguera ya es el rollo
                    m.transform.localScale = Vector3.one * PistolaEscala;
                    // colgada del gancho con la boca para abajo y el lomo hacia afuera
                    Vector3 afuera = spot.position - can.position; afuera.y = 0;
                    m.transform.SetPositionAndRotation(spot.position, Quaternion.LookRotation(Vector3.down, afuera.normalized));
                    foreach (var r in m.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
                    vista.pistola = m;
                }
            }
            else Debug.LogWarning("[Cosecha] Falta Canilla.fbx");

            int n = Razas.Count;
            const int PC = Riego.AspersoresPorCorral;
            vista.aspersores = new Transform[n]; vista.cabezas = new Transform[n * PC]; vista.bocas = new Transform[n * PC]; vista.escala = 1;
            var ap = Prefab(Models + "Aspersor.fbx", "M_Pot");
            for (int i = 0; ap && i < n; i++)
            {
                var cc = Corrales.CentroDe(i);
                var grupo = new GameObject("Aspersor" + i); grupo.transform.SetParent(root, false);
                grupo.transform.position = new Vector3(cc.x, GroundShape.Height(cc.x, cc.y), cc.y);
                for (int k = 0; k < PC; k++)
                {
                    var a = (GameObject)PrefabUtility.InstantiatePrefab(ap, grupo.transform);
                    PrefabUtility.UnpackPrefabInstance(a, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    var q = Riego.LugarAspersor(i, k);
                    a.transform.SetPositionAndRotation(new Vector3(q.x, GroundShape.Height(q.x, q.y), q.y), Quaternion.Euler(0, 35f + 90f * (i + k), 0));
                    a.transform.localScale = Vector3.one * AspersorEscala;
                    var cab = PlantField.FindDeep(a.transform, "Cabeza"); var boca = PlantField.FindDeep(a.transform, "Boca");
                    if (cab && boca) boca.SetParent(cab, true);
                    foreach (var r in a.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
                    vista.cabezas[i * PC + k] = cab; vista.bocas[i * PC + k] = boca;
                }
                vista.aspersores[i] = grupo.transform;
                grupo.SetActive(false);
            }
            Debug.Log($"[Cosecha] Canilla en {can.position}");
            return vista;
        }

        // ------------------------------------------------------------------ cotorras (cotorras.py, PROGRESION.md tanda 3)
        // La bandada se arma en tiempo de juego (CotorrasVista): acá van los modelos y una piedra apagada de molde.
        static CotorrasVista BuildCotorras()
        {
            var root = new GameObject("Cotorras");
            var vista = root.AddComponent<CotorrasVista>();
            vista.cotorraPrefab = Prefab(Models + "Cotorra.fbx", "M_Cotorra");
            vista.plumaPrefab = Prefab(Models + "Pluma.fbx", "M_Pluma");
            if (!vista.cotorraPrefab) Debug.LogWarning("[Cosecha] Falta Cotorra.fbx");
            var p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            p.name = "PiedraMolde"; p.transform.SetParent(root.transform, false);
            Object.DestroyImmediate(p.GetComponent<Collider>());
            p.transform.localScale = new Vector3(0.05f, 0.042f, 0.046f);
            p.GetComponent<Renderer>().sharedMaterial = MaterialLibrary.Get("M_GomeraPiedra");
            p.SetActive(false);
            vista.piedraMolde = p;
            return vista;
        }

        // ------------------------------------------------------------------ la gomera automática (Cotorras.cs: AutoGomera, 24/12)
        // Una torreta al borde del camino, en el hueco entre los corrales de adelante y los del medio (AutoGomera.fbx,
        // auto_gomera.py): un poste con pie en cruz, el cajón de piedras y un cartel que mira al camino; arriba, sobre
        // una rótula, la viga con la horqueta, que gira entera para apuntar. Apagada hasta que la comprás.
        static readonly Vector3 AutoGomeraPos = new Vector3(AutoGomera.Lugar(0).x, 0, AutoGomera.Lugar(0).y);
        // Una goma de gomera: una línea de dos puntos que la vista estira cada cuadro (la de mano y la automática).
        static LineRenderer Goma(string n, Transform padre, float ancho)
        {
            var go = new GameObject(n); go.transform.SetParent(padre, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true; lr.positionCount = 2; lr.widthMultiplier = ancho; lr.numCapVertices = 2;
            lr.sharedMaterial = MaterialLibrary.Get("M_GomeraGoma");
            lr.shadowCastingMode = ShadowCastingMode.Off; lr.receiveShadows = false;
            lr.alignment = LineAlignment.View;
            return lr;
        }

        static AutoGomeraVista BuildAutoGomera()
        {
            var root = new GameObject("AutoGomera").transform;
            root.position = new Vector3(AutoGomeraPos.x, GroundShape.Height(AutoGomeraPos.x, AutoGomeraPos.z), AutoGomeraPos.z);
            var vista = root.gameObject.AddComponent<AutoGomeraVista>();
            var col = root.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 1.15f, 0); col.height = 2.3f; col.radius = 0.16f;
            var pf = Prefab(Models + "AutoGomera.fbx", "M_Wood");
            if (!pf)
            {
                Debug.LogWarning("[Cosecha] Falta AutoGomera.fbx para la gomera automática");
                root.gameObject.SetActive(false);
                return vista;
            }
            var m = (GameObject)PrefabUtility.InstantiatePrefab(pf, root);
            PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            m.transform.localPosition = Vector3.zero;
            Transform F(string n) => PlantField.FindDeep(m.transform, n);
            var frente = F("Frente");
            if (frente)
            {
                // el cartel mira al camino
                Vector3 d = frente.position - root.position; d.y = 0;
                m.transform.RotateAround(root.position, Vector3.up, Vector3.SignedAngle(d, new Vector3(-AutoGomeraPos.x, 0, 0), Vector3.up));
            }
            var torreta = F("Torreta"); var tip = F("GomeraTip");
            vista.puntaI = F("PuntaI"); vista.puntaD = F("PuntaD"); vista.bolsa = F("Bolsa"); vista.piedra = F("Piedra");
            vista.bolsaI = F("BolsaI"); vista.bolsaD = F("BolsaD");
            if (torreta && tip && vista.bolsa && vista.puntaI && vista.puntaD)
            {
                // la cabeza: un pivote en la rótula con +Z hacia donde sale la piedra; la torreta entera cuelga de él
                Vector3 f = tip.position - vista.bolsa.position; f.y = 0;
                var cabeza = new GameObject("Cabeza").transform;
                cabeza.SetParent(root, false);
                cabeza.SetPositionAndRotation(torreta.position, Quaternion.LookRotation(f.normalized, Vector3.up));
                torreta.SetParent(cabeza, true);
                vista.cabeza = cabeza;
                // la piedra y las puntas de la bolsa viajan con la bolsa (en el FBX vienen sueltas)
                foreach (var t in new[] { vista.piedra, vista.bolsaI, vista.bolsaD }) if (t) t.SetParent(vista.bolsa, true);
                LineRenderer Tensa(string n, Transform punta, Transform enBolsa)
                {
                    var lr = Goma(n, cabeza, vista.anchoGoma);
                    lr.SetPosition(0, punta.position); lr.SetPosition(1, (enBolsa ? enBolsa : vista.bolsa).position);
                    return lr;
                }
                vista.gomaI = Tensa("GomaI", vista.puntaI, vista.bolsaI); vista.gomaD = Tensa("GomaD", vista.puntaD, vista.bolsaD);
            }
            else Debug.LogWarning("[Cosecha] A AutoGomera.fbx le faltan piezas (Torreta, GomeraTip, Bolsa, PuntaI o PuntaD)");
            foreach (var r in m.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
            Debug.Log($"[Cosecha] Gomera automática en {root.position} · rótula {(vista.cabeza ? vista.cabeza.position : Vector3.zero)} · boca {vista.Boca}");
            root.gameObject.SetActive(false);
            return vista;
        }

        // ------------------------------------------------------------------ caño de vacío y dron (cano_dron.py, PROGRESION.md tanda 4)
        // Las bocas, los arcos y el caño se arman en tiempo de juego (CanoVista) según los corrales abiertos; acá van los modelos,
        // el material del caño y una esfera apagada de molde para el bulto que viaja por adentro.
        static CanoVista BuildCano()
        {
            var root = new GameObject("Cano");
            var vista = root.AddComponent<CanoVista>();
            vista.bocaPrefab = Prefab(Models + "Boca.fbx", "M_Cano");
            vista.arcoPrefab = Prefab(Models + "Arco.fbx", "M_Cano");
            vista.picoPrefab = Prefab(Models + "CanoPico.fbx", "M_Cano");
            vista.material = MaterialLibrary.Get("M_Cano");
            if (!vista.bocaPrefab) Debug.LogWarning("[Cosecha] Falta Boca.fbx");
            var b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            b.name = "BultoMolde"; b.transform.SetParent(root.transform, false);
            Object.DestroyImmediate(b.GetComponent<Collider>());
            b.GetComponent<Renderer>().sharedMaterial = vista.material;
            b.SetActive(false);
            vista.bultoMolde = b;
            vista.pistaMolde = PistaCanoMolde(root.transform);
            return vista;
        }

        static DronVista BuildDron()
        {
            var root = new GameObject("DronRaiz");
            var vista = root.AddComponent<DronVista>();
            vista.dronPrefab = Prefab(Models + "Dron.fbx", "M_DronCasco");
            vista.cableMaterial = MaterialLibrary.Get("M_DronCable");
            if (!vista.dronPrefab) Debug.LogWarning("[Cosecha] Falta Dron.fbx");
            root.SetActive(false);
            return vista;
        }

        // ------------------------------------------------------------------ el pizarrón de la deuda (deuda.py, tanda 5)
        // Parado al costado del banco de la aspiradora, girado entre el camino y el mostrador; un recibo por lugar, apagado.
        static readonly Vector3 PizarronPos = new Vector3(6.4f, 0, -8.6f);
        static readonly Vector3 PizarronMira = new Vector3(-0.55f, 0, 0.83f);
        static DeudaVista BuildDeuda()
        {
            var root = new GameObject("Deuda").transform;
            root.position = new Vector3(PizarronPos.x, GroundShape.Height(PizarronPos.x, PizarronPos.z), PizarronPos.z);
            var vista = root.gameObject.AddComponent<DeudaVista>();
            var pf = Prefab(Models + "Pizarron.fbx", "M_DeudaMadera");
            var rf = Prefab(Models + "Recibo.fbx", "M_DeudaPapel");
            if (!pf || !rf) { Debug.LogWarning("[Cosecha] Falta Pizarron.fbx o Recibo.fbx"); return vista; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, root);
            go.transform.localPosition = Vector3.zero;
            var frente = PlantField.FindDeep(go.transform, "Frente");
            if (frente)
            {
                Vector3 d = frente.position - root.position; d.y = 0;
                go.transform.RotateAround(root.position, Vector3.up, Vector3.SignedAngle(d, PizarronMira.normalized, Vector3.up));
            }
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
            var normal = new GameObject("Normal").transform; normal.SetParent(root, false);
            normal.rotation = Quaternion.LookRotation(PizarronMira.normalized, Vector3.up);
            vista.frente = normal;
            var rnd = new System.Random(5);
            vista.recibos = new Transform[Deuda.Cuotas];
            for (int i = 0; i < Deuda.Cuotas; i++)
            {
                var lugar = PlantField.FindDeep(go.transform, "Lugar" + i);
                if (!lugar) { Debug.LogWarning("[Cosecha] Pizarron.fbx sin Lugar" + i); continue; }
                var rec = (GameObject)PrefabUtility.InstantiatePrefab(rf, root);
                rec.name = "Recibo" + i;
                // torcido apenas, cada uno a su manera, sobre la cara del pizarrón
                var tuerce = Quaternion.AngleAxis((float)(rnd.NextDouble() * 9 - 4.5), PizarronMira.normalized);
                rec.transform.SetPositionAndRotation(lugar.position, tuerce * go.transform.rotation);
                foreach (var r in rec.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
                rec.SetActive(false);
                vista.recibos[i] = rec.transform;
            }
            var col = new GameObject("ColPizarron"); col.transform.SetParent(normal, false);
            var bc = col.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.9f, 0); bc.size = new Vector3(1.6f, 1.8f, 0.5f);
            Debug.Log($"[Cosecha] Pizarrón de la deuda en {root.position}");
            return vista;
        }

        // ------------------------------------------------------------------ la casa del Gordo (casa.py, ROADMAP §8.10)
        // Una sala cerrada abajo del campo (Casa.Origen) con la mesa del brujo. Los empties de Casa.fbx dicen dónde
        // entrás, dónde te sentás y dónde va el brujo; la puerta de afuera es la del club (la pieza Door de Club.fbx).
        static CasaVista BuildCasa(Transform club)
        {
            var root = new GameObject("Casa").transform;
            root.position = Casa.Origen;
            var vista = root.gameObject.AddComponent<CasaVista>();
            vista.puertaClub = PuertaDelClub(club);
            var pf = Prefab(Models + "Casa.fbx", "M_CasaMadera");
            if (!pf) { Debug.LogWarning("[Cosecha] Falta Casa.fbx"); return vista; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, root);
            go.transform.localPosition = Vector3.zero;
            Transform F(string n) => PlantField.FindDeep(go.transform, n);
            vista.entrada = F("Entrada"); vista.salida = F("Salida"); vista.silla = F("Silla"); vista.bandeja = F("Bandeja");
            var brujoSpot = F("BrujoSpot");
            if (!vista.entrada || !vista.salida || !vista.silla || !vista.bandeja || !brujoSpot) { Debug.LogWarning("[Cosecha] Casa.fbx sin sus empties"); return vista; }

            // ejes de la sala (los de Blender): y hacia el brujo, x a la derecha mirándolo
            Vector3 fy = brujoSpot.position - vista.silla.position; fy.y = 0; fy.Normalize();
            var ejes = Quaternion.LookRotation(fy, Vector3.up);
            vista.bandeja.rotation = ejes;
            foreach (var t in new[] { vista.entrada, vista.salida, vista.silla }) t.rotation = ejes;

            // colisiones: piso, paredes, mesa, sillón, biblioteca, la mesita de la bola y el caldero (la banqueta no).
            // La sala sigue a la derecha pasando el arco (x = 2.8) hasta x = 6.6: el ala del blackjack (ROADMAP §8.11).
            var col = new GameObject("Colisiones").transform; col.SetParent(root, false); col.rotation = ejes;
            var bjMesa = F("BJ_Mesa");
            // x de Blender → x local de las colisiones: se mide con la mesa de blackjack (está en x = 4.7)
            float ladoX = bjMesa ? Mathf.Sign(col.InverseTransformPoint(bjMesa.position).x) : 1f;
            void Caja(string n, float x, float y, float z, float sx, float sy, float sz) => Box(col, n, new Vector3(x * ladoX, z, y), new Vector3(sx, sz, sy));
            Caja("ColPiso", 1.9f, 0, -0.05f, 9.8f, 6.6f, 0.1f);
            Caja("ColParedIzq", -2.86f, 0, 1.4f, 0.12f, 6.2f, 2.8f); Caja("ColParedDer", 6.66f, 0, 1.4f, 0.12f, 6.2f, 2.8f);
            Caja("ColParedFondo", 1.9f, 3.06f, 1.4f, 9.6f, 0.12f, 2.8f); Caja("ColParedPuerta", 1.9f, -3.06f, 1.4f, 9.6f, 0.12f, 2.8f);
            Caja("ColTecho", 1.9f, 0, 2.85f, 9.6f, 6.2f, 0.1f);
            Caja("ColArcoAtras", 2.8f, 2.42f, 1.4f, 0.24f, 1.2f, 2.8f); Caja("ColArcoAdelante", 2.8f, -2.42f, 1.4f, 0.24f, 1.2f, 2.8f);
            Caja("ColMesaBJ", 4.7f, 0.45f, 0.4f, 2.2f, 1.2f, 0.8f);
            Caja("ColCrupier", 4.7f, 2.0f, 0.6f, 2.6f, 1.9f, 1.2f);   // detrás de la mesa: el lugar del Gordo y el aparador
            Caja("ColMesa", 0, 0.25f, 0.4f, 1.5f, 1.5f, 0.8f);
            Caja("ColSillon", 0, 1.35f, 0.6f, 1.0f, 0.75f, 1.2f);
            Caja("ColBiblioteca", 0, 2.8f, 1.2f, 2.6f, 0.42f, 2.4f);
            Caja("ColBola", 2.0f, 2.05f, 0.45f, 0.6f, 0.6f, 0.9f);
            Caja("ColCaldero", -2.05f, -2.2f, 0.3f, 0.75f, 0.75f, 0.6f);

            // las llamas titilan sueltas y no hacen sombra; una luz puntual por fuente
            var llamas = new List<Transform>();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                if (r.name.StartsWith("Llama_")) llamas.Add(r.transform);
            }
            vista.llamas = llamas.ToArray();
            var luces = new List<Light>();
            void Luz(string n, Color c, float range, float intensity)
            {
                var e = F(n); if (!e) return;
                var l = new GameObject(n).AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.position = e.position;
                l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
                luces.Add(l);
            }
            Luz("Luz_Mesa", new Color(1f, 0.7f, 0.42f), 6f, 2.6f);
            Luz("Luz_Izq", new Color(1f, 0.66f, 0.38f), 4.5f, 1.6f);
            Luz("Luz_Der", new Color(1f, 0.66f, 0.38f), 4.5f, 1.6f);
            Luz("Luz_BJ", new Color(1f, 0.84f, 0.6f), 3.6f, 3.2f);
            Luz("Luz_BJDer", new Color(1f, 0.66f, 0.38f), 4.5f, 1.5f);
            Luz("Luz_Bola", new Color(0.72f, 0.6f, 1f), 2.4f, 1.1f);
            Luz("Luz_Salida", new Color(1f, 0.66f, 0.38f), 3.2f, 1.5f);      // el aplique al lado de la puerta: sin él quedaba negra
            vista.luces = luces.ToArray();

            // el brujo es el primo del Gordo (§8.22): el mismo modelo, sentado del otro lado de la mesa, con túnica violeta,
            // gorro, y colorado: barba (primo.py) y el pelo, las cejas y el bigote del mismo color
            var primo = GordoDeCasa(root, "Brujo", brujoSpot.position, -fy, Puesto.Brujo);
            if (primo)
            {
                Material tunica = MaterialLibrary.Get("M_BrujoTunica"), pelo = MaterialLibrary.Get("M_CasaBarba");
                foreach (var r in primo.GetComponentsInChildren<Renderer>())
                {
                    var ms = r.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++)
                    {
                        if (!ms[i]) continue;
                        if (ms[i].name.StartsWith("M_GordoTank")) ms[i] = tunica;
                        else if (ms[i].name.StartsWith("M_Hair")) ms[i] = pelo;
                    }
                    r.sharedMaterials = ms;
                }
                vista.brujo = primo;
                Colgar(primo, "GorroBrujo.fbx", "Gorro", "M_CasaGorro");
                Colgar(primo, "BarbaBrujo.fbx", "Barba", "M_CasaBarba");
            }

            // los d20: el tuyo (y una copia para tirar con ventaja o desventaja) y el del brujo
            var dpf = Prefab(Models + "D20.fbx", "M_DadoTuyo");
            if (dpf)
            {
                var d = (GameObject)PrefabUtility.InstantiatePrefab(dpf, root);
                PrefabUtility.UnpackPrefabInstance(d, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                var tuyo = PlantField.FindDeep(d.transform, "D20Tuyo"); var suyo = PlantField.FindDeep(d.transform, "D20Brujo");
                if (tuyo && suyo)
                {
                    tuyo.SetParent(root, true); suyo.SetParent(root, true);
                    var otro = Object.Instantiate(tuyo.gameObject, root); otro.name = "D20Tuyo2";
                    vista.dadoA = tuyo; vista.dadoB = otro.transform; vista.dadoBrujo = suyo;
                    foreach (var t in new[] { tuyo, otro.transform, suyo })
                        foreach (var r in t.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                }
                Object.DestroyImmediate(d);
            }
            // la mesa de blackjack: las cartas y las fichas las arma BlackjackVista en código
            if (bjMesa)
            {
                Transform sillaBJ = F("BJ_Silla"), crupier = F("BJ_Crupier"), descarte = F("BJ_Descarte");
                foreach (var t in new[] { bjMesa, sillaBJ, crupier, descarte }) if (t) t.rotation = ejes;
                var bv = new GameObject("Blackjack").AddComponent<BlackjackVista>();
                bv.transform.SetParent(root, false);
                bv.mesa = bjMesa; bv.silla = sillaBJ; bv.crupier = crupier; bv.zapato = F("BJ_Zapato"); bv.descarte = descarte;
                bv.matCartas = MaterialLibrary.Get("M_BJCartas"); bv.matFichas = MaterialLibrary.Get("M_BJFichas");
                vista.bj = bv; vista.sillaBJ = sillaBJ; vista.crupier = crupier;
                // el Gordo, de crupier, tal cual atiende el mostrador (§8.22). Queda a la altura del sillón del brujo:
                // no tiene piernas y la mesa le tapa la panza
                if (crupier) vista.gordo = GordoDeCasa(root, "GordoCrupier", new Vector3(crupier.position.x, brujoSpot.position.y, crupier.position.z), -fy, Puesto.Crupier);
            }
            else Debug.LogWarning("[Cosecha] Casa.fbx sin la mesa de blackjack (BJ_Mesa)");
            Debug.Log($"[Cosecha] Casa en {root.position} · lado x {ladoX} · puerta del club en {(vista.puertaClub ? vista.puertaClub.position : Vector3.zero)} · {luces.Count} luces, {llamas.Count} llamas");
            return vista;
        }

        // ------------------------------------------------------------------ la cueva (cueva.py, ROADMAP §8.17)
        // Todo cuelga de un punto: el eje del pozo a ras del suelo, al costado del club. La roca y el piso vienen en una
        // malla cada uno y acá se cortan en trozos de 6 m (12 m de alto en el pozo), así cada trozo toma sus cuatro luces
        // más cercanas (el render es forward, con tope de 4 luces por objeto).
        static CuevaVista BuildCueva()
        {
            float suelo = GroundShape.Height(Cueva.Trampilla.x, Cueva.Trampilla.y);
            var root = new GameObject("Cueva").transform;
            root.position = new Vector3(Cueva.Trampilla.x, suelo, Cueva.Trampilla.y);
            var vista = root.gameObject.AddComponent<CuevaVista>();
            vista.suelo = suelo;
            var cpf = Prefab(Models + "Cueva.fbx", "M_CuevaRoca");
            var mpf = Prefab(Models + "Montacargas.fbx", "M_CuevaMetal");
            var tpf = Prefab(Models + "Trampilla.fbx", "M_CuevaMadera");
            if (!cpf || !mpf || !tpf) { Debug.LogWarning("[Cosecha] Falta Cueva.fbx, Montacargas.fbx o Trampilla.fbx"); return vista; }

            // --- la cueva
            var cueva = (GameObject)PrefabUtility.InstantiatePrefab(cpf, root);
            PrefabUtility.UnpackPrefabInstance(cueva, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            cueva.transform.localPosition = Vector3.zero; cueva.transform.localRotation = Quaternion.identity;
            Transform F(string n) => PlantField.FindDeep(cueva.transform, n);
            int trozos = 0;
            foreach (var n in new[] { "CuevaRoca", "CuevaPiso" }) { var t = F(n); if (t) trozos += Trocear(t, 6f, 12f); }
            foreach (var r in cueva.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            // choques: macetas (una cápsula por boca), cajones y estalagmitas (su malla)
            var col = new GameObject("Colisiones").transform; col.SetParent(root, false);
            foreach (Transform t in cueva.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("Maceta") && !t.name.StartsWith("Macetas"))
                {
                    var cc = new GameObject("Col" + t.name).AddComponent<CapsuleCollider>(); cc.transform.SetParent(col, false);
                    cc.transform.position = t.position - Vector3.up * 0.15f; cc.radius = 0.27f; cc.height = 0.6f;
                }
                else if ((t.name.StartsWith("Cajons_") || t.name.StartsWith("Estalagmitas_")) && t.GetComponent<MeshFilter>())
                    t.gameObject.AddComponent<MeshCollider>().sharedMesh = t.GetComponent<MeshFilter>().sharedMesh;
            }

            // --- las luces de abajo: una por empty (arrancan apagadas; CuevaVista las prende al bajar)
            var luces = new List<Light>();
            Light Luz(Transform e, string nombre, Color c, float range, float intensity, Transform padre)
            {
                var l = new GameObject(nombre).AddComponent<Light>(); l.transform.SetParent(padre, false); l.transform.position = e.position;
                l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None; l.enabled = false;
                return l;
            }
            foreach (Transform t in cueva.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (t.GetComponent<MeshFilter>()) continue;
                if (n.StartsWith("Lampara")) luces.Add(Luz(t, n, new Color(1f, 0.63f, 0.32f), 9.5f, 3.4f, root));
                else if (n.StartsWith("LuzPozo")) luces.Add(Luz(t, n, new Color(1f, 0.8f, 0.58f), 7f, 2.2f, root));
                else if (n == "LuzParada") luces.Add(Luz(t, n, new Color(1f, 0.78f, 0.52f), 8.5f, 2.6f, root));
                // los hongos brillan solos; uno de cada dos grupos además tiñe la pared (sobran luces si no)
                else if (n.StartsWith("Hongos") && !n.StartsWith("HongosVer") && int.TryParse(n.Substring(6), out int hi) && hi % 2 == 0)
                    luces.Add(Luz(t, n, new Color(0.42f, 0.86f, 1f), 2.8f, 1.1f, root));
            }
            vista.luces = luces.ToArray();
            vista.lucesBase = new float[luces.Count];
            for (int i = 0; i < luces.Count; i++) vista.lucesBase[i] = luces[i].intensity;

            // --- nivel 1: las bocas de las macetas, las bombitas de las lámparas y el tablero eléctrico
            T[] Numerados<T>(string pre, int n, System.Func<Transform, T> f) where T : Object
            {
                var a = new T[n];
                foreach (Transform t in cueva.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith(pre) && int.TryParse(t.name.Substring(pre.Length), out int i) && i >= 0 && i < n) a[i] = f(t);
                return a;
            }
            vista.macetas = Numerados<Transform>("Maceta", Macetas.Total, t => t.GetComponent<MeshFilter>() ? null : t);
            vista.bombitas = Numerados<Renderer>("Bombita", Macetas.Grupos, t => t.GetComponent<Renderer>());
            vista.palancas = Numerados<Transform>("TableroPalanca", Macetas.Grupos, t => t);
            vista.tableroSpot = F("TableroSpot");
            var tab = F("Tablero");
            if (tab && tab.GetComponent<MeshFilter>()) tab.gameObject.AddComponent<MeshCollider>().sharedMesh = tab.GetComponent<MeshFilter>().sharedMesh;
            int nm = 0; foreach (var m in vista.macetas) if (m) nm++;
            Debug.Log($"[Cosecha] Nivel 1: {nm} macetas, bombitas {vista.bombitas.Length}, palancas {vista.palancas.Length}, tablero {(vista.tableroSpot ? "sí" : "no")}");

            // --- tanda 4: un ventilador (o extractor) por grupo. CuevaVista los ubica al arrancar y prende el que compraste.
            var vpf = Prefab(Models + "Ventilacion.fbx", "M_Pot");
            vista.ventilacion = new Transform[Macetas.Grupos];
            for (int i = 0; vpf && i < Macetas.Grupos; i++)
            {
                var v = (GameObject)PrefabUtility.InstantiatePrefab(vpf, root);
                PrefabUtility.UnpackPrefabInstance(v, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                v.name = "Ventilacion" + i;
                foreach (var r in v.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
                v.SetActive(false);
                vista.ventilacion[i] = v.transform;
            }
            if (!vpf) Debug.LogWarning("[Cosecha] Falta Ventilacion.fbx");

            // --- el montacargas: el origen es la cara de arriba del piso, en el centro
            var mc = (GameObject)PrefabUtility.InstantiatePrefab(mpf, root);
            PrefabUtility.UnpackPrefabInstance(mc, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            mc.name = "Montacargas"; mc.transform.localPosition = Vector3.zero; mc.transform.localRotation = Quaternion.identity;
            vista.plataforma = mc.transform;
            vista.cable = PlantField.FindDeep(mc.transform, "CableTramo");
            float h = Cueva.Plat / 2;
            Box(mc.transform, "ColPiso", new Vector3(0, -Cueva.Piso / 2, 0), new Vector3(Cueva.Plat, Cueva.Piso, Cueva.Plat));
            // baranda: dos costados y el fondo (el lado de +Z queda abierto, mirando a la galería y al campo)
            Box(mc.transform, "ColBarandaA", new Vector3(h - 0.04f, 0.6f, 0), new Vector3(0.08f, 1.2f, Cueva.Plat));
            Box(mc.transform, "ColBarandaB", new Vector3(-h + 0.04f, 0.6f, 0), new Vector3(0.08f, 1.2f, Cueva.Plat));
            Box(mc.transform, "ColBarandaC", new Vector3(0, 0.6f, -h + 0.04f), new Vector3(Cueva.Plat, 1.2f, 0.08f));
            var fe = PlantField.FindDeep(mc.transform, "Foco");
            if (fe) { vista.foco = Luz(fe, "LuzFoco", new Color(1f, 0.84f, 0.62f), 9f, 2.2f, mc.transform); vista.foco.enabled = false; }
            foreach (var r in mc.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.On; }

            // --- la trampilla con el castillete
            var tr = (GameObject)PrefabUtility.InstantiatePrefab(tpf, root);
            PrefabUtility.UnpackPrefabInstance(tr, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            tr.name = "Trampilla"; tr.transform.localPosition = Vector3.zero; tr.transform.localRotation = Quaternion.identity;
            vista.tapaIzq = PlantField.FindDeep(tr.transform, "TapaIzq");
            vista.tapaDer = PlantField.FindDeep(tr.transform, "TapaDer");
            vista.candado = PlantField.FindDeep(tr.transform, "Candado");
            vista.polea = PlantField.FindDeep(tr.transform, "PoleaCable");
            // cada tapa levanta girando sobre su Z local hacia el lado donde queda su centro (y = x·sen θ)
            float Signo(Transform t)
            {
                var mf = t ? t.GetComponent<MeshFilter>() : null;
                if (!mf || !mf.sharedMesh) return 1;
                var b = mf.sharedMesh.bounds;
                t.gameObject.AddComponent<BoxCollider>().center = b.center;
                t.GetComponent<BoxCollider>().size = b.size;
                return Mathf.Sign(b.center.x);
            }
            vista.signoIzq = Signo(vista.tapaIzq); vista.signoDer = Signo(vista.tapaDer);
            foreach (var n in new[] { "Marco", "Castillete" })
            {
                var t = PlantField.FindDeep(tr.transform, n);
                if (t && t.GetComponent<MeshFilter>()) t.gameObject.AddComponent<MeshCollider>().sharedMesh = t.GetComponent<MeshFilter>().sharedMesh;
            }
            foreach (var r in tr.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
            Debug.Log($"[Cosecha] Cueva en {root.position}: {trozos} trozos de roca y piso, {luces.Count} luces, tapas {vista.signoIzq}/{vista.signoDer}");
            return vista;
        }

        // El rancho de la tanda 5 (Rancho.cs, rancho.py): parado en el RanchoSpot del rincón de la cueva y girado para
        // que la puerta mire a RanchoMira (la sala). Choques: las paredes con su malla, la tarima, la cama y la mesa con
        // una caja cada una; el techo, el pizarrón y las cosas chicas, sin choque.
        static RanchoVista BuildRancho(CuevaVista cueva)
        {
            if (!cueva) return null;
            var spot = PlantField.FindDeep(cueva.transform, "RanchoSpot"); var mira = PlantField.FindDeep(cueva.transform, "RanchoMira");
            var pf = Prefab(Models + "Rancho.fbx", "M_Wood");
            if (!spot || !mira || !pf) { Debug.LogWarning("[Cosecha] Falta Rancho.fbx o el RanchoSpot de la cueva"); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, cueva.transform);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = "Rancho";
            go.transform.position = spot.position;
            Transform F(string n) => PlantField.FindDeep(go.transform, n);
            // el frente del modelo sale de Despertar → DespertarMira; se gira sobre el origen hasta que mire a la sala
            var d0 = F("Despertar"); var d1 = F("DespertarMira");
            Vector3 f0 = d1.position - d0.position, f1 = mira.position - spot.position; f0.y = 0; f1.y = 0;
            go.transform.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(f0, f1, Vector3.up), Vector3.up) * go.transform.rotation;
            go.transform.position = spot.position;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }

            var paredes = F("RanchoParedes");
            if (paredes && paredes.GetComponent<MeshFilter>()) paredes.gameObject.AddComponent<MeshCollider>().sharedMesh = paredes.GetComponent<MeshFilter>().sharedMesh;
            foreach (var n in new[] { "RanchoPiso", "Cama", "Mesa" })
            {
                var t = F(n); var mf = t ? t.GetComponent<MeshFilter>() : null;
                if (!mf || !mf.sharedMesh) continue;
                var bc = t.gameObject.AddComponent<BoxCollider>(); bc.center = mf.sharedMesh.bounds.center; bc.size = mf.sharedMesh.bounds.size;
            }
            var bombita = F("RanchoBombita");
            if (bombita && bombita.GetComponent<Renderer>()) bombita.GetComponent<Renderer>().sharedMaterial = MaterialLibrary.Get("M_CuevaFoco");
            var farol = F("RanchoFarol");
            if (farol && farol.GetComponent<Renderer>()) farol.GetComponent<Renderer>().sharedMaterial = MaterialLibrary.Get("M_CuevaFoco");

            var vista = go.AddComponent<RanchoVista>();
            vista.cama = F("CamaSpot"); vista.despertar = F("Despertar"); vista.pizarron = F("PizarronSpot");
            // despertar mira hacia afuera: su forward apunta a DespertarMira
            if (vista.despertar && d1) vista.despertar.rotation = Quaternion.LookRotation(Flat(d1.position - vista.despertar.position), Vector3.up);
            vista.bombita = bombita ? bombita.GetComponent<Renderer>() : null;
            var le = F("LuzRancho");
            if (le)
            {
                var l = new GameObject("LuzRancho").AddComponent<Light>(); l.transform.SetParent(go.transform, false); l.transform.position = le.position;
                l.type = LightType.Point; l.color = new Color(1f, 0.76f, 0.48f); l.range = 5.5f; l.intensity = vista.luzBase; l.shadows = LightShadows.None; l.enabled = false;
                vista.luz = l;
            }
            var lg = F("LuzGaleria");
            if (lg)
            {
                var l = new GameObject("LuzGaleria").AddComponent<Light>(); l.transform.SetParent(go.transform, false); l.transform.position = lg.position;
                l.type = LightType.Point; l.color = new Color(1f, 0.72f, 0.42f); l.range = 6.5f; l.intensity = vista.galeriaBase; l.shadows = LightShadows.None; l.enabled = false;
                vista.luzGaleria = l;
            }
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Cosecha/UI/Crema/DynaPuff-600.ttf");
            var pt = F("PizarronTexto");
            if (font && pt)
            {
                var tx = new GameObject("Tiza"); tx.transform.SetParent(go.transform, false);
                tx.transform.position = pt.position;
                tx.transform.rotation = Quaternion.LookRotation(-f1.normalized, Vector3.up);   // se lee desde afuera, de frente
                var tm = tx.AddComponent<TextMesh>();
                tm.font = font; tm.fontSize = 64; tm.characterSize = vista.tizaBase; tm.lineSpacing = 0.95f;
                tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
                tm.color = new Color(0.93f, 0.94f, 0.88f);
                var mr = tx.GetComponent<MeshRenderer>(); mr.sharedMaterial = TextoMaterial(font, "M_TextoTiza"); mr.shadowCastingMode = ShadowCastingMode.Off;
                vista.tiza = tm;
                vista.Escribir("Pedidos");
            }
            Debug.Log($"[Cosecha] Rancho en {go.transform.position}, mirando a {f1.normalized}; tiza {(vista.tiza ? "sí" : "no")}, luz {(vista.luz ? "sí" : "no")}");
            return vista;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude > 1e-8f ? v.normalized : Vector3.forward; }

        // Corta una malla en trozos por celda (el centro de cada triángulo decide), con las normales de la malla
        // entera (no quedan costuras de luz) y un MeshCollider por trozo. Devuelve cuántos trozos hizo.
        static int Trocear(Transform t, float lado, float alto)
        {
            var mf = t.GetComponent<MeshFilter>(); var mr = t.GetComponent<MeshRenderer>();
            if (!mf || !mf.sharedMesh) return 0;
            var m = mf.sharedMesh;
            var v = m.vertices; var n = m.normals; var c = m.colors; var uv = m.uv; var tri = m.triangles;
            var celdas = new Dictionary<Vector3Int, List<int>>();
            for (int i = 0; i < tri.Length; i += 3)
            {
                var ce = (v[tri[i]] + v[tri[i + 1]] + v[tri[i + 2]]) / 3f;
                var k = new Vector3Int(Mathf.FloorToInt(ce.x / lado), Mathf.FloorToInt(ce.y / alto), Mathf.FloorToInt(ce.z / lado));
                if (!celdas.TryGetValue(k, out var l)) celdas[k] = l = new List<int>();
                l.Add(i);
            }
            int idx = 0;
            foreach (var kv in celdas)
            {
                var mapa = new Dictionary<int, int>();
                var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nc = new List<Color>(); var nuv = new List<Vector2>(); var nt = new List<int>();
                foreach (int i in kv.Value)
                    for (int j = 0; j < 3; j++)
                    {
                        int o = tri[i + j];
                        if (!mapa.TryGetValue(o, out int q))
                        {
                            q = nv.Count; mapa[o] = q; nv.Add(v[o]);
                            if (n.Length == v.Length) nn.Add(n[o]);
                            if (c.Length == v.Length) nc.Add(c[o]);
                            if (uv.Length == v.Length) nuv.Add(uv[o]);
                        }
                        nt.Add(q);
                    }
                var mesh = new Mesh { name = $"{t.name}_{idx}" };
                if (nv.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(nv); if (nn.Count > 0) mesh.SetNormals(nn); if (nc.Count > 0) mesh.SetColors(nc); if (nuv.Count > 0) mesh.SetUVs(0, nuv);
                mesh.SetTriangles(nt, 0); mesh.RecalculateBounds();
                SaveAsset(mesh, $"{Gen}/Cueva_{t.name}_{idx}.asset");
                var go = new GameObject(mesh.name);
                go.transform.SetParent(t.parent, false);
                go.transform.localPosition = t.localPosition; go.transform.localRotation = t.localRotation; go.transform.localScale = t.localScale;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = mr.sharedMaterials;
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
                idx++;
            }
            Object.DestroyImmediate(t.gameObject);
            return idx;
        }

        // La puerta de adelante del club: la pieza Door trae las dos puertas (la del fondo también); se toman los vértices
        // del frente (+Z) y se deja un punto en el piso, en la cara de afuera, mirando al campo.
        static Transform PuertaDelClub(Transform club)
        {
            var door = PlantField.FindDeep(club, "Door");
            var mf = door ? door.GetComponent<MeshFilter>() : null;
            var p = new GameObject("PuertaCasa").transform; p.SetParent(club, false);
            Vector3 c = club.position + new Vector3(-4.15f, 0, 0.25f);
            if (mf && mf.sharedMesh)
            {
                var m = door.localToWorldMatrix; Vector3 suma = Vector3.zero; int n = 0; float zMax = float.MinValue;
                foreach (var v in mf.sharedMesh.vertices)
                {
                    var w = m.MultiplyPoint3x4(v);
                    if (w.z < club.position.z - 1f) continue;
                    suma += w; n++; zMax = Mathf.Max(zMax, w.z);
                }
                if (n > 0) { c = suma / n; c.z = zMax; }
            }
            c.y = club.position.y;
            p.SetPositionAndRotation(c, Quaternion.LookRotation(Vector3.forward, Vector3.up));
            return p;
        }

        // Centra un objeto sobre un punto, con lo más bajo de sus mallas apoyado en él.
        static void Apoyar(Transform t, Vector3 punto)
        {
            var b = Limites(t, true);
            t.position += new Vector3(punto.x - b.center.x, punto.y - b.min.y, punto.z - b.center.z);
        }

        // Caja en mundo de las mallas (activas) de un objeto, desde la matriz al día: en batch Renderer.bounds queda viejo tras mover.
        static Bounds Limites(Transform t, bool hijos)
        {
            var mfs = hijos ? t.GetComponentsInChildren<MeshFilter>() : t.GetComponents<MeshFilter>();
            bool hay = false; var b = new Bounds(t.position, Vector3.zero);
            foreach (var mf in mfs)
            {
                if (!mf.sharedMesh) continue;
                var mb = mf.sharedMesh.bounds; var m = mf.transform.localToWorldMatrix;
                for (int k = 0; k < 8; k++)
                {
                    var c = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1)));
                    if (!hay) { b = new Bounds(c, Vector3.zero); hay = true; } else b.Encapsulate(c);
                }
            }
            return b;
        }

        // Una copia del Gordo para la casa: en 'pos', mirando hacia 'mira', sin sombras y con su puesto (Casa.cs).
        static Gordo GordoDeCasa(Transform root, string nombre, Vector3 pos, Vector3 mira, Puesto puesto)
        {
            var gpf = Prefab(Models + "Gordo.fbx", "Placeholder");
            if (!gpf) { Debug.LogWarning("[Cosecha] Falta Gordo.fbx"); return null; }
            var b = (GameObject)PrefabUtility.InstantiatePrefab(gpf, root);
            b.name = nombre;
            b.transform.position = pos;
            var frente = PlantField.FindDeep(b.transform, "Frente");
            if (frente)
            {
                Vector3 f = frente.position - b.transform.position; f.y = 0;
                b.transform.RotateAround(b.transform.position, Vector3.up, Vector3.SignedAngle(f, mira, Vector3.up));
            }
            foreach (var r in b.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            var gd = b.AddComponent<Gordo>(); gd.puesto = puesto;
            Transform G(string n) => PlantField.FindDeep(b.transform, n);
            gd.cuerpo = G("Cuerpo"); gd.cabeza = G("Cabeza"); gd.ojos = G("Ojos"); gd.boca = G("Boca");
            gd.cejaL = G("CejaL"); gd.cejaR = G("CejaR"); gd.brazoR = G("BrazoR"); gd.brazoL = G("BrazoL"); gd.frente = frente;
            return gd;
        }

        // Cuelga de la cabeza una pieza hecha en las coordenadas del Gordo, con el origen en el cuello (el gorro, la barba).
        static void Colgar(Gordo gd, string fbx, string pieza, string material)
        {
            if (!gd || !gd.cabeza) return;
            if (AssetImporter.GetAtPath(Models + fbx) is ModelImporter mi && !mi.preserveHierarchy) mi.SaveAndReimport();   // CosechaImport le pone preserveHierarchy
            var pf = Prefab(Models + fbx, material);
            if (!pf) { Debug.LogWarning($"[Cosecha] Falta {fbx}"); return; }
            var h = (GameObject)PrefabUtility.InstantiatePrefab(pf, gd.transform);
            h.transform.localPosition = Vector3.zero; h.transform.localRotation = Quaternion.identity; h.transform.localScale = Vector3.one;
            PrefabUtility.UnpackPrefabInstance(h, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var t = PlantField.FindDeep(h.transform, pieza);
            if (t)
            {
                foreach (var r in t.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                t.SetParent(gd.cabeza, true);
            }
            else Debug.LogWarning($"[Cosecha] {fbx} sin la pieza {pieza}");
            Object.DestroyImmediate(h);
        }

        // El Gordo atiende detrás del despacho, mirando al mostrador, con la panza sobre el mostrador interior.
        static void BuildGordo(Transform club, Transform cashierSpot, Transform shopSpot)
        {
            var pf = Prefab(Models + "Gordo.fbx", "Placeholder");
            if (!pf) { Debug.LogWarning("[Cosecha] Falta Gordo.fbx"); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, club);
            go.name = "Gordo";
            Vector3 spot = cashierSpot ? cashierSpot.position : club.TransformPoint(new Vector3(0, 0, -0.75f));
            spot.y = club.position.y;
            Vector3 toShop = shopSpot.position - spot; toShop.y = 0; toShop.Normalize();
            go.transform.position = spot - toShop * 0.2f;
            var frente = PlantField.FindDeep(go.transform, "Frente");
            if (frente)
            {
                Vector3 f = frente.position - go.transform.position; f.y = 0;
                go.transform.RotateAround(go.transform.position, Vector3.up, Vector3.SignedAngle(f, toShop, Vector3.up));
            }
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
            var gd = go.AddComponent<Gordo>();
            Transform F(string n) => PlantField.FindDeep(go.transform, n);
            gd.cuerpo = F("Cuerpo"); gd.cabeza = F("Cabeza"); gd.ojos = F("Ojos"); gd.boca = F("Boca");
            gd.cejaL = F("CejaL"); gd.cejaR = F("CejaR"); gd.brazoR = F("BrazoR"); gd.brazoL = F("BrazoL"); gd.frente = frente;
        }

        static void Box(Transform parent, string name, Vector3 localCenter, Vector3 size)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var bc = go.AddComponent<BoxCollider>(); bc.center = localCenter; bc.size = size;
        }

        // ------------------------------------------------------------------ plantas
        static PlantField BuildField()
        {
            var go = new GameObject("Campo");
            var f = go.AddComponent<PlantField>();
            var list = new List<GameObject>();
            foreach (var n in new[] { "Plant_A", "Plant_B", "Plant_C" }) { var p = Prefab(Models + n + ".fbx", "M_Leaf"); if (p) list.Add(p); }
            f.plantPrefabs = list.ToArray();
            f.budPrefab = Prefab(Models + "Cogollo.fbx", "M_Bud");
            f.colaPrefab = Prefab(Models + "Cogollo_Cola.fbx", "M_Bud");
            f.budMaterial = MaterialLibrary.Get("M_Bud");
            f.goldMaterial = MaterialLibrary.Get("M_BudGold");
            f.mohoMaterial = MaterialLibrary.Get("M_BudMoho");
            f.charcoMaterial = MaterialLibrary.Get("M_Charco");
            f.budPrefabsRaza = RazaPrefabs("");
            f.colaPrefabsRaza = RazaPrefabs("_Cola");
            f.budMaterialsRaza = new Material[Razas.Count];
            for (int i = 0; i < Razas.Count; i++) f.budMaterialsRaza[i] = MaterialLibrary.Get("M_Bud_" + Razas.Keys[i]);
            // las plantas no van en la escena: PlantField las arma al arrancar (384 plantas eran 38 MB de archivo)
            return f;
        }

        // Cogollo_<key><sufijo>.fbx de las 6 razas, en el orden de Razas.Keys
        static GameObject[] RazaPrefabs(string sufijo)
        {
            var arr = new GameObject[Razas.Count];
            for (int i = 0; i < Razas.Count; i++)
            {
                arr[i] = Prefab(Models + "Cogollo_" + Razas.Keys[i] + sufijo + ".fbx", "M_Bud_" + Razas.Keys[i]);
                if (!arr[i]) Debug.LogWarning("[Cosecha] Falta el cogollo de la raza " + Razas.Keys[i] + sufijo);
            }
            return arr;
        }

        // ------------------------------------------------------------------ jugador
        static GameObject BuildPlayer(out Camera cam, out ViewModel vm)
        {
            var go = new GameObject("Jugador");
            go.transform.position = new Vector3(4.2f, GroundShape.Height(4.2f, -3.2f) + 0.05f, -3.2f);
            go.transform.rotation = Quaternion.Euler(0, -20.6f, 0);
            var cc = go.AddComponent<CharacterController>(); cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0, 0.9f, 0); cc.stepOffset = 0.35f; cc.slopeLimit = 50;
            var pc = go.AddComponent<PlayerController>();
            var head = new GameObject("Cabeza").transform; head.SetParent(go.transform, false); head.localPosition = new Vector3(0, 1.65f, 0);
            pc.cameraPivot = head;

            var camGo = new GameObject("Camara"); camGo.tag = "MainCamera"; camGo.transform.SetParent(head, false);
            cam = camGo.AddComponent<Camera>(); cam.fieldOfView = 70; cam.nearClipPlane = 0.05f; cam.farClipPlane = Paisaje.Horizonte;
            camGo.AddComponent<Lejania>();
            cam.cullingMask = ~(1 << ViewModelLayer);
            camGo.AddComponent<AudioListener>();
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; data.antialiasingQuality = AntialiasingQuality.High;
            pc.cam = cam;

            var vmCamGo = new GameObject("CamaraMano"); vmCamGo.transform.SetParent(camGo.transform, false);
            var vmCam = vmCamGo.AddComponent<Camera>(); vmCam.fieldOfView = 58; vmCam.nearClipPlane = 0.01f; vmCam.farClipPlane = 5; vmCam.cullingMask = 1 << ViewModelLayer;
            var vmData = vmCam.GetUniversalAdditionalCameraData(); vmData.renderType = CameraRenderType.Overlay; vmData.renderShadows = false;
            data.cameraStack.Add(vmCam);

            // brazo + herramientas
            var vmRoot = new GameObject("PrimeraPersona"); vmRoot.transform.SetParent(camGo.transform, false);
            vm = vmRoot.AddComponent<ViewModel>();
            vmRoot.transform.localPosition = vm.handPose.position;
            var armPf = Prefab(Models + "ArmR.fbx", "M_Skin");
            if (armPf)
            {
                var arm = (GameObject)PrefabUtility.InstantiatePrefab(armPf, vmRoot.transform);
                arm.transform.localPosition = Vector3.zero; arm.transform.localRotation = Quaternion.identity;
                vm.arm = arm.transform;
                var hand = PlantField.FindDeep(arm.transform, "Hand");
                var grip = new GameObject("Grip").transform; grip.SetParent(hand ? hand : arm.transform, false);
                vm.gripSocket = grip;
            }
            else
            {
                var arm = GameObject.CreatePrimitive(PrimitiveType.Capsule); arm.name = "BrazoProvisorio"; Object.DestroyImmediate(arm.GetComponent<Collider>());
                arm.transform.SetParent(vmRoot.transform, false); arm.transform.localScale = new Vector3(0.08f, 0.2f, 0.08f); arm.transform.localRotation = Quaternion.Euler(70, 0, 0);
                arm.GetComponent<Renderer>().sharedMaterial = MaterialLibrary.Get("M_Skin");
                vm.arm = arm.transform; vm.gripSocket = arm.transform;
            }
            var sc = Prefab(Models + "Tijeras.fbx", "M_Metal");
            if (sc)
            {
                var s = (GameObject)PrefabUtility.InstantiatePrefab(sc, vmRoot.transform);
                vm.scissors = s.transform; vm.bladeUpper = PlantField.FindDeep(s.transform, "BladeUpper"); vm.bladeLower = PlantField.FindDeep(s.transform, "BladeLower");
            }
            var vc = Prefab(Models + "Aspiradora.fbx", "M_Casing");
            if (vc)
            {
                var v = (GameObject)PrefabUtility.InstantiatePrefab(vc, vmRoot.transform);
                vm.vacuum = v.transform; vm.nozzleTip = PlantField.FindDeep(v.transform, "NozzleTip");
                vm.trigger = PlantField.FindDeep(v.transform, "Trigger"); vm.tankFill = PlantField.FindDeep(v.transform, "TankFill");
                if (vm.tankFill) vm.tankFillRenderer = vm.tankFill.GetComponent<Renderer>();
            }
            var mg = Prefab(Models + "Manguera.fbx", "M_MangueraCuerpo");
            if (mg)
            {
                var m = (GameObject)PrefabUtility.InstantiatePrefab(mg, vmRoot.transform);
                vm.manguera = m.transform; vm.mangueraTip = PlantField.FindDeep(m.transform, "MangueraTip");
                vm.mangueraTrigger = PlantField.FindDeep(m.transform, "Trigger");
                m.SetActive(false);
            }
            var gm = Prefab(Models + "Gomera.fbx", "M_GomeraMadera");
            if (gm)
            {
                var m = (GameObject)PrefabUtility.InstantiatePrefab(gm, vmRoot.transform);
                PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                Transform F(string n) => PlantField.FindDeep(m.transform, n);
                vm.gomera = m.transform; vm.gomeraTip = F("GomeraTip"); vm.gomeraBolsa = F("Bolsa"); vm.gomeraPiedra = F("Piedra");
                vm.puntaI = F("PuntaI"); vm.puntaD = F("PuntaD"); vm.bolsaI = F("BolsaI"); vm.bolsaD = F("BolsaD");
                if (vm.gomeraPiedra && vm.gomeraBolsa) vm.gomeraPiedra.SetParent(vm.gomeraBolsa, true);   // la piedra va con la bolsa
                vm.gomaI = Goma("GomaI", m.transform, ViewModel.AnchoGoma); vm.gomaD = Goma("GomaD", m.transform, ViewModel.AnchoGoma);
                m.SetActive(false);
            }
            var po = Prefab(Models + "Porro.fbx", "M_Porro_Papel");
            if (po)
            {
                var p = (GameObject)PrefabUtility.InstantiatePrefab(po, vmRoot.transform);
                vm.porro = p.transform; vm.porroPunta = PlantField.FindDeep(p.transform, "Porro_Punta");
                var br = PlantField.FindDeep(p.transform, "Porro_Brasa"); if (br) vm.porroBrasa = br.GetComponent<Renderer>();
                p.SetActive(false);
            }
            vmRoot.transform.localPosition = Vector3.zero;
            GripFit.Fit(vm);
            SetLayer(vmRoot, ViewModelLayer);
            foreach (var r in vmRoot.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            return go;
        }

        static void SetLayer(GameObject g, int layer) { g.layer = layer; foreach (Transform t in g.transform) SetLayer(t.gameObject, layer); }

        // ------------------------------------------------------------------ música provisoria (Audio/Musica/LICENCIAS.md)
        const string TemaInicial = "08_montego";   // con cuál arranca la radio en una instalación nueva: reggae, a pedido (25/12)
        static readonly Dictionary<string, string> TemasNombre = new Dictionary<string, string>
        {
            { "01_milonga_cosecha", "Milonga de Cosecha" },
            { "02_etirwer", "Etirwer · Kistol" },
            { "03_a_small_fire_will_do", "A Small Fire Will Do · Trex0n" },
            { "04_aimless_autumn", "Aimless Autumn · Icerider007" },
            { "05_sunset_plains", "Sunset Plains · Yoiyami" },
            { "06_balance", "Balance · Komiku" },
            { "07_wooden_inn", "Wooden Inn · Indieteur" },
            { "08_montego", "Montego · Kevin MacLeod" },
            { "09_maccary_bay", "Maccary Bay · Kevin MacLeod" },
            { "10_gonna_start", "Gonna Start · Kevin MacLeod" },
            { "11_easy_jam", "Easy Jam · Kevin MacLeod" },
        };

        static Musica BuildMusica(GameObject go)
        {
            var m = go.AddComponent<Musica>();
            var clips = new List<AudioClip>(); var nombres = new List<string>();
            var paths = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Cosecha/Audio/Musica" })) paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            paths.Sort(System.StringComparer.Ordinal);
            foreach (var p in paths)
            {
                var c = AssetDatabase.LoadAssetAtPath<AudioClip>(p); if (!c) continue;
                clips.Add(c); nombres.Add(TemasNombre.TryGetValue(c.name, out var n) ? n : c.name);
            }
            m.temas = clips.ToArray(); m.nombres = nombres.ToArray();
            m.inicial = Mathf.Max(0, clips.FindIndex(c => c.name == TemaInicial));
            Debug.Log($"[Cosecha] Música: {clips.Count} temas");
            return m;
        }

        // ------------------------------------------------------------------ juego y HUD
        static Game BuildGame(GameObject player, Camera cam, PlantField field, ViewModel vm, Transform hopper, Transform shopSpot)
        {
            var go = new GameObject("Juego");
            var g = go.AddComponent<Game>();
            g.player = player.GetComponent<PlayerController>(); g.field = field; g.viewModel = vm; g.hopperMouth = hopper; g.shopSpot = shopSpot;
            g.fx = go.AddComponent<Fx>(); g.fx.particleMaterial = MaterialLibrary.Particles();
            g.sfx = go.AddComponent<Sfx>();
            g.musica = BuildMusica(go);
            g.pegue = go.AddComponent<Pegue>();
            var cq = new GameObject("Cuadrilla").AddComponent<Cuadrilla>();
            cq.peonPrefab = Prefab(Models + "Peon.fbx", "Placeholder");
            cq.modelos = System.Array.ConvertAll(Peones.Plantel, a => Prefab(Models + a.Modelo + ".fbx", "Placeholder"));
            cq.spawn = hopper;
            g.cuadrilla = cq;
            var hv = new GameObject("Hallazgo").AddComponent<HallazgoVista>();
            hv.copoPrefab = Prefab(Models + "Hallazgo_Copo.fbx", "M_Porro_Crema");
            hv.barraPrefab = Prefab(Models + "Hallazgo_Barra.fbx", "M_Hallazgo_Choco");
            g.hallazgoVista = hv;
            var wind = go.AddComponent<CosechaWind>(); wind.player = player.transform;
            g.looseBudPrefab = Prefab(Models + "Cogollo.fbx", "M_Bud");
            g.looseBudMaterial = MaterialLibrary.Get("M_Bud"); g.looseGoldMaterial = MaterialLibrary.Get("M_BudGold"); g.looseMohoMaterial = MaterialLibrary.Get("M_BudMoho");
            g.looseBudPrefabsRaza = RazaPrefabs("");
            g.bultoPrefabs = new[] { null, Prefab(Models + "Bulto_Bolsita.fbx", "M_Bulto_Kraft"), Prefab(Models + "Bulto_Paquete.fbx", "M_Bulto_Kraft"),
                                     Prefab(Models + "Bulto_Ladrillo.fbx", "M_Bulto_Cinta"), Prefab(Models + "Bulto_Fardo.fbx", "M_Bulto_Arpillera") };

            var hudGo = new GameObject("HUD");
            var doc = hudGo.AddComponent<UIDocument>();
            doc.panelSettings = PanelSettingsAsset();
            var hud = hudGo.AddComponent<Hud>();
            hud.style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/Cosecha/UI/Hud.uss");
            g.hud = hud;
            return g;
        }

        static PanelSettings PanelSettingsAsset()
        {
            string path = "Assets/Cosecha/UI/PanelHUD.asset";
            var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
            if (ps) return ps;
            ps = ScriptableObject.CreateInstance<PanelSettings>();
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize; ps.referenceResolution = new Vector2Int(1920, 1080); ps.match = 0.5f;
            var theme = AssetDatabase.FindAssets("t:ThemeStyleSheet");
            if (theme.Length > 0) ps.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(AssetDatabase.GUIDToAssetPath(theme[0]));
            AssetDatabase.CreateAsset(ps, path);
            return ps;
        }

        // ------------------------------------------------------------------ util
        static void EnsureLayer(int index, string name)
        {
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tm.FindProperty("layers");
            var p = layers.GetArrayElementAtIndex(index);
            if (p.stringValue != name) { p.stringValue = name; tm.ApplyModifiedProperties(); }
        }
    }
}
