// La cuota en la cara del Gordo (ROADMAP §9.6): el fajo en la mano y en el puño del cuerpo, los billetes sueltos, y las piernas del
// Gordo, que se prenden solo cuando sale de atrás del mostrador.
using UnityEditor;
using UnityEngine;

namespace Cosecha.EditorTools
{
    public static partial class SceneBuilder
    {
        // Atendiendo o sentado en la casa, las piernas no se ven y atravesarían la banqueta.
        static void SinPiernas(GameObject gordo)
        {
            foreach (var r in gordo.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.name == "GordoPiernas") r.enabled = false;
        }

        static Transform Fajo(Transform padre)
        {
            var pf = Prefab(Models + "Fajo.fbx", "M_Billete");
            if (!pf) { Debug.LogWarning("[Cosecha] Falta Fajo.fbx"); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, padre); go.name = "Fajo";
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            return go.transform;
        }

        static BilletesVista BuildBilletes(ViewModel vm, CuerpoVista cuerpo)
        {
            var v = new GameObject("Billetes").AddComponent<BilletesVista>();
            v.fajoPrefab = Prefab(Models + "Fajo.fbx", "M_Billete"); v.billetePrefab = Prefab(Models + "Billete.fbx", "M_Billete");
            if (!v.fajoPrefab || !v.billetePrefab) Debug.LogWarning("[Cosecha] Faltan Fajo.fbx o Billete.fbx");
            if (cuerpo) cuerpo.fajo = Fajo(cuerpo.transform);
            return v;
        }
    }
}
