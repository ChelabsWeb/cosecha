// Cosecha · lo que suma la línea «chacra» al armado de la escena (25/12/26: corrales de 64 plantas).
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Cosecha.EditorTools
{
    public static partial class SceneBuilder
    {
        // Modelos que se ven de a cientos o de lejos: se importan con niveles de detalle (Mesh LOD). Unity elige el nivel
        // solo según el tamaño en pantalla; las plantas y los cogollos de los corrales lo piden a mano (CampoGpu.cs).
        static readonly string[] ConNiveles =
        {
            "Plant_A", "Plant_B", "Plant_C", "Cogollo", "Cogollo_Cola",
        };
        static readonly string[] ArbolesConNiveles =
        {
            "CommonTree_1", "CommonTree_2", "CommonTree_3", "CommonTree_4", "CommonTree_5",
            "TwistedTree_1", "TwistedTree_2", "TwistedTree_3", "TwistedTree_4", "TwistedTree_5",
            "Pine_1", "Pine_2", "Pine_3", "Pine_4", "Pine_5", "Bush_Common", "Bush_Common_Flowers",
        };

        static void PrepararChacra()
        {
            int n = 0;
            foreach (var m in ConNiveles) n += Niveles(Models + m + ".fbx");
            foreach (var k in Razas.Keys) { n += Niveles(Models + "Cogollo_" + k + ".fbx"); n += Niveles(Models + "Cogollo_" + k + "_Cola.fbx"); }
            foreach (var m in ArbolesConNiveles) n += Niveles(QModels + m + ".fbx");
            if (n > 0) Debug.Log($"[Cosecha] Niveles de detalle: {n} modelos reimportados");
        }

        static int Niveles(string path)
        {
            var mi = AssetImporter.GetAtPath(path) as ModelImporter;
            if (mi == null || mi.generateMeshLods) return 0;
            mi.generateMeshLods = true;
            mi.SaveAndReimport();
            return 1;
        }

        // Rendimiento (25/12): lo que más pesa con la placa integrada son los píxeles de sombra y de follaje.
        // El sol pide sombras suaves de calidad media (la del pipeline es la alta, con muchas más muestras por píxel) y
        // lo chico o lejano no proyecta sombra: flores, pasto suelto, hongos, piedritas y los árboles de las sierras.
        static void SolBarato(Light sol)
        {
            var datos = sol.GetComponent<UniversalAdditionalLightData>();
            if (!datos) datos = sol.gameObject.AddComponent<UniversalAdditionalLightData>();
            datos.softShadowQuality = SoftShadowQuality.Medium;
        }
        static void SinSombra(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        // El alambrado: donde termina la zona de juego (antes el borde era un muro invisible y nada más). Postes de madera
        // cada tanto y tres hilos que siguen el terreno; del otro lado quedan el monte y las sierras. No tiene colisión:
        // el jugador frena medio metro antes (GroundShape.PlayLim) y los cogollos rebotan antes todavía (BudLim).
        static void BuildAlambrado()
        {
            var parent = new GameObject("Alambrado").transform;
            float R = GroundShape.PlayLim + GroundShape.AlambradoAfuera; int n = Mathf.RoundToInt(Mapa.Perimetro(R) / 2.7f);
            var cubo = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var rnd = new System.Random(7);
            float Azar() => (float)rnd.NextDouble();
            var postes = new List<CombineInstance>(); var hilos = new List<CombineInstance>();
            var pie = new Vector3[n]; var arriba = new Vector3[n]; var paso = new bool[n];
            for (int i = 0; i < n; i++)
            {
                var q = Mapa.Contorno((i + (Azar() - 0.5f) * 0.25f) / n, R); float x = q.x, z = q.y;
                pie[i] = new Vector3(x, GroundShape.Height(x, z), z);
                float alto = 1.12f + Azar() * 0.16f;
                var giro = Quaternion.Euler((Azar() - 0.5f) * 7f, Azar() * 360f, (Azar() - 0.5f) * 7f);
                arriba[i] = giro * Vector3.up; paso[i] = Isla.EnElPaso(q);
                if (paso[i]) continue;
                postes.Add(new CombineInstance { mesh = cubo, transform = Matrix4x4.TRS(pie[i] + arriba[i] * (alto / 2 - 0.15f), giro, new Vector3(0.1f, alto + 0.3f, 0.1f)) });
            }
            float[] alturas = { 0.34f, 0.66f, 0.98f };
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                if (paso[i] || paso[j]) continue;                            // por acá sale el sendero a la caleta
                foreach (float h in alturas)
                {
                    Vector3 p = pie[i] + arriba[i] * h, q = pie[j] + arriba[j] * h, d = q - p;
                    hilos.Add(new CombineInstance { mesh = cubo, transform = Matrix4x4.TRS((p + q) / 2, Quaternion.LookRotation(d), new Vector3(0.022f, 0.022f, d.magnitude)) });
                }
            }
            void Parte(string nombre, List<CombineInstance> piezas, Material mat, bool sombra)
            {
                var mesh = new Mesh { name = "Alambrado_" + nombre, indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(piezas.ToArray(), true, true);
                mesh.RecalculateBounds();
                SaveAsset(mesh, Gen + "/Alambrado_" + nombre + ".asset");
                var go = new GameObject(nombre); go.transform.SetParent(parent, false); go.isStatic = true;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.lightProbeUsage = LightProbeUsage.Off;
                mr.shadowCastingMode = sombra ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
            Parte("Postes", postes, MaterialLibrary.Get("M_Tranquera"), true);
            Parte("Hilos", hilos, MaterialLibrary.Get("M_MetalDark"), false);
            Debug.Log($"[Cosecha] Alambrado: {n} postes a {R:0.0} m del eje del camino");
        }

        // Hojas de pasto por metro cuadrado según la distancia al centro de la zona de juego: tupido donde se camina,
        // ralo hacia el borde (ahí lo tapa el monte y está lejos).
        // En el camino largo es tupido solo cerca del camino: a los costados del campo no se va casi nunca.
        static float PastoDensidad(float r, float alcance, float z)
        {
            if (z > GroundShape.PlayC.y + 24f) return Mathf.Lerp(40, 7, Mathf.InverseLerp(10f, 24f, r));
            float cerca = GroundShape.PlayR - 10f;
            return r < cerca ? 40 : Mathf.Lerp(40, 10, Mathf.InverseLerp(cerca, alcance, r));
        }

        // ------------------------------------------------------------------ guadaña y ciclón (vuelta 2)
        // Los modelos propios de la guadaña y el ciclón (cosecha-assets/blender/herramientas_v2.py). No tocan ViewModel ni
        // CuerpoVista: la guadaña cuelga de las tijeras de la primera persona y el ciclón es un kit sobre la aspiradora
        // (Ciclon.fbx trae el mismo cuerpo: de ahí se usan solo la campana, la hélice, las turbinas y el escape).
        // Herramientas.cs prende y apaga cada cosa según lo comprado.
        static readonly string[] KitCiclon = { "Nozzle", "Helice", "Turbinas", "Escape" };
        // La guadaña cuelga de las tijeras sin corrimiento (comparten el centro del agarre). Cómo se ve en la mano lo dan
        // estos dos, en el espacio de la cámara de la mano (los del informe de arte, herramientas_v2_informe.md): dónde va
        // el agarre y hacia dónde apunta el cabo. GuadanaMezcla: cuánto de esa pose se aplica (0 = parada como las tijeras).
        static readonly Vector3 GuadanaGrip = new Vector3(0.30f, -0.33f, 0.36f), GuadanaEuler = new Vector3(-16f, 12f, -8f);
        const float GuadanaMezcla = 1f;
        const float MuestraX = -1.35f;   // dónde va la exhibición a lo largo del mostrador (x local de la ferretería)

        static void BuildHerramientas(Game game, ViewModel vm, CuerpoVista cv, Transform local)
        {
            var gdPf = Prefab(Models + "Guadana.fbx", "M_GomeraMadera"); var ccPf = Prefab(Models + "Ciclon.fbx", "M_Casing");
            if (!gdPf && !ccPf) { Debug.LogWarning("[Cosecha] Herramientas: faltan Guadana.fbx y Ciclon.fbx"); return; }
            var h = new GameObject("Herramientas").AddComponent<Herramientas>();
            h.game = game; h.mano = vm ? vm.transform : null;
            int piezas = 0;

            // --- primera persona: la guadaña, hija de las tijeras
            if (gdPf && vm && vm.scissors)
            {
                h.tijerasMallas = vm.scissors.GetComponentsInChildren<Renderer>(true);
                var g = (GameObject)PrefabUtility.InstantiatePrefab(gdPf, vm.scissors);
                PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                g.name = "Guadana";
                // Las tijeras van con las hojas a lo largo del puño (su z) y los dedos hacia su x. La guadaña se agarra como
                // una pistola: la manija (su y) a lo largo del puño y el cabo (su z) hacia donde apuntan los dedos.
                g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.forward); g.transform.localScale = Vector3.one;
                h.guadana = g.transform;
                // la pose: de cómo queda colgada (con la mano en la pose de las tijeras) a la del informe de arte
                var sp = vm.scissorsPose; var rz = vm.transform; var re = Quaternion.Euler(sp.euler);
                Quaternion cuelga = re * (Quaternion.Inverse(rz.rotation) * g.transform.rotation);
                h.manoReposo = sp.position;
                h.agarreReposo = sp.position + re * rz.InverseTransformPoint(g.transform.position);
                h.agarreQuiero = GuadanaGrip;
                h.giro = Quaternion.Euler(GuadanaEuler) * Quaternion.Inverse(cuelga);
                h.mezcla = GuadanaMezcla;
                Debug.Log($"[Cosecha] Herramientas: la guadaña cuelga en {h.agarreReposo.ToString("F3")} girada {cuelga.eulerAngles.ToString("F0")} · va a {GuadanaGrip.ToString("F2")} girada {GuadanaEuler.ToString("F0")} · giro de la mano {Quaternion.Angle(Quaternion.identity, h.giro):0}°");
                h.guadanaPivot = PlantField.FindDeep(g.transform, "Pivot");
                h.guadanaHoja = PlantField.FindDeep(g.transform, "Hoja"); h.guadanaTrapo = PlantField.FindDeep(g.transform, "Trapo");
                Prefijo(g.transform, "Guadana");
                DeLaMano(g);
                g.SetActive(false);
                piezas++;
            }
            // --- primera persona: el kit del ciclón sobre la aspiradora
            if (ccPf && vm && vm.vacuum)
            {
                var boq = PlantField.FindDeep(vm.vacuum, "Nozzle");
                h.boquilla = boq ? boq.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
                var k = ArmarKit(ccPf, vm.vacuum);
                h.kit = new[] { k }; h.helice = PlantField.FindDeep(k.transform, "Helice");
                Prefijo(k.transform, "Ciclon");
                DeLaMano(k);
                k.SetActive(false);
                piezas++;
            }
            // --- tercera persona: el mismo kit sobre la aspiradora que lleva el cuerpo
            if (ccPf && cv && cv.aspiradora)
            {
                var boq = PlantField.FindDeep(cv.aspiradora, "Nozzle");
                h.boquilla3 = boq ? boq.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
                var k = ArmarKit(ccPf, cv.aspiradora);
                h.kit3 = new[] { k }; h.helice3 = PlantField.FindDeep(k.transform, "Helice");
                Prefijo(k.transform, "Ciclon");
                foreach (var r in k.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.On; r.lightProbeUsage = LightProbeUsage.Off; }
                k.SetActive(false);
                piezas++;
            }
            // --- tercera persona: la guadaña en la mano derecha del cuerpo (el agarre viene suelto en la raíz del FBX)
            if (gdPf && cv && cv.modelo)
            {
                Transform aL = PlantField.FindDeep(cv.modelo, "AgarreL"), aR = PlantField.FindDeep(cv.modelo, "AgarreR");
                var ag = !aL ? aR : !aR ? aL : aL.position.x > aR.position.x ? aL : aR;
                if (ag)
                {
                    var g = (GameObject)PrefabUtility.InstantiatePrefab(gdPf, ag);
                    g.name = "GuadanaEnMano";
                    // apuntando adelante y un poco abajo, con la hoja cruzada por delante
                    g.transform.SetPositionAndRotation(ag.position, Quaternion.LookRotation(new Vector3(0, -0.35f, 0.94f), Vector3.up));
                    foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.On; r.lightProbeUsage = LightProbeUsage.Off; }
                    g.SetActive(false);
                    h.guadana3 = g; piezas++;
                }
            }
            // --- el mostrador: una de cada una en exhibición hasta que las comprás
            if (local)
            {
                // se acomoda con el local sin girar (Apoyar trabaja sobre los ejes del mundo) y al final gira todo junto
                var giro = local.rotation; local.rotation = Quaternion.identity;
                float piso = local.position.y;
                if (ccPf)
                {
                    var m = (GameObject)PrefabUtility.InstantiatePrefab(ccPf, local);
                    m.name = "MuestraCiclon";
                    m.transform.localPosition = new Vector3(MuestraX + 0.45f, 0, 1.2f); m.transform.localRotation = Quaternion.Euler(0, 205f, 0);
                    Apoyar(m, local.position.y + Pueblo.MostradorAlto + 0.005f, float.NaN);
                    Exhibida(m); h.muestraCiclon = m; piezas++;
                }
                if (gdPf)
                {
                    var m = (GameObject)PrefabUtility.InstantiatePrefab(gdPf, local);
                    m.name = "MuestraGuadana";
                    // parada contra el frente del mostrador, con la hoja arriba
                    m.transform.localPosition = new Vector3(MuestraX - 0.35f, 0, 1.9f); m.transform.localRotation = Quaternion.Euler(-104f, 0, 0) * Quaternion.Euler(0, 0, 180f);
                    m.transform.localScale = Vector3.one * 1.25f;
                    Apoyar(m, piso, local.position.z + Pueblo.MostradorHasta + 0.02f);
                    Exhibida(m); h.muestraGuadana = m; piezas++;
                }
                local.rotation = giro;
            }
            Debug.Log($"[Cosecha] Herramientas: guadaña {(h.guadana ? "sí" : "no")}, kit del ciclón en la mano {(h.kit != null ? "sí" : "no")} y en el cuerpo {(h.kit3 != null ? "sí" : "no")}, hélice {(h.helice ? "sí" : "no")}, {piezas} piezas");
        }

        // De Ciclon.fbx, solo lo que la aspiradora no tiene: cuelga de ella sin corrimiento (mismos pivotes).
        static GameObject ArmarKit(GameObject ciclon, Transform aspiradora)
        {
            var k = (GameObject)PrefabUtility.InstantiatePrefab(ciclon, aspiradora);
            PrefabUtility.UnpackPrefabInstance(k, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            k.name = "KitCiclon";
            k.transform.localPosition = Vector3.zero; k.transform.localRotation = Quaternion.identity; k.transform.localScale = Vector3.one;
            var sobra = new List<GameObject>();
            foreach (Transform t in k.transform) if (System.Array.IndexOf(KitCiclon, t.name) < 0) sobra.Add(t.gameObject);
            foreach (var s in sobra) Object.DestroyImmediate(s);
            return k;
        }
        // Las piezas nuevas no se llaman igual que las de las tijeras o la aspiradora: nadie las encuentra por error buscando por nombre.
        static void Prefijo(Transform raiz, string prefijo) { foreach (Transform t in raiz) if (!t.name.StartsWith(prefijo)) t.name = prefijo + t.name; }
        static void DeLaMano(GameObject g)
        {
            SetLayer(g, ViewModelLayer);
            foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; }
        }
        static void Exhibida(GameObject g)
        {
            foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.On; r.lightProbeUsage = LightProbeUsage.Off; }
        }
        // Sube o baja el objeto hasta que su punto más bajo toca esa altura; con zAtras, lo corre hasta que su parte de
        // atrás toca ese plano (para apoyarlo contra algo).
        static void Apoyar(GameObject g, float y, float zAtras)
        {
            var rs = g.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            Vector3 corre = new Vector3(0, y - b.min.y, float.IsNaN(zAtras) ? 0 : zAtras - b.min.z);
            g.transform.position += corre;
        }
    }
}
