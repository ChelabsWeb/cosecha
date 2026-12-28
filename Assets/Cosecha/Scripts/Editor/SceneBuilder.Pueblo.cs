// El pueblo en la escena (Pueblo.cs, ROADMAP §9): los cuatro locales de la plaza, cada uno con su modelo. Todavía no hay
// quién atienda. El club lo arma BuildClub.
// Cada local se arma con el frente hacia +z, como el club, y se gira entero.
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cosecha.EditorTools
{
    public static partial class SceneBuilder
    {
        static PuebloVista BuildPueblo(Game game)
        {
            var raiz = new GameObject("Pueblo").transform;
            var vista = raiz.gameObject.AddComponent<PuebloVista>(); vista.game = game;
            vista.renglones = new TextMesh[Pueblo.Nuevos.Length];
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Cosecha/UI/Crema/DynaPuff-700.ttf");
            if (!font) Debug.LogWarning("[Cosecha] Pueblo: falta la fuente de los carteles");
            else vista.textoMat = TextoMaterial(font, "M_TextoPueblo");
            for (int i = 0; i < Pueblo.Nuevos.Length; i++)
            {
                var l = Pueblo.Nuevos[i]; var o = Pueblo.OrigenDe(l); var f = Pueblo.Frente(l); var lugar = Pueblo.Mostrador(l);
                var t = new GameObject(l.ToString()).transform; t.SetParent(raiz, false);
                // el piso del local es el de donde te parás: así el mostrador queda a la altura justa
                t.SetPositionAndRotation(new Vector3(o.x, GroundShape.Height(lugar.x, lugar.y), o.y), Quaternion.LookRotation(new Vector3(f.x, 0, f.y)));
                ArmarLocal(t, l, vista, i, font);
                if (l == Local.Ferreteria) vista.ferreteria = t;
            }
            Debug.Log($"[Cosecha] Pueblo: {Pueblo.Nuevos.Length} locales · ferretería en {vista.ferreteria.position:F1}");
            return vista;
        }

        // Un modelo de locales.py en su lugar, con el frente hacia +z local (lado 1) o hacia -z (lado -1).
        static GameObject ModeloPueblo(Transform padre, string nombre, int lado)
        {
            var pf = Prefab(Models + nombre + ".fbx", "M_Local");
            if (!pf) { Debug.LogWarning($"[Cosecha] Pueblo: falta {nombre}.fbx"); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, padre);
            go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity;
            var frente = PlantField.FindDeep(go.transform, "Frente");
            if (frente && padre.InverseTransformPoint(frente.position).z * lado < 0) go.transform.localRotation = Quaternion.Euler(0, 180, 0);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.On; r.lightProbeUsage = LightProbeUsage.Off; }
            return go;
        }

        // El modelo del local (cosecha-assets/blender/locales.py): una sola malla con el color en los vértices, el nombre ya en
        // relieve. Acá van el renglón de abajo, que cambia en juego, y por dónde no se pasa.
        static void ArmarLocal(Transform t, Local l, PuebloVista vista, int i, Font font)
        {
            const float mh = Pueblo.MostradorAlto;
            ModeloPueblo(t, "Local" + l, 1);
            if (font)
            {
                var go = new GameObject("Renglon"); go.transform.SetParent(t, false);
                go.transform.localPosition = new Vector3(0, 3.2f, 0.415f); go.transform.localRotation = Quaternion.Euler(0, 180, 0);   // el TextMesh se lee desde -z
                var tm = go.AddComponent<TextMesh>();
                tm.font = font; tm.fontSize = 96; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = PuebloVista.Crema;
                var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = vista.textoMat; mr.shadowCastingMode = ShadowCastingMode.Off;
                PuebloVista.Escribir(tm, Pueblo.Rubro(l), PuebloVista.LetraRenglon);
                vista.renglones[i] = tm;
            }
            Box(t, "ColEdificio", new Vector3(0, Pueblo.Alto / 2, -Pueblo.Fondo / 2), new Vector3(Pueblo.Ancho, Pueblo.Alto + 0.5f, Pueblo.Fondo));
            // el mostrador y lo que hay a los costados (barril, latas, bolsas): todo el frente
            Box(t, "ColMostrador", new Vector3(0, mh / 2, (Pueblo.MostradorDesde + Pueblo.MostradorHasta) / 2), new Vector3(Pueblo.Ancho, mh, Pueblo.MostradorHasta - Pueblo.MostradorDesde));
        }
    }
}
