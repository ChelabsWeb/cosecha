// Cosecha · lo que suma la línea «chacra» al armado de la escena (25/12/26: corrales de 64 plantas).
using UnityEditor;
using UnityEngine;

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

        // Hojas de pasto por metro cuadrado según la distancia al centro de la zona de juego: tupido donde se camina,
        // ralo hacia el borde (ahí lo tapa el monte y está lejos).
        static float PastoDensidad(float r, float alcance)
        {
            float cerca = GroundShape.PlayR - 10f;
            return r < cerca ? 40 : Mathf.Lerp(40, 10, Mathf.InverseLerp(cerca, alcance, r));
        }
    }
}
