// Línea mascota: los pistaccios en la escena (Pistaccio.cs, Comilon.cs, PistaccioVista.cs). El modelo es Pistaccio.fbx
// (mascota_v3.py). Son las bocas donde se deposita: el del club (la mascota) y el del fondo, grandes y parados en un
// cajón, y el molde de los chicos del caño, con su repisa. Además arma, con primitivas, el «!» del susto y las «z».
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cosecha.EditorTools
{
    public static partial class SceneBuilder
    {
        // qué material cambia por cuál: así cada uno es distinto con el mismo modelo
        static readonly (string, string)[] PistaRopaFondo = { ("M_PistaCascara", "M_PistaCascaraTostada"), ("M_PistaHoja", "M_PistaHojaSeca"), ("M_PistaPiel", "M_PistaPielFondo") };
        static readonly (string, string)[] PistaRopaCano = { ("M_PistaCascara", "M_PistaCascaraVerde"), ("M_PistaPiel", "M_PistaPielCano") };

        static PistaccioVista BuildPistaccio(Transform hopper)
        {
            Vector3 boca = hopper ? hopper.position : new Vector3(4.4f, 1.4f, -7.8f);
            return PistaGrande("Pistaccio", PistaLugar.Club, boca, Pistaccio.AlCamino(boca) * Pistaccio.Frente, GroundShape.Height(boca.x, boca.z), null);
        }

        // Uno grande en su cajón, con los labios debajo de la boca de depositar.
        static PistaccioVista PistaGrande(string nombre, PistaLugar lugar, Vector3 boca, float giro, float piso, (string, string)[] ropa)
        {
            Vector3 pies = Pistaccio.Pies(boca, giro, Pistaccio.EscalaGrande, piso);
            var root = new GameObject(nombre).transform;
            root.SetPositionAndRotation(pies, Quaternion.Euler(0, giro, 0));
            root.localScale = Vector3.one * Pistaccio.EscalaGrande;
            var vista = PistaVestir(root, lugar, ropa);
            PistaCajon(nombre + "Cajon", new Vector3(pies.x, piso, pies.z), giro);
            return vista;
        }

        static PistaccioVista PistaVestir(Transform root, PistaLugar lugar, (string, string)[] ropa)
        {
            var vista = root.gameObject.AddComponent<PistaccioVista>(); vista.lugar = lugar;
            var pf = Prefab(Models + "Pistaccio.fbx", "Placeholder");
            if (!pf) { Debug.LogWarning("[Cosecha] Falta Pistaccio.fbx"); return vista; }
            var m = (GameObject)PrefabUtility.InstantiatePrefab(pf, root);
            PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            m.transform.localPosition = Vector3.zero;
            vista.modelo = m.transform;
            int tris = 0, cambios = 0;
            foreach (var r in m.GetComponentsInChildren<Renderer>(true))
            {
                // la sombra la dan las cáscaras, la hoja y los pies: lo chico de la cara no suma nada y son pasadas de más
                bool chico = r.name.StartsWith("Ojo") || r.name.StartsWith("Parpado") || r.name == "Fruto";
                r.shadowCastingMode = chico ? ShadowCastingMode.Off : ShadowCastingMode.On; r.lightProbeUsage = LightProbeUsage.Off;
                var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) tris += mf.sharedMesh.triangles.Length / 3;
                if (ropa == null) continue;
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                    foreach (var (de, a) in ropa)
                        if (ms[i] && ms[i].name == de && MaterialLibrary.Get(a)) { ms[i] = MaterialLibrary.Get(a); cambios++; break; }
                r.sharedMaterials = ms;
            }
            if (lugar != PistaLugar.Cano)
            {
                vista.senal = PistaSenal(root);
                vista.zetas = new Transform[Pistaccio.Zetas];
                for (int i = 0; i < vista.zetas.Length; i++) vista.zetas[i] = PistaZeta(root, i);
            }
            string faltan = "";
            foreach (var n in new[] { "Cascara_Arriba", "Cascara_Abajo", "Fruto", "Hoja", "Ojo_D", "Ojo_I", "Parpado_D", "Parpado_I", "Pie_D", "Pie_I", "Frente", "Boca" })
                if (!PlantField.FindDeep(m.transform, n)) faltan += " " + n;
            Debug.Log($"[Cosecha] Pistaccio {lugar} en {root.position:F2}, {tris} triángulos, {cambios} materiales cambiados; piezas que faltan:{(faltan == "" ? " ninguna" : faltan)}");
            return vista;
        }

        // El chico del caño, apagado: CanoVista lo copia en cada boca. La repisa va del codo al caño que sube.
        static GameObject PistaCanoMolde(Transform padre)
        {
            var root = new GameObject("PistaccioMolde").transform; root.SetParent(padre, false);
            root.localScale = Vector3.one * Pistaccio.EscalaCano;
            PistaVestir(root, PistaLugar.Cano, PistaRopaCano);
            const float alto = 0.05f;
            PistaPieza(root, "Repisa", PrimitiveType.Cylinder, new Vector3(0, -alto * 0.5f, 0) / Pistaccio.EscalaCano, new Vector3(0.62f, alto * 0.5f, 0.62f) / Pistaccio.EscalaCano, Quaternion.identity, "M_PistaRepisa", true);
            root.gameObject.SetActive(false);
            return root.gameObject;
        }

        // El cajón de madera del grande: tres tablas por lado, cuatro parantes y la tapa. Con su choque, que abarca también al cuerpo.
        static void PistaCajon(string nombre, Vector3 piso, float giro)
        {
            var c = new GameObject(nombre).transform; c.SetPositionAndRotation(piso, Quaternion.Euler(0, giro, 0));
            const float ancho = 1.16f, fondo = 0.92f; float alto = Pistaccio.CajonAlto;
            PistaPieza(c, "Relleno", PrimitiveType.Cube, new Vector3(0, alto * 0.48f, 0), new Vector3(ancho - 0.08f, alto * 0.9f, fondo - 0.08f), Quaternion.identity, "M_PistaParante", true);
            for (int i = 0; i < 3; i++)
                PistaPieza(c, "Tabla", PrimitiveType.Cube, new Vector3(0, 0.075f + i * 0.128f, 0), new Vector3(ancho, 0.108f, fondo), Quaternion.identity, "M_PistaTabla", true);
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    PistaPieza(c, "Parante", PrimitiveType.Cube, new Vector3(sx * ancho * 0.48f, alto * 0.5f, sz * fondo * 0.48f), new Vector3(0.1f, alto + 0.03f, 0.1f), Quaternion.identity, "M_PistaParante", true);
            PistaPieza(c, "Tapa", PrimitiveType.Cube, new Vector3(0, alto - 0.015f, 0), new Vector3(ancho - 0.06f, 0.03f, fondo - 0.06f), Quaternion.identity, "M_PistaTabla", true);
            Box(c, "Col" + nombre, new Vector3(0, 0.75f, 0), new Vector3(1.45f, 1.5f, 1.0f));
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
