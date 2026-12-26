// Línea cueva (enjambre, 25/12): lo que la galería grande le suma a la cueva que arma BuildCueva.
// Va aparte para no tocar BuildCueva: lee de Cueva.fbx los empties que exporta cueva.py (Farol<i>, Via<i>, Geoda<i>).
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cosecha.EditorTools
{
    public static partial class SceneBuilder
    {
        static void BuildGaleria(Game game, PlantField field)
        {
            BuildRazasDeCueva(game, field);
            var vista = game.cueva;
            if (!vista) return;
            // --- los faroles de pared: una luz tibia y corta cada uno, para que el salón no quede negro con los grupos
            //     apagados. Se suman a las luces de abajo (CuevaVista las prende al bajar y las hace respirar).
            var luces = new List<Light>(vista.luces ?? new Light[0]);
            int faroles = 0;
            foreach (var t in Marcas(vista.transform, "Farol"))
            {
                var l = new GameObject(t.name).AddComponent<Light>(); l.transform.SetParent(vista.transform, false); l.transform.position = t.position;
                l.type = LightType.Point; l.color = new Color(1f, 0.78f, 0.52f); l.range = 9f; l.intensity = 2.0f; l.shadows = LightShadows.None; l.enabled = false;
                luces.Add(l); faroles++;
            }
            vista.luces = luces.ToArray();
            vista.lucesBase = new float[luces.Count];
            for (int i = 0; i < luces.Count; i++) vista.lucesBase[i] = luces[i].intensity;
            Debug.Log($"[Cosecha] Galería: {faroles} faroles, {luces.Count} luces abajo en total");
        }

        // Las razas de cueva (Razas 6 a 11): sus cogollos, colas y materiales, a continuación de los seis de la chacra
        // en las listas del campo y de los cogollos sueltos. BuildField y BuildGame arman las primeras seis; acá se
        // estiran las listas a Razas.Total. Si falta el modelo de alguna, usa el genérico con el material de la raza.
        static void BuildRazasDeCueva(Game game, PlantField field)
        {
            GameObject[] Estirar(GameObject[] de, string sufijo, GameObject generico)
            {
                var a = new GameObject[Razas.Total];
                for (int i = 0; i < Razas.Total; i++)
                {
                    if (de != null && i < de.Length && i < Razas.PrimeraCueva) { a[i] = de[i]; continue; }
                    string k = Razas.Keys[i];
                    a[i] = Prefab(Models + "Cogollo_" + k + sufijo + ".fbx", "M_Bud_" + k);
                    if (!a[i]) { a[i] = generico; Debug.LogWarning("[Cosecha] Falta el cogollo de la raza de cueva " + k + sufijo + ": va el genérico"); }
                }
                return a;
            }
            field.budPrefabsRaza = Estirar(field.budPrefabsRaza, "", field.budPrefab);
            field.colaPrefabsRaza = Estirar(field.colaPrefabsRaza, "_Cola", field.colaPrefab);
            var mats = new Material[Razas.Total];
            for (int i = 0; i < Razas.Total; i++) mats[i] = MaterialLibrary.Get("M_Bud_" + Razas.Keys[i]);
            field.budMaterialsRaza = mats;
            game.looseBudPrefabsRaza = Estirar(game.looseBudPrefabsRaza, "", field.budPrefab);
            int n = 0; for (int i = Razas.PrimeraCueva; i < Razas.Total; i++) if (field.budPrefabsRaza[i] && field.budPrefabsRaza[i] != field.budPrefab) n++;
            Debug.Log($"[Cosecha] Razas de cueva: {n} de {Razas.Cueva} con modelo propio");
        }

        // Los empties «<prefijo><número>» que cuelgan de raiz, en orden de número (sin las mallas de nombre parecido).
        static List<Transform> Marcas(Transform raiz, string prefijo)
        {
            var l = new List<(int i, Transform t)>();
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith(prefijo) && !t.GetComponent<MeshFilter>() && !t.GetComponent<Light>() && int.TryParse(t.name.Substring(prefijo.Length), out int i)) l.Add((i, t));
            l.Sort((a, b) => a.i.CompareTo(b.i));
            var r = new List<Transform>();
            foreach (var x in l) r.Add(x.t);
            return r;
        }
    }
}
