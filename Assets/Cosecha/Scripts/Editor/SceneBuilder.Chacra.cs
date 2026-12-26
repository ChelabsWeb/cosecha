// Cosecha · lo que suma la línea «chacra» al armado de la escena (25/12/26: corrales de 64 plantas).
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Cosecha.EditorTools
{
    public static partial class SceneBuilder
    {
        // Modelos que se ven de a cientos o de lejos: se importan con niveles de detalle (Mesh LOD). Unity elige el nivel
        // solo según el tamaño en pantalla; las plantas y los cogollos de los corrales lo piden a mano (CampoGpu.cs).
        static readonly string[] ConNiveles =
        {
            "Plant_A", "Plant_B", "Plant_C", "Cogollo", "Cogollo_Cola",
        };
        static readonly string[] ArbolesConNiveles =
        {
            "CommonTree_1", "CommonTree_2", "CommonTree_3", "CommonTree_4", "CommonTree_5",
            "TwistedTree_1", "TwistedTree_2", "TwistedTree_3", "TwistedTree_4", "TwistedTree_5",
            "Pine_1", "Pine_2", "Pine_3", "Pine_4", "Pine_5", "Bush_Common", "Bush_Common_Flowers",
        };

        static void PrepararChacra()
        {
            int n = 0;
            foreach (var m in ConNiveles) n += Niveles(Models + m + ".fbx");
            foreach (var k in Razas.Keys) { n += Niveles(Models + "Cogollo_" + k + ".fbx"); n += Niveles(Models + "Cogollo_" + k + "_Cola.fbx"); }
            foreach (var m in ArbolesConNiveles) n += Niveles(QModels + m + ".fbx");
            if (n > 0) Debug.Log($"[Cosecha] Niveles de detalle: {n} modelos reimportados");
        }

        static int Niveles(string path)
        {
            var mi = AssetImporter.GetAtPath(path) as ModelImporter;
            if (mi == null || mi.generateMeshLods) return 0;
            mi.generateMeshLods = true;
            mi.SaveAndReimport();
            return 1;
        }

        // Rendimiento (25/12): lo que más pesa con la placa integrada son los píxeles de sombra y de follaje.
        // El sol pide sombras suaves de calidad media (la del pipeline es la alta, con muchas más muestras por píxel) y
        // lo chico o lejano no proyecta sombra: flores, pasto suelto, hongos, piedritas y los árboles de las sierras.
        static void SolBarato(Light sol)
        {
            var datos = sol.GetComponent<UniversalAdditionalLightData>();
            if (!datos) datos = sol.gameObject.AddComponent<UniversalAdditionalLightData>();
            datos.softShadowQuality = SoftShadowQuality.Medium;
        }
        static void SinSombra(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        // El alambrado: donde termina la zona de juego (antes el borde era un muro invisible y nada más). Postes de madera
        // cada tanto y tres hilos que siguen el terreno; del otro lado quedan el monte y las sierras. No tiene colisión:
        // el jugador frena medio metro antes (GroundShape.PlayLim) y los cogollos rebotan antes todavía (BudLim).
        static void BuildAlambrado()
        {
            var parent = new GameObject("Alambrado").transform;
            float R = GroundShape.PlayLim + GroundShape.AlambradoAfuera; Vector2 C = GroundShape.PlayC;
            int n = Mathf.RoundToInt(2 * Mathf.PI * R / 2.7f);
            var cubo = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var rnd = new System.Random(7);
            float Azar() => (float)rnd.NextDouble();
            var postes = new List<CombineInstance>(); var hilos = new List<CombineInstance>();
            var pie = new Vector3[n]; var arriba = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = (i + (Azar() - 0.5f) * 0.25f) * 2 * Mathf.PI / n;
                float x = C.x + Mathf.Sin(a) * R, z = C.y + Mathf.Cos(a) * R;
                pie[i] = new Vector3(x, GroundShape.Height(x, z), z);
                float alto = 1.12f + Azar() * 0.16f;
                var giro = Quaternion.Euler((Azar() - 0.5f) * 7f, Azar() * 360f, (Azar() - 0.5f) * 7f);
                arriba[i] = giro * Vector3.up;
                postes.Add(new CombineInstance { mesh = cubo, transform = Matrix4x4.TRS(pie[i] + arriba[i] * (alto / 2 - 0.15f), giro, new Vector3(0.1f, alto + 0.3f, 0.1f)) });
            }
            float[] alturas = { 0.34f, 0.66f, 0.98f };
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                foreach (float h in alturas)
                {
                    Vector3 p = pie[i] + arriba[i] * h, q = pie[j] + arriba[j] * h, d = q - p;
                    hilos.Add(new CombineInstance { mesh = cubo, transform = Matrix4x4.TRS((p + q) / 2, Quaternion.LookRotation(d), new Vector3(0.022f, 0.022f, d.magnitude)) });
                }
            }
            void Parte(string nombre, List<CombineInstance> piezas, Material mat, bool sombra)
            {
                var mesh = new Mesh { name = "Alambrado_" + nombre, indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(piezas.ToArray(), true, true);
                mesh.RecalculateBounds();
                SaveAsset(mesh, Gen + "/Alambrado_" + nombre + ".asset");
                var go = new GameObject(nombre); go.transform.SetParent(parent, false); go.isStatic = true;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.lightProbeUsage = LightProbeUsage.Off;
                mr.shadowCastingMode = sombra ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
            Parte("Postes", postes, MaterialLibrary.Get("M_Tranquera"), true);
            Parte("Hilos", hilos, MaterialLibrary.Get("M_MetalDark"), false);
            Debug.Log($"[Cosecha] Alambrado: {n} postes a {R:0.0} m del centro de la zona de juego");
        }

        // Hojas de pasto por metro cuadrado según la distancia al centro de la zona de juego: tupido donde se camina,
        // ralo hacia el borde (ahí lo tapa el monte y está lejos).
        static float PastoDensidad(float r, float alcance)
        {
            float cerca = GroundShape.PlayR - 10f;
            return r < cerca ? 40 : Mathf.Lerp(40, 10, Mathf.InverseLerp(cerca, alcance, r));
        }
    }
}
