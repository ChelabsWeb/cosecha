// El pueblo en la escena (Pueblo.cs, ROADMAP §9 tanda G2): los cuatro locales de la plaza, en cajas con cartel. Todavía no
// hay modelos ni quién atienda: es para probar tamaños y distancias. El club lo arma BuildClub.
// Cada local se arma con el frente hacia +z, como el club, y se gira entero.
using System.Collections.Generic;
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
            vista.nombres = new TextMesh[Pueblo.Nuevos.Length]; vista.renglones = new TextMesh[Pueblo.Nuevos.Length];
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

        static GameObject CajaPueblo(Transform padre, string nombre, Vector3 centro, Vector3 medida, string material, PrimitiveType forma = PrimitiveType.Cube)
        {
            var go = GameObject.CreatePrimitive(forma); go.name = nombre; go.transform.SetParent(padre, false);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.localPosition = centro; go.transform.localScale = medida;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = MaterialLibrary.Get(material); r.shadowCastingMode = ShadowCastingMode.On; r.lightProbeUsage = LightProbeUsage.Off;
            return go;
        }

        static void ArmarLocal(Transform t, Local l, PuebloVista vista, int i, Font font)
        {
            const float A = Pueblo.Ancho, F = Pueblo.Fondo, H = Pueblo.Alto;
            const float mz = (Pueblo.MostradorDesde + Pueblo.MostradorHasta) / 2, mf = Pueblo.MostradorHasta - Pueblo.MostradorDesde, mh = Pueblo.MostradorAlto;
            string color = "M_Pueblo_" + l;
            // el edificio: piso de material, paredes, el hueco por donde se atiende y el techo
            CajaPueblo(t, "Zocalo", new Vector3(0, -0.1f, -F / 2), new Vector3(A + 0.3f, 0.5f, F + 0.3f), "M_Pueblo_Zocalo");
            CajaPueblo(t, "Paredes", new Vector3(0, H / 2, -F / 2), new Vector3(A, H, F), "M_Pueblo_Pared");
            CajaPueblo(t, "Hueco", new Vector3(0, 1.72f, 0.005f), new Vector3(3.8f, 1.2f, 0.05f), "M_Pueblo_Hueco");
            CajaPueblo(t, "Techo", new Vector3(0, H + 0.11f, -F / 2 + 0.05f), new Vector3(A + 0.6f, 0.22f, F + 0.7f), color);
            // el mostrador con su tabla y el toldo sobre dos postes
            CajaPueblo(t, "Mostrador", new Vector3(0, (mh - 0.07f) / 2 - 0.1f, mz), new Vector3(Pueblo.MostradorAncho, mh - 0.07f + 0.2f, mf), "M_Pueblo_Madera");
            CajaPueblo(t, "Tabla", new Vector3(0, mh - 0.035f, mz), new Vector3(Pueblo.MostradorAncho + 0.14f, 0.07f, mf + 0.1f), "M_Pueblo_MaderaClara");
            var toldo = CajaPueblo(t, "Toldo", new Vector3(0, 2.52f, 1.02f), new Vector3(A - 0.3f, 0.09f, 2.15f), color);
            toldo.transform.localRotation = Quaternion.Euler(11f, 0, 0);
            foreach (int s in new[] { -1, 1 }) CajaPueblo(t, "Poste", new Vector3(s * 2.38f, 1.1f, 1.92f), new Vector3(0.11f, 2.4f, 0.11f), "M_Pueblo_Madera");
            // el cartel, arriba del toldo
            CajaPueblo(t, "Marco", new Vector3(0, 3.62f, 0.3f), new Vector3(4.8f, 1.62f, 0.12f), "M_Pueblo_Madera");
            CajaPueblo(t, "Cartel", new Vector3(0, 3.62f, 0.34f), new Vector3(4.56f, 1.38f, 0.12f), "M_Pueblo_Cartel_" + l);
            if (font)
            {
                vista.nombres[i] = Letrero("Nombre", 3.84f, 128, PuebloVista.LetraNombre, Pueblo.Nombre(l));
                vista.renglones[i] = Letrero("Renglon", 3.2f, 96, PuebloVista.LetraRenglon, Pueblo.Rubro(l));
                // el taller le da la espalda al que vuelve del norte: el nombre va también en la pared de atrás
                if (l == Local.Taller)
                {
                    CajaPueblo(t, "CartelAtras", new Vector3(0, 1.85f, -F - 0.04f), new Vector3(4.3f, 1.3f, 0.1f), "M_Pueblo_Cartel_" + l);
                    var atras = Letrero("NombreAtras", 3.62f, 128, PuebloVista.LetraNombre, Pueblo.Nombre(l)).transform;
                    atras.localPosition = new Vector3(0, 1.85f, -F - 0.105f); atras.localRotation = Quaternion.identity;
                }
            }
            Mercaderia(t, l, mh, mz);
            Box(t, "ColEdificio", new Vector3(0, H / 2, -F / 2), new Vector3(A, H + 0.5f, F));
            Box(t, "ColMostrador", new Vector3(0, mh / 2, mz), new Vector3(Pueblo.MostradorAncho, mh, mf));

            TextMesh Letrero(string nombre, float y, int cuerpo, float letra, string texto)
            {
                var go = new GameObject(nombre); go.transform.SetParent(t, false);
                go.transform.localPosition = new Vector3(0, y, 0.415f); go.transform.localRotation = Quaternion.Euler(0, 180, 0);   // el TextMesh se lee desde -z
                var tm = go.AddComponent<TextMesh>();
                tm.font = font; tm.fontSize = cuerpo; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = PuebloVista.Crema;
                var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = vista.textoMat; mr.shadowCastingMode = ShadowCastingMode.Off;
                PuebloVista.Escribir(tm, texto, letra);
                return tm;
            }
        }

        // Algo a la vista de lo que vende cada uno, con lo que ya hay hecho. La ferretería lleva la guadaña y el ciclón (BuildHerramientas).
        static void Mercaderia(Transform t, Local l, float alto, float z)
        {
            if (l == Local.Vivero)
            {
                string[] plantas = { "Bush_Common_Flowers", "Fern_1", "Plant_7" };
                for (int k = 0; k < plantas.Length; k++)
                {
                    float x = -1.5f + k * 1.5f;
                    CajaPueblo(t, "Maceta", new Vector3(x, alto + 0.12f, z), new Vector3(0.38f, 0.12f, 0.38f), "M_Pueblo_Maceta", PrimitiveType.Cylinder);
                    var go = Place(QModels + plantas[k] + ".fbx", t.TransformPoint(new Vector3(x, alto + 0.22f, z)), 40f * k, 0.32f, t);
                    if (go) SinSombra(go);
                }
            }
            else if (l == Local.Riego)
            {
                foreach (float x in new[] { -3.3f, 3.3f })
                    CajaPueblo(t, "Tanque", new Vector3(x, 0.6f, -1.2f), new Vector3(0.95f, 0.65f, 0.95f), "M_Pueblo_Riego", PrimitiveType.Cylinder);
            }
            else if (l == Local.Taller)
            {
                for (int k = 0; k < 3; k++)
                    CajaPueblo(t, "Goma", new Vector3(3.3f, 0.12f + k * 0.24f, -0.9f), new Vector3(0.75f, 0.11f, 0.75f), "M_Pueblo_Hueco", PrimitiveType.Cylinder);
            }
        }
    }
}
