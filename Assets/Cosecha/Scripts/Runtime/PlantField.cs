// Campo de plantas: 6 corrales de 16 plantas (ver Corrales). Solo se ven y se cosechan las compradas.
// Cada planta: modelo sin cogollos + cogollos instanciados en sus BudSlot_N.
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
        public int raza;                  // índice en Razas (= su corral)
        public int k;                     // orden dentro del corral (0..15): se compran en ese orden
        public Vector3 Top => slots.Length > 0 ? slots[0].position : root.position + Vector3.up;
        public Vector3 SlotPos(int i) => slots[Mathf.Min(i, slots.Length - 1)].position + (i >= slots.Length ? Vector3.up * 0.08f : Vector3.zero);
    }

    public sealed class PlantField : MonoBehaviour
    {
        public GameObject[] plantPrefabs;
        public GameObject budPrefab;
        public GameObject colaPrefab;
        public Material budMaterial, goldMaterial;
        [Tooltip("Uno por raza (Razas.Count). Si faltan, se usan budPrefab / colaPrefab / budMaterial.")]
        public GameObject[] budPrefabsRaza, colaPrefabsRaza;
        public Material[] budMaterialsRaza;
        public int seed = 5;

        public readonly List<Plant> all = new List<Plant>();      // las 96
        public readonly List<Plant> plants = new List<Plant>();   // las compradas: las únicas que crecen y se cosechan
        MaterialPropertyBlock mpb;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        public void Build()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var c = transform.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
            }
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
                    p.gold = R() < Economy.GoldChance;
                    all.Add(p); plants.Add(p);
                }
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

        static T Pick<T>(T[] arr, int i, T fallback) where T : Object => arr != null && i < arr.Length && arr[i] ? arr[i] : fallback;

        public Material BudMaterial(int raza) => Pick(budMaterialsRaza, raza, budMaterial);

        public static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var r = FindDeep(c, name); if (r) return r; }
            return null;
        }

        void Awake() { mpb = new MaterialPropertyBlock(); if (plants.Count == 0) CollectExisting(); }

        // Al entrar en Play, reconstruir la lista desde los hijos ya puestos por el SceneBuilder
        void CollectExisting()
        {
            plants.Clear(); all.Clear();
            foreach (Transform go in transform)
            {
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
                p.gold = Random.value < Economy.GoldChance;
                all.Add(p); plants.Add(p);
            }
        }

        public void Tick(float dt, GameState S, Vector3 playerPos, List<Plant> targets, Plant candidate, float dance)
        {
            float t = S.time;
            int y = Economy.YieldP(S.Lv("rinde"));
            foreach (var p in plants)
            {
                if (p.g < 1) { p.g = Mathf.Min(1, p.g + dt / Economy.Rebrote(S, p.raza)); if (p.g >= 1) { p.pop = 0.35f; p.gold = Random.value < Economy.GoldChance; } }
                p.pop = Mathf.Max(0, p.pop - dt); p.tug = Mathf.Max(0, p.tug - dt * 2.5f);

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
                    b.localScale = Vector3.one * gs * jig;
                    var rr = p.budRenderers[s];
                    if (rr)
                    {
                        bool g0 = p.gold && s == 0 && p.g >= 1;
                        var bm = BudMaterial(p.raza);
                        if (goldMaterial && bm) { var want = g0 ? goldMaterial : bm; if (rr.sharedMaterial != want) rr.sharedMaterial = want; }
                        Color e = isT ? new Color(0.55f, 0.5f, 0.2f) * (0.4f + p.tug) : isC ? new Color(0.25f, 0.24f, 0.12f) : Color.black;
                        if (g0) e += new Color(0.6f, 0.5f, 0.04f) * (0.6f + 0.4f * Mathf.Sin(t * 5));
                        rr.GetPropertyBlock(mpb); mpb.SetColor(EmissionId, e); rr.SetPropertyBlock(mpb);
                    }
                }
            }
        }

        static float Ease(float t) => 1 - Mathf.Pow(1 - t, 3);
    }
}
