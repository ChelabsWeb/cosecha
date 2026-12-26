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
            BuildVagoneta(game, vista);
            BuildGeodas(game, vista);
        }

        // --- la vagoneta: la vía se arma acá, siguiendo las marcas Via<i> (el kit trae tramos rectos y curvas de radio
        //     fijo, que no dan la vuelta al salón); el carro es el del kit (cueva_kit.py), copiado como Galeria_Vagoneta.
        static void BuildVagoneta(Game game, CuevaVista vista)
        {
            var marcas = Marcas(vista.transform, "Via");
            if (marcas.Count < 3) { Debug.LogWarning("[Cosecha] Galería: Cueva.fbx no trae la vía (Via<i>): no hay vagoneta"); return; }
            var pts = new Vector3[marcas.Count];
            for (int i = 0; i < pts.Length; i++) pts[i] = marcas[i].position;
            var via = new Via(pts);

            var raizVia = new GameObject("Via").transform; raizVia.SetParent(vista.transform, false);
            raizVia.position = Vector3.zero; raizVia.rotation = Quaternion.identity;
            var mats = new[] { MaterialLibrary.Get("M_CuevaMetal"), MaterialLibrary.Get("M_CuevaMadera") };
            // en trozos de unos seis metros: con forward cada objeto recibe pocas luces
            int trozos = Mathf.Max(1, Mathf.RoundToInt(via.Largo / 6f));
            var rng = new System.Random(61);
            for (int k = 0; k < trozos; k++)
            {
                var mesh = MallaVia(via, via.Largo * k / trozos, via.Largo * (k + 1) / trozos, rng);
                mesh.name = "Galeria_Via_" + k;
                SaveAsset(mesh, $"{Gen}/{mesh.name}.asset");
                var go = new GameObject(mesh.name); go.transform.SetParent(raizVia, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = mats;
                mr.shadowCastingMode = ShadowCastingMode.Off; mr.lightProbeUsage = LightProbeUsage.Off;
            }

            var carro = new GameObject("Vagoneta"); carro.transform.SetParent(vista.transform, false);
            carro.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var modelo = Place(Models + "Galeria_Vagoneta.fbx", Vector3.zero, 0, 1, carro.transform);
            var vv = carro.AddComponent<VagonetaVista>();
            vv.marcas = pts;
            var ruedas = new List<Transform>();
            if (!modelo) Debug.LogWarning("[Cosecha] Galería: falta Galeria_Vagoneta.fbx");
            else foreach (var t in modelo.GetComponentsInChildren<Transform>()) { if (t.name.StartsWith("Rueda")) ruedas.Add(t); }
            vv.ruedas = ruedas.ToArray();
            var caja = carro.AddComponent<BoxCollider>();
            caja.center = new Vector3(0, 0.12f + (Vagoneta.Piso - 0.12f) / 2, 0); caja.size = new Vector3(0.95f, Vagoneta.Piso - 0.12f, 1.6f);
            vv.cuerpo = caja;
            carro.transform.SetPositionAndRotation(via.Pos(vv.inicio), Quaternion.LookRotation(via.Dir(vv.inicio), Vector3.up));
            game.vagoneta = vv;
            Debug.Log($"[Cosecha] Galería: vía de {via.Largo:0.0} m en {trozos} trozos, vagoneta {(modelo ? "sí" : "no")} con {ruedas.Count} ruedas");
        }

        // Un tramo de vía entre dos metros: los dos rieles y los durmientes que caen adentro.
        static Mesh MallaVia(Via via, float s0, float s1, System.Random rng)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var metal = new List<int>(); var madera = new List<int>();
            void Cara(List<int> tri, Vector3 a, Vector3 b, Vector3 d, Vector3 e, Vector3 afuera, Color col)
            {
                int i = v.Count; v.Add(a); v.Add(b); v.Add(d); v.Add(e);
                for (int k = 0; k < 4; k++) c.Add(col);
                bool bien = Vector3.Dot(Vector3.Cross(b - a, d - a), afuera) >= 0;
                if (bien) { tri.Add(i); tri.Add(i + 1); tri.Add(i + 2); tri.Add(i); tri.Add(i + 2); tri.Add(i + 3); }
                else { tri.Add(i); tri.Add(i + 2); tri.Add(i + 1); tri.Add(i); tri.Add(i + 3); tri.Add(i + 2); }
            }
            Color hierro = new Color(0.36f, 0.38f, 0.40f), lustre = new Color(0.62f, 0.64f, 0.66f), oxido = new Color(0.50f, 0.32f, 0.20f);
            const float paso = 0.4f, medio = 0.03f, yAbajo = 0.045f, yArriba = 0.14f;
            int n = Mathf.Max(1, Mathf.CeilToInt((s1 - s0) / paso));
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(s0, s1, i / (float)n), b = Mathf.Lerp(s0, s1, (i + 1) / (float)n);
                Vector3 pa = via.Pos(a), pb = via.Pos(b), la = Vector3.Cross(Vector3.up, via.Dir(a)).normalized, lb = Vector3.Cross(Vector3.up, via.Dir(b)).normalized;
                foreach (int sg in new[] { -1, 1 })
                {
                    Vector3 ca = pa + la * (sg * Vagoneta.Trocha / 2), cb = pb + lb * (sg * Vagoneta.Trocha / 2);
                    Vector3 a0 = ca - la * medio, a1 = ca + la * medio, b0 = cb - lb * medio, b1 = cb + lb * medio;
                    Vector3 up0 = Vector3.up * yAbajo, up1 = Vector3.up * yArriba;
                    Cara(metal, a0 + up1, a1 + up1, b1 + up1, b0 + up1, Vector3.up, lustre);
                    Cara(metal, a0 + up0, a0 + up1, b0 + up1, b0 + up0, -la, sg < 0 ? oxido : hierro);
                    Cara(metal, a1 + up0, a1 + up1, b1 + up1, b1 + up0, la, sg > 0 ? oxido : hierro);
                }
            }
            // durmientes: uno cada 62 cm, un poco torcidos y de largo desparejo, como en el kit
            const float cada = 0.62f;
            for (float s = Mathf.Ceil(s0 / cada) * cada; s < s1 - 1e-3f; s += cada)
            {
                Vector3 p = via.Pos(s), d = Quaternion.Euler(0, (float)(rng.NextDouble() * 7 - 3.5), 0) * via.Dir(s), l = Vector3.Cross(Vector3.up, d).normalized;
                float largo = 0.98f + (float)(rng.NextDouble() * 0.12 - 0.05), ancho = 0.17f + (float)(rng.NextDouble() * 0.035 - 0.015), tono = 0.82f + (float)rng.NextDouble() * 0.2f;
                var col = new Color(0.50f * tono, 0.35f * tono, 0.23f * tono);
                Vector3 x = l * (largo / 2), z = d * (ancho / 2), y0 = Vector3.up * -0.045f, y1 = Vector3.up * 0.055f;
                Cara(madera, p - x - z + y1, p + x - z + y1, p + x + z + y1, p - x + z + y1, Vector3.up, col);
                Cara(madera, p - x - z + y0, p + x - z + y0, p + x - z + y1, p - x - z + y1, -d, col * 0.85f);
                Cara(madera, p - x + z + y0, p + x + z + y0, p + x + z + y1, p - x + z + y1, d, col * 0.85f);
                Cara(madera, p - x - z + y0, p - x + z + y0, p - x + z + y1, p - x - z + y1, -l, col * 0.75f);
                Cara(madera, p + x - z + y0, p + x + z + y0, p + x + z + y1, p + x - z + y1, l, col * 0.75f);
            }
            var mesh = new Mesh();
            mesh.SetVertices(v); mesh.SetColors(c); mesh.subMeshCount = 2;
            mesh.SetTriangles(metal, 0); mesh.SetTriangles(madera, 1);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        // --- las geodas: en cada hueco de la pared (Geoda<i>, con GeodaVer<i> enfrente) la piedra entera del kit, metida
        //     a medias en la roca, y en el piso de abajo sus dos mitades, apagadas hasta que la partan.
        static void BuildGeodas(Game game, CuevaVista vista)
        {
            var huecos = Marcas(vista.transform, "Geoda"); var frentes = Marcas(vista.transform, "GeodaVer");
            int n = Mathf.Min(Mathf.Min(huecos.Count, frentes.Count), Geodas.Max);
            if (n == 0) { Debug.LogWarning("[Cosecha] Galería: Cueva.fbx no trae huecos de geodas (Geoda<i>)"); return; }
            var raiz = new GameObject("Geodas"); raiz.transform.SetParent(vista.transform, false);
            raiz.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var gv = raiz.AddComponent<GeodasVista>();
            gv.enteras = new Transform[n]; gv.abiertas = new Transform[n];
            var rng = new System.Random(77);
            const float grande = 1.7f, centro = 0.215f;   // el centro de la piedra del kit está a 21,5 cm de su apoyo
            int puestas = 0;
            for (int i = 0; i < n; i++)
            {
                Vector3 w = huecos[i].position, f = frentes[i].position;
                var sale = new Vector3(f.x - w.x, 0, f.z - w.z); sale = sale.sqrMagnitude > 1e-4f ? sale.normalized : Vector3.forward;
                var entera = new GameObject("Geoda_" + i).transform; entera.SetParent(raiz.transform, false);
                entera.position = w + sale * 0.12f;
                var m = Place(Models + "Galeria_Geoda.fbx", entera.position - Vector3.up * (centro * grande), (float)rng.NextDouble() * 360f, grande, entera);
                if (m) puestas++;
                var rota = new GameObject("GeodaRota_" + i).transform; rota.SetParent(raiz.transform, false);
                rota.position = new Vector3(w.x, f.y, w.z) + sale * 0.8f;
                Place(Models + "Galeria_Geoda_Abierta.fbx", rota.position, (float)rng.NextDouble() * 360f, 1.5f, rota);
                rota.gameObject.SetActive(false);
                gv.enteras[i] = entera; gv.abiertas[i] = rota;
            }
            game.geodas = gv;
            Debug.Log($"[Cosecha] Galería: {n} geodas en la pared ({puestas} con modelo)");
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
