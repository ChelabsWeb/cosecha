// El cartel de las metas en el cantero de la plaza (Metas.cs, MetasVista.cs, ROADMAP §9 tanda G3): un zócalo con un poste, la
// tabla en alto con dos caras (se pasa caminando por abajo) y el cogollo de oro arriba. En cajas, como el pueblo.
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cosecha.EditorTools
{
    public static partial class SceneBuilder
    {
        static MetasVista BuildMetas(Game game, Material textoMat)
        {
            const float A = 3.5f, H = Pueblo.MetasAlto, Y = Pueblo.MetasTabla, Largo = Y - H / 2 - 0.12f, Z = 0.1f, Riel = 2.9f;   // la tabla: ancho, alto, altura del centro, media profundidad; y la barra
            var isla = Pueblo.Isla; var f = Pueblo.MetasFrente;
            var t = new GameObject("Metas").transform;
            t.SetPositionAndRotation(new Vector3(isla.x, GroundShape.Height(isla.x, isla.y), isla.y), Quaternion.LookRotation(new Vector3(f.x, 0, f.y)));
            var vista = t.gameObject.AddComponent<MetasVista>(); vista.game = game;
            vista.numeros = new TextMesh[2]; vista.renglones = new TextMesh[2]; vista.barras = new Transform[2];

            float base_ = Pueblo.MetasBase;
            CajaPueblo(t, "Zocalo", new Vector3(0, 0.1f, 0), new Vector3(base_, 0.2f, base_), "M_Pueblo_Zocalo", PrimitiveType.Cylinder);
            CajaPueblo(t, "Cantero", new Vector3(0, 0.36f, 0), new Vector3(base_ * 0.74f, 0.1f, base_ * 0.74f), "M_Pueblo_Maceta", PrimitiveType.Cylinder);
            CajaPueblo(t, "Poste", new Vector3(0, (Largo + 0.2f) / 2, 0), new Vector3(0.26f, Largo - 0.2f, 0.26f), "M_Pueblo_Madera");   // termina abajo de la tabla: si sube, tapa el renglón
            CajaPueblo(t, "Marco", new Vector3(0, Y, 0), new Vector3(A + 0.24f, H + 0.24f, 2 * Z - 0.06f), "M_Pueblo_Madera");
            CajaPueblo(t, "Tabla", new Vector3(0, Y, 0), new Vector3(A, H, 2 * Z), "M_Metas_Tabla");
            CajaPueblo(t, "Pie", new Vector3(0, Y + H / 2 + 0.2f, 0), new Vector3(0.7f, 0.09f, 0.7f), "M_Pueblo_Madera", PrimitiveType.Cylinder);

            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Cosecha/UI/Crema/DynaPuff-700.ttf");
            for (int i = 0; i < 2; i++)
            {
                var cara = new GameObject(i == 0 ? "Frente" : "Atras").transform; cara.SetParent(t, false);
                cara.localRotation = Quaternion.Euler(0, i * 180f, 0);
                // vista de frente, la izquierda es +x: la barra arranca ahí y crece hacia -x
                SinSombra(CajaPueblo(cara, "Riel", new Vector3(0, Y - 0.36f, Z), new Vector3(Riel + 0.1f, 0.26f, 0.05f), "M_Pueblo_Hueco"));
                var barra = new GameObject("Barra").transform; barra.SetParent(cara, false); barra.localPosition = new Vector3(Riel / 2, Y - 0.36f, Z + 0.02f);
                SinSombra(CajaPueblo(barra, "Lleno", new Vector3(-Riel / 2, 0, 0), new Vector3(Riel, 0.17f, 0.05f), "M_Metas_Barra"));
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
