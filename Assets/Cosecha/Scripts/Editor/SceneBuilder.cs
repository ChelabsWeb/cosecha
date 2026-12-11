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
    public static class SceneBuilder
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
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sun = BuildLighting();
            BuildPost();
            var ground = BuildGround();
            BuildGrass();
            var rnd = new System.Random(11);
            BuildScatter(rnd);
            var corrales = BuildCorrales(rnd);
            var club = BuildClub(out var hopper, out var shopSpot, out var cashierSpot);
            BuildGordo(club.transform, cashierSpot, shopSpot);
            var field = BuildField();
            var player = BuildPlayer(out var cam, out var vm);
            var game = BuildGame(player, cam, field, vm, hopper, shopSpot);
            game.corrales = corrales;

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
            Vector3 toSun = new Vector3(0.55f, 0.33f, 0.77f).normalized;          // hora dorada, de frente-derecha mirando al campo
            go.transform.rotation = Quaternion.LookRotation(-toSun, Vector3.up);
            RenderSettings.sun = l;

            var sky = Mat("Cielo", "Cosecha/Sky");
            RenderSettings.skybox = sky;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 55; RenderSettings.fogEndDistance = 340;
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
        static List<float> Axis(float min, float max, float coarse, float fineMin, float fineMax, float fine)
        {
            var l = new List<float>(); float v = min;
            while (v < max) { l.Add(v); v += (v >= fineMin && v < fineMax) ? fine : coarse; }
            l.Add(max); return l;
        }

        static GameObject BuildGround()
        {
            var xs = Axis(-110, 110, 1.6f, -16, 16, 0.25f);
            var zs = Axis(-110, 110, 1.6f, -18, 20, 0.2f);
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
                    float rc = Mathf.Sqrt(center.x * center.x + (center.z - 2) * (center.z - 2));
                    if (rc > reach + 4) continue;
                    float density = rc < 18 ? 40 : Mathf.Lerp(40, 12, Mathf.InverseLerp(18, reach, rc));
                    int count = Mathf.RoundToInt(density * tile * tile);
                    for (int b = 0; b < count; b++)
                    {
                        float x = tx + R() * tile, z = tz + R() * tile;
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
            if (GroundShape.FieldMask(x, z, 0.01f) > 0 || (x > GroundShape.Field.xMin - pad && x < GroundShape.Field.xMax + pad && z > GroundShape.Field.yMin - pad && z < GroundShape.Field.yMax + pad)) return true;
            if (x > -7 - pad && x < 7 + pad && z < -5.5f + pad && z > -17 - pad) return true;   // club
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
            float PR = GroundShape.PlayR; Vector2 PC = GroundShape.PlayC;
            Vector3 AtPolar(float ang, float r) { float x = PC.x + Mathf.Cos(ang) * r, z = PC.y + Mathf.Sin(ang) * r; return new Vector3(x, GroundShape.Height(x, z), z); }

            void Tree(Vector3 p, string m, float scale)
            {
                var go = Place(QModels + m + ".fbx", p - Vector3.up * 0.1f, R() * 360, scale, parent);
                if (!go) return;
                placed.Add(p);
                // tronco: cápsula vertical en el pie del árbol (los FBX vienen con escala 100, por eso va en un objeto aparte)
                var c = new GameObject("Tronco_" + m).AddComponent<CapsuleCollider>();
                c.transform.SetParent(cols, false); c.transform.position = p;
                c.radius = 0.38f * scale; c.height = 6f; c.center = new Vector3(0, 3f, 0);
            }
            string Pick(float r) => r > PR + 14 && R() < 0.5f ? pines[(int)(R() * 5)] : (R() < 0.3f ? twisted[(int)(R() * 5)] : trees[(int)(R() * 5)]);

            // 1) borde: manchas de monte que cierran la zona de juego, con claros entre ellas para ver las sierras
            int clumps = 13;
            for (int c = 0; c < clumps; c++)
            {
                float a0 = (c + 0.2f + R() * 0.5f) / clumps * Mathf.PI * 2;
                int n = 2 + (int)(R() * 3);
                for (int k = 0, tries = 0; k < n && tries < 40; tries++)
                {
                    float ang = a0 + (R() - 0.5f) * 0.22f, r = PR + 0.5f + R() * 6f;
                    var p = AtPolar(ang, r);
                    if (Blocked(p.x, p.z, 3) || !Free(p, 3.6f)) continue;
                    Tree(p, Pick(r), Mathf.Lerp(0.95f, 1.35f, R())); k++;
                }
            }
            // 2) adentro: pocos árboles sueltos que dan sombra y referencia
            for (int i = 0, done = 0; i < 300 && done < 6; i++)
            {
                float ang = R() * Mathf.PI * 2, r = Mathf.Lerp(15, PR - 4, R());
                var p = AtPolar(ang, r);
                if (Blocked(p.x, p.z, 4) || !Free(p, 8f)) continue;
                Tree(p, trees[(int)(R() * 5)], Mathf.Lerp(0.95f, 1.2f, R())); done++;
            }
            // 3) lejos: árboles sueltos en las sierras
            for (int i = 0, done = 0; i < 400 && done < 26; i++)
            {
                float ang = R() * Mathf.PI * 2, r = Mathf.Lerp(PR + 9, 70, Mathf.Pow(R(), 0.8f));
                var p = AtPolar(ang, r);
                if (!Free(p, 7f)) continue;
                Tree(p, Pick(r), Mathf.Lerp(0.85f, 1.3f, R())); done++;
            }

            // arbustos, piedras, flores y matas: en manchas chicas, con aire entre ellas
            void Clumps(string[] models, int clumpCount, Vector2 perClump, float rMin, float rMax, float pad, Vector2 scale, float spread, float minDist, bool rock = false)
            {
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
                    }
                }
            }
            Clumps(new[] { "Bush_Common", "Bush_Common_Flowers" }, 7, new Vector2(2, 3), 12, PR + 2, 1.2f, new Vector2(0.8f, 1.3f), 2.5f, 1.8f);
            Clumps(new[] { "Rock_Medium_1", "Rock_Medium_2", "Rock_Medium_3" }, 5, new Vector2(1, 3), 14, PR + 1, 2f, new Vector2(0.7f, 1.6f), 2.2f, 2.2f, rock: true);
            Clumps(new[] { "Fern_1", "Plant_1", "Plant_7" }, 6, new Vector2(2, 3), 10, PR, 0.8f, new Vector2(0.7f, 1.0f), 1.6f, 1.1f);
            Clumps(new[] { "Flower_3_Group", "Flower_4_Group", "Flower_3_Single", "Flower_4_Single", "Clover_1", "Clover_2" }, 8, new Vector2(3, 5), 7, PR - 2, 0.6f, new Vector2(0.8f, 1.2f), 1.8f, 0.6f);
            Clumps(new[] { "Grass_Common_Short", "Grass_Wispy_Short", "Grass_Common_Tall" }, 12, new Vector2(3, 5), 8, PR, 0.5f, new Vector2(0.8f, 1.2f), 1.5f, 0.45f);
            Clumps(new[] { "Mushroom_Common" }, 2, new Vector2(2, 3), 16, PR, 2, new Vector2(0.8f, 1.1f), 0.8f, 0.5f);
            Clumps(new[] { "Pebble_Round_1", "Pebble_Round_2", "Pebble_Round_3" }, 6, new Vector2(2, 3), 6, PR - 2, 0.3f, new Vector2(0.7f, 1.2f), 1.2f, 0.6f);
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

        static Material TextoMaterial(Font font)
        {
            string path = "Assets/Cosecha/Materials/M_TextoCartel.mat";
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
                var h = GameObject.CreatePrimitive(PrimitiveType.Cylinder); h.name = "Tolva"; Object.DestroyImmediate(h.GetComponent<Collider>());
                h.transform.SetParent(root, false); h.transform.localPosition = new Vector3(4.4f, 0.7f, 1.5f); h.transform.localScale = new Vector3(1.3f, 0.7f, 1.3f);
                h.GetComponent<Renderer>().sharedMaterial = MaterialLibrary.Get("M_Metal");
            }
            else Box(root, "ColTolva", root.InverseTransformPoint(hopper.position) + Vector3.down * 0.75f, new Vector3(1.2f, 1.3f, 1.2f));
            shopSpot = club ? PlantField.FindDeep(club.transform, "ShopSpot") : null;
            if (!shopSpot) { shopSpot = new GameObject("ShopSpot").transform; shopSpot.SetParent(root, false); shopSpot.localPosition = new Vector3(0, 0, 2.6f); }
            cashierSpot = club ? PlantField.FindDeep(club.transform, "CashierSpot") : null;
            return root.gameObject;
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
            f.budPrefabsRaza = RazaPrefabs("");
            f.colaPrefabsRaza = RazaPrefabs("_Cola");
            f.budMaterialsRaza = new Material[Razas.Count];
            for (int i = 0; i < Razas.Count; i++) f.budMaterialsRaza[i] = MaterialLibrary.Get("M_Bud_" + Razas.Keys[i]);
            f.Build();
            // la planta no proyecta sombra desde los cogollos (barato) pero sí desde hojas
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
            cam = camGo.AddComponent<Camera>(); cam.fieldOfView = 70; cam.nearClipPlane = 0.05f; cam.farClipPlane = 400;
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
        static readonly Dictionary<string, string> TemasNombre = new Dictionary<string, string>
        {
            { "01_milonga_cosecha", "Milonga de Cosecha" },
            { "02_etirwer", "Etirwer · Kistol" },
            { "03_a_small_fire_will_do", "A Small Fire Will Do · Trex0n" },
            { "04_aimless_autumn", "Aimless Autumn · Icerider007" },
            { "05_sunset_plains", "Sunset Plains · Yoiyami" },
            { "06_balance", "Balance · Komiku" },
            { "07_wooden_inn", "Wooden Inn · Indieteur" },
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
            var wind = go.AddComponent<CosechaWind>(); wind.player = player.transform;
            g.looseBudPrefab = Prefab(Models + "Cogollo.fbx", "M_Bud");
            g.looseBudMaterial = MaterialLibrary.Get("M_Bud"); g.looseGoldMaterial = MaterialLibrary.Get("M_BudGold");
            g.looseBudPrefabsRaza = RazaPrefabs("");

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
