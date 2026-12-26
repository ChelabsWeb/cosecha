// La radio del mostrador (Radio.cs, RadioVista.cs; modelo de cosecha-assets/blender/radio.py). Pedido del 25/12.
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cosecha.EditorTools
{
    public static partial class SceneBuilder
    {
        // Apoyada en la tapa del mostrador, del lado contrario a la tolva, con el frente al campo y apenas girada hacia el medio.
        static RadioVista BuildRadio(Transform club, Game game, Transform hopper)
        {
            float tolvaX = hopper ? club.InverseTransformPoint(hopper.position).x : 4.4f;
            var root = new GameObject("Radio").transform;
            root.SetParent(club, false);
            root.localPosition = Radio.Lugar(tolvaX);
            float alMedio = root.localPosition.x < 0 ? 14f : -14f;
            root.localRotation = Quaternion.Euler(0, alMedio, 0);
            var vista = root.gameObject.AddComponent<RadioVista>();
            vista.musica = game.musica;
            game.radioSpot = root;

            var pf = Prefab(Models + "Radio.fbx", "Placeholder");
            if (pf)
            {
                var m = (GameObject)PrefabUtility.InstantiatePrefab(pf, root);
                PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                m.transform.localPosition = Vector3.zero;
                Transform F(string n) => PlantField.FindDeep(m.transform, n);
                var frente = F("Frente");
                if (frente)
                {
                    // el parlante mira para donde mira la raíz (+Z local: al campo)
                    Vector3 d = root.InverseTransformPoint(frente.position); d.y = 0;
                    if (d.sqrMagnitude > 1e-6f) m.transform.localRotation = Quaternion.Euler(0, -Vector3.SignedAngle(Vector3.forward, d, Vector3.up), 0) * m.transform.localRotation;
                }
                vista.modelo = m.transform;
                vista.parlante = F("Parlante"); vista.antena = F("Antena"); vista.perillaDial = F("Perilla_Dial");
                vista.perillaVolumen = F("Perilla_Volumen"); vista.aguja = F("Aguja"); vista.notas = F("Notas");
                var luz = F("Luz"); vista.luz = luz ? luz.GetComponent<Renderer>() : null;
                foreach (var r in m.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
                // ejes de las piezas, en el espacio de cada una: la aguja corre a lo ancho de la radio y las perillas giran sobre el eje que sale del frente
                // subir de emisora es hacia la derecha de quien la mira de frente: −X de la raíz. El dial mide 0,124 m de punta a punta (radio_informe.md).
                if (vista.aguja && vista.aguja.parent) { vista.agujaEje = vista.aguja.parent.InverseTransformDirection(-root.right); vista.agujaRecorrido = 0.124f; }
                if (vista.perillaDial) vista.perillaEje = vista.perillaDial.InverseTransformDirection(root.forward);
                if (vista.antena) vista.antenaEje = vista.antena.InverseTransformDirection(root.forward);
                string faltan = "";
                if (!vista.parlante) faltan += " Parlante"; if (!vista.antena) faltan += " Antena"; if (!vista.perillaDial) faltan += " Perilla_Dial";
                if (!vista.perillaVolumen) faltan += " Perilla_Volumen"; if (!vista.aguja) faltan += " Aguja"; if (!vista.luz) faltan += " Luz"; if (!vista.notas) faltan += " Notas"; if (!frente) faltan += " Frente";
                if (faltan != "") Debug.LogWarning("[Cosecha] A Radio.fbx le faltan piezas:" + faltan);
            }
            else
            {
                // sin modelo todavía: una caja con parlante y antena, para que se pueda usar igual
                Debug.LogWarning("[Cosecha] Falta Radio.fbx: va la radio de cajas");
                var cuerpo = new GameObject("Modelo").transform; cuerpo.SetParent(root, false);
                Transform Pieza(PrimitiveType tipo, string n, Vector3 pos, Vector3 escala, Vector3 giro, string mat)
                {
                    var p = GameObject.CreatePrimitive(tipo); p.name = n; Object.DestroyImmediate(p.GetComponent<Collider>());
                    p.transform.SetParent(cuerpo, false); p.transform.localPosition = pos; p.transform.localScale = escala; p.transform.localEulerAngles = giro;
                    p.GetComponent<Renderer>().sharedMaterial = MaterialLibrary.Get(mat) ?? MaterialLibrary.Get("Placeholder");
                    return p.transform;
                }
                Pieza(PrimitiveType.Cube, "Cuerpo", new Vector3(0, 0.13f, 0), new Vector3(0.42f, 0.26f, 0.13f), Vector3.zero, "M_Wood");
                vista.parlante = Pieza(PrimitiveType.Cylinder, "Parlante", new Vector3(-0.09f, 0.13f, 0.068f), new Vector3(0.17f, 0.006f, 0.17f), new Vector3(90, 0, 0), "M_Metal");
                vista.antena = new GameObject("Antena").transform; vista.antena.SetParent(cuerpo, false); vista.antena.localPosition = new Vector3(0.17f, 0.26f, -0.03f);
                var varilla = Pieza(PrimitiveType.Cylinder, "Varilla", Vector3.zero, new Vector3(0.012f, 0.17f, 0.012f), Vector3.zero, "M_Metal");
                varilla.SetParent(vista.antena, false); varilla.localPosition = new Vector3(0, 0.17f, 0);
                vista.notas = new GameObject("Notas").transform; vista.notas.SetParent(cuerpo, false); vista.notas.localPosition = new Vector3(-0.09f, 0.3f, 0.08f);
                vista.modelo = cuerpo;
            }

            var notas = new System.Collections.Generic.List<GameObject>();
            foreach (var n in new[] { "Nota.fbx", "Nota2.fbx" }) { var np = Prefab(Models + n, "Placeholder"); if (np) notas.Add(np); }
            vista.notaModelos = notas.ToArray();
            Debug.Log($"[Cosecha] Radio en {root.position} (lado {(root.localPosition.x < 0 ? "−X" : "+X")}), modelo {(pf ? "Radio.fbx" : "de cajas")}, {notas.Count} notas");
            return vista;
        }
    }
}
