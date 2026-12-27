// Línea movil: la bici y el cuatriciclo en la escena (Vehiculos.cs, VehiculoVista.cs, VehiculosVista.cs) y su
// estacionamiento al costado del taller. Usa Bici.fbx y Cuatri.fbx (vehiculos.py); si falta alguno, lo arma con primitivas.
// SceneBuilder.cs solo llama a BuildVehiculos.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cosecha.EditorTools
{
    public static partial class SceneBuilder
    {
        static readonly Dictionary<string, Material> movilMats = new Dictionary<string, Material>();

        static VehiculosVista BuildVehiculos()
        {
            var root = new GameObject("Vehiculos").transform;
            var vista = root.gameObject.AddComponent<VehiculosVista>();
            vista.lugarBici = MovilLugar(root, Vehiculo.Bici);
            vista.lugarCuatri = MovilLugar(root, Vehiculo.Cuatri);
            vista.bici = BuildVehiculo(root, Vehiculo.Bici, vista.lugarBici);
            vista.cuatri = BuildVehiculo(root, Vehiculo.Cuatri, vista.lugarCuatri);
            BuildEstacionamiento(vista.lugarBici);
            vista.acoplado = BuildAcoplado(root, vista.cuatri);
            MaterialLibrary.Remap(root.gameObject, "Placeholder");     // los colores de las primitivas pasan a ser materiales toon
            vista.bahias = BuildBahias(root);   // después del Remap: le cambiaba el shader al texto de los carteles
            foreach (var m in movilMats.Values) Object.DestroyImmediate(m);
            movilMats.Clear();
            // aparecen cuando los comprás (VehiculosVista.Sync)
            vista.bici.gameObject.SetActive(false); vista.cuatri.gameObject.SetActive(false);
            if (vista.acoplado) vista.acoplado.gameObject.SetActive(false);
            foreach (var b in vista.bahias) b.SetActive(false);   // cada una con su corral (VehiculosVista.SyncBahias)
            Debug.Log($"[Cosecha] Vehículos: bici en {vista.lugarBici.position:F2}, cuatri en {vista.lugarCuatri.position:F2}");
            return vista;
        }

        static Transform MovilLugar(Transform root, Vehiculo v)
        {
            var l = Vehiculos.Lugar(v);
            var t = new GameObject(v == Vehiculo.Bici ? "LugarBici" : "LugarCuatri").transform; t.SetParent(root, false);
            t.SetPositionAndRotation(new Vector3(l.x, GroundShape.Height(l.x, l.y), l.y), Quaternion.Euler(0, Vehiculos.LugarRumbo * Mathf.Rad2Deg, 0));
            return t;
        }

        static VehiculoVista BuildVehiculo(Transform root, Vehiculo tipo, Transform lugar)
        {
            var p = Vehiculos.Perfil(tipo);
            var go = new GameObject(tipo == Vehiculo.Bici ? "Bici" : "Cuatri"); go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(lugar.position, lugar.rotation);
            var v = go.AddComponent<VehiculoVista>(); v.tipo = tipo;
            var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0, p.Alto * 0.5f, 0); bc.size = new Vector3(p.Ancho, p.Alto, p.Largo);
            v.choque = bc;
            var cuerpo = new GameObject("Cuerpo").transform; cuerpo.SetParent(go.transform, false);
            v.cuerpo = cuerpo;
            if (!MovilDesdeModelo(v, cuerpo, tipo == Vehiculo.Bici ? "Bici.fbx" : "Cuatri.fbx"))
            {
                if (tipo == Vehiculo.Bici) BiciDePrimitivas(v, cuerpo); else CuatriDePrimitivas(v, cuerpo);
            }
            return v;
        }

        // El FBX de vehiculos.py (el contrato está arriba de ese script): «Direccion» es lo que dobla (lleva el manillar, la
        // rueda de adelante y los puños Mano_I / Mano_D), «Pedalier» gira con los pedales Pie_I / Pie_D (en el cuatri son
        // los estribos, fijos), «Asiento» es la cadera del que maneja, «Frente» dice hacia dónde mira, y las ruedas
        // empiezan con «Rueda». La pata de la bici no viene en el modelo: se le agrega acá.
        static bool MovilDesdeModelo(VehiculoVista v, Transform cuerpo, string fbx)
        {
            var pf = Prefab(Models + fbx, "Placeholder");
            if (!pf) return false;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, cuerpo);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.transform.localPosition = Vector3.zero;
            var frente = PlantField.FindDeep(go.transform, "Frente");
            if (frente)
            {
                Vector3 d = frente.position - cuerpo.position; d.y = 0;
                if (d.sqrMagnitude > 1e-4f) go.transform.RotateAround(cuerpo.position, Vector3.up, Vector3.SignedAngle(d, cuerpo.forward, Vector3.up));
            }
            Transform F(string n) => PlantField.FindDeep(go.transform, n);
            v.asiento = F("Asiento"); v.manillar = F("Direccion"); v.plato = F("Pedalier"); v.carga = F("Carga");
            // izquierda y derecha según dónde quedaron, no según el nombre
            void Par(string a, string b, out Transform izq, out Transform der)
            {
                Transform x = F(a), y = F(b);
                bool xIzq = !x || !y || cuerpo.InverseTransformPoint(x.position).x <= cuerpo.InverseTransformPoint(y.position).x;
                izq = xIzq ? x : y; der = xIzq ? y : x;
            }
            Par("Mano_I", "Mano_D", out v.punoI, out v.punoD);
            Par("Pie_I", "Pie_D", out v.pedalI, out v.pedalD);
            var ruedas = new List<Transform>();
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Rueda") && !(t.parent && t.parent.name.StartsWith("Rueda"))) ruedas.Add(t);
            v.ruedas = ruedas.ToArray(); v.ruedasQueDoblan = new Transform[0];   // las de adelante cuelgan de la dirección
            if (v.tipo == Vehiculo.Bici)
                v.pata = MovilTubo(cuerpo, "Pata", new Vector3(-0.045f, 0.3f, -0.16f), new Vector3(-0.2f, 0.035f, -0.3f), 0.02f, MovilMat("M_MetalDark", "#4b5058"));
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
            Debug.Log($"[Cosecha] {fbx}: ruedas {ruedas.Count}, asiento {(v.asiento ? "sí" : "no")}, dirección {(v.manillar ? "sí" : "no")}, pedalier {(v.plato ? "sí" : "no")}, puños {(v.punoI && v.punoD ? "sí" : "no")}, pies {(v.pedalI && v.pedalD ? "sí" : "no")}");
            return true;
        }

        // ------------------------------------------------------------------ primitivas
        // Un material con nombre y color: MaterialLibrary.Remap lo cambia después por uno toon con ese color.
        static Material MovilMat(string nombre, string hex)
        {
            if (movilMats.TryGetValue(nombre, out var m) && m) return m;
            m = new Material(Shader.Find("Cosecha/Toon")) { name = nombre };
            ColorUtility.TryParseHtmlString(hex, out var c); m.SetColor("_BaseColor", c);
            movilMats[nombre] = m; return m;
        }
        static Material MovilMetal => MovilMat("M_Metal", "#c3ccd4");
        static Material MovilGoma => MovilMat("M_MovilGoma", "#34302f");
        static Material MovilCuero => MovilMat("M_MovilCuero", "#7a4a2c");
        static Material MovilCrema => MovilMat("M_MovilCrema", "#f2e6c8");

        static Transform MovilVacio(Transform parent, string nombre, Vector3 pos)
        {
            var t = new GameObject(nombre).transform; t.SetParent(parent, false); t.localPosition = pos; return t;
        }

        static GameObject MovilPieza(Transform parent, string nombre, PrimitiveType tipo, Vector3 pos, Vector3 escala, Quaternion rot, Material mat)
        {
            var g = GameObject.CreatePrimitive(tipo); g.name = nombre;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localRotation = rot; g.transform.localScale = escala;
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.On; r.lightProbeUsage = LightProbeUsage.Off;
            return g;
        }
        static GameObject MovilCaja(Transform parent, string nombre, Vector3 pos, Vector3 medida, Material mat, Vector3 euler = default) =>
            MovilPieza(parent, nombre, PrimitiveType.Cube, pos, medida, Quaternion.Euler(euler), mat);
        static GameObject MovilBola(Transform parent, string nombre, Vector3 pos, Vector3 medida, Material mat) =>
            MovilPieza(parent, nombre, PrimitiveType.Sphere, pos, medida, Quaternion.identity, mat);
        // Un caño de «a» a «b».
        static GameObject MovilTubo(Transform parent, string nombre, Vector3 a, Vector3 b, float grosor, Material mat)
        {
            var d = b - a;
            return MovilPieza(parent, nombre, PrimitiveType.Cylinder, (a + b) * 0.5f, new Vector3(grosor, d.magnitude * 0.5f, grosor), Quaternion.FromToRotation(Vector3.up, d.normalized), mat);
        }
        // Un disco parado, con el eje en X (el de las ruedas).
        static GameObject MovilDisco(Transform parent, string nombre, Vector3 pos, float radio, float ancho, Material mat) =>
            MovilPieza(parent, nombre, PrimitiveType.Cylinder, pos, new Vector3(radio * 2, ancho * 0.5f, radio * 2), Quaternion.Euler(0, 0, 90), mat);

        // La cubierta: un toro con el eje en X. Se guarda como malla del proyecto (una por medida).
        static Mesh MovilToro(float radio, float grosor)
        {
            string path = $"{Gen}/MovilToro_{Mathf.RoundToInt(radio * 1000)}_{Mathf.RoundToInt(grosor * 1000)}.asset";
            const int nu = 30, nv = 10;
            var vs = new Vector3[nu * nv]; var ns = new Vector3[nu * nv]; var tri = new int[nu * nv * 6];
            for (int i = 0; i < nu; i++)
            {
                float u = i * 2 * Mathf.PI / nu; var e = new Vector3(0, Mathf.Cos(u), Mathf.Sin(u));
                for (int j = 0; j < nv; j++)
                {
                    float w = j * 2 * Mathf.PI / nv;
                    var n = e * Mathf.Cos(w) + Vector3.right * Mathf.Sin(w);
                    vs[i * nv + j] = e * radio + n * grosor; ns[i * nv + j] = n;
                }
            }
            int k = 0;
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                {
                    int i1 = (i + 1) % nu, j1 = (j + 1) % nv;
                    int a = i * nv + j, b = i1 * nv + j, c = i * nv + j1, d = i1 * nv + j1;
                    tri[k++] = a; tri[k++] = b; tri[k++] = c;
                    tri[k++] = b; tri[k++] = d; tri[k++] = c;
                }
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool nueva = !mesh;
            if (nueva) mesh = new Mesh { name = System.IO.Path.GetFileNameWithoutExtension(path) }; else mesh.Clear();
            mesh.vertices = vs; mesh.normals = ns; mesh.triangles = tri; mesh.RecalculateBounds();
            if (nueva) AssetDatabase.CreateAsset(mesh, path); else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        // Una rueda: el pivote en la maza (gira sobre X), la cubierta, la llanta y unos rayos para que se note que gira.
        static Transform MovilRueda(Transform parent, string nombre, Vector3 centro, float radio, float grosor, int rayos, Material llanta)
        {
            var piv = MovilVacio(parent, nombre, centro);
            var goma = new GameObject("Cubierta"); goma.transform.SetParent(piv, false);
            goma.AddComponent<MeshFilter>().sharedMesh = MovilToro(radio - grosor, grosor);
            var r = goma.AddComponent<MeshRenderer>(); r.sharedMaterial = MovilGoma; r.shadowCastingMode = ShadowCastingMode.On; r.lightProbeUsage = LightProbeUsage.Off;
            float adentro = radio - grosor * 1.7f;
            if (grosor > 0.06f)
            {
                // rueda gorda (cuatri): llanta llena con cuatro tuercas
                MovilDisco(piv, "Llanta", Vector3.zero, adentro, grosor * 1.5f, llanta);
                MovilDisco(piv, "Maza", Vector3.zero, adentro * 0.38f, grosor * 1.75f, MovilMetal);
                for (int i = 0; i < rayos; i++)
                {
                    float a = i * 2 * Mathf.PI / rayos;
                    MovilDisco(piv, "Tuerca", new Vector3(0, Mathf.Cos(a), Mathf.Sin(a)) * adentro * 0.66f, adentro * 0.14f, grosor * 1.66f, MovilGoma);
                }
            }
            else
            {
                // rueda fina (bici): aro, maza y rayos
                MovilDisco(piv, "Maza", Vector3.zero, 0.035f, 0.09f, MovilMetal);
                for (int i = 0; i < rayos; i++)
                    MovilCaja(piv, "Rayo", Vector3.zero, new Vector3(0.012f, (radio - grosor) * 2, 0.012f), llanta, new Vector3(i * 180f / rayos, 0, 0));
            }
            return piv;
        }

        // Bici de paseo: cuadro pistacho, canasto, portabultos y timbre. Mira a +Z, apoyada en y = 0.
        static void BiciDePrimitivas(VehiculoVista v, Transform c)
        {
            var cuadro = MovilMat("M_MovilBici", "#8fcf6a"); var mimbre = MovilMat("M_MovilMimbre", "#d6a066");
            float R = Vehiculos.Perfil(Vehiculo.Bici).Rueda;
            Vector3 atras = new Vector3(0, R, -0.50f), adelante = new Vector3(0, R, 0.55f);
            Vector3 caja = new Vector3(0, 0.30f, -0.05f), sillin = new Vector3(0, 0.84f, -0.25f), dirA = new Vector3(0, 0.94f, 0.34f), dirB = new Vector3(0, 0.70f, 0.39f);
            // cuadro
            MovilTubo(c, "TuboAsiento", caja, sillin, 0.045f, cuadro);
            MovilTubo(c, "TuboArriba", Vector3.Lerp(caja, sillin, 0.86f), dirA + Vector3.down * 0.04f, 0.042f, cuadro);
            MovilTubo(c, "TuboAbajo", caja, dirB, 0.05f, cuadro);
            MovilTubo(c, "Direccion", dirB + (dirB - dirA) * 0.15f, dirA, 0.06f, cuadro);
            for (int s = -1; s <= 1; s += 2)
            {
                var x = Vector3.right * 0.045f * s;
                MovilTubo(c, "Vaina", caja + x, atras + x, 0.026f, cuadro);
                MovilTubo(c, "Tirante", Vector3.Lerp(caja, sillin, 0.8f) + x, atras + x, 0.022f, cuadro);
                MovilTubo(c, "Parrilla", atras + x * 1.6f, new Vector3(0.07f * s, 0.71f, -0.74f), 0.014f, MovilMetal);
            }
            MovilCaja(c, "Portabultos", new Vector3(0, 0.715f, -0.58f), new Vector3(0.15f, 0.018f, 0.40f), MovilMetal);
            MovilTubo(c, "Caño", sillin, sillin + new Vector3(0, 0.07f, -0.012f), 0.03f, MovilMetal);
            MovilBola(c, "Asiento", new Vector3(0, 0.93f, -0.27f), new Vector3(0.19f, 0.075f, 0.30f), MovilCuero);
            v.asiento = MovilVacio(c, "AsientoSpot", new Vector3(0, 1.065f, -0.27f));
            // ruedas
            var rt = MovilRueda(c, "RuedaT", atras, R, 0.028f, 4, MovilMetal);
            // el plato con los pedales
            var plato = MovilVacio(c, "Plato", caja); v.plato = plato;
            MovilDisco(plato, "Corona", new Vector3(0.05f, 0, 0), 0.085f, 0.012f, MovilMetal);
            MovilTubo(plato, "PalancaI", new Vector3(-0.075f, 0, 0), new Vector3(-0.075f, -0.17f, 0), 0.02f, MovilMetal);
            MovilTubo(plato, "PalancaD", new Vector3(0.075f, 0, 0), new Vector3(0.075f, 0.17f, 0), 0.02f, MovilMetal);
            MovilTubo(plato, "Eje", new Vector3(-0.08f, 0, 0), new Vector3(0.08f, 0, 0), 0.03f, MovilMetal);
            MovilCaja(plato, "PedalIzq", new Vector3(-0.135f, -0.17f, 0), new Vector3(0.1f, 0.022f, 0.075f), MovilGoma);
            MovilCaja(plato, "PedalDer", new Vector3(0.135f, 0.17f, 0), new Vector3(0.1f, 0.022f, 0.075f), MovilGoma);
            v.pedalI = MovilVacio(plato, "PedalI", new Vector3(-0.135f, -0.17f, 0)); v.pedalD = MovilVacio(plato, "PedalD", new Vector3(0.135f, 0.17f, 0));
            // el manillar lleva la horquilla, la rueda de adelante y el canasto
            var man = MovilVacio(c, "Manillar", dirA); v.manillar = man;
            Vector3 L(Vector3 mundo) => mundo - dirA;
            for (int s = -1; s <= 1; s += 2)
                MovilTubo(man, "Horquilla", L(dirB) + Vector3.right * 0.05f * s, L(adelante) + Vector3.right * 0.05f * s, 0.028f, cuadro);
            var rd = MovilRueda(man, "RuedaD", L(adelante), R, 0.028f, 4, MovilMetal);
            Vector3 barra = new Vector3(0, 0.15f, -0.03f);
            MovilTubo(man, "Potencia", Vector3.zero, barra, 0.03f, MovilMetal);
            MovilTubo(man, "Barra", barra + Vector3.left * 0.25f, barra + Vector3.right * 0.25f, 0.026f, MovilMetal);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 codo = barra + Vector3.right * 0.25f * s, punta = codo + new Vector3(0.04f * s, 0, -0.20f);
                MovilTubo(man, "Cuerno", codo, punta, 0.026f, MovilMetal);
                MovilBola(man, "Codo", codo, Vector3.one * 0.03f, MovilMetal);
                MovilTubo(man, "Puno", Vector3.Lerp(codo, punta, 0.45f), punta, 0.04f, MovilCuero);
                var spot = MovilVacio(man, s < 0 ? "PunoI" : "PunoD", Vector3.Lerp(codo, punta, 0.72f));
                if (s < 0) v.punoI = spot; else v.punoD = spot;
            }
            MovilBola(man, "Timbre", barra + new Vector3(0.13f, 0.035f, 0), new Vector3(0.06f, 0.045f, 0.06f), MovilMetal);
            // canasto
            Vector3 can = new Vector3(0, 0.02f, 0.25f);
            MovilCaja(man, "CanastoFondo", can + Vector3.down * 0.1f, new Vector3(0.32f, 0.02f, 0.24f), mimbre);
            MovilCaja(man, "CanastoFrente", can + Vector3.forward * 0.12f, new Vector3(0.34f, 0.2f, 0.02f), mimbre);
            MovilCaja(man, "CanastoAtras", can + Vector3.back * 0.12f, new Vector3(0.34f, 0.2f, 0.02f), mimbre);
            MovilCaja(man, "CanastoIzq", can + Vector3.left * 0.16f, new Vector3(0.02f, 0.2f, 0.24f), mimbre);
            MovilCaja(man, "CanastoDer", can + Vector3.right * 0.16f, new Vector3(0.02f, 0.2f, 0.24f), mimbre);
            MovilCaja(man, "CanastoBorde", can + Vector3.up * 0.1f + Vector3.forward * 0.12f, new Vector3(0.36f, 0.025f, 0.035f), MovilCuero);
            MovilTubo(man, "CanastoSoporte", new Vector3(0, -0.06f, 0.03f), can + new Vector3(0, -0.1f, -0.1f), 0.018f, MovilMetal);
            // la pata, del lado izquierdo
            v.pata = MovilTubo(c, "Pata", new Vector3(-0.04f, 0.28f, -0.14f), new Vector3(-0.2f, 0.035f, -0.26f), 0.02f, MovilMetal);
            v.ruedas = new[] { rt, rd }; v.ruedasQueDoblan = new Transform[0];
        }

        // Cuatriciclo: carrocería frambuesa, cubiertas gordas, parrilla atrás con el tanque extra. Mira a +Z.
        static void CuatriDePrimitivas(VehiculoVista v, Transform c)
        {
            var roja = MovilMat("M_MovilCuatri", "#d23c62"); var oscuro = MovilMat("M_MetalDark", "#5c6066"); var faro = MovilMat("M_MovilFaro", "#fff3c4");
            var pistacho = MovilMat("M_MovilBici", "#8fcf6a");
            float R = Vehiculos.Perfil(Vehiculo.Cuatri).Rueda; const float tx = 0.44f, tz = 0.62f, g = 0.10f;
            var ruedas = new List<Transform>(); var doblan = new List<Transform>();
            for (int sz = 1; sz >= -1; sz -= 2)
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    string n = "Rueda" + (sz > 0 ? "Del" : "Tras") + (sx < 0 ? "I" : "D");
                    var r = MovilRueda(c, n, new Vector3(tx * sx, R, tz * sz), R, g, 4, MovilCrema);
                    ruedas.Add(r); if (sz > 0) doblan.Add(r);
                    MovilBola(c, "Guardabarros", new Vector3(tx * sx, R * 2 + 0.07f, tz * sz), new Vector3(0.36f, 0.12f, 0.62f), roja);
                }
            v.ruedas = ruedas.ToArray(); v.ruedasQueDoblan = doblan.ToArray();
            for (int sz = -1; sz <= 1; sz += 2) MovilTubo(c, "Eje", new Vector3(-tx, R, tz * sz), new Vector3(tx, R, tz * sz), 0.05f, oscuro);
            MovilCaja(c, "Chasis", new Vector3(0, 0.37f, 0), new Vector3(0.46f, 0.16f, 1.46f), oscuro);
            MovilBola(c, "Trompa", new Vector3(0, 0.62f, 0.52f), new Vector3(0.6f, 0.34f, 0.74f), roja);
            MovilBola(c, "Tanque", new Vector3(0, 0.68f, 0.1f), new Vector3(0.42f, 0.34f, 0.62f), roja);
            MovilCaja(c, "Cola", new Vector3(0, 0.6f, -0.5f), new Vector3(0.52f, 0.16f, 0.66f), roja);
            MovilPieza(c, "Asiento", PrimitiveType.Capsule, new Vector3(0, 0.76f, -0.26f), new Vector3(0.34f, 0.36f, 0.17f), Quaternion.Euler(90, 0, 0), MovilGoma);
            v.asiento = MovilVacio(c, "AsientoSpot", new Vector3(0, 0.945f, -0.24f));
            MovilBola(c, "Faro", new Vector3(0, 0.7f, 0.86f), new Vector3(0.2f, 0.15f, 0.1f), faro);
            MovilTubo(c, "Paragolpes", new Vector3(-0.3f, 0.44f, 0.96f), new Vector3(0.3f, 0.44f, 0.96f), 0.045f, MovilMetal);
            for (int s = -1; s <= 1; s += 2)
            {
                MovilTubo(c, "ParagolpesBrazo", new Vector3(0.2f * s, 0.44f, 0.96f), new Vector3(0.2f * s, 0.42f, 0.7f), 0.035f, MovilMetal);
                MovilCaja(c, "Estribo", new Vector3(0.33f * s, 0.36f, 0.0f), new Vector3(0.2f, 0.03f, 0.42f), oscuro);
                var pie = MovilVacio(c, s < 0 ? "PedalI" : "PedalD", new Vector3(0.33f * s, 0.385f, 0.04f));
                if (s < 0) v.pedalI = pie; else v.pedalD = pie;
                // la parrilla de atrás
                MovilTubo(c, "ParrillaLargo", new Vector3(0.24f * s, 0.7f, -0.5f), new Vector3(0.24f * s, 0.7f, -0.94f), 0.03f, MovilMetal);
            }
            MovilTubo(c, "ParrillaFin", new Vector3(-0.24f, 0.7f, -0.94f), new Vector3(0.24f, 0.7f, -0.94f), 0.03f, MovilMetal);
            MovilTubo(c, "ParrillaMedio", new Vector3(-0.24f, 0.7f, -0.74f), new Vector3(0.24f, 0.7f, -0.74f), 0.03f, MovilMetal);
            // el tanque extra: por eso la aspiradora carga ×1,5
            MovilPieza(c, "TanqueExtra", PrimitiveType.Cylinder, new Vector3(0, 0.89f, -0.72f), new Vector3(0.36f, 0.17f, 0.36f), Quaternion.identity, MovilCrema);
            MovilPieza(c, "TanqueFaja", PrimitiveType.Cylinder, new Vector3(0, 0.9f, -0.72f), new Vector3(0.375f, 0.035f, 0.375f), Quaternion.identity, pistacho);
            MovilPieza(c, "TanqueTapa", PrimitiveType.Cylinder, new Vector3(0, 1.065f, -0.72f), new Vector3(0.14f, 0.015f, 0.14f), Quaternion.identity, MovilMetal);
            // el manillar
            var man = MovilVacio(c, "Manillar", new Vector3(0, 1.0f, 0.34f)); v.manillar = man;
            MovilTubo(man, "Columna", new Vector3(0, -0.32f, 0.1f), new Vector3(0, 0.04f, 0), 0.045f, oscuro);
            Vector3 barra = new Vector3(0, 0.05f, -0.02f);
            MovilTubo(man, "Barra", barra + Vector3.left * 0.36f, barra + Vector3.right * 0.36f, 0.035f, MovilMetal);
            MovilCaja(man, "Tablero", barra + new Vector3(0, 0.02f, 0.04f), new Vector3(0.16f, 0.07f, 0.09f), oscuro);
            for (int s = -1; s <= 1; s += 2)
            {
                MovilTubo(man, "Puno", barra + Vector3.right * 0.24f * s, barra + Vector3.right * 0.37f * s, 0.05f, MovilGoma);
                var spot = MovilVacio(man, s < 0 ? "PunoI" : "PunoD", barra + Vector3.right * 0.31f * s);
                if (s < 0) v.punoI = spot; else v.punoD = spot;
            }
        }

        // Los clips que trae un modelo con esqueleto.
        static AnimationClip[] ClipsDe(string modelo)
        {
            var clips = new List<AnimationClip>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(Models + modelo + ".fbx")) if (o is AnimationClip c && !c.name.StartsWith("__")) clips.Add(c);
            return clips.ToArray();
        }

        // El cuerpo del jugador (CuerpoVista.cs): Rasta.fbx (rasta.py), con sus huesos y sus clips, y lo que lleva en las manos.
        static CuerpoVista BuildCuerpo()
        {
            var root = new GameObject("CuerpoJugador");
            var cv = root.AddComponent<CuerpoVista>();
            var pf = Prefab(Models + "Rasta.fbx", "Placeholder");
            if (!pf) { Debug.LogWarning("[Cosecha] Cuerpo del jugador: no está Rasta.fbx"); return cv; }
            var m = (GameObject)PrefabUtility.InstantiatePrefab(pf, root.transform);
            PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            m.transform.localPosition = Vector3.zero;
            cv.modelo = m.transform;
            cv.clips = ClipsDe("Rasta");
            var vc = Prefab(Models + "Aspiradora.fbx", "M_Casing");
            if (vc)
            {
                var a = (GameObject)PrefabUtility.InstantiatePrefab(vc, root.transform);
                PrefabUtility.UnpackPrefabInstance(a, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                cv.aspiradora = a.transform;
            }
            // en tercera persona la manguera y la gomera también se ven en la mano (tanda 2 de la mascota)
            var mg = Prefab(Models + "Manguera.fbx", "M_MangueraCuerpo");
            if (mg)
            {
                var a = (GameObject)PrefabUtility.InstantiatePrefab(mg, root.transform);
                PrefabUtility.UnpackPrefabInstance(a, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                cv.manguera = a.transform;
            }
            var gm = Prefab(Models + "Gomera.fbx", "M_GomeraMadera");
            if (gm)
            {
                var a = (GameObject)PrefabUtility.InstantiatePrefab(gm, root.transform);
                PrefabUtility.UnpackPrefabInstance(a, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                cv.gomera = a.transform;
                cv.gomaI = Goma("GomaI", a.transform, ViewModel.AnchoGoma); cv.gomaD = Goma("GomaD", a.transform, ViewModel.AnchoGoma);
            }
            var po = Prefab(Models + "Porro.fbx", "M_Porro_Papel");
            if (po)
            {
                var a = (GameObject)PrefabUtility.InstantiatePrefab(po, root.transform);
                PrefabUtility.UnpackPrefabInstance(a, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                cv.porro = a.transform;
            }
            foreach (var r in root.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.On; r.lightProbeUsage = LightProbeUsage.Off; }
            Debug.Log($"[Cosecha] Cuerpo del jugador: Rasta.fbx con {cv.clips.Length} clips");
            return cv;
        }

        // El acoplado del cuatri: Acoplado.fbx (vehiculos.py, «ACOPLADO»). El portón viene suelto y acá se cuelga de la caja.
        static AcopladoVista BuildAcoplado(Transform root, VehiculoVista cuatri)
        {
            var pf = Prefab(Models + "Acoplado.fbx", "Placeholder");
            if (!pf) { Debug.LogError("[Cosecha] Falta Acoplado.fbx (cosecha-assets/blender/vehiculos.py only=acoplado)"); return null; }
            var go = new GameObject("Acoplado"); go.transform.SetParent(root, false);
            var v = go.AddComponent<AcopladoVista>();
            var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0, Acoplado.Alto * 0.5f, Acoplado.Atras); bc.size = new Vector3(Acoplado.Ancho, Acoplado.Alto, Acoplado.Largo);
            v.choque = bc;
            var cuerpo = new GameObject("Cuerpo").transform; cuerpo.SetParent(go.transform, false); v.cuerpo = cuerpo;
            var m = (GameObject)PrefabUtility.InstantiatePrefab(pf, cuerpo);
            PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            m.transform.localPosition = Vector3.zero;
            Transform F(string n) => PlantField.FindDeep(m.transform, n);
            var frente = F("Frente");
            if (frente) { Vector3 d = frente.position - cuerpo.position; d.y = 0; if (d.sqrMagnitude > 1e-4f) m.transform.RotateAround(cuerpo.position, Vector3.up, Vector3.SignedAngle(d, cuerpo.forward, Vector3.up)); }
            v.caja = F("Caja"); v.porton = F("Porton"); v.carga = F("Carga");
            v.porton.SetParent(v.caja, true); v.carga.SetParent(v.caja, true);
            v.ruedas = new[] { F("Rueda_I"), F("Rueda_D") };
            v.relleno = MaterialLibrary.Get("M_AcopladoMonton");
            foreach (var r in m.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
            cuatri.Estacionar(cuatri.transform.position, Vehiculos.LugarRumbo, false); v.Enderezar(cuatri);
            var bocha = F("Enganche").position; var atras = cuatri.transform.TransformPoint(new Vector3(0, bocha.y - cuatri.transform.position.y, -Acoplado.Enganche));
            Debug.Log($"[Cosecha] Acoplado: la bocha a {Vector3.Distance(bocha, atras):0.000} m del enganche del cuatri");
            return v;
        }

        // El lugar de cada parcela para dejar los vehículos (Bahias.cs): dos troncos en el fondo y un cartel. La tierra la pinta el terreno.
        static GameObject[] BuildBahias(Transform root)
        {
            var l = new GameObject[Bahias.Cuantas];
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Cosecha/UI/Crema/DynaPuff-700.ttf");
            for (int i = 0; i < l.Length; i++)
            {
                int c = i + Bahias.Primera; var r = Bahias.Planta(c); float lado = Bahias.Lado(c);
                var t = new GameObject("Bahia" + (c + 1)).transform; t.SetParent(root, false); l[i] = t.gameObject;
                float fondo = r.center.x + lado * (Bahias.Ancho / 2 - 0.12f);
                Vector3 P(float x, float z, float y) => new Vector3(x, GroundShape.Height(x, z) + y, z);
                foreach (float dz in new[] { -2.3f, 2.3f })
                {
                    Vector3 a = P(fondo, r.center.y + dz - 1.35f, 0.13f), b = P(fondo, r.center.y + dz + 1.35f, 0.13f);
                    var tr = CajaPueblo(t, "Tronco", (a + b) / 2, new Vector3(0.3f, (b - a).magnitude / 2, 0.3f), "M_Pueblo_Madera", PrimitiveType.Cylinder);
                    tr.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (b - a).normalized);
                }
                // el cartel, entre los dos troncos y mirando al camino
                var k = new GameObject("Cartel").transform; k.SetParent(t, false);
                k.SetPositionAndRotation(P(fondo + lado * 0.1f, r.center.y, 0), Quaternion.Euler(0, lado * 90f, 0));   // -z local mira al camino
                CajaPueblo(k, "Poste", new Vector3(0, 0.75f, 0.05f), new Vector3(0.11f, 1.7f, 0.11f), "M_Pueblo_Madera");
                CajaPueblo(k, "Marco", new Vector3(0, 1.55f, 0), new Vector3(1.86f, 0.56f, 0.06f), "M_Pueblo_Madera");
                CajaPueblo(k, "Tabla", new Vector3(0, 1.55f, -0.02f), new Vector3(1.74f, 0.44f, 0.06f), "M_Pueblo_Cartel_Taller");
                if (!font) continue;
                var go = new GameObject("Texto"); go.transform.SetParent(k, false); go.transform.localPosition = new Vector3(0, 1.555f, -0.056f);
                var tm = go.AddComponent<TextMesh>();
                tm.font = font; tm.fontSize = 96; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = PuebloVista.Crema;
                var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = TextoMaterial(font, "M_TextoPueblo"); mr.shadowCastingMode = ShadowCastingMode.Off;
                PuebloVista.Escribir(tm, "Estacionamiento", 0.024f, 1.6f);
            }
            return l;
        }

        // Un bicicletero al lado de donde queda la bici: está desde el principio, para que se vea dónde van.
        static void BuildEstacionamiento(Transform lugarBici)
        {
            var e = new GameObject("Bicicletero").transform; e.SetParent(lugarBici, false);
            e.localPosition = new Vector3(-0.47f, 0, 0.05f);
            Vector3 a = new Vector3(0, -0.05f, -0.34f), b = new Vector3(0, 0.74f, -0.34f), c2 = new Vector3(0, 0.74f, 0.34f), d = new Vector3(0, -0.05f, 0.34f);
            MovilTubo(e, "PataA", a, b, 0.045f, MovilMetal); MovilTubo(e, "Travesaño", b, c2, 0.045f, MovilMetal); MovilTubo(e, "PataB", c2, d, 0.045f, MovilMetal);
            MovilBola(e, "CodoA", b, Vector3.one * 0.05f, MovilMetal); MovilBola(e, "CodoB", c2, Vector3.one * 0.05f, MovilMetal);
        }
    }
}
