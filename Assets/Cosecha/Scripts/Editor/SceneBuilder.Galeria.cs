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
        static void BuildGaleria(CuevaVista vista)
        {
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
