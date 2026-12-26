// Campo de plantas: 6 corrales de 256 plantas (ver Corrales). Solo se ven y se cosechan las compradas.
// Cada planta: modelo sin cogollos + cogollos instanciados en sus BudSlot_N.
// Las de los corrales se dibujan por tandas con instancing de GPU (CampoGpu.cs); las de la cueva, con sus MeshRenderer.
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public sealed class Plant
    {
        public Transform root;
        public Transform[] slots;
        public Transform[] buds;          // uno por slot
        public Renderer[] budRenderers;
        public float x, z, yaw, scale;
        public float g = 1, pop, tug, sx, sz;
        public object res;                // null, "P" (jugador) o un empleado
        public bool gold;
        public bool arco;                 // el dorado de esta vez es multicolor (vale ×20; gold también queda en true)
        public int moho;                  // en la cueva: los cogollos con moho, un bit por slot (Humedad.cs)
        public float moja;                // segundos que le quedan mojada (Riego): rebrota al doble
        public Transform charco;          // la tierra mojada al pie (se arma en tiempo de juego)
        public int raza;                  // índice en Razas (= su corral)
        public int k;                     // orden dentro del corral (0..255): se compran de a dos surcos, en ese orden
        public int gpu = -1;              // su lugar en CampoGpu (-1 = la dibujan sus MeshRenderer)
        public bool premio;               // sale dorada seguro la próxima vez que madure (Barrido: corral barrido)
        public int maceta = -1;           // en la cueva: su maceta (0..14, Macetas.cs); -1 = en un corral de arriba
        public Vector3 Top => slots.Length > 0 ? slots[0].position : root.position + Vector3.up;
        public Vector3 SlotPos(int i) => slots[Mathf.Min(i, slots.Length - 1)].position + (i >= slots.Length ? Vector3.up * 0.08f : Vector3.zero);
    }

    public sealed class PlantField : MonoBehaviour
    {
        public GameObject[] plantPrefabs;
        public GameObject budPrefab;
        public GameObject colaPrefab;
        public Material budMaterial, goldMaterial, mohoMaterial;
        public Material charcoMaterial;      // tierra mojada al pie de la planta regada
        [Tooltip("Uno por raza (Razas.Count). Si faltan, se usan budPrefab / colaPrefab / budMaterial.")]
        public GameObject[] budPrefabsRaza, colaPrefabsRaza;
        public Material[] budMaterialsRaza;
        public int seed = 5;

        public readonly List<Plant> all = new List<Plant>();      // las 1.536
        public readonly List<Plant> plants = new List<Plant>();   // las compradas: las únicas que crecen y se cosechan
        public readonly List<Plant> cueva = new List<Plant>();    // las 15 de las macetas de abajo
        public readonly List<Plant> cuevaActivas = new List<Plant>();   // las que tienen lámpara y raza
        MaterialPropertyBlock mpb;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        // Sortea si el cogollo de arriba sale especial (Economy.Brote): dorado o multicolor.
        public static void Brotar(Plant p, GameState S, float r) { int e = Economy.Brote(S, r); p.gold = e > 0; p.arco = e == 2; }

        // El material del multicolor: el del dorado, con el color dando la vuelta al arcoíris (lo comparten las plantas
        // y los cogollos sueltos, así cambian todos a la vez).
        Material arcoMat;
        public Material ArcoMaterial { get { if (!arcoMat && goldMaterial) arcoMat = new Material(goldMaterial) { name = "M_BudArco" }; return arcoMat; } }
        public static Color ArcoColor(float t) => Color.HSVToRGB(Mathf.Repeat(t * 0.55f, 1f), 0.72f, 1f);

        public void Build()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var c = transform.GetChild(i).gameObject;
                if (!c.name.StartsWith("Planta_")) continue;      // las macetas de la cueva también cuelgan de acá
                if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
            }
            var reloj = System.Diagnostics.Stopwatch.StartNew();
            plants.Clear(); all.Clear();
            var rnd = new System.Random(seed);
            float R() => (float)rnd.NextDouble();
            for (int c = 0; c < Razas.Count; c++)
                for (int k = 0; k < Economy.PlantasMax; k++)
                {
                    var q = Corrales.Planta(c, k);
                    var p = new Plant
                    {
                        x = q.x + (R() - 0.5f) * 0.2f,
                        z = q.y + (R() - 0.5f) * 0.2f,
                        raza = c, k = k,
                    };
                    int v = (int)(R() * plantPrefabs.Length) % Mathf.Max(1, plantPrefabs.Length);
                    p.yaw = R() * 360f; p.scale = 0.9f + R() * 0.22f;
                    var prefab = plantPrefabs.Length > 0 ? plantPrefabs[v] : null;
                    GameObject go = prefab ? Instantiate(prefab, transform) : GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    go.name = $"Planta_{c}_{k}";
                    go.transform.SetParent(transform, false);
                    go.transform.localPosition = new Vector3(p.x, GroundShape.Height(p.x, p.z) - 0.02f, p.z);
                    go.transform.localRotation = Quaternion.Euler(0, p.yaw, 0);
                    go.transform.localScale = Vector3.one * p.scale;
                    p.root = go.transform;
                    var slots = new List<Transform>();
                    for (int s = 0; s < 8; s++) { var t = FindDeep(go.transform, "BudSlot_" + s); if (t) slots.Add(t); }
                    if (slots.Count == 0) { var t = new GameObject("BudSlot_0").transform; t.SetParent(go.transform, false); t.localPosition = Vector3.up * 1.2f; slots.Add(t); }
                    p.slots = slots.ToArray();
                    p.buds = new Transform[p.slots.Length];
                    p.budRenderers = new Renderer[p.slots.Length];
                    for (int s = 0; s < p.slots.Length; s++)
                    {
                        var bud = Pick(budPrefabsRaza, p.raza, budPrefab);
                        var cola = Pick(colaPrefabsRaza, p.raza, colaPrefab);
                        var bp = s == 0 && cola ? cola : bud;
                        GameObject b = bp ? Instantiate(bp, p.slots[s]) : GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        b.name = "Cogollo";
                        b.transform.SetParent(p.slots[s], false);
                        b.transform.localPosition = Vector3.zero;
                        b.transform.localRotation = Quaternion.identity;
                        if (!bp) b.transform.localScale = Vector3.one * 0.1f;
                        var col = b.GetComponent<Collider>(); if (col) { if (Application.isPlaying) Destroy(col); else DestroyImmediate(col); }
                        p.buds[s] = b.transform;
                        p.budRenderers[s] = b.GetComponentInChildren<Renderer>();
                    }
                    Brotar(p, null, R());
                    all.Add(p); plants.Add(p);
                }
            ArmarGpu();
            Debug.Log($"[Cosecha] Campo: {all.Count} plantas en {reloj.ElapsedMilliseconds} ms");
        }

        // ---------- dibujo por tandas (CampoGpu.cs) ----------
        CampoGpu gpu;
        Camera camGpu;
        public CampoGpu Gpu => gpu;
        void ArmarGpu()
        {
            if (!Application.isPlaying) return;      // en el editor la escena se arma con los MeshRenderer de siempre
            gpu = new CampoGpu();
            foreach (var p in all) gpu.Registrar(p);
        }
        // Se dibuja todos los cuadros, también en pausa y con un menú abierto (Tick no corre ahí).
        void LateUpdate()
        {
            if (gpu == null) return;
            if (!camGpu || !camGpu.isActiveAndEnabled) camGpu = Camera.main;
            gpu.Dibujar(plants, camGpu);
        }

        // Muestra solo las plantas compradas. Con nuevas = true, las que aparecen arrancan chicas y crecen.
        public void Sync(GameState S, bool nuevas)
        {
            plants.Clear();
            foreach (var p in all)
            {
                bool on = p.k < S.Plantas(p.raza);
                if (p.root.gameObject.activeSelf != on)
                {
                    p.root.gameObject.SetActive(on);
                    if (on && nuevas) { p.g = 0; p.res = null; }
                }
                if (on) plants.Add(p);
            }
        }

        // ---------- la cueva (Macetas.cs) ----------
        // Una planta por maceta, chica para que quepa (se arma al arrancar el juego). Los cogollos se ponen al elegir la raza.
        public void ArmarCueva(Transform[] macetas)
        {
            foreach (var p in cueva) if (p.root) Destroy(p.root.gameObject);
            cueva.Clear(); cuevaActivas.Clear();
            if (macetas == null || plantPrefabs == null || plantPrefabs.Length == 0) return;
            for (int i = 0; i < macetas.Length; i++)
            {
                var m = macetas[i]; if (!m) continue;
                var go = Instantiate(plantPrefabs[(i * 7 + 3) % plantPrefabs.Length], transform);
                go.name = $"Maceta_{i}";
                var p = new Plant { maceta = i, raza = -1, yaw = (i * 73) % 360, scale = 0.62f + 0.06f * ((i * 5) % 3) };
                go.transform.position = m.position;
                go.transform.localRotation = Quaternion.Euler(0, p.yaw, 0);
                go.transform.localScale = Vector3.one * p.scale;
                var lp = go.transform.localPosition; p.x = lp.x; p.z = lp.z;
                p.root = go.transform;
                var slots = new List<Transform>();
                for (int s = 0; s < 8; s++) { var t = FindDeep(go.transform, "BudSlot_" + s); if (t) slots.Add(t); }
                p.slots = slots.ToArray();
                p.buds = new Transform[p.slots.Length]; p.budRenderers = new Renderer[p.slots.Length];
                foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
                go.SetActive(false);
                cueva.Add(p);
            }
        }

        // Prende las macetas de los grupos con lámpara y raza; si cambió la raza, cambia los cogollos y arranca de cero.
        public void SyncCueva(GameState S)
        {
            cuevaActivas.Clear();
            foreach (var p in cueva)
            {
                int gr = Macetas.Grupo(p.maceta), r = Macetas.Raza(S, gr);
                bool on = Macetas.Activa(S, gr);
                if (on && p.raza != r) { Cogollos(p, r); p.g = 0; p.res = null; p.gold = false; p.arco = false; p.moho = 0; }
                if (p.root.gameObject.activeSelf != on) { p.root.gameObject.SetActive(on); if (on) p.g = Mathf.Min(p.g, 0.05f); }
                if (on) cuevaActivas.Add(p);
            }
        }

        void Cogollos(Plant p, int raza)
        {
            p.raza = raza;
            for (int s = 0; s < p.slots.Length; s++)
            {
                if (p.buds[s]) Destroy(p.buds[s].gameObject);
                var bud = Pick(budPrefabsRaza, raza, budPrefab);
                var cola = Pick(colaPrefabsRaza, raza, colaPrefab);
                var bp = s == 0 && cola ? cola : bud;
                var b = bp ? Instantiate(bp, p.slots[s]) : GameObject.CreatePrimitive(PrimitiveType.Sphere);
                b.name = "Cogollo";
                b.transform.SetParent(p.slots[s], false);
                b.transform.localPosition = Vector3.zero; b.transform.localRotation = Quaternion.identity;
                if (!bp) b.transform.localScale = Vector3.one * 0.1f;
                var col = b.GetComponent<Collider>(); if (col) Destroy(col);
                p.buds[s] = b.transform; p.budRenderers[s] = b.GetComponentInChildren<Renderer>();
            }
        }

        static T Pick<T>(T[] arr, int i, T fallback) where T : Object => arr != null && i < arr.Length && arr[i] ? arr[i] : fallback;

        public Material BudMaterial(int raza) => Pick(budMaterialsRaza, raza, budMaterial);

        public static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var r = FindDeep(c, name); if (r) return r; }
            return null;
        }

        // Las plantas de los corrales se arman al arrancar (25/12): con las 384 de entonces en la escena, el archivo pesaba 49 MB.
        // Si la escena las trae puestas (una armada a mano en el editor), se usan esas.
        void Awake()
        {
            mpb = new MaterialPropertyBlock();
            if (all.Count > 0) return;
            bool puestas = false;
            foreach (Transform h in transform) if (h.name.StartsWith("Planta_")) { puestas = true; break; }
            if (puestas) { CollectExisting(); ArmarGpu(); }
            else Build();
        }

        // Al entrar en Play, reconstruir la lista desde los hijos ya puestos por el SceneBuilder
        void CollectExisting()
        {
            plants.Clear(); all.Clear();
            foreach (Transform go in transform)
            {
                if (!go.name.StartsWith("Planta_")) continue;
                var p = new Plant { root = go, x = go.localPosition.x, z = go.localPosition.z, yaw = go.localEulerAngles.y, scale = go.localScale.x };
                var slots = new List<Transform>();
                for (int s = 0; s < 8; s++) { var t = FindDeep(go, "BudSlot_" + s); if (t) slots.Add(t); }
                p.slots = slots.ToArray();
                var parts = go.name.Split('_');          // Planta_<corral>_<orden>
                if (parts.Length == 3 && int.TryParse(parts[1], out int c) && int.TryParse(parts[2], out int k)) { p.raza = c; p.k = k; }
                p.buds = new Transform[slots.Count]; p.budRenderers = new Renderer[slots.Count];
                for (int s = 0; s < slots.Count; s++)
                {
                    var b = slots[s].Find("Cogollo");
                    p.buds[s] = b; p.budRenderers[s] = b ? b.GetComponentInChildren<Renderer>() : null;
                }
                Brotar(p, null, Random.value);
                all.Add(p); plants.Add(p);
            }
        }

        public void Tick(float dt, GameState S, Vector3 playerPos, List<Plant> targets, Plant candidate, float dance)
        {
            float t = S.time;
            int y0 = Economy.YieldP(S.Lv("rinde"));
            if (arcoMat) arcoMat.SetColor(BaseColorId, ArcoColor(Time.time));
            for (int i = 0; i < plants.Count + cuevaActivas.Count; i++)
            {
                var p = i < plants.Count ? plants[i] : cuevaActivas[i - plants.Count];
                int y = Crecer(p, dt, S, y0, out _);
                CharcoTick(p, dt);
                p.pop = Mathf.Max(0, p.pop - dt); p.tug = Mathf.Max(0, p.tug - dt * 2.5f);
                if (p.gpu >= 0)
                {
                    float lx = playerPos.x - p.x, lz = playerPos.z - p.z;
                    int cada = CampoGpu.CadaCuantos(Mathf.Sqrt(lx * lx + lz * lz));
                    if (cada > 1 && (Time.frameCount + i) % cada != 0) continue;
                }

                // balanceo: brisa + tirón hacia quien cosecha + se corre cuando pasás
                float tx = 0.03f * Mathf.Sin(t * 1.1f + p.x * 0.35f + p.z * 0.2f), tz = 0.03f * Mathf.Cos(t * 0.9f + p.x * 0.2f - p.z * 0.3f);
                if (dance > 0) { tx += dance * Mathf.Sin(t * 6 + p.x * 0.9f); tz += dance * Mathf.Cos(t * 6 + p.z * 0.9f); }
                if (p.tug > 0)
                {
                    float dx = p.sx - p.x, dz = p.sz - p.z, d = Mathf.Max(0.001f, Mathf.Sqrt(dx * dx + dz * dz)), k = p.tug * 0.3f;
                    tx += dx / d * k + Random.Range(-0.04f, 0.04f) * p.tug; tz += dz / d * k + Random.Range(-0.04f, 0.04f) * p.tug;
                }
                {
                    float dx = playerPos.x - p.x, dz = playerPos.z - p.z, d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d < 0.9f && d > 0.01f) { float k = (0.9f - d) * 0.7f; tx -= dx / d * k; tz -= dz / d * k; }
                }
                float a = Mathf.Sqrt(tx * tx + tz * tz);
                Quaternion lean = a > 1e-5f ? Quaternion.AngleAxis(a * Mathf.Rad2Deg, new Vector3(tz / a, 0, -tx / a)) : Quaternion.identity;
                p.root.localRotation = lean * Quaternion.Euler(0, p.yaw, 0);
                float sc = p.scale * (1 + (p.pop > 0 ? Mathf.Sin((1 - p.pop / 0.35f) * Mathf.PI) * 0.05f : 0));
                p.root.localScale = Vector3.one * sc;

                // cogollos
                float gs = p.g >= 1 ? 1 + (p.pop > 0 ? Mathf.Sin((1 - p.pop / 0.35f) * Mathf.PI) * 0.35f : 0) : 0.12f + 0.6f * Ease(p.g);
                bool isT = targets != null && targets.Contains(p), isC = p == candidate;
                for (int s = 0; s < p.buds.Length; s++)
                {
                    var b = p.buds[s]; if (!b) continue;
                    bool show = p.g >= 0.03f && s < y;
                    if (b.gameObject.activeSelf != show) b.gameObject.SetActive(show);
                    if (!show) continue;
                    float jig = isT ? 1 + Mathf.Sin(t * 40 + s) * 0.04f * p.tug : 1;
                    if (b.localScale.x != gs * jig) b.localScale = Vector3.one * gs * jig;
                    var rr = p.budRenderers[s];
                    if (rr)
                    {
                        bool g0 = p.gold && s == 0 && p.g >= 1, mh = !g0 && p.g >= 1 && (p.moho & (1 << s)) != 0;
                        var bm = BudMaterial(p.raza);
                        if (goldMaterial && bm) { var want = g0 ? (p.arco && ArcoMaterial ? ArcoMaterial : goldMaterial) : mh && mohoMaterial ? mohoMaterial : bm; if (rr.sharedMaterial != want) rr.sharedMaterial = want; }
                        // el cogollo común de un corral se dibuja por tandas; el que brilla o lleva otro material, con su MeshRenderer
                        if (gpu != null && p.gpu >= 0)
                        {
                            bool propio = isT || isC || g0 || mh;
                            gpu.Cogollo(p, s, propio);
                            if (!propio && !gpu.Propio(p, s)) continue;
                        }
                        Color e = isT ? new Color(0.55f, 0.5f, 0.2f) * (0.4f + p.tug) : isC ? new Color(0.25f, 0.24f, 0.12f) : Color.black;
                        if (g0) e += (p.arco ? ArcoColor(Time.time) * 0.45f : new Color(0.6f, 0.5f, 0.04f)) * (0.6f + 0.4f * Mathf.Sin(t * 5));
                        rr.GetPropertyBlock(mpb); mpb.SetColor(EmissionId, e); rr.SetPropertyBlock(mpb);
                    }
                }
            }
        }

        // Lo que crece una planta en dt: rebrote, dorado y moho al madurar, contagio y riego. Devuelve cuántos cogollos
        // da (y). maduro: verdadero si maduró en este paso.
        static int Crecer(Plant p, float dt, GameState S, int y0, out bool maduro)
        {
            int y = y0; maduro = false;
            if (p.maceta >= 0)
            {
                // abajo: rebrota con la luz del grupo y la luz suma cogollos
                int gr = Macetas.Grupo(p.maceta); y += Macetas.Extra[Macetas.Luz(S, gr)];
                float h = Humedad.Nivel(S, gr);
                if (p.g < 1) { p.g = Mathf.Min(1, p.g + dt / Macetas.Rebrote(S, gr)); if (p.g >= 1) { maduro = true; p.pop = 0.35f; Brotar(p, S, Random.value); p.moho = Mohos(p, y, Humedad.ProbMoho(h)); } }
                else if (p.res == null)
                {
                    // maduro y sin cosechar: con la humedad alta se va mohoseando de a uno
                    float c = Humedad.Contagio(h, dt);
                    if (c > 0) for (int s = p.gold ? 1 : 0; s < y && s < 31; s++) if ((p.moho & (1 << s)) == 0 && Random.value < c) { p.moho |= 1 << s; p.pop = Mathf.Max(p.pop, 0.15f); }
                }
            }
            else
            {
                float vel = Riego.Velocidad(p.moja > 0, Riego.ConAspersor(S, p.raza));
                if (p.g < 1) { p.g = Mathf.Min(1, p.g + dt * vel / Economy.Rebrote(S, p.raza)); if (p.g >= 1) { maduro = true; p.pop = 0.35f; Brotar(p, S, Barrido.Suerte(p.premio, Random.value, Economy.ChanceArco(S))); p.premio = false; } }
            }
            p.moja = Riego.Secar(p.moja, dt);
            return y;
        }

        // Lo que pasa en una noche (Rancho.cs): todo crece y la humedad sube, de a un paso, sin dibujar nada.
        // Devuelve las plantas que maduraron arriba y abajo y los cogollos con moho que quedaron en las macetas.
        public (int arriba, int abajo, int mohos) Adelantar(GameState S, float t)
        {
            int y0 = Economy.YieldP(S.Lv("rinde")), arriba = 0, abajo = 0;
            int n = Rancho.Pasos(t); float paso = n > 0 ? t / n : 0;
            for (int k = 0; k < n; k++)
            {
                Humedad.Tick(S, paso);
                foreach (var p in plants) { Crecer(p, paso, S, y0, out bool m); if (m) arriba++; }
                foreach (var p in cuevaActivas) { Crecer(p, paso, S, y0, out bool m); if (m) abajo++; }
            }
            int mohos = 0;
            foreach (var p in cuevaActivas) if (p.g >= 1) for (int s = 0; s < 31; s++) if ((p.moho & (1 << s)) != 0) mohos++;
            foreach (var p in plants) { p.pop = 0; p.tug = 0; }
            foreach (var p in cuevaActivas) { p.pop = 0; p.tug = 0; }
            return (arriba, abajo, mohos);
        }

        static int Mohos(Plant p, int y, float prob)
        {
            int m = 0;
            if (prob > 0) for (int s = p.gold ? 1 : 0; s < y && s < 31; s++) if (Random.value < prob) m |= 1 << s;
            return m;
        }

        static float Ease(float t) => 1 - Mathf.Pow(1 - t, 3);

        // ---------- riego ----------
        public void Mojar(Plant p)
        {
            if (p.moja <= 0) p.pop = Mathf.Max(p.pop, 0.2f);   // un saltito la primera vez que le llega el agua
            p.moja = Riego.Mojada;
        }

        static Mesh discoMalla;
        // Un disco de tierra oscura al pie: crece al mojarla y se achica en los últimos 4 s.
        void CharcoTick(Plant p, float dt)
        {
            float meta = p.moja > 0 ? Mathf.Clamp01(p.moja / 4f) : 0;
            if (!p.charco)
            {
                if (meta <= 0 || !charcoMaterial) return;
                var go = new GameObject("Charco");
                go.transform.SetParent(transform, false);
                go.transform.position = p.root.position + Vector3.up * 0.015f;   // sobre la tierra del cantero, no sobre el terreno
                go.transform.localRotation = Quaternion.Euler(0, p.yaw, 0);
                go.AddComponent<MeshFilter>().sharedMesh = discoMalla ? discoMalla : (discoMalla = Disco());
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = charcoMaterial;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                p.charco = go.transform; p.charco.localScale = Vector3.zero;
            }
            float s = Mathf.MoveTowards(p.charco.localScale.x, meta, dt * (meta > p.charco.localScale.x ? 4f : 0.6f));
            p.charco.localScale = new Vector3(s, 1, s);
            bool on = s > 0.001f && p.root.gameObject.activeSelf;
            if (p.charco.gameObject.activeSelf != on) p.charco.gameObject.SetActive(on);
        }

        // Disco irregular de 0,55 m de radio (borde ondulado, como un charco que se chupa la tierra).
        static Mesh Disco()
        {
            const int n = 20; var v = new Vector3[n + 1]; var t = new int[n * 3];
            v[0] = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                float a = 2 * Mathf.PI * i / n, r = 0.55f * (1 + 0.12f * Mathf.Sin(a * 3 + 0.7f) + 0.07f * Mathf.Sin(a * 5 + 2.1f));
                v[i + 1] = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                t[i * 3] = 0; t[i * 3 + 1] = 1 + (i + 1) % n; t[i * 3 + 2] = 1 + i;
            }
            var m = new Mesh { name = "Charco", vertices = v, triangles = t };
            var nn = new Vector3[n + 1]; for (int i = 0; i <= n; i++) nn[i] = Vector3.up; m.normals = nn;
            m.RecalculateBounds();
            return m;
        }
    }
}
