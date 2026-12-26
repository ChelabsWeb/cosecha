// Línea hongos (25/12): la galería de hongos, 95 m abajo del costado del club, colgada de la misma raíz que la cueva.
// CuevaHongos.fbx (cueva_hongos.py) trae el tramo nuevo del pozo, la sala, los hongos gigantes, los charcos y la
// reja. Acá se agujerea el piso de las macetas donde pasa la jaula, se le pone el marco y la reja, se corta la
// roca en trozos con choque y se arman las luces.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cosecha.EditorTools
{
    public static partial class SceneBuilder
    {
        const float HoyoMedio = Cueva.Lado / 2;          // media boca del agujero: lo que mide la reja
        const float MarcoAncho = 0.7f;                   // la chapa que tapa el corte desparejo del piso

        static HongosVista BuildHongos(CuevaVista cueva)
        {
            if (!cueva) return null;
            var pf = Prefab(Models + "CuevaHongos.fbx", "M_CuevaRoca");
            if (!pf) { Debug.LogWarning("[Cosecha] Falta CuevaHongos.fbx: no hay galería de hongos"); return null; }
            var root = cueva.transform;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, root);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = "Hongos"; go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity;
            var vista = go.AddComponent<HongosVista>();
            vista.suelo = cueva.suelo;
            Transform F(string n) => PlantField.FindDeep(go.transform, n);

            // --- el agujero del pozo en el piso de las macetas, con su marco de chapa
            int quitados = AgujeroDelPozo(root, go.transform);
            var reja = new[] { F("RejaIzq"), F("RejaDer") };
            var metal = reja[0] && reja[0].GetComponent<Renderer>() ? reja[0].GetComponent<Renderer>().sharedMaterial : MaterialLibrary.Get("M_CuevaMetal");
            var marco = new GameObject("MarcoReja").transform; marco.SetParent(go.transform, false);
            marco.localPosition = new Vector3(0, -Cueva.Hondo, 0);
            float a = HoyoMedio, b = HoyoMedio + MarcoAncho, m = (a + b) / 2, alto = 0.04f;
            void Chapa(string n, Vector3 centro, Vector3 medida)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube); c.name = n; c.transform.SetParent(marco, false);
                c.transform.localPosition = centro; c.transform.localScale = medida;
                var r = c.GetComponent<MeshRenderer>(); r.sharedMaterial = metal; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            }
            Chapa("MarcoA", new Vector3(m, 0, 0), new Vector3(MarcoAncho, alto, 2 * b));
            Chapa("MarcoB", new Vector3(-m, 0, 0), new Vector3(MarcoAncho, alto, 2 * b));
            Chapa("MarcoC", new Vector3(0, 0, m), new Vector3(2 * a, alto, MarcoAncho));
            Chapa("MarcoD", new Vector3(0, 0, -m), new Vector3(2 * a, alto, MarcoAncho));

            // --- la reja: dos hojas que cuelgan hacia el pozo cuando pasa la jaula (giran como las tapas de arriba, al revés)
            var choques = new List<Collider>();
            float Signo(Transform t)
            {
                var mf = t ? t.GetComponent<MeshFilter>() : null;
                if (!mf || !mf.sharedMesh) return 1;
                var bd = mf.sharedMesh.bounds;
                var bc = t.gameObject.AddComponent<BoxCollider>(); bc.center = bd.center; bc.size = bd.size;
                choques.Add(bc);
                return Mathf.Sign(bd.center.x);
            }
            vista.rejaIzq = reja[0]; vista.rejaDer = reja[1];
            vista.signoIzq = Signo(reja[0]); vista.signoDer = Signo(reja[1]);
            vista.rejaChoque = choques.ToArray();

            // --- la roca y el piso, en trozos con choque
            int trozos = 0;
            foreach (var n in new[] { "HongosRoca", "HongosPiso" }) { var t = F(n); if (t) trozos += Trocear(t, 8f, 12f); }
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                var mf = t.GetComponent<MeshFilter>();
                if (!mf || !mf.sharedMesh || t.GetComponent<Collider>()) continue;
                bool pie = t.name.StartsWith("HongoGigantes_") && t.name.Contains("Pie");
                if (pie || t.name.StartsWith("Estalagmitas_") || t.name == "TableroHongos") t.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }

            // --- lo que brilla: los sombreros de los gigantes y el agua de los charcos
            void Emite(string n, Color c, float rim)
            {
                var mat = MaterialLibrary.Get(n);
                if (!mat) { Debug.LogWarning("[Cosecha] Hongos: falta el material " + n); return; }
                mat.SetColor("_EmissionColor", c); mat.SetFloat("_RimStrength", rim); EditorUtility.SetDirty(mat);
            }
            Emite("M_HongosSombreroA", new Color(0.13f, 0.56f, 0.5f), 0.7f);
            Emite("M_HongosSombreroB", new Color(0.16f, 0.36f, 0.74f), 0.7f);
            Emite("M_HongosSombreroC", new Color(0.4f, 0.26f, 0.7f), 0.7f);
            Emite("M_HongosCharco", new Color(0.1f, 0.5f, 0.45f), 0.2f);

            // --- las luces: una por empty (arrancan apagadas; HongosVista las prende al bajar)
            var luces = new List<Light>();
            void Luz(Transform e, Color c, float range, float intensity)
            {
                var l = new GameObject(e.name).AddComponent<Light>(); l.transform.SetParent(go.transform, false); l.transform.position = e.position;
                l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None; l.enabled = false;
                luces.Add(l);
            }
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (t.GetComponent<MeshFilter>() || t.GetComponent<Light>()) continue;
                if (n.StartsWith("LuzGaleria"))
                    Luz(t, n.EndsWith("_B") ? new Color(0.3f, 0.55f, 1f) : n.EndsWith("_C") ? new Color(0.62f, 0.42f, 1f) : new Color(0.25f, 0.92f, 0.8f), 13f, 2.6f);
                else if (n.StartsWith("LuzCharco")) Luz(t, new Color(0.25f, 1f, 0.85f), 5.5f, 1.6f);
                else if (n.StartsWith("LuzPozoHongos")) Luz(t, new Color(0.35f, 0.82f, 0.95f), 7.5f, 1.5f);
            }
            vista.luces = luces.ToArray();
            vista.lucesBase = new float[luces.Count];
            for (int i = 0; i < luces.Count; i++) vista.lucesBase[i] = luces[i].intensity;
            vista.tableroSpot = F("TableroHongosSpot");

            Debug.Log($"[Cosecha] Hongos: {trozos} trozos de roca y piso, {quitados} triángulos menos en el piso de las macetas, {luces.Count} luces, reja {vista.signoIzq}/{vista.signoDer}, tablero {(vista.tableroSpot ? "sí" : "no")}");
            return vista;
        }

        // Saca del piso de las macetas los triángulos que tocan la boca del pozo (los que están planos a esa altura y
        // tienen algún vértice adentro del cuadrado de la reja). No mira nombres: lo que la cueva ponga ahí, se abre.
        static int AgujeroDelPozo(Transform raiz, Transform mio)
        {
            int total = 0;
            foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh || mf.transform.IsChildOf(mio)) continue;
                var col = mf.GetComponent<MeshCollider>();
                if (!col) continue;                       // solo lo que se pisa
                var malla = mf.sharedMesh; var v = malla.vertices; var tri = malla.triangles;
                var loc = new Vector3[v.Length];
                bool cerca = false;
                for (int i = 0; i < v.Length; i++)
                {
                    loc[i] = raiz.InverseTransformPoint(mf.transform.TransformPoint(v[i]));
                    if (Mathf.Abs(loc[i].y + Cueva.Hondo) < 0.2f && Mathf.Abs(loc[i].x) < HoyoMedio && Mathf.Abs(loc[i].z) < HoyoMedio) cerca = true;
                }
                if (!cerca) continue;
                var queda = new List<int>(tri.Length);
                int fuera = 0;
                for (int i = 0; i < tri.Length; i += 3)
                {
                    bool plano = true, toca = false;
                    for (int j = 0; j < 3; j++)
                    {
                        var p = loc[tri[i + j]];
                        if (Mathf.Abs(p.y + Cueva.Hondo) >= 0.2f) plano = false;
                        if (Mathf.Abs(p.x) < HoyoMedio && Mathf.Abs(p.z) < HoyoMedio) toca = true;
                    }
                    if (plano && toca) { fuera++; continue; }
                    queda.Add(tri[i]); queda.Add(tri[i + 1]); queda.Add(tri[i + 2]);
                }
                if (fuera == 0) continue;
                var nueva = Object.Instantiate(malla); nueva.name = malla.name + "_Pozo";
                nueva.SetTriangles(queda, 0); nueva.RecalculateBounds();
                SaveAsset(nueva, $"{Gen}/Hongos_Pozo_{mf.name}.asset");
                mf.sharedMesh = nueva; col.sharedMesh = nueva;
                total += fuera;
            }
            if (total == 0) Debug.LogWarning("[Cosecha] Hongos: no encontré piso que abrir en la boca del pozo de las macetas");
            return total;
        }
    }
}
