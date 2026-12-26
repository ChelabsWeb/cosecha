// Línea hongos (25/12): la galería de hongos, 95 m abajo del costado del club, colgada de la misma raíz que la cueva.
// CuevaHongos.fbx (cueva_hongos.py) trae el tramo nuevo del pozo, la sala, los hongos gigantes, los charcos y la
// reja. Acá se agujerea el piso de las macetas donde pasa la jaula, se le pone el marco y la reja, se corta la
// roca en trozos con choque y se arman las luces.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cosecha.EditorTools
{
    public static partial class SceneBuilder
    {
        const float HoyoMedio = Cueva.Lado / 2;          // media boca del agujero: lo que mide la reja
        const float MarcoAncho = 0.7f;                   // la chapa que tapa el corte desparejo del piso

        static HongosVista BuildHongos(CuevaVista cueva, Game game)
        {
            if (!cueva) return null;
            var pf = Prefab(Models + "CuevaHongos.fbx", "M_CuevaRoca");
            if (!pf) { Debug.LogWarning("[Cosecha] Falta CuevaHongos.fbx: no hay galería de hongos"); return null; }
            var root = cueva.transform;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, root);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = "Hongos"; go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity;
            var vista = go.AddComponent<HongosVista>();
            vista.suelo = cueva.suelo;
            Transform F(string n) => PlantField.FindDeep(go.transform, n);

            // --- el agujero del pozo en el piso de las macetas, con su marco de chapa
            int quitados = AgujeroDelPozo(root, go.transform);
            var reja = new[] { F("RejaIzq"), F("RejaDer") };
            var metal = reja[0] && reja[0].GetComponent<Renderer>() ? reja[0].GetComponent<Renderer>().sharedMaterial : MaterialLibrary.Get("M_CuevaMetal");
            // la chapa del marco: el metal de la reja, oscuro (los cubos no traen color pintado y saldrían blancos)
            var chapa = metal;
            if (metal)
            {
                chapa = new Material(metal) { name = "M_HongosMarco" };
                chapa.SetColor("_BaseColor", new Color(0.17f, 0.16f, 0.16f)); chapa.SetFloat("_VertexColorStrength", 0);
                SaveAsset(chapa, $"{Gen}/M_HongosMarco.mat");
            }
            var marco = new GameObject("MarcoReja").transform; marco.SetParent(go.transform, false);
            marco.localPosition = new Vector3(0, -Cueva.Hondo, 0);
            float a = HoyoMedio, b = HoyoMedio + MarcoAncho, m = (a + b) / 2, alto = 0.04f;
            void Chapa(string n, Vector3 centro, Vector3 medida)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube); c.name = n; c.transform.SetParent(marco, false);
                c.transform.localPosition = centro; c.transform.localScale = medida;
                var r = c.GetComponent<MeshRenderer>(); r.sharedMaterial = chapa; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            }
            Chapa("MarcoA", new Vector3(m, 0, 0), new Vector3(MarcoAncho, alto, 2 * b));
            Chapa("MarcoB", new Vector3(-m, 0, 0), new Vector3(MarcoAncho, alto, 2 * b));
            Chapa("MarcoC", new Vector3(0, 0, m), new Vector3(2 * a, alto, MarcoAncho));
            Chapa("MarcoD", new Vector3(0, 0, -m), new Vector3(2 * a, alto, MarcoAncho));

            // --- la reja: dos hojas que cuelgan hacia el pozo cuando pasa la jaula (giran como las tapas de arriba, al revés)
            var choques = new List<Collider>();
            float Signo(Transform t)
            {
                var mf = t ? t.GetComponent<MeshFilter>() : null;
                if (!mf || !mf.sharedMesh) return 1;
                var bd = mf.sharedMesh.bounds;
                var bc = t.gameObject.AddComponent<BoxCollider>(); bc.center = bd.center; bc.size = bd.size;
                choques.Add(bc);
                return Mathf.Sign(bd.center.x);
            }
            vista.rejaIzq = reja[0]; vista.rejaDer = reja[1];
            vista.signoIzq = Signo(reja[0]); vista.signoDer = Signo(reja[1]);
            vista.rejaChoque = choques.ToArray();

            // --- la roca y el piso, en trozos con choque
            int trozos = 0;
            foreach (var n in new[] { "HongosRoca", "HongosPiso" }) { var t = F(n); if (t) trozos += Trocear(t, 8f, 12f); }
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                var mf = t.GetComponent<MeshFilter>();
                if (!mf || !mf.sharedMesh || t.GetComponent<Collider>()) continue;
                bool pie = t.name.StartsWith("HongoGigantes_") && t.name.Contains("Pie");
                if (pie || t.name.StartsWith("Estalagmitas_") || t.name == "TableroHongos") t.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }

            // --- lo que brilla: los sombreros de los gigantes y el agua de los charcos
            void Emite(string n, Color c, float rim)
            {
                var mat = MaterialLibrary.Get(n);
                if (!mat) { Debug.LogWarning("[Cosecha] Hongos: falta el material " + n); return; }
                mat.SetColor("_EmissionColor", c); mat.SetFloat("_RimStrength", rim); EditorUtility.SetDirty(mat);
            }
            Emite("M_HongosSombreroA", new Color(0.13f, 0.56f, 0.5f), 0.7f);
            Emite("M_HongosSombreroB", new Color(0.16f, 0.36f, 0.74f), 0.7f);
            Emite("M_HongosSombreroC", new Color(0.4f, 0.26f, 0.7f), 0.7f);
            Emite("M_HongosCharco", new Color(0.1f, 0.5f, 0.45f), 0.2f);

            // --- las luces: una por empty (arrancan apagadas; HongosVista las prende al bajar)
            var luces = new List<Light>();
            void Luz(Transform e, Color c, float range, float intensity)
            {
                var l = new GameObject(e.name).AddComponent<Light>(); l.transform.SetParent(go.transform, false); l.transform.position = e.position;
                l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None; l.enabled = false;
                luces.Add(l);
            }
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (t.GetComponent<MeshFilter>() || t.GetComponent<Light>()) continue;
                if (n.StartsWith("LuzGaleria"))
                    Luz(t, n.EndsWith("_B") ? new Color(0.3f, 0.55f, 1f) : n.EndsWith("_C") ? new Color(0.62f, 0.42f, 1f) : new Color(0.25f, 0.92f, 0.8f), 13f, 2.6f);
                else if (n.StartsWith("LuzCharco")) Luz(t, new Color(0.25f, 1f, 0.85f), 5.5f, 1.6f);
                else if (n.StartsWith("LuzPozoHongos")) Luz(t, new Color(0.35f, 0.82f, 0.95f), 7.5f, 1.5f);
            }
            vista.luces = luces.ToArray();
            vista.lucesBase = new float[luces.Count];
            for (int i = 0; i < luces.Count; i++) vista.lucesBase[i] = luces[i].intensity;
            vista.tableroSpot = F("TableroHongosSpot");
            BuildCultivo(vista, go.transform, game);

            Debug.Log($"[Cosecha] Hongos: {trozos} trozos de roca y piso, {quitados} triángulos menos en el piso de las macetas, {luces.Count} luces, reja {vista.signoIzq}/{vista.signoDer}, tablero {(vista.tableroSpot ? "sí" : "no")}");
            return vista;
        }

        // ------------------------------------------------------------------ el cultivo (Hongos.cs)
        // El centro de la zona de cada especie, medido desde el pozo (x a la derecha, z hacia el campo): dos filas de
        // tres a los lados del pasillo del medio. Son las mismas de cueva_hongos.py (ZONAS_UNITY): ahí no hay gigantes.
        static readonly Vector2[] ZonaHongos =
        {
            new Vector2(-1.5f, 13.6f), new Vector2(8f, 13.6f), new Vector2(17.5f, 13.6f),
            new Vector2(17.5f, 22.4f), new Vector2(8f, 22.4f), new Vector2(-1.5f, 22.4f),
        };
        // Los cuatro canteros de una zona (2,4 × 1,2 m cada uno), con un pasillo de 90 cm entre ellos.
        // A tamaño 1 el Rey del Sótano (0,69 m) no entra de a 12 en un cantero: va más chico. Los demás, como vienen.
        static readonly float[] EscalaHongo = { 1f, 1f, 1f, 0.92f, 1f, 0.66f };
        static readonly Vector2[] CanteroEn = { new Vector2(-1.65f, -1.05f), new Vector2(1.65f, -1.05f), new Vector2(-1.65f, 1.05f), new Vector2(1.65f, 1.05f) };

        static void BuildCultivo(HongosVista vista, Transform go, Game game)
        {
            var cpf = Prefab(Models + "Cantero.fbx", "M_CuevaMadera");
            var tpf = Prefab(Models + "Tronco_Hongos.fbx", "M_CuevaMadera");
            var hpf = new GameObject[Hongos.Especies];
            for (int e = 0; e < Hongos.Especies; e++)
            {
                hpf[e] = Prefab(Models + $"Hongo_{Hongos.Claves[e]}.fbx", "M_CuevaHongoPie");
                if (!hpf[e]) Debug.LogWarning($"[Cosecha] Falta Hongo_{Hongos.Claves[e]}.fbx: va uno de bolitas");
            }
            if (!cpf || !tpf) Debug.LogWarning("[Cosecha] Falta Cantero.fbx o Tronco_Hongos.fbx: van cajones lisos");
            var madera = MaterialLibrary.Get("M_CuevaMadera");

            // lo que brilla de cada hongo, y un poco de luz propia en el resto para que se lean a oscuras
            void Emite(string n, Color c, float rim)
            {
                var mat = MaterialLibrary.Get(n);
                if (!mat) return;
                mat.SetColor("_EmissionColor", c); mat.SetFloat("_RimStrength", rim); EditorUtility.SetDirty(mat);
            }
            // (los M_Glow_* tienen su luz en MaterialLibrary, bloque «hongos»)
            Emite("M_Hongo_champi", new Color(0.16f, 0.15f, 0.12f), 0.5f);
            Emite("M_Hongo_oreja", new Color(0.2f, 0.1f, 0.03f), 0.5f);
            Emite("M_Hongo_sombrero", new Color(0.2f, 0.04f, 0.03f), 0.5f);
            Emite("M_Hongo_melena", new Color(0.17f, 0.16f, 0.14f), 0.5f);
            Emite("M_Hongo_rey", new Color(0.22f, 0.16f, 0.04f), 0.6f);
            Emite("M_HongoPie", new Color(0.1f, 0.1f, 0.09f), 0.4f);
            Emite("M_Tronco_Musgo", new Color(0.03f, 0.07f, 0.02f), 0.3f);
            // el dorado: todo el hongo de oro
            var baseOro = MaterialLibrary.Get("M_Hongo_rey") ?? MaterialLibrary.Get("M_CuevaHongo");
            if (baseOro)
            {
                var oro = new Material(baseOro) { name = "M_HongoDorado" };
                oro.SetColor("_BaseColor", new Color(1f, 0.8f, 0.22f)); oro.SetColor("_EmissionColor", new Color(0.8f, 0.5f, 0.06f)); oro.SetFloat("_RimStrength", 0.9f);
                SaveAsset(oro, $"{Gen}/M_HongoDorado.mat");
                vista.oro = oro;
            }

            var raiz = new GameObject("Cultivo").transform; raiz.SetParent(go, false);
            raiz.localPosition = new Vector3(0, -Cueva.HondoHongos, 0);
            vista.canteros = new GameObject[Hongos.Especies * Hongos.CanterosMax];
            vista.hongo = new Transform[Hongos.Total]; vista.hongoRend = new Renderer[Hongos.Total];
            var rnd = new System.Random(5);
            float Azar(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

            GameObject Poner(GameObject pf, Transform padre, Vector3 en, float giro, string nombre)
            {
                var o = (GameObject)PrefabUtility.InstantiatePrefab(pf, padre);
                PrefabUtility.UnpackPrefabInstance(o, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                o.name = nombre; o.transform.localPosition = en; o.transform.localRotation = Quaternion.Euler(0, giro, 0) * pf.transform.localRotation;
                return o;
            }
            GameObject Caja(Transform padre, string nombre, Vector3 centro, Vector3 medida, Material m)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube); c.name = nombre; Object.DestroyImmediate(c.GetComponent<Collider>());
                c.transform.SetParent(padre, false); c.transform.localPosition = centro; c.transform.localScale = medida;
                c.GetComponent<MeshRenderer>().sharedMaterial = m;
                return c;
            }
            void Choque(Transform t, Vector3 centro, Vector3 medida) { var bc = t.gameObject.AddComponent<BoxCollider>(); bc.center = centro; bc.size = medida; }

            int hechos = 0, deBolitas = 0;
            for (int e = 0; e < Hongos.Especies; e++)
                for (int c = 0; c < Hongos.CanterosMax; c++)
                {
                    var grupo = new GameObject($"Cantero_{Hongos.Claves[e]}_{c}").transform; grupo.SetParent(raiz, false);
                    grupo.localPosition = new Vector3(ZonaHongos[e].x + CanteroEn[c].x, 0, ZonaHongos[e].y + CanteroEn[c].y);
                    vista.canteros[e * Hongos.CanterosMax + c] = grupo.gameObject;
                    var slots = new List<Transform>();
                    if (e == 2 && tpf)
                    {
                        // la Oreja de Gordo crece en troncos: dos por «cantero», de a seis orejas cada uno
                        for (int t = 0; t < 2; t++)
                        {
                            float z = t == 0 ? -0.5f : 0.5f;
                            var tr = Poner(tpf, grupo, new Vector3(Azar(-0.08f, 0.08f), 0, z), (t == 0 ? 0 : 180) + Azar(-5f, 5f), "Tronco" + t);
                            Choque(grupo, new Vector3(0, 0.27f, z), new Vector3(2.04f, 0.5f, 0.5f));
                            for (int k = 0; k < 6; k++) { var s = PlantField.FindDeep(tr.transform, "HongoSlot_" + k); if (s) slots.Add(s); }
                        }
                    }
                    else if (cpf)
                    {
                        var ca = Poner(cpf, grupo, Vector3.zero, c % 2 == 0 ? 0 : 180, "Cajon");
                        Choque(grupo, new Vector3(0, 0.18f, 0), new Vector3(2.42f, 0.36f, 1.22f));
                        for (int k = 0; k < Hongos.PorCantero; k++) { var s = PlantField.FindDeep(ca.transform, "HongoSlot_" + k); if (s) slots.Add(s); }
                    }
                    else
                    {
                        Caja(grupo, "Cajon", new Vector3(0, 0.11f, 0), new Vector3(2.4f, 0.22f, 1.2f), madera);
                        Choque(grupo, new Vector3(0, 0.11f, 0), new Vector3(2.4f, 0.22f, 1.2f));
                    }
                    for (int k = 0; k < Hongos.PorCantero; k++)
                    {
                        int i = Cultivo.Indice(e, c, k);
                        Transform h;
                        if (hpf[e])
                        {
                            var o = (GameObject)PrefabUtility.InstantiatePrefab(hpf[e], k < slots.Count ? slots[k] : grupo);
                            PrefabUtility.UnpackPrefabInstance(o, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                            h = o.transform;
                            if (k >= slots.Count) h.localPosition = new Vector3(-1f + (k % 6) * 0.4f, 0.22f, k < 6 ? -0.3f : 0.3f);
                        }
                        else
                        {
                            // sin el modelo: un pie y un sombrero de bolitas, del color de la especie
                            h = new GameObject("HongoProvisorio").transform; h.SetParent(grupo, false);
                            h.localPosition = k < slots.Count ? grupo.InverseTransformPoint(slots[k].position) : new Vector3(-1f + (k % 6) * 0.4f, 0.22f, k < 6 ? -0.3f : 0.3f);
                            var m = new Material(MaterialLibrary.Get("M_CuevaHongo")) { name = "M_HongoProvisorio_" + Hongos.Claves[e] };
                            m.SetColor("_BaseColor", Hongos.Colores[e]); m.SetColor("_EmissionColor", Hongos.Colores[e] * 0.35f);
                            if (k == 0 && c == 0) SaveAsset(m, $"{Gen}/M_HongoProvisorio_{Hongos.Claves[e]}.mat"); else m = AssetDatabase.LoadAssetAtPath<Material>($"{Gen}/M_HongoProvisorio_{Hongos.Claves[e]}.mat");
                            var pie = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(pie.GetComponent<Collider>());
                            pie.transform.SetParent(h, false); pie.transform.localPosition = new Vector3(0, 0.12f, 0); pie.transform.localScale = new Vector3(0.07f, 0.12f, 0.07f);
                            pie.GetComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Get("M_CuevaHongoPie");
                            var som = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(som.GetComponent<Collider>());
                            som.transform.SetParent(h, false); som.transform.localPosition = new Vector3(0, 0.26f, 0); som.transform.localScale = new Vector3(0.3f, 0.16f, 0.3f);
                            som.GetComponent<MeshRenderer>().sharedMaterial = m;
                            deBolitas++;
                        }
                        h.SetParent(grupo, true);
                        h.name = $"Hongo_{Hongos.Claves[e]}_{c}_{k}";
                        h.localScale *= EscalaHongo[e] * Azar(0.86f, 1.14f);
                        vista.hongo[i] = h; vista.hongoRend[i] = h.GetComponentInChildren<Renderer>();
                        hechos++;
                    }
                }
            foreach (var r in raiz.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; }

            // --- un cartelito por zona, del lado del pasillo del medio
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Cosecha/UI/Crema/DynaPuff-600.ttf");
            // la tabla: madera oscura (los cubos no traen color pintado y saldrían blancos)
            var tabla = madera;
            if (madera)
            {
                tabla = new Material(madera) { name = "M_HongosCartel" };
                tabla.SetColor("_BaseColor", new Color(0.3f, 0.21f, 0.14f)); tabla.SetFloat("_VertexColorStrength", 0); tabla.SetColor("_EmissionColor", new Color(0.05f, 0.035f, 0.02f));
                SaveAsset(tabla, $"{Gen}/M_HongosCartel.mat");
            }
            vista.carteles = new TextMesh[Hongos.Especies];
            for (int e = 0; e < Hongos.Especies; e++)
            {
                var cartel = new GameObject("Cartel_" + Hongos.Claves[e]).transform; cartel.SetParent(raiz, false);
                cartel.localPosition = new Vector3(ZonaHongos[e].x, 0, ZonaHongos[e].y - 2.55f);   // del lado del pozo: lo leés al llegar
                cartel.localRotation = Quaternion.identity;
                Caja(cartel, "Poste", new Vector3(0, 0.45f, 0), new Vector3(0.07f, 0.9f, 0.07f), tabla).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                Caja(cartel, "Tabla", new Vector3(0, 1.02f, 0), new Vector3(1.75f, 0.46f, 0.045f), tabla).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                if (!font) continue;
                var tx = new GameObject("Letras"); tx.transform.SetParent(cartel, false); tx.transform.localPosition = new Vector3(0, 1.02f, -0.03f);
                var tm = tx.AddComponent<TextMesh>();
                tm.font = font; tm.fontSize = 64; tm.characterSize = 0.017f; tm.lineSpacing = 0.9f;
                tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
                tm.color = new Color(0.93f, 0.94f, 0.88f); tm.text = Hongos.Nombres[e];
                var mr = tx.GetComponent<MeshRenderer>(); mr.sharedMaterial = TextoMaterial(font, "M_TextoTiza"); mr.shadowCastingMode = ShadowCastingMode.Off;
                vista.carteles[e] = tm;
            }

            // --- la canasta, en la mano (hija de la cámara, en la capa de la primera persona)
            var kpf = Prefab(Models + "Canasta.fbx", "M_CuevaMadera");
            var camT = game && game.viewModel ? game.viewModel.transform.parent : null;
            if (kpf && camT)
            {
                var mano = new GameObject("CanastaMano").transform; mano.SetParent(camT, false);
                mano.localPosition = new Vector3(0.36f, -0.1f, 0.62f); mano.localRotation = Quaternion.Euler(-24f, -14f, 5f); mano.localScale = Vector3.one * 0.7f;
                var k = Poner(kpf, mano, Vector3.zero, 0, "Canasta");
                Emite("M_Canasta_Mimbre", new Color(0.08f, 0.055f, 0.03f), 0.35f);
                var fondo = PlantField.FindDeep(k.transform, "Canasta_Fondo"); var boca = PlantField.FindDeep(k.transform, "Canasta_Boca");
                var colmo = new List<Transform>();
                // lo que asoma: hongos chiquitos que se van apilando del fondo a la boca
                Vector3 f = fondo ? mano.InverseTransformPoint(fondo.position) : new Vector3(0, -0.38f, 0), b = boca ? mano.InverseTransformPoint(boca.position) : new Vector3(0, -0.2f, 0);
                for (int n = 0; n < 8; n++)
                {
                    int e = n % Hongos.Especies; if (!hpf[e]) continue;
                    float u = n / 7f, a = n * 2.4f, r = 0.05f + 0.07f * ((n * 7) % 3) / 2f;
                    var o = Poner(hpf[e], mano, Vector3.Lerp(f, b, 0.35f + 0.75f * u) + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r * 0.8f), n * 67f, "Colmo" + n);
                    o.transform.localRotation = Quaternion.Euler(Azar(-35f, 35f), n * 67f, Azar(-35f, 35f)) * hpf[e].transform.localRotation;
                    o.transform.localScale = hpf[e].transform.localScale * (e == 5 ? 0.22f : 0.34f);
                    o.SetActive(false);
                    colmo.Add(o.transform);
                }
                foreach (var r in mano.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; }
                SetLayer(mano.gameObject, ViewModelLayer);
                vista.canasta = mano; vista.colmo = colmo.ToArray();
            }
            else Debug.LogWarning("[Cosecha] Falta Canasta.fbx (o la cámara): no hay canasta en la mano");
            Debug.Log($"[Cosecha] Cultivo de hongos: {hechos} hongos en {vista.canteros.Length} canteros ({deBolitas} de bolitas), dorado {(vista.oro ? "sí" : "no")}, canasta {(vista.canasta ? "sí" : "no")}");
        }

        // Saca del piso de las macetas los triángulos que tocan la boca del pozo (los que están planos a esa altura y
        // tienen algún vértice adentro del cuadrado de la reja). No mira nombres: lo que la cueva ponga ahí, se abre.
        static int AgujeroDelPozo(Transform raiz, Transform mio)
        {
            int total = 0;
            foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh || mf.transform.IsChildOf(mio)) continue;
                var col = mf.GetComponent<MeshCollider>();
                if (!col) continue;                       // solo lo que se pisa
                var malla = mf.sharedMesh; var v = malla.vertices; var tri = malla.triangles;
                var loc = new Vector3[v.Length];
                bool cerca = false;
                for (int i = 0; i < v.Length; i++)
                {
                    loc[i] = raiz.InverseTransformPoint(mf.transform.TransformPoint(v[i]));
                    if (Mathf.Abs(loc[i].y + Cueva.Hondo) < 0.2f && Mathf.Abs(loc[i].x) < HoyoMedio && Mathf.Abs(loc[i].z) < HoyoMedio) cerca = true;
                }
                if (!cerca) continue;
                var queda = new List<int>(tri.Length);
                int fuera = 0;
                for (int i = 0; i < tri.Length; i += 3)
                {
                    bool plano = true, toca = false;
                    for (int j = 0; j < 3; j++)
                    {
                        var p = loc[tri[i + j]];
                        if (Mathf.Abs(p.y + Cueva.Hondo) >= 0.2f) plano = false;
                        if (Mathf.Abs(p.x) < HoyoMedio && Mathf.Abs(p.z) < HoyoMedio) toca = true;
                    }
                    if (plano && toca) { fuera++; continue; }
                    queda.Add(tri[i]); queda.Add(tri[i + 1]); queda.Add(tri[i + 2]);
                }
                if (fuera == 0) continue;
                var nueva = Object.Instantiate(malla); nueva.name = malla.name + "_Pozo";
                nueva.SetTriangles(queda, 0); nueva.RecalculateBounds();
                SaveAsset(nueva, $"{Gen}/Hongos_Pozo_{mf.name}.asset");
                mf.sharedMesh = nueva; col.sharedMesh = nueva;
                total += fuera;
            }
            if (total == 0) Debug.LogWarning("[Cosecha] Hongos: no encontré piso que abrir en la boca del pozo de las macetas");
            return total;
        }
    }
}
