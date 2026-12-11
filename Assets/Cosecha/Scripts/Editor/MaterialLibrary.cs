// Biblioteca de materiales toon de Cosecha: todos los looks en un solo lugar.
// Los modelos (Blender y Quaternius) traen materiales con nombre; acá se reemplazan por estos según el nombre.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cosecha.EditorTools
{
    public static class MaterialLibrary
    {
        public const string Dir = "Assets/Cosecha/Materials";
        const string QTex = "Assets/Cosecha/Art/Quaternius/Nature/Textures/";
        const string MyTex = "Assets/Cosecha/Art/Textures/";

        static Shader Toon => Shader.Find("Cosecha/Toon");
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        static Color H(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        sealed class Spec
        {
            public string color = "#ffffff"; public string tex; public bool alpha, wind, transparent, twoSided;
            public float windAmount = 0.15f, windFlutter = 0.02f, windHeight = 1f, windMode = 0, push = 0;
            public float rim = 0.35f, spec = 0, smooth = 0.6f, trans = 0, noise = 0.06f, noiseScale = 2.5f, hue = 0, vc = 1, cutoff = 0.5f;
            public string gradB, gradT; public float gradH = 0, gradO = 0; public float sphere = 0; public Vector3 sphereC = new Vector3(0, 1, 0);
            public bool flipBack = true; public string shadow = "#9ea8eb"; public float rampC = 0.48f, rampS = 0.12f; public float opacity = 1; public string emission;
        }

        // nombre → especificación
        static readonly Dictionary<string, Spec> Specs = new Dictionary<string, Spec>
        {
            // --- suelo y pasto
            ["Ground"] = new Spec { color = "#ffffff", noise = 0.1f, noiseScale = 1.6f, rim = 0.0f },
            ["GrassBlades"] = new Spec { color = "#ffffff", flipBack = false, wind = true, windMode = 1, windAmount = 0.22f, windFlutter = 0.03f, push = 1, twoSided = true, rim = 0.15f, trans = 0.35f, noise = 0 },
            // --- Quaternius
            ["Leaves_NormalTree"] = new Spec { tex = QTex + "Leaves_NormalTree.png", alpha = true, wind = true, windAmount = 0.06f, windFlutter = 0.03f, windHeight = 6, twoSided = true, gradB = "#3a7d34", gradT = "#b4dc58", gradH = 5f, gradO = 1.5f, trans = 0.45f, rim = 0.25f, hue = 0.08f, sphere = 0.55f, sphereC = new Vector3(0, 4.5f, 0), noise = 0 },
            ["Leaves_TwistedTree"] = new Spec { tex = QTex + "Leaves_TwistedTree.png", alpha = true, wind = true, windAmount = 0.06f, windFlutter = 0.03f, windHeight = 5, twoSided = true, gradB = "#41793a", gradT = "#bfdc5c", gradH = 4.5f, gradO = 1f, trans = 0.45f, rim = 0.25f, hue = 0.15f, sphere = 0.5f, sphereC = new Vector3(0, 3.5f, 0), noise = 0 },
            ["Leaves_Pine"] = new Spec { tex = QTex + "Leaf_Pine_C.png", alpha = true, wind = true, windAmount = 0.04f, windHeight = 8, twoSided = true, color = "#dfeec0", trans = 0.3f, rim = 0.2f, hue = 0.08f, noise = 0 },
            ["Leaves"] = new Spec { tex = QTex + "Leaves.png", alpha = true, wind = true, windAmount = 0.12f, windFlutter = 0.04f, windHeight = 0.8f, twoSided = true, trans = 0.4f, rim = 0.2f, noise = 0 },
            ["Flowers"] = new Spec { tex = QTex + "Flowers.png", alpha = true, wind = true, windAmount = 0.12f, windFlutter = 0.04f, windHeight = 0.8f, twoSided = true, trans = 0.3f, rim = 0.2f, noise = 0 },
            ["Grass"] = new Spec { tex = QTex + "Grass.png", wind = true, windAmount = 0.18f, windFlutter = 0.03f, windHeight = 0.6f, twoSided = true, trans = 0.35f, rim = 0.15f, push = 0.8f, noise = 0 },
            ["Bark_NormalTree"] = new Spec { tex = QTex + "Bark_NormalTree.png", alpha = true, rim = 0.2f, noise = 0.05f },
            ["Bark_TwistedTree"] = new Spec { tex = QTex + "Bark_TwistedTree.png", rim = 0.2f, noise = 0.05f },
            ["Bark_DeadTree"] = new Spec { tex = QTex + "Bark_DeadTree.png", rim = 0.2f },
            ["Rocks"] = new Spec { tex = QTex + "Rocks_Diffuse.png", rim = 0.3f, noise = 0.05f, shadow = "#c3c7e4", hue = 0.04f },
            ["PathRocks"] = new Spec { tex = QTex + "PathRocks_Diffuse.png", rim = 0.25f },
            ["Mushrooms"] = new Spec { tex = QTex + "Mushrooms.png", rim = 0.3f },
            // --- planta y cogollo
            ["M_Leaf"] = new Spec { color = "#7cc24a", tex = MyTex + "Leaf.png", alpha = true, wind = true, windAmount = 0.05f, windFlutter = 0.05f, windHeight = 1.3f, twoSided = true, trans = 0.55f, rim = 0.3f, hue = 0.06f, noise = 0, shadow = "#8fa0e0" },
            ["M_Stem"] = new Spec { color = "#98bb55", wind = true, windAmount = 0.05f, windFlutter = 0.0f, windHeight = 1.3f, rim = 0.25f, noise = 0 },
            ["M_Bud"] = new Spec { color = "#9fd05a", spec = 0.35f, smooth = 0.55f, rim = 0.55f, noise = 0.08f, noiseScale = 30, hue = 0.04f },
            ["M_BudGold"] = new Spec { color = "#ffe94a", spec = 0.9f, smooth = 0.7f, rim = 0.8f, noise = 0.05f, noiseScale = 30, emission = "#4a3c00", shadow = "#d8cc8a", rampC = 0.4f },
            ["M_Pistil"] = new Spec { color = "#f08a2c", rim = 0.4f, noise = 0 },
            ["M_Frost"] = new Spec { color = "#f6fbe9", spec = 1f, smooth = 0.8f, rim = 0.8f, noise = 0 },
            // --- herramientas
            ["M_Metal"] = new Spec { color = "#c3ccd4", spec = 1.2f, smooth = 0.75f, rim = 0.6f, noise = 0, shadow = "#7f88b0" },
            ["M_MetalDark"] = new Spec { color = "#5c6066", spec = 0.8f, smooth = 0.7f, rim = 0.4f, noise = 0 },
            ["M_Grip"] = new Spec { color = "#ffffff", spec = 0.25f, smooth = 0.4f, rim = 0.4f, noise = 0 },
            ["M_Casing"] = new Spec { color = "#ffffff", spec = 0.4f, smooth = 0.6f, rim = 0.5f, noise = 0.02f, noiseScale = 12 },
            ["M_Rubber"] = new Spec { color = "#ffffff", spec = 0.15f, smooth = 0.3f, rim = 0.3f, noise = 0 },
            ["M_Glass"] = new Spec { color = "#d9f2ff", transparent = true, opacity = 0.28f, spec = 1.5f, smooth = 0.9f, rim = 1.2f, noise = 0, twoSided = false },
            ["M_TankFill"] = new Spec { color = "#9fd05a", rim = 0.4f, noise = 0.12f, noiseScale = 40 },
            ["M_Tape"] = new Spec { color = "#ffffff", spec = 0.5f, smooth = 0.5f, rim = 0.3f, noise = 0 },
            ["M_LighterBody"] = new Spec { color = "#ffffff", spec = 0.6f, smooth = 0.7f, rim = 0.5f, noise = 0 },
            // --- manos
            ["M_Skin"] = new Spec { color = "#ffe3d0", rim = 0.4f, trans = 0.12f, noise = 0, shadow = "#c9909a", rampS = 0.18f },
            ["M_Nail"] = new Spec { color = "#ffffff", spec = 0.4f, smooth = 0.6f, rim = 0.4f, noise = 0 },
            ["M_Sleeve"] = new Spec { color = "#ffffff", tex = MyTex + "Sleeve.png", rim = 0.3f, noise = 0 },
            // --- el Gordo (color desde el FBX)
            ["M_GordoSkin"] = new Spec { color = "#ffffff", rim = 0.35f, trans = 0.06f, noise = 0, shadow = "#c48a8e", rampS = 0.2f },
            ["M_GordoTank"] = new Spec { color = "#ffffff", rim = 0.3f, noise = 0.04f, noiseScale = 9f, shadow = "#a8aee0", rampS = 0.16f },
            ["M_Hair"] = new Spec { color = "#ffffff", rim = 0.35f, spec = 0.25f, smooth = 0.45f, noise = 0, shadow = "#7a7096" },
            ["M_Eye"] = new Spec { color = "#ffffff", spec = 1.2f, smooth = 0.9f, rim = 0.15f, noise = 0 },
            ["M_EyeHi"] = new Spec { color = "#ffffff", rim = 0, noise = 0, emission = "#ffffff" },
            ["M_Mouth"] = new Spec { color = "#ffffff", rim = 0.1f, noise = 0 },
            ["M_Gold"] = new Spec { color = "#ffffff", spec = 1.2f, smooth = 0.8f, rim = 0.7f, noise = 0, emission = "#2a1a00" },
            ["M_Mate"] = new Spec { color = "#ffffff", spec = 0.4f, smooth = 0.55f, rim = 0.3f, noise = 0.08f, noiseScale = 30f },
            ["M_Yerba"] = new Spec { color = "#ffffff", rim = 0.2f, noise = 0.15f, noiseScale = 60f },
            // --- club
            ["M_Wall"] = new Spec { color = "#ffffff", noise = 0.09f, noiseScale = 1.4f, rim = 0.2f },
            ["M_Plinth"] = new Spec { color = "#ffffff", noise = 0.1f, noiseScale = 2f, rim = 0.15f },
            ["M_Brick"] = new Spec { color = "#ffffff", noise = 0.08f, noiseScale = 6f, rim = 0.15f },
            ["M_Roof"] = new Spec { color = "#ffffff", noise = 0.08f, noiseScale = 3f, rim = 0.3f },
            ["M_Wood"] = new Spec { color = "#ffffff", noise = 0.12f, noiseScale = 5f, rim = 0.2f },
            ["M_Tranquera"] = new Spec { color = "#a3825a", noise = 0.16f, noiseScale = 5f, rim = 0.2f },
            ["M_WoodPaint"] = new Spec { color = "#ffffff", noise = 0.08f, noiseScale = 4f, rim = 0.25f },
            ["M_Awning"] = new Spec { color = "#ffffff", tex = MyTex + "Awning.png", rim = 0.25f, noise = 0.03f, twoSided = true, trans = 0.3f },
            ["M_Jar"] = new Spec { color = "#e6f4ee", spec = 1.2f, smooth = 0.85f, rim = 0.8f, noise = 0 },
            ["M_Plant"] = new Spec { color = "#ffffff", wind = true, windAmount = 0.05f, windHeight = 0.6f, rim = 0.3f, trans = 0.4f, noise = 0, twoSided = true },
            ["M_Pot"] = new Spec { color = "#ffffff", spec = 0.3f, rim = 0.3f, noise = 0.05f },
            // --- genéricos de la escena
            // vallas por raza (vallas.py): el color sale del FBX; acá solo el brillo y el grano
            ["M_Valla_Madera"] = new Spec { noise = 0.15f, noiseScale = 6f, rim = 0.2f },
            ["M_Valla_Tabla"] = new Spec { noise = 0.14f, noiseScale = 5f, rim = 0.2f },
            ["M_Valla_Goma"] = new Spec { spec = 0.2f, smooth = 0.35f, rim = 0.25f, noise = 0 },
            ["M_Valla_Cano"] = new Spec { spec = 0.6f, smooth = 0.65f, rim = 0.4f, noise = 0 },
            ["M_Valla_Acero"] = new Spec { spec = 1f, smooth = 0.75f, rim = 0.5f, noise = 0, shadow = "#7f88b0" },
            ["M_Valla_Hierro"] = new Spec { spec = 0.7f, smooth = 0.7f, rim = 0.45f, noise = 0 },
            ["M_Valla_Oro"] = new Spec { spec = 1.1f, smooth = 0.75f, rim = 0.6f, noise = 0 },
            ["M_Valla_Piedra"] = new Spec { color = "#b4b0bc", noise = 0.1f, noiseScale = 4f, rim = 0.25f, shadow = "#a6a0b0" },
            // --- porro (Fumar)
            ["M_Porro_Papel"] = new Spec { color = "#f8f2e4", noise = 0.03f, noiseScale = 40f, rim = 0.3f, shadow = "#d8cbbc" },
            ["M_Porro_Filtro"] = new Spec { color = "#e6d0a8", noise = 0.04f, noiseScale = 40f, rim = 0.2f, shadow = "#c4a98a" },
            ["M_Porro_Ceniza"] = new Spec { color = "#8e8984", noise = 0.1f, noiseScale = 60f, rim = 0.1f, shadow = "#6e6864" },
            ["M_Porro_Brasa"] = new Spec { color = "#ff6a2a", noise = 0.1f, noiseScale = 80f, rim = 0.2f, shadow = "#c84a20", emission = "#ff4a10" },
            ["M_Valla_Blanco"] = new Spec { color = "#f6f0e4", noise = 0.05f, noiseScale = 5f, rim = 0.25f, shadow = "#d8cfc4" },
            ["M_Valla_Bambu"] = new Spec { color = "#bfd472", spec = 0.3f, smooth = 0.6f, rim = 0.35f, noise = 0.04f, shadow = "#9cb064" },
            ["FencePost"] = new Spec { color = "#8a6a46", noise = 0.15f, noiseScale = 6f, rim = 0.2f },
            ["FenceWire"] = new Spec { color = "#c7cdd2", spec = 1f, smooth = 0.8f, rim = 0.6f, noise = 0 },
            ["Placeholder"] = new Spec { color = "#d8c6a6", rim = 0.3f },
        };

        // Materiales por raza (M_Bud_<key>, M_Pistil_<key>, M_Frost_<key>): el mismo look que los de arriba,
        // con el color base de cada raza. Volver al Mono lleva la escarcha más brillante (resina).
        static MaterialLibrary()
        {
            for (int i = 0; i < Razas.Count; i++)
            {
                string k = Razas.Keys[i];
                bool resina = k == "mono";
                Specs["M_Bud_" + k] = new Spec { color = Razas.Cuerpo[i], spec = 0.35f, smooth = 0.55f, rim = 0.55f, noise = 0.08f, noiseScale = 30, hue = 0.02f,
                                                 shadow = SombraDe(Razas.Cuerpo[i]), rampC = 0.4f };
                Specs["M_Pistil_" + k] = new Spec { color = Razas.Pelitos[i], rim = 0.4f, noise = 0 };
                Specs["M_Cartel_" + k] = new Spec { color = Razas.Cuerpo[i], noise = 0.08f, noiseScale = 4f, rim = 0.25f, shadow = SombraDe(Razas.Cuerpo[i]) };
                Specs["M_Frost_" + k] = new Spec { color = Razas.Escarcha[i], spec = resina ? 1.4f : 1f, smooth = resina ? 0.92f : 0.8f, rim = 0.8f, noise = 0 };
            }
        }

        // Sombra en el tono del propio cogollo: con la lavanda de siempre, a contraluz (la vista desde el club)
        // el rojo se iba a magenta, el violeta a azul y el salvia a celeste.
        static string SombraDe(string cuerpo)
        {
            var c = H(cuerpo);
            float mx = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            var tono = new Color(c.r / mx, c.g / mx, c.b / mx) * 0.85f;
            var t = Color.Lerp(H("#9ea8eb"), tono, 0.8f);
            return "#" + ColorUtility.ToHtmlStringRGB(t);
        }

        public static Material Get(string name) => Get(name, null);

        // src: el material importado del FBX. Si la especificación deja el color en blanco
        // (o no hay especificación), se usa el color difuso que trae el modelo.
        static Material Get(string name, Material src)
        {
            if (cache.TryGetValue(name, out var m) && m) return m;
            Specs.TryGetValue(name, out var s);
            if (s == null)
            {
                if (!src || !name.StartsWith("M_") || name.Length < 4) return null;
                s = new Spec { rim = 0.3f, noise = 0 };
            }
            if (src && s.color.ToLowerInvariant() == "#ffffff")
            {
                Color c = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : src.HasProperty("_Color") ? src.GetColor("_Color") : Color.white;
                s.color = "#" + ColorUtility.ToHtmlStringRGB(c);
            }
            Directory.CreateDirectory(Dir);
            string path = $"{Dir}/{name}.mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = !m;
            if (created) m = new Material(Toon) { name = name };
            m.shader = Toon;
            Apply(m, s);
            if (created) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            cache[name] = m;
            return m;
        }

        public static bool Has(string name) => Specs.ContainsKey(name);

        static void Apply(Material m, Spec s)
        {
            m.SetColor("_BaseColor", H(s.color));
            if (!string.IsNullOrEmpty(s.tex))
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(s.tex);
                if (t) { m.SetTexture("_BaseMap", t); }
            }
            m.SetFloat("_VertexColorStrength", s.vc);
            m.SetFloat("_HueVar", s.hue);
            m.SetFloat("_NoiseStrength", s.noise);
            m.SetFloat("_NoiseScale", s.noiseScale);
            m.SetFloat("_RampCenter", s.rampC);
            m.SetFloat("_RampSoft", s.rampS);
            m.SetColor("_ShadowTint", H(s.shadow));
            m.SetFloat("_RimStrength", s.rim);
            m.SetFloat("_Specular", s.spec);
            m.SetFloat("_Smoothness", s.smooth);
            m.SetFloat("_Translucency", s.trans);
            m.SetFloat("_FlipBack", s.flipBack ? 1 : 0);
            m.SetFloat("_WindAmount", s.windAmount);
            m.SetFloat("_WindFlutter", s.windFlutter);
            m.SetFloat("_WindHeight", s.windHeight);
            m.SetFloat("_WindMaskMode", s.windMode);
            m.SetFloat("_PlayerPush", s.push);
            m.SetFloat("_SpherizeNormals", s.sphere);
            m.SetVector("_SphereCenter", s.sphereC);
            m.SetFloat("_Cutoff", s.cutoff);
            m.SetColor("_GradBottom", s.gradB != null ? H(s.gradB) : Color.white);
            m.SetColor("_GradTop", s.gradT != null ? H(s.gradT) : Color.white);
            m.SetFloat("_GradHeight", s.gradH);
            m.SetFloat("_GradOffset", s.gradO);
            m.SetColor("_EmissionColor", s.emission != null ? H(s.emission) : Color.black);
            m.SetFloat("_Cull", s.twoSided ? (float)CullMode.Off : (float)CullMode.Back);
            Kw(m, "_ALPHATEST_ON", s.alpha); m.SetFloat("_AlphaClip", s.alpha ? 1 : 0);
            Kw(m, "_WIND", s.wind); m.SetFloat("_Wind", s.wind ? 1 : 0);
            Kw(m, "_TRANSPARENT", s.transparent);
            if (s.transparent)
            {
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0);
                m.SetFloat("_Alpha", s.opacity);
                m.renderQueue = (int)RenderQueue.Transparent; m.SetOverrideTag("RenderType", "Transparent");
                m.SetShaderPassEnabled("ShadowCaster", false); m.SetShaderPassEnabled("DepthOnly", false); m.SetShaderPassEnabled("DepthNormals", false);
            }
            else
            {
                m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.Zero); m.SetFloat("_ZWrite", 1);
                m.renderQueue = s.alpha ? (int)RenderQueue.AlphaTest : (int)RenderQueue.Geometry;
                m.SetOverrideTag("RenderType", s.alpha ? "TransparentCutout" : "Opaque");
            }
            m.enableInstancing = true;
        }

        static void Kw(Material m, string k, bool on) { if (on) m.EnableKeyword(k); else m.DisableKeyword(k); }

        // Reemplaza los materiales importados de un objeto por los de la biblioteca (por nombre).
        public static void Remap(GameObject root, string fallback = null)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string n = mats[i] ? mats[i].name.Replace(" (Instance)", "") : "";
                    int dot = n.IndexOf('.'); if (dot > 0) n = n.Substring(0, dot);          // M_Leaf.001 → M_Leaf
                    var lib = Get(n, mats[i]) ?? (fallback != null ? Get(fallback) : null);
                    if (lib) mats[i] = lib;
                    else if (mats[i]) Debug.LogWarning($"[Cosecha] Material sin especificación: '{n}' en {root.name}/{r.name}");
                }
                r.sharedMaterials = mats;
            }
        }

        // Partículas
        public static Material Particles()
        {
            string path = $"{Dir}/Particulas.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m) return m;
            Directory.CreateDirectory(Dir);
            m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            var tex = SoftDot();
            m.SetTexture("_BaseMap", tex);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static Texture2D SoftDot()
        {
            string path = MyTex + "SoftDot.png";
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (t) return t;
            Directory.CreateDirectory(MyTex);
            var tx = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(32, 32)) / 32f;
                    float a = Mathf.Clamp01(1 - Mathf.SmoothStep(0.55f, 1f, d));
                    tx.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            File.WriteAllBytes(path, tx.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
