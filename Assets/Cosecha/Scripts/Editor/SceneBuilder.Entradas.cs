// La entrada de cada corral, una por raza (cosecha-assets/blender/entradas.py → Entrada_<raza>.fbx y Pizarra.fbx):
// el pórtico con el nombre en relieve, el portón de dos hojas con su candado, la bandera redonda que asoma sobre el camino
// y el pizarrón. En los FBX el frente es +Z y lo que en Blender va hacia +X acá queda hacia -X.
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cosecha.EditorTools
{
    public static partial class SceneBuilder
    {
        // Una pieza suelta del FBX: el objeto queda como pivote y la malla, adentro, con el giro y la escala del archivo.
        static Transform PiezaEntrada(string fbx, string pieza, Transform padre, Vector3 pos, Quaternion giro, System.Func<Material, Material> cambia = null)
        {
            var pf = Prefab(Models + fbx, "Placeholder");
            // se busca entre las mallas: en Pizarra.fbx la raíz se llama igual que la pieza
            var src = pf ? System.Array.Find(pf.GetComponentsInChildren<MeshFilter>(true), f => f.name == pieza)?.transform : null;
            var mf = src ? src.GetComponent<MeshFilter>() : null;
            if (!mf) { Debug.LogWarning($"[Cosecha] Entradas: falta {pieza} en {fbx}"); return null; }
            var piv = new GameObject(pieza).transform; piv.SetParent(padre, false); piv.SetPositionAndRotation(pos, giro);
            var go = new GameObject("Malla"); go.transform.SetParent(piv, false);
            go.transform.localRotation = src.rotation; go.transform.localScale = src.lossyScale;
            go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
            var mats = src.GetComponent<MeshRenderer>().sharedMaterials;
            if (cambia != null) for (int i = 0; i < mats.Length; i++) mats[i] = cambia(mats[i]);
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = mats; mr.lightProbeUsage = LightProbeUsage.Off;
            mr.shadowCastingMode = ShadowCastingMode.On;
            return piv;
        }

        // Lo chico no se dibuja de lejos: por debajo de esta parte del alto de la pantalla, afuera.
        static void SoloDeCerca(Transform t, float parte)
        {
            var lod = t.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(parte, t.GetComponentsInChildren<Renderer>(true)) }); lod.RecalculateBounds();
        }

        static void ArmarEntrada(CorralesVista vista, Transform cg, int c)
        {
            string key = Razas.Keys[c], fbx = "Entrada_" + key + ".fbx";
            var t = Corrales.Tranquera(c); float d = Corrales.HaciaCamino(c);
            Vector3 G(Vector2 q) => new Vector3(q.x, GroundShape.Height(q.x, q.y), q.y);
            var alCamino = Quaternion.LookRotation(new Vector3(d, 0, 0));
            // el pórtico es una sola pieza: apoya en el pilar más bajo, para que ninguno quede en el aire
            var pc = G(t + new Vector2(0, -Corrales.Pilar)); var pf = G(t + new Vector2(0, Corrales.Pilar));
            float piso = Mathf.Min(pc.y, pf.y);
            var raiz = new GameObject("Entrada").transform; raiz.SetParent(cg, false);
            PiezaEntrada(fbx, key + "_Portico", raiz, new Vector3(t.x, piso, t.y), alCamino);
            PiezaEntrada(fbx, key + "_Bandera", raiz, new Vector3(t.x, piso, pc.z), alCamino);
            foreach (var p in new[] { pc, pf })
            {
                var col = new GameObject("Pilar").AddComponent<BoxCollider>(); col.transform.SetParent(raiz, false);
                col.transform.position = new Vector3(p.x, piso + 1.4f, p.z); col.size = new Vector3(0.5f, 2.8f, 0.5f);
            }

            // el portón: cada hoja cuelga de su pivote; la malla sale del pivote hacia el medio de la entrada
            for (int h = 0; h < Entradas.Hojas; h++)
            {
                var q = Entradas.Bisagra(c, h);
                var piv = new GameObject("Hoja_" + h).transform; piv.SetParent(raiz, false); piv.position = new Vector3(q.x, G(t).y, q.y);
                var m = PiezaEntrada(fbx, key + "_Hoja", piv, piv.position, Quaternion.Euler(0, -90f * Entradas.Lado(h), 0));
                if (m) SoloDeCerca(m, 0.012f);
                var hc = piv.gameObject.AddComponent<BoxCollider>();
                hc.center = new Vector3(0, 0.7f, -Entradas.Lado(h) * Entradas.LargoHoja / 2); hc.size = new Vector3(0.15f, 1.4f, Entradas.LargoHoja);
                vista.hojas[c * Entradas.Hojas + h] = piv;
            }
            var cierre = new GameObject("Candado").transform; cierre.SetParent(raiz, false);
            cierre.position = G(t) + new Vector3(-d * (Entradas.Metida - 0.1f), 0, 0);
            PiezaEntrada("Pizarra.fbx", "Cadena", cierre, cierre.position + Vector3.up * 0.72f, alCamino);
            PiezaEntrada("Pizarra.fbx", "Candado", cierre, cierre.position + Vector3.up * 0.5f + new Vector3(d * 0.04f, 0, 0), alCamino);
            SoloDeCerca(cierre, 0.015f);
            vista.candados[c] = cierre.gameObject;

            // el pizarrón, mirando al camino, con la franja del color de la raza
            var fr = Corrales.CartelFrente(c); var mira = Quaternion.LookRotation(new Vector3(fr.x, 0, fr.y));
            var franja = MaterialLibrary.Get("M_Cartel_" + key);
            var piz = PiezaEntrada("Pizarra.fbx", "Pizarra", raiz, G(Corrales.Cartel(c)), mira, m => m && m.name == "M_Ent_Franja" ? franja : m);
            if (!piz) return;
            var pcol = piz.gameObject.AddComponent<BoxCollider>(); pcol.center = new Vector3(0, 0.85f, 0); pcol.size = new Vector3(1.5f, 1.7f, 0.2f);
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Cosecha/UI/Baloo2-800.ttf");
            if (font)
            {
                vista.textoMat = TextoMaterial(font);
                vista.arriba[c] = Renglon("Arriba", 1.35f, CorralesVista.LetraArriba, new Color(0.62f, 0.72f, 0.62f));
                vista.datos[c] = Renglon("Dato", 1.09f, CorralesVista.LetraDato, new Color(0.96f, 0.9f, 0.76f));
                var (a, dato) = Entradas.Pizarra(new GameState(), c);
                CorralesVista.Escribir(vista.arriba[c], a, CorralesVista.LetraArriba);
                CorralesVista.Escribir(vista.datos[c], dato, CorralesVista.LetraDato);
            }
            SoloDeCerca(piz, 0.012f);

            TextMesh Renglon(string nombre, float y, float letra, Color color)
            {
                var tx = new GameObject(nombre); tx.transform.SetParent(piz, false);
                tx.transform.localPosition = new Vector3(0, y, 0.034f); tx.transform.localRotation = Quaternion.Euler(0, 180, 0);   // el TextMesh se lee desde -z
                var tm = tx.AddComponent<TextMesh>();
                tm.font = font; tm.fontSize = 64; tm.characterSize = letra; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
                tm.color = color;   // los colores de vértice no pasan a lineal: se ven un poco más claros que acá
                var mr = tx.GetComponent<MeshRenderer>(); mr.sharedMaterial = vista.textoMat; mr.shadowCastingMode = ShadowCastingMode.Off;
                return tm;
            }
        }
    }
}
