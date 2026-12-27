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
            ["M_BudMoho"] = new Spec { color = "#d3d9d4", spec = 0.05f, smooth = 0.15f, rim = 0.9f, noise = 0.35f, noiseScale = 70, vc = 0.5f, shadow = "#8f989b", rampC = 0.4f, emission = "#1e2422" },   // la cueva: cogollo con moho (Humedad.cs)
            ["M_Pistil"] = new Spec { color = "#f08a2c", rim = 0.4f, noise = 0 },
            ["M_Frost"] = new Spec { color = "#f6fbe9", spec = 1f, smooth = 0.8f, rim = 0.8f, noise = 0 },
            // --- herramientas
            ["M_Metal"] = new Spec { color = "#c3ccd4", spec = 1.2f, smooth = 0.75f, rim = 0.6f, noise = 0, shadow = "#7f88b0" },
            ["M_MetalDark"] = new Spec { color = "#5c6066", spec = 0.8f, smooth = 0.7f, rim = 0.4f, noise = 0 },
            ["M_Grip"] = new Spec { color = "#ffffff", spec = 0.25f, smooth = 0.4f, rim = 0.4f, noise = 0 },
            ["M_Casing"] = new Spec { color = "#ffffff", spec = 0.4f, smooth = 0.6f, rim = 0.5f, noise = 0.02f, noiseScale = 12 },
            ["M_Rubber"] = new Spec { color = "#ffffff", spec = 0.15f, smooth = 0.3f, rim = 0.3f, noise = 0 },
            ["M_Charco"] = new Spec { color = "#22160d", transparent = true, opacity = 0.72f, spec = 1.1f, smooth = 0.85f, rim = 0.1f, noise = 0.12f, noiseScale = 6f },   // tierra mojada al pie (Riego)
            // --- la gomera y las cotorras (cotorras.py, 15/12): la gomera trae su color; las gomas y la piedra se usan sin FBX
            ["M_GomeraMadera"] = new Spec { color = "#d6a066", noise = 0.08f, noiseScale = 30f, rim = 0.35f, shadow = "#b0805a" },
            ["M_GomeraCuero"] = new Spec { color = "#8a5a36", noise = 0.06f, noiseScale = 40f, rim = 0.3f, shadow = "#6a4630" },
            ["M_GomeraGoma"] = new Spec { color = "#e3a43c", spec = 0.6f, smooth = 0.6f, rim = 0.4f, noise = 0, shadow = "#a8702a" },
            ["M_GomeraPiedra"] = new Spec { color = "#a39d92", noise = 0.18f, noiseScale = 40f, rim = 0.25f, shadow = "#7a7470" },
            ["M_Cotorra"] = new Spec { rim = 0.45f, noise = 0.04f, noiseScale = 60f, trans = 0.1f, shadow = "#8fa0d8" },
            ["M_CotorraOjo"] = new Spec { color = "#ffffff", spec = 1.3f, smooth = 0.92f, rim = 0.1f, noise = 0 },
            ["M_Pluma"] = new Spec { rim = 0.5f, noise = 0, trans = 0.3f, twoSided = true, shadow = "#8fa0d8" },
            // --- el caño de vacío y el dron (cano_dron.py, 15/12): traen su color en los vértices
            ["M_Cano"] = new Spec { color = "#c4cbd2", spec = 1.0f, smooth = 0.72f, rim = 0.45f, noise = 0, shadow = "#7f88b0" },
            ["M_CanoPintura"] = new Spec { color = "#ffffff", spec = 0.5f, smooth = 0.6f, rim = 0.4f, noise = 0 },
            ["M_CanoMadera"] = new Spec { color = "#ffffff", noise = 0.1f, noiseScale = 6f, rim = 0.2f },
            // el pizarrón de la deuda y sus recibos (deuda.py, tanda 5)
            ["M_DeudaMadera"] = new Spec { color = "#ffffff", noise = 0.1f, noiseScale = 6f, rim = 0.2f },
            ["M_DeudaPizarra"] = new Spec { color = "#ffffff", spec = 0.05f, smooth = 0.1f, rim = 0.15f, noise = 0 },
            ["M_DeudaTiza"] = new Spec { color = "#ffffff", spec = 0f, rim = 0.1f, noise = 0 },
            ["M_DeudaPapel"] = new Spec { color = "#ffffff", spec = 0.1f, smooth = 0.2f, rim = 0.3f, noise = 0 },
            ["M_DeudaSello"] = new Spec { color = "#ffffff", spec = 0.2f, smooth = 0.3f, rim = 0.2f, noise = 0 },
            ["M_DeudaChinche"] = new Spec { color = "#ffffff", spec = 0.9f, smooth = 0.8f, rim = 0.4f, noise = 0 },
            // la cueva, tanda 1 (cueva.py, ROADMAP §8.17): roca con capas en el color de vértice, sombra azul de penumbra
            ["M_CuevaRoca"] = new Spec { color = "#ffffff", noise = 0.1f, noiseScale = 3f, rim = 0.12f, shadow = "#5f6ea8", rampS = 0.22f },
            ["M_CuevaCaliza"] = new Spec { color = "#ffffff", spec = 0.35f, smooth = 0.7f, rim = 0.3f, noise = 0.05f, noiseScale = 12f, shadow = "#7d88b8" },
            ["M_CuevaRaiz"] = new Spec { color = "#ffffff", noise = 0.1f, noiseScale = 20f, rim = 0.15f, shadow = "#5a4a5e" },
            ["M_CuevaHongoPie"] = new Spec { color = "#ffffff", rim = 0.4f, trans = 0.4f, noise = 0, emission = "#1c3a44" },
            ["M_CuevaHongo"] = new Spec { color = "#9cecff", rim = 0.8f, noise = 0, emission = "#4cd2ff", shadow = "#9cecff" },
            ["M_CuevaMetal"] = new Spec { color = "#ffffff", spec = 0.6f, smooth = 0.6f, rim = 0.35f, noise = 0.05f, noiseScale = 8f, shadow = "#7a7f8a" },
            ["M_CuevaFoco"] = new Spec { color = "#fff0c8", rim = 0, noise = 0, emission = "#ffd890", shadow = "#fff0c8" },
            ["M_CuevaSodio"] = new Spec { color = "#ffc07a", rim = 0, noise = 0, emission = "#ff9a3a", shadow = "#ffc07a" },
            ["M_CuevaCable"] = new Spec { color = "#ffffff", rim = 0.1f, noise = 0 },
            ["M_CuevaMaceta"] = new Spec { color = "#ffffff", rim = 0.25f, noise = 0.05f, noiseScale = 10f },
            ["M_CuevaTierra"] = new Spec { color = "#ffffff", rim = 0.1f, noise = 0.15f, noiseScale = 30f },
            ["M_CuevaMadera"] = new Spec { color = "#ffffff", noise = 0.1f, noiseScale = 6f, rim = 0.2f },
            ["M_CuevaTiza"] = new Spec { color = "#ffffff", rim = 0.1f, noise = 0 },
            ["M_CuevaPintura"] = new Spec { color = "#ffffff", spec = 0.3f, smooth = 0.5f, rim = 0.3f, noise = 0.03f, noiseScale = 9f },
            // --- hongos (línea hongos, 25/12): lo que brilla en los hongos de la galería (hongos.py). Luz propia, sin vertex color
            ["M_Glow_Azul"] = new Spec { color = "#58c8ff", rim = 0.7f, noise = 0, vc = 0.35f, emission = "#2f8fd0", shadow = "#58c8ff" },      // el sombrero entero de la Gota Azul
            ["M_Glow_Crema"] = new Spec { color = "#fff0c8", rim = 0.5f, noise = 0, vc = 0.35f, emission = "#8f8462", shadow = "#fff0c8" },
            ["M_Glow_Naranja"] = new Spec { color = "#ffc45a", rim = 0.5f, noise = 0, vc = 0.35f, emission = "#b07824", shadow = "#ffc45a" },
            ["M_Glow_Violeta"] = new Spec { color = "#b06aff", rim = 0.6f, noise = 0, vc = 0.35f, emission = "#7438c4", shadow = "#b06aff" },
            ["M_Glow_Blanco"] = new Spec { color = "#fff8e6", rim = 0.5f, noise = 0, vc = 0.35f, emission = "#8c877a", shadow = "#fff8e6" },
            // --- línea cueva (vuelta 2): lo que brilla del kit de la cueva (cueva_kit.py), el murciélago y la gota
            ["M_Glow_Rosa"] = new Spec { color = "#ff7cc4", rim = 0.6f, noise = 0, vc = 0.35f, emission = "#b8366f", shadow = "#ff7cc4" },
            ["M_Glow_Celeste"] = new Spec { color = "#6fdcff", rim = 0.7f, noise = 0, vc = 0.35f, emission = "#2f96c8", shadow = "#6fdcff" },
            ["M_Glow_Ambar"] = new Spec { color = "#ffc070", rim = 0.3f, noise = 0, vc = 0.35f, emission = "#e09038", shadow = "#ffc070" },
            ["M_Murcielago"] = new Spec { color = "#ffffff", rim = 0.7f, noise = 0, twoSided = true, shadow = "#3f3856", emission = "#1c1626" },   // algo de luz propia: en la galería de los hongos, oscuro contra oscuro no se veían
            ["M_Gota"] = new Spec { color = "#cfeaff", rim = 0.8f, noise = 0, spec = 1f, smooth = 0.9f, emission = "#3f6a86", shadow = "#9cc8e8" },
            ["M_DronCasco"] = new Spec { color = "#ffffff", spec = 0.8f, smooth = 0.78f, rim = 0.5f, noise = 0 },
            ["M_DronLuz"] = new Spec { color = "#ffffff", rim = 0.2f, noise = 0, emission = "#6a6a6a" },
            // la radio del mostrador (radio.py): el color del plástico va pintado en los vértices
            ["M_Radio_Plastico"] = new Spec { color = "#ffffff", spec = 0.35f, smooth = 0.55f, rim = 0.4f, noise = 0 },
            ["M_Radio_Metal"] = new Spec { color = "#c3ccd4", spec = 1.0f, smooth = 0.75f, rim = 0.5f, noise = 0, shadow = "#7f88b0" },
            // --- el pueblo en cajas (SceneBuilder.Pueblo.cs, 26/12): un color por local
            ["M_Pueblo_Pared"] = new Spec { color = "#f1e2c4", noise = 0.07f, noiseScale = 2.5f, rim = 0.2f },
            ["M_AcopladoMadera"] = new Spec { color = "#ffffff", noise = 0.12f, noiseScale = 5f, rim = 0.2f },   // el color va en los vértices
            ["M_AcopladoMonton"] = new Spec { color = "#5d7f36", noise = 0.35f, noiseScale = 14f, rim = 0.15f, shadow = "#5a6a3a" },   // lo de abajo del montón (AcopladoVista.cs)
            ["M_Pueblo_Zocalo"] = new Spec { color = "#a89a88", noise = 0.12f, noiseScale = 5f, rim = 0.15f },
            ["M_Pueblo_Madera"] = new Spec { color = "#9a6438", noise = 0.14f, noiseScale = 6f, rim = 0.2f, shadow = "#a07a6a" },
            ["M_Pueblo_MaderaClara"] = new Spec { color = "#d3a062", noise = 0.12f, noiseScale = 7f, rim = 0.25f, shadow = "#b0805a" },
            ["M_Pueblo_Hueco"] = new Spec { color = "#3a261a", noise = 0.05f, rim = 0.05f },
            ["M_Pueblo_Maceta"] = new Spec { color = "#c8683c", noise = 0.08f, noiseScale = 8f, rim = 0.25f, shadow = "#a0584a" },
            ["M_Pueblo_Ferreteria"] = new Spec { color = "#d9692b", noise = 0.07f, noiseScale = 4f, rim = 0.25f, shadow = "#b06a5a" },
            ["M_Pueblo_Vivero"] = new Spec { color = "#4f8f3a", noise = 0.07f, noiseScale = 4f, rim = 0.25f },
            ["M_Pueblo_Riego"] = new Spec { color = "#2b86bd", noise = 0.07f, noiseScale = 4f, rim = 0.25f },
            ["M_Pueblo_Taller"] = new Spec { color = "#7d55a6", noise = 0.07f, noiseScale = 4f, rim = 0.25f },
            // las tablas de los carteles, con algo de luz propia: a la mañana quedan a contraluz
            ["M_Pueblo_Cartel_Ferreteria"] = new Spec { color = "#b04a1a", noise = 0.05f, noiseScale = 4f, rim = 0.2f, emission = "#321306" },
            ["M_Pueblo_Cartel_Vivero"] = new Spec { color = "#34702a", noise = 0.05f, noiseScale = 4f, rim = 0.2f, emission = "#0f2a0a" },
            ["M_Pueblo_Cartel_Riego"] = new Spec { color = "#1d669e", noise = 0.05f, noiseScale = 4f, rim = 0.2f, emission = "#08263e" },
            ["M_Pueblo_Cartel_Taller"] = new Spec { color = "#5e3a8c", noise = 0.05f, noiseScale = 4f, rim = 0.2f, emission = "#211035" },
            // el cartel de las metas (SceneBuilder.Metas.cs)
            ["M_Metas_Tabla"] = new Spec { color = "#6b3a1e", noise = 0.05f, noiseScale = 4f, rim = 0.2f, emission = "#24120a" },
            ["M_Metas_Barra"] = new Spec { color = "#ffc936", noise = 0, rim = 0.2f, emission = "#5a4204", shadow = "#e0a030" },
            ["M_Ent_Letra"] = new Spec { color = "#fff0d2", rim = 0.2f, noise = 0, emission = "#6b6350", shadow = "#fff0d2" },   // los nombres de las entradas: algo de luz propia, para que a contraluz no queden grises
            ["M_Radio_Luz"] = new Spec { color = "#ffb347", rim = 0, noise = 0, shadow = "#ffb347" },   // el color y la emisión los pone RadioVista
            ["M_Radio_Nota"] = new Spec { color = "#e8456a", rim = 0.3f, noise = 0, shadow = "#e8456a", emission = "#5a1424" },
            ["M_DronCable"] = new Spec { color = "#2a2a2e", rim = 0f, noise = 0 },
            ["M_Glass"] = new Spec { color = "#d9f2ff", transparent = true, opacity = 0.28f, spec = 1.5f, smooth = 0.9f, rim = 1.2f, noise = 0, twoSided = false },
            ["M_TankFill"] = new Spec { color = "#9fd05a", rim = 0.4f, noise = 0.12f, noiseScale = 40 },
            ["M_Tape"] = new Spec { color = "#ffffff", spec = 0.5f, smooth = 0.5f, rim = 0.3f, noise = 0 },
            ["M_LighterBody"] = new Spec { color = "#ffffff", spec = 0.6f, smooth = 0.7f, rim = 0.5f, noise = 0 },
            // --- manos
            ["M_Skin"] = new Spec { color = "#ac7650", rim = 0.35f, trans = 0.08f, noise = 0, shadow = "#5f3b2e", rampS = 0.18f },   // la mano de primera persona: la misma piel que el cuerpo (M_RastaPiel, un punto más clara porque el color por vértice la baja)
            ["M_Nail"] = new Spec { color = "#dcb598", spec = 0.4f, smooth = 0.6f, rim = 0.4f, noise = 0 },
            ["M_Sleeve"] = new Spec { color = "#ffffff", tex = MyTex + "Sleeve.png", rim = 0.3f, noise = 0 },
            // --- el Gordo (color desde el FBX)
            ["M_GordoSkin"] = new Spec { color = "#ffffff", rim = 0.35f, trans = 0.06f, noise = 0, shadow = "#c48a8e", rampS = 0.2f },
            ["M_GordoTank"] = new Spec { color = "#ffffff", rim = 0.3f, noise = 0.04f, noiseScale = 9f, shadow = "#a8aee0", rampS = 0.16f },
            ["M_Hair"] = new Spec { color = "#ffffff", rim = 0.35f, spec = 0.25f, smooth = 0.45f, noise = 0, shadow = "#7a7096" },
            ["M_Eye"] = new Spec { color = "#ffffff", spec = 1.2f, smooth = 0.9f, rim = 0.15f, noise = 0 },
            ["M_EyeHi"] = new Spec { color = "#ffffff", rim = 0, noise = 0, emission = "#ffffff" },
            ["M_EyeWhite"] = new Spec { color = "#ffffff", rim = 0.2f, spec = 0.5f, smooth = 0.85f, noise = 0, shadow = "#b9b4dc", rampS = 0.2f },   // el blanco del ojo (gordo.py, versión 2)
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
            // --- el paisaje (línea chacra, vuelta 2, 25/12): sierras del fondo, agua, y los hitos de paisaje_campo.py (el color viene en los vértices)
            ["M_Paisaje_Sierra"] = new Spec { color = "#ffffff", rim = 0, noise = 0, shadow = "#8fa0d6", twoSided = true, flipBack = false },
            ["M_Paisaje_Agua"] = new Spec { color = "#5fa9bd", transparent = true, opacity = 0.86f, spec = 1.6f, smooth = 0.92f, rim = 0.9f, noise = 0, twoSided = false },
            ["M_GuadanaTrapo"] = new Spec { color = "#ffffff", rim = 0.3f, noise = 0, twoSided = true },   // el pañuelo de la guadaña: el celeste va en el color de vértice
            ["M_Charco_Camino"] = new Spec { color = "#3f3a33", transparent = true, opacity = 0.8f, spec = 1.3f, smooth = 0.92f, rim = 0.25f, noise = 0, twoSided = false },
            ["M_Molino_Chapa"] = new Spec { spec = 0.7f, smooth = 0.7f, rim = 0.45f, noise = 0.05f, noiseScale = 3f },
            ["M_Molino_Rojo"] = new Spec { spec = 0.3f, smooth = 0.5f, rim = 0.3f, noise = 0 },
            ["M_Tanque_Chapa"] = new Spec { spec = 0.6f, smooth = 0.65f, rim = 0.4f, noise = 0.06f, noiseScale = 2.5f },
            ["M_Tanque_Agua"] = new Spec { spec = 1.6f, smooth = 0.92f, rim = 0.9f, noise = 0 },
            ["M_Tanque_Hormigon"] = new Spec { noise = 0.12f, noiseScale = 5f, rim = 0.2f },
            ["M_Euca_Tronco"] = new Spec { noise = 0.1f, noiseScale = 3f, rim = 0.2f },
            ["M_Euca_Hoja"] = new Spec { noise = 0.08f, noiseScale = 1.2f, rim = 0.3f, trans = 0.25f },
            ["M_Vaca_Pelo"] = new Spec { noise = 0, rim = 0.3f },
            ["M_Vaca_Blanco"] = new Spec { noise = 0, rim = 0.3f },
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
            // --- cigarrillo Dubai (Pistaccio; los nombres siguen diciendo Porro porque el código los busca así)
            ["M_Porro_Papel"] = new Spec { color = "#7e4f2e", spec = 0.55f, smooth = 0.72f, noise = 0.03f, noiseScale = 40f, rim = 0.35f, shadow = "#5c3c20" },   // chocolate con leche
            ["M_Porro_Filtro"] = new Spec { color = "#f0c968", spec = 1.1f, smooth = 0.7f, noise = 0.05f, noiseScale = 60f, rim = 0.5f, shadow = "#b08a3c" },   // papel dorado
            ["M_Porro_Crema"] = new Spec { color = "#b4dc78", spec = 0.4f, smooth = 0.65f, noise = 0.02f, noiseScale = 40f, rim = 0.4f, shadow = "#6f9a3e" },   // crema de pistacho
            ["M_Hallazgo_Choco"] = new Spec { color = "#5c3c20", spec = 0.7f, smooth = 0.75f, noise = 0.02f, noiseScale = 40f, rim = 0.4f, shadow = "#3a2414" },   // barra Dubai (hallazgo)
            // --- lo que se tira según la venta por mayor (bultos.py, 12/12)
            ["M_Bulto_Nylon"] = new Spec { color = "#eef6e4", transparent = true, opacity = 0.5f, spec = 1.2f, smooth = 0.85f, rim = 0.9f, noise = 0, twoSided = false },
            ["M_Bulto_Nudo"] = new Spec { color = "#e4eed6", spec = 0.8f, smooth = 0.8f, rim = 0.6f, noise = 0 },
            ["M_Bulto_Kraft"] = new Spec { color = "#c8955a", noise = 0.08f, noiseScale = 30f, rim = 0.3f, shadow = "#8e6a48" },
            ["M_Bulto_Hilo"] = new Spec { color = "#f2e6c0", noise = 0.04f, noiseScale = 60f, rim = 0.3f, shadow = "#b8a87e" },
            ["M_Bulto_Sello"] = new Spec { color = "#4f8a3a", spec = 0.3f, smooth = 0.6f, rim = 0.3f, noise = 0 },
            ["M_Bulto_Cinta"] = new Spec { color = "#c08a42", spec = 1f, smooth = 0.85f, rim = 0.55f, noise = 0.03f, noiseScale = 20f, shadow = "#8a5e2c" },
            ["M_Bulto_Prensado"] = new Spec { color = "#6f8a3a", noise = 0.2f, noiseScale = 40f, rim = 0.3f, shadow = "#4a5e26" },
            ["M_Bulto_Arpillera"] = new Spec { color = "#c9a96c", noise = 0.16f, noiseScale = 70f, rim = 0.25f, shadow = "#8e7448" },
            ["M_Bulto_Soga"] = new Spec { color = "#7a5532", noise = 0.1f, noiseScale = 50f, rim = 0.25f, shadow = "#4e3420" },
            ["M_Porro_Kataifi"] = new Spec { color = "#f2c46a", noise = 0, rim = 0.3f, shadow = "#b88a3a" },
            ["M_Porro_Ceniza"] = new Spec { color = "#8e8984", noise = 0.1f, noiseScale = 60f, rim = 0.1f, shadow = "#6e6864" },
            ["M_Porro_Brasa"] = new Spec { color = "#ff6a2a", noise = 0.1f, noiseScale = 80f, rim = 0.2f, shadow = "#c84a20", emission = "#ff4a10" },
            ["M_Valla_Blanco"] = new Spec { color = "#f6f0e4", noise = 0.05f, noiseScale = 5f, rim = 0.25f, shadow = "#d8cfc4" },
            ["M_Valla_Bambu"] = new Spec { color = "#bfd472", spec = 0.3f, smooth = 0.6f, rim = 0.35f, noise = 0.04f, shadow = "#9cb064" },
            ["FencePost"] = new Spec { color = "#8a6a46", noise = 0.15f, noiseScale = 6f, rim = 0.2f },
            ["FenceWire"] = new Spec { color = "#c7cdd2", spec = 1f, smooth = 0.8f, rim = 0.6f, noise = 0 },
            // --- la casa del Gordo y la mesa del brujo (casa.py): lo que brilla de noche, la túnica y los dados
            ["M_CasaLlama"] = new Spec { color = "#ffd27a", rim = 0, noise = 0, emission = "#ffb24a", shadow = "#ffd27a" },
            ["M_CasaLuna"] = new Spec { color = "#fff1b8", rim = 0, noise = 0, emission = "#c8b874" },
            ["M_CasaNoche"] = new Spec { color = "#24356e", rim = 0, noise = 0.08f, noiseScale = 6f, emission = "#101a3c" },
            ["M_CasaBola"] = new Spec { color = "#b49bff", spec = 1.4f, smooth = 0.9f, rim = 1.1f, noise = 0, emission = "#4a3290" },
            ["M_CasaPocion"] = new Spec { color = "#8ee05e", rim = 0.4f, noise = 0.1f, noiseScale = 20f, emission = "#2e6a18" },
            ["M_CasaVela"] = new Spec { color = "#f3e6c6", rim = 0.25f, trans = 0.5f, noise = 0, shadow = "#d9b896", emission = "#2a1608" },
            ["M_CasaMetal"] = new Spec { color = "#e0b04e", spec = 1.1f, smooth = 0.75f, rim = 0.5f, noise = 0, shadow = "#8a6a3a" },
            ["M_CasaGorroBanda"] = new Spec { color = "#ffd25e", spec = 1.2f, smooth = 0.8f, rim = 0.6f, noise = 0, emission = "#2a1a00" },
            // el primo del Gordo es colorado: la barba (primo.py) y, en su copia, el pelo, las cejas y el bigote (§8.22)
            ["M_CasaBarba"] = new Spec { color = "#d0622c", rim = 0.35f, spec = 0.25f, smooth = 0.45f, noise = 0, shadow = "#8a3a44" },
            ["M_BrujoTunica"] = new Spec { color = "#5e3a96", rim = 0.3f, noise = 0.04f, noiseScale = 9f, shadow = "#3a2a6a", rampS = 0.16f },
            ["M_DadoTuyo"] = new Spec { color = "#cfe6a0", spec = 0.9f, smooth = 0.8f, rim = 0.5f, noise = 0 },
            ["M_DadoBrujo"] = new Spec { color = "#6a44a8", spec = 0.9f, smooth = 0.8f, rim = 0.5f, noise = 0 },
            // la mesa de blackjack (ROADMAP §8.11): las cartas y las fichas son mallas hechas en código con su atlas
            ["M_BJCartas"] = new Spec { color = "#ffffff", tex = MyTex + "Cartas.png", rim = 0.12f, noise = 0, shadow = "#d8c6ae", rampS = 0.2f },
            ["M_BJFichas"] = new Spec { color = "#ffffff", tex = MyTex + "Fichas.png", spec = 0.5f, smooth = 0.7f, rim = 0.3f, noise = 0, shadow = "#b8a8c8" },
            ["M_BJLampara"] = new Spec { color = "#3f9a5e", spec = 0.8f, smooth = 0.8f, rim = 0.4f, noise = 0, emission = "#163c22" },
            ["M_BJPano"] = new Spec { color = "#2a6b4a", rim = 0.1f, noise = 0.08f, noiseScale = 30f, shadow = "#1c4a3a" },
            ["M_DadoBrujoNum"] = new Spec { color = "#ffd25e", spec = 0.8f, smooth = 0.7f, rim = 0.3f, noise = 0, emission = "#3a2800" },
            // --- línea mascota: Pistaccio (mascota_v3.py) y su posadero, el «!» del susto y las «z» del sueño
            ["M_PistaCascara"] = new Spec { color = "#fbf0da", rim = 0.3f, noise = 0.03f, shadow = "#dcb994", rampS = 0.2f },
            ["M_PistaAdentro"] = new Spec { color = "#b88250", rim = 0.1f, noise = 0, shadow = "#7c4c38" },
            ["M_PistaFruto"] = new Spec { color = "#aad76a", spec = 0.4f, smooth = 0.7f, rim = 0.3f, noise = 0, shadow = "#6f9a3e" },
            ["M_PistaPiel"] = new Spec { color = "#d43c7a", rim = 0.3f, noise = 0, shadow = "#8e2a5e" },
            ["M_PistaHoja"] = new Spec { color = "#7cc850", rim = 0.3f, noise = 0, shadow = "#4a8a3a" },
            // los otros pistaccios (§8.49): el del fondo, tostado y con la hoja seca; los del caño, verdes todavía
            ["M_PistaCascaraTostada"] = new Spec { color = "#dcae72", rim = 0.3f, noise = 0.05f, shadow = "#a8744e", rampS = 0.2f },
            ["M_PistaHojaSeca"] = new Spec { color = "#cfa63e", rim = 0.3f, noise = 0, shadow = "#8e6a30" },
            ["M_PistaPielFondo"] = new Spec { color = "#6a57b8", rim = 0.3f, noise = 0, shadow = "#41347e" },
            ["M_PistaCascaraVerde"] = new Spec { color = "#d3e3a4", rim = 0.3f, noise = 0.03f, shadow = "#93b06c", rampS = 0.2f },
            ["M_PistaPielCano"] = new Spec { color = "#e8893c", rim = 0.3f, noise = 0, shadow = "#a8543a" },
            ["M_PistaParante"] = new Spec { color = "#6d4a2e", rim = 0.2f, noise = 0.12f, noiseScale = 5f },
            ["M_PistaRepisa"] = new Spec { color = "#c8403c", spec = 0.5f, smooth = 0.6f, rim = 0.4f, noise = 0 },
            ["M_PistaTabla"] = new Spec { color = "#a9764a", rim = 0.2f, noise = 0.12f, noiseScale = 5f },
            ["M_PistaSenal"] = new Spec { color = "#ffcf3a", rim = 0, noise = 0, emission = "#6a4400" },
            ["M_PistaZeta"] = new Spec { color = "#f4f1ff", rim = 0, noise = 0, emission = "#4a4670" },
            ["Placeholder"] = new Spec { color = "#d8c6a6", rim = 0.3f },
        };

        // Materiales por raza (M_Bud_<key>, M_Pistil_<key>, M_Frost_<key>): el mismo look que los de arriba,
        // con el color base de cada raza. Mono con Navaja lleva la escarcha más brillante (resina); de las de cueva
        // (25/12, razas_cueva.json: frost_rough), Menta Glacial y Oro Negro.
        static MaterialLibrary()
        {
            for (int i = 0; i < Razas.Total; i++)
            {
                string k = Razas.Keys[i];
                bool resina = k == "mono" || k == "menta" || k == "petroleo";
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
