// El cartel de las metas en el cantero de la plaza (Metas.cs, MetasVista.cs, ROADMAP §9 tanda G3): un cantero con un poste,
// la tabla en alto con dos caras y bombitas en el marco (se pasa caminando por abajo) y el cogollo de oro arriba. El modelo es
// CartelMetas.fbx (cosecha-assets/blender/_local_carteles.py); la barra y los textos se arman acá porque cambian en juego.
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cosecha.EditorTools
{
    public static partial class SceneBuilder
    {
        static MetasVista BuildMetas(Game game, Material textoMat)
        {
            const float H = Pueblo.MetasAlto, Y = Pueblo.MetasTabla, Largo = Y - H / 2 - 0.12f, Z = 0.1f, Riel = 2.9f;   // la tabla: alto, altura del centro, dónde termina el poste, media profundidad; y la barra
            var isla = Pueblo.Isla; var f = Pueblo.MetasFrente;
            var t = new GameObject("Metas").transform;
            t.SetPositionAndRotation(new Vector3(isla.x, GroundShape.Height(isla.x, isla.y), isla.y), Quaternion.LookRotation(new Vector3(f.x, 0, f.y)));
            var vista = t.gameObject.AddComponent<MetasVista>(); vista.game = game;
            vista.numeros = new TextMesh[2]; vista.renglones = new TextMesh[2]; vista.barras = new Transform[2];

            float base_ = Pueblo.MetasBase;
            ModeloPueblo(t, "CartelMetas", 1);

            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Cosecha/UI/Crema/DynaPuff-700.ttf");
            for (int i = 0; i < 2; i++)
            {
                var cara = new GameObject(i == 0 ? "Frente" : "Atras").transform; cara.SetParent(t, false);
                cara.localRotation = Quaternion.Euler(0, i * 180f, 0);
                // vista de frente, la izquierda es +x: la barra arranca ahí y crece hacia -x
                var barra = new GameObject("Barra").transform; barra.SetParent(cara, false); barra.localPosition = new Vector3(Riel / 2, Y - 0.36f, Z + 0.02f);
                var lleno = GameObject.CreatePrimitive(PrimitiveType.Cube); lleno.name = "Lleno"; lleno.transform.SetParent(barra, false);
                Object.DestroyImmediate(lleno.GetComponent<Collider>());
                lleno.transform.localPosition = new Vector3(-Riel / 2, 0, 0); lleno.transform.localScale = new Vector3(Riel, 0.17f, 0.05f);
                lleno.GetComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Get("M_Metas_Barra"); SinSombra(lleno);
                barra.localScale = new Vector3(0.001f, 1, 1); vista.barras[i] = barra;
                if (!font) continue;
                Letra(cara, "Titulo", Y + 0.72f, 96, MetasVista.LetraTitulo, "Cogollos vendidos", PuebloVista.Crema);
                vista.numeros[i] = Letra(cara, "Numero", Y + 0.22f, 128, MetasVista.LetraNumero, "0", PuebloVista.Dorado);
                vista.renglones[i] = Letra(cara, "Renglon", Y - 0.74f, 96, MetasVista.LetraRenglon, Metas.Cartel(new GameState()), PuebloVista.Crema);
            }

            // el cogollo de oro: el pie arriba de la tabla; con escala 1 mide un metro
            var pie = new GameObject("Cogollo").transform; pie.SetParent(t, false); pie.localPosition = new Vector3(0, Y + H / 2 + 0.24f, 0);
            var pf = Prefab(Models + "Cogollo_Cola.fbx", "M_Bud");
            if (!pf) Debug.LogWarning("[Cosecha] Metas: falta el modelo del cogollo");
            else
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, pie);
                var oro = MaterialLibrary.Get("M_BudGold"); var b = new Bounds(); bool hay = false;
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                {
                    var ms = r.sharedMaterials; for (int k = 0; k < ms.Length; k++) ms[k] = oro; r.sharedMaterials = ms;
                    r.shadowCastingMode = ShadowCastingMode.On;
                    if (hay) b.Encapsulate(r.bounds); else { b = r.bounds; hay = true; }
                }
                float k1 = 1f / Mathf.Max(0.001f, b.size.y); Vector3 centro = pie.InverseTransformPoint(new Vector3(b.center.x, b.min.y, b.center.z));
                go.transform.localScale *= k1; go.transform.localPosition = (go.transform.localPosition - centro) * k1;
                pie.localScale = Vector3.one * Metas.Alto(0);
            }
            vista.cogollo = pie;
            Box(t, "ColZocalo", new Vector3(0, 0.2f, 0), new Vector3(base_ * 0.8f, 0.5f, base_ * 0.8f));
            Box(t, "ColPoste", new Vector3(0, Largo / 2, 0), new Vector3(0.26f, Largo, 0.26f));
            Debug.Log($"[Cosecha] Metas: cartel en {t.position:F1}, {Metas.Cuantas} metas");
            return vista;

            TextMesh Letra(Transform cara, string nombre, float y, int cuerpo, float letra, string texto, Color color)
            {
                var go = new GameObject(nombre); go.transform.SetParent(cara, false);
                go.transform.localPosition = new Vector3(0, y, Z + 0.02f); go.transform.localRotation = Quaternion.Euler(0, 180, 0);   // el TextMesh se lee desde -z
                var tm = go.AddComponent<TextMesh>();
                tm.font = font; tm.fontSize = cuerpo; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = color;
                var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = textoMat; mr.shadowCastingMode = ShadowCastingMode.Off;
                PuebloVista.Escribir(tm, texto, letra, MetasVista.AnchoTexto);
                return tm;
            }
        }
    }
}
