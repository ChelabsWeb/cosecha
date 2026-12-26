// Línea mascota: Pistaccio en la escena (Pistaccio.cs, PistaccioVista.cs). El modelo es Pistaccio.fbx (mascota_v3.py),
// parado en un posadero: una tablita en la punta del poste del cartel «Vendé acá», al lado de la tolva del club. Además
// arma, con primitivas, el «!» del susto y las «z» del sueño. SceneBuilder.cs solo llama a BuildPistaccio.
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cosecha.EditorTools
{
    public static partial class SceneBuilder
    {
        static PistaccioVista BuildPistaccio(Transform hopper)
        {
            Vector3 boca = hopper ? hopper.position : new Vector3(4.4f, 1.4f, -7.8f);
            Vector3 pies = Pistaccio.Lugar(boca);
            var root = new GameObject("Pistaccio").transform;
            root.SetPositionAndRotation(pies, Quaternion.Euler(0, Pistaccio.AlCamino(boca) * Pistaccio.Frente, 0));   // mira al campo, un poco hacia el camino
            root.localScale = Vector3.one * Pistaccio.Escala;
            var vista = root.gameObject.AddComponent<PistaccioVista>();
            PistaPosadero(Pistaccio.Poste(boca), pies);
            var pf = Prefab(Models + "Pistaccio.fbx", "Placeholder");
            if (!pf) { Debug.LogWarning("[Cosecha] Falta Pistaccio.fbx: la mascota no aparece"); return vista; }
            var m = (GameObject)PrefabUtility.InstantiatePrefab(pf, root);
            PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            m.transform.localPosition = Vector3.zero;
            vista.modelo = m.transform;
            int tris = 0;
            foreach (var r in m.GetComponentsInChildren<Renderer>(true))
            {
                // la sombra la dan las cáscaras, la hoja y los pies: lo chico de la cara no suma nada y son pasadas de más
                bool chico = r.name.StartsWith("Ojo") || r.name.StartsWith("Parpado") || r.name == "Fruto";
                r.shadowCastingMode = chico ? ShadowCastingMode.Off : ShadowCastingMode.On; r.lightProbeUsage = LightProbeUsage.Off;
                var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) tris += mf.sharedMesh.triangles.Length / 3;
            }
            vista.senal = PistaSenal(root);
            vista.zetas = new Transform[Pistaccio.Zetas];
            for (int i = 0; i < vista.zetas.Length; i++) vista.zetas[i] = PistaZeta(root, i);
            string piezas = "";
            foreach (var n in new[] { "Cascara_Arriba", "Cascara_Abajo", "Fruto", "Hoja", "Ojo_D", "Ojo_I", "Parpado_D", "Parpado_I", "Pie_D", "Pie_I", "Frente", "Boca", "Cabeza_Arriba" })
            {
                var t = PlantField.FindDeep(m.transform, n);
                piezas += $" {n}={(t ? (t.parent ? t.parent.name : "raíz") : "FALTA")}";
            }
            Debug.Log($"[Cosecha] Pistaccio en {pies:F2}, {tris} triángulos; piezas (y de quién cuelgan):{piezas}");
            return vista;
        }

        static GameObject PistaPieza(Transform parent, string nombre, PrimitiveType tipo, Vector3 pos, Vector3 escala, Quaternion rot, string material, bool sombra)
        {
            var g = GameObject.CreatePrimitive(tipo); g.name = nombre;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localRotation = rot; g.transform.localScale = escala;
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = MaterialLibrary.Get(material) ?? MaterialLibrary.Get("Placeholder");
            r.shadowCastingMode = sombra ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off;
            return g;
        }

        // La tablita: apoyada en la punta del poste del cartel, sale hacia la tolva. La sostiene un tirante en diagonal
        // desde el poste y la abrocha una grampa de chapa.
        static void PistaPosadero(Vector3 poste, Vector3 pies)
        {
            var p = new GameObject("PistaccioPosadero").transform;
            p.position = pies;
            Vector3 a = poste - pies; a.y = 0;                            // del pie de Pistaccio al poste, en el plano
            float largo = a.magnitude; Vector3 dir = largo > 1e-4f ? a / largo : Vector3.right;
            Quaternion rumbo = Quaternion.LookRotation(dir, Vector3.up);
            const float ancho = 0.32f, pasa = 0.07f, cola = 0.30f;       // lo que pasa del poste y lo que sigue detrás de él
            float total = largo + pasa + cola;
            PistaPieza(p, "Tabla", PrimitiveType.Cube, dir * ((largo + pasa - cola) * 0.5f) + Vector3.down * (Pistaccio.TablaAlto * 0.5f),
                       new Vector3(ancho, Pistaccio.TablaAlto, total), rumbo, "M_PistaTabla", true);
            // el tirante: del poste, más abajo, a la tabla debajo de sus pies
            Vector3 abajo = dir * (largo - 0.05f) + Vector3.down * (Pistaccio.TablaAlto + 0.34f), arriba = dir * -0.12f + Vector3.down * Pistaccio.TablaAlto;
            Vector3 d = arriba - abajo;
            PistaPieza(p, "Tirante", PrimitiveType.Cube, (abajo + arriba) * 0.5f, new Vector3(0.04f, 0.035f, d.magnitude), Quaternion.LookRotation(d.normalized, Vector3.up), "M_PistaTabla", true);
            PistaPieza(p, "Grampa", PrimitiveType.Cube, dir * largo + Vector3.down * (Pistaccio.TablaAlto + 0.045f), new Vector3(0.12f, 0.09f, 0.12f), rumbo, "M_Metal", true);
        }

        // El «!»: un palo gordo arriba y el punto abajo. El origen queda en el punto.
        static Transform PistaSenal(Transform root)
        {
            var s = new GameObject("Senal_Susto").transform; s.SetParent(root, false);
            PistaPieza(s, "Palo", PrimitiveType.Capsule, new Vector3(0, 0.17f, 0), new Vector3(0.075f, 0.1f, 0.075f), Quaternion.identity, "M_PistaSenal", false);
            PistaPieza(s, "Punto", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.075f, Quaternion.identity, "M_PistaSenal", false);
            s.gameObject.SetActive(false);
            return s;
        }

        // Una «z» de tres tablitas. Se lee desde +Z (PistaccioVista la pone de frente a la cámara): por eso la diagonal
        // va al revés que vista desde atrás. Cada una un poco más grande que la anterior.
        static Transform PistaZeta(Transform root, int i)
        {
            var z = new GameObject("Zeta_" + i).transform; z.SetParent(root, false);
            float t = 0.085f + 0.02f * i, g = 0.028f;
            var forma = new GameObject("Forma").transform; forma.SetParent(z, false);
            PistaPieza(forma, "Arriba", PrimitiveType.Cube, new Vector3(0, t * 0.5f, 0), new Vector3(t, g, g), Quaternion.identity, "M_PistaZeta", false);
            PistaPieza(forma, "Abajo", PrimitiveType.Cube, new Vector3(0, -t * 0.5f, 0), new Vector3(t, g, g), Quaternion.identity, "M_PistaZeta", false);
            PistaPieza(forma, "Diagonal", PrimitiveType.Cube, Vector3.zero, new Vector3(t * 1.32f, g, g), Quaternion.Euler(0, 0, -45f), "M_PistaZeta", false);
            z.gameObject.SetActive(false);
            return z;
        }
    }
}
