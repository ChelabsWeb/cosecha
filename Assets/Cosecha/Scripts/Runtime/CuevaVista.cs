// La cueva en escena (ROADMAP §8.17): mueve la plataforma, el cable y las tapas de la trampilla, prende las luces de
// abajo y pasa de la luz del día a la de la cueva según lo hondo que estés. La arma SceneBuilder.BuildCueva.
using UnityEngine;
using UnityEngine.Rendering;

namespace Cosecha
{
    public sealed class CuevaVista : MonoBehaviour
    {
        public Transform plataforma, cable, polea, tapaIzq, tapaDer, candado;
        public float signoIzq = 1, signoDer = -1;        // hacia dónde levanta cada tapa (giro sobre su Z local)
        public float suelo;                              // altura del suelo en la boca
        public Light foco;                               // el de la plataforma: alumbra el pozo mientras baja
        public Light[] luces;                            // las de abajo (pozo, parada, lámparas, hongos)
        public float[] lucesBase;

        [Header("Nivel 1: macetas, lámparas y tablero (Macetas.cs)")]
        public Transform[] macetas;                      // la boca de cada maceta (Macetas.Total), donde va la planta
        public Renderer[] bombitas;                      // la bombita de cada lámpara de grupo (Macetas.Grupos)
        public Transform[] palancas;                     // las llaves del tablero, una por grupo
        public Transform tableroSpot;                    // parado acá se abre el tablero
        public Transform[] montones;                     // la carga apilada en la jaula (la arma Game con los bultos)

        [Header("Tanda 4: ventilación por grupo (Humedad.cs)")]
        public Transform[] ventilacion;                  // uno por grupo: Ventilador + VentAspas y Extractor + ExtAspas

        [Header("Ambiente de la cueva")]
        public Color niebla = new Color(0.075f, 0.085f, 0.13f);
        public float nieblaDesde = 4f, nieblaHasta = 44f, lejos = 55f;
        public Color cielo = new Color(0.16f, 0.2f, 0.34f), horizonte = new Color(0.14f, 0.15f, 0.22f), suelo_ = new Color(0.2f, 0.14f, 0.11f);
        public float ambiente = 0.75f;

        public float Abre { get; private set; }          // tapas: 0 cerradas, 1 abiertas
        public Vector3 Centro => new Vector3(Cueva.Trampilla.x, suelo, Cueva.Trampilla.y);

        // la luz de afuera, tomada al arrancar
        float solBase = -1, ambBase; Color fogBase, cieloBase, horBase, sueloBase; float fogDesdeBase, fogHastaBase, lejosBase;
        CameraClearFlags clearBase; Color fondoBase; bool fogOnBase;
        float kAplicado = -1;
        AmbientSetup amb; Light sol;
        float gotaT = 2f;
        bool[] apagada;                                  // lámparas de grupo sin comprar: no se prenden al bajar
        Quaternion[] palancaBase;
        float[] palancaA;
        MaterialPropertyBlock mpb;
        static readonly int EmisionId = Shader.PropertyToID("_EmissionColor"), BaseId = Shader.PropertyToID("_BaseColor");

        // color de la luz, intensidad, alcance y lo que brilla la bombita, por nivel de lámpara (Macetas.Luces)
        static readonly Color[] LuzColor = { Color.black, new Color(1f, 0.63f, 0.32f), new Color(0.86f, 0.64f, 1f), new Color(1f, 0.96f, 0.88f) };
        static readonly float[] LuzFuerza = { 0, 3.4f, 3.2f, 4.6f }, LuzAlcance = { 0, 9.5f, 8.5f, 10.5f };
        static readonly Color[] BombitaEmite = { Color.black, new Color(1f, 0.6f, 0.25f) * 3f, new Color(0.72f, 0.38f, 1f) * 3.2f, new Color(1f, 0.95f, 0.85f) * 4.5f };

        // ---------- lámparas y llaves ----------
        int GrupoDeLuz(Light l) => l && l.name.StartsWith("Lampara") && int.TryParse(l.name.Substring(7), out int g) ? g : -1;

        public void SyncLamparas(GameState S)
        {
            if (luces == null) return;
            if (apagada == null || apagada.Length != luces.Length) apagada = new bool[luces.Length];
            for (int i = 0; i < luces.Length; i++)
            {
                int gr = GrupoDeLuz(luces[i]); if (gr < 0 || gr >= Macetas.Grupos) continue;
                int lv = Macetas.Luz(S, gr);
                apagada[i] = lv == 0;
                luces[i].color = LuzColor[lv]; luces[i].range = LuzAlcance[lv];
                if (lucesBase != null && i < lucesBase.Length) lucesBase[i] = LuzFuerza[lv];
                if (kAplicado > 0) luces[i].enabled = lv > 0;
            }
            if (mpb == null) mpb = new MaterialPropertyBlock();
            if (bombitas != null)
                for (int gr = 0; gr < bombitas.Length; gr++)
                {
                    var r = bombitas[gr]; if (!r) continue;
                    int lv = Macetas.Luz(S, gr);
                    r.GetPropertyBlock(mpb);
                    mpb.SetColor(EmisionId, BombitaEmite[lv]);
                    mpb.SetColor(BaseId, lv == 0 ? new Color(0.35f, 0.33f, 0.3f) : Color.white);
                    r.SetPropertyBlock(mpb);
                }
            if (palancas != null)
            {
                if (palancaBase == null || palancaBase.Length != palancas.Length)
                {
                    palancaBase = new Quaternion[palancas.Length]; palancaA = new float[palancas.Length];
                    for (int i = 0; i < palancas.Length; i++) if (palancas[i]) palancaBase[i] = palancas[i].localRotation;
                }
            }
            luzS = S;
        }
        GameState luzS;
        public const float PalancaArriba = 70f;

        // ---------- ventilación: uno por grupo, al costado del lado con más aire, mirando a las macetas ----------
        Transform[] venFijo, venAspas, extFijo, extAspas; BoxCollider[] venChoque;
        Vector3[] venEje, extEje; Quaternion[] venRot0, extRot0;
        float[] giro, vueltas;
        GameState ventS;
        public Vector3[] VentPos { get; private set; }
        public const float VentRadio = 2.5f;             // al costado del cuadro de 4 × 4 macetas (medio lado 1,7 m)

        public void ArmarVentilacion()
        {
            if (ventilacion == null || macetas == null) return;
            int n = ventilacion.Length;
            venFijo = new Transform[n]; venAspas = new Transform[n]; extFijo = new Transform[n]; extAspas = new Transform[n]; venChoque = new BoxCollider[n];
            venEje = new Vector3[n]; extEje = new Vector3[n]; venRot0 = new Quaternion[n]; extRot0 = new Quaternion[n];
            giro = new float[n]; vueltas = new float[n]; VentPos = new Vector3[n];
            var cs = new Vector3[n];
            for (int gr = 0; gr < n; gr++)
            {
                Vector3 c = Vector3.zero; int k = 0;
                for (int m = 0; m < macetas.Length; m++) if (macetas[m] && Macetas.Grupo(m) == gr) { c += macetas[m].position; k++; }
                cs[gr] = k > 0 ? c / k : Centro;
            }
            for (int gr = 0; gr < n; gr++)
            {
                var v = ventilacion[gr]; if (!v) continue;
                Vector3 c = cs[gr]; float piso0 = PisoEn(c.x, c.z);
                Vector3 mejor = c + Vector3.right * VentRadio; float puntaje = float.MinValue;
                for (int d = 0; d < 24; d++)
                {
                    float a = d * Mathf.PI * 2 / 24f;
                    var p = c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * VentRadio;
                    float y = PisoEn(p.x, p.z);
                    if (Mathf.Abs(y - piso0) > 0.35f) continue;
                    float libre = Libre(new Vector3(p.x, y + 1.1f, p.z));
                    if (libre < 0.45f) continue;   // pegado a la roca no entra
                    float lejos = Flat(p - Centro);
                    for (int o = 0; o < n; o++) if (o != gr) lejos = Mathf.Min(lejos, Flat(p - cs[o]));
                    // con aire alrededor, pero cerca de la pared (que no estorbe el paso) y lejos de los otros grupos y la parada
                    float s = Mathf.Min(libre, 0.9f) * 2f - Mathf.Max(0, libre - 1.6f) * 0.4f + Mathf.Min(lejos, 4f) * 0.5f;
                    if (s > puntaje) { puntaje = s; mejor = new Vector3(p.x, y, p.z); }
                }
                VentPos[gr] = mejor;
                bool activo = v.gameObject.activeSelf;
                v.gameObject.SetActive(true);
                v.position = mejor;
                venFijo[gr] = PlantField.FindDeep(v, "Ventilador"); venAspas[gr] = PlantField.FindDeep(v, "VentAspas");
                extFijo[gr] = PlantField.FindDeep(v, "Extractor"); extAspas[gr] = PlantField.FindDeep(v, "ExtAspas");
                var vf = PlantField.FindDeep(v, "VentFrente"); var ef = PlantField.FindDeep(v, "ExtFrente");
                // girarlo para que sople a las macetas
                if (venAspas[gr] && vf)
                {
                    var dir = vf.position - venAspas[gr].position; dir.y = 0;
                    var meta = c - mejor; meta.y = 0;
                    if (dir.sqrMagnitude > 1e-6f && meta.sqrMagnitude > 1e-6f)
                        v.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(dir, meta, Vector3.up), Vector3.up) * v.rotation;
                }
                if (venAspas[gr] && vf) { venEje[gr] = (vf.position - venAspas[gr].position).normalized; venRot0[gr] = venAspas[gr].rotation; }
                if (extAspas[gr] && ef) { extEje[gr] = (ef.position - extAspas[gr].position).normalized; extRot0[gr] = extAspas[gr].rotation; }
                // un choque para no atravesarlo (derecho, en coordenadas del mundo)
                var ch = new GameObject("Choque").AddComponent<BoxCollider>();
                ch.transform.SetParent(v, false);
                ch.transform.SetPositionAndRotation(mejor, Quaternion.LookRotation(c - mejor == Vector3.zero ? Vector3.forward : Vector3.ProjectOnPlane(c - mejor, Vector3.up)));
                ch.transform.localScale = Vector3.one;
                venChoque[gr] = ch;
                v.gameObject.SetActive(activo);
            }
        }

        // Cuánto aire hay alrededor de o: la distancia a la roca más cercana, mirando en doce direcciones.
        static float Libre(Vector3 o)
        {
            float min = 3f;
            for (int i = 0; i < 12; i++)
                if (Physics.Raycast(o, Quaternion.Euler(0, i * 30f, 0) * Vector3.forward, out var h, 3f, ~0, QueryTriggerInteraction.Ignore))
                    min = Mathf.Min(min, h.distance);
            return min;
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        // Prende el ventilador o el extractor del grupo según lo comprado.
        public void SyncVentilacion(GameState S)
        {
            ventS = S;
            if (ventilacion == null) return;
            for (int gr = 0; gr < ventilacion.Length; gr++)
            {
                var v = ventilacion[gr]; if (!v) continue;
                int lv = Humedad.Vent(S, gr);
                if (v.gameObject.activeSelf != lv > 0) v.gameObject.SetActive(lv > 0);
                if (venFijo != null)
                {
                    if (venFijo[gr]) venFijo[gr].gameObject.SetActive(lv == 1);
                    if (venAspas[gr]) venAspas[gr].gameObject.SetActive(lv == 1);
                    if (extFijo[gr]) extFijo[gr].gameObject.SetActive(lv >= 2);
                    if (extAspas[gr]) extAspas[gr].gameObject.SetActive(lv >= 2);
                    var ch = venChoque[gr];
                    if (ch) { ch.size = lv >= 2 ? new Vector3(1.0f, 1.9f, 0.9f) : new Vector3(0.5f, 1.4f, 0.5f); ch.center = new Vector3(0, ch.size.y / 2, lv >= 2 ? 0.1f : 0); }
                }
            }
        }

        // Las aspas: arrancan y frenan de a poco; con el grupo apagado quedan girando lento.
        void GirarAspas(float dt)
        {
            if (ventS == null || giro == null) return;
            for (int gr = 0; gr < giro.Length; gr++)
            {
                int lv = Humedad.Vent(ventS, gr);
                if (lv == 0) continue;
                float meta = Macetas.Activa(ventS, gr) ? (lv >= 2 ? 1.6f : 2.2f) : 0.25f;   // vueltas por segundo (sin estroboscópico)
                vueltas[gr] = Mathf.MoveTowards(vueltas[gr], meta, dt * 1.5f);
                giro[gr] = (giro[gr] + vueltas[gr] * 360f * dt) % 360f;
                var a = lv >= 2 ? extAspas[gr] : venAspas[gr];
                if (a) a.rotation = Quaternion.AngleAxis(giro[gr], lv >= 2 ? extEje[gr] : venEje[gr]) * (lv >= 2 ? extRot0[gr] : venRot0[gr]);
            }
        }

        // ---------- el piso de la cueva para los cogollos sueltos: un mapa de alturas tomado con rayos al arrancar ----------
        // La galería grande (25/12) va de x = -12 a 28 y de z = -5 a 41 desde el eje del pozo (cueva.py: el piso entero).
        float[] piso; int pw, ph; const float PisoPaso = 0.5f, PisoX0 = -12f, PisoZ0 = -5f, PisoAncho = 40f, PisoLargo = 46f;
        public void ArmarPiso()
        {
            pw = Mathf.CeilToInt(PisoAncho / PisoPaso) + 1; ph = Mathf.CeilToInt(PisoLargo / PisoPaso) + 1;
            piso = new float[pw * ph];
            float hondo = suelo - Cueva.Hondo;
            for (int j = 0; j < ph; j++)
                for (int i = 0; i < pw; i++)
                {
                    var o = new Vector3(Centro.x + PisoX0 + i * PisoPaso, hondo + 3.2f, Centro.z + PisoZ0 + j * PisoPaso);
                    piso[j * pw + i] = Physics.Raycast(o, Vector3.down, out var hit, 8f, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y : hondo;
                }
        }
        public bool Abajo(Vector3 p) => p.y < suelo - Cueva.Umbral;
        public float PisoEn(float x, float z)
        {
            float hondo = suelo - Cueva.Hondo;
            if (piso == null) return hondo;
            int i = Mathf.RoundToInt((x - Centro.x - PisoX0) / PisoPaso), j = Mathf.RoundToInt((z - Centro.z - PisoZ0) / PisoPaso);
            if (i < 0 || j < 0 || i >= pw || j >= ph) return hondo;
            return piso[j * pw + i];
        }

        // La carga apilada en la jaula: tantos bultos como la fracción llena.
        public void Carga(float frac)
        {
            if (montones == null) return;
            int n = frac <= 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt(frac * montones.Length), 1, montones.Length);
            for (int i = 0; i < montones.Length; i++) if (montones[i] && montones[i].gameObject.activeSelf != i < n) montones[i].gameObject.SetActive(i < n);
        }

        void Base()
        {
            if (solBase >= 0) return;
            sol = RenderSettings.sun; amb = FindAnyObjectByType<AmbientSetup>();
            solBase = sol ? sol.intensity : 1;
            fogOnBase = RenderSettings.fog; fogBase = RenderSettings.fogColor;
            fogDesdeBase = RenderSettings.fogStartDistance; fogHastaBase = RenderSettings.fogEndDistance;
            if (amb) { cieloBase = amb.sky; horBase = amb.horizon; sueloBase = amb.ground; ambBase = amb.intensity; }
            var cam = Camera.main;
            if (cam) { lejosBase = cam.farClipPlane; clearBase = cam.clearFlags; fondoBase = cam.backgroundColor; }
        }

        // Plataforma, cable y tapas, según el montacargas y si la trampilla está abierta.
        public void Sync(Montacargas mc, bool abierta, float dt)
        {
            if (plataforma)
            {
                plataforma.position = new Vector3(Centro.x, suelo - mc.Prof, Centro.z);
                if (cable && polea)
                {
                    float largo = Mathf.Max(0.01f, polea.position.y - cable.position.y);
                    cable.localScale = new Vector3(1, largo, 1);
                }
            }
            float meta = Cueva.TapaAbierta(abierta, mc) ? 1 : 0;
            Abre = dt <= 0 ? meta : Mathf.MoveTowards(Abre, meta, dt / Cueva.TapaTarda);
            float a = Cueva.AnguloTapa(Abre);
            if (tapaIzq) tapaIzq.localRotation = Quaternion.AngleAxis(signoIzq * a, Vector3.forward);
            if (tapaDer) tapaDer.localRotation = Quaternion.AngleAxis(signoDer * a, Vector3.forward);
            if (candado) candado.gameObject.SetActive(!abierta);
            if (foco) foco.enabled = mc.Prof > 0.3f || mc.Viajando;
        }

        // Luz y niebla: k = Cueva.Hundido(profundidad del jugador). En la casa no se toca (la casa pone la suya).
        public void Ambiente(float k)
        {
            Base();
            k = Mathf.Clamp01(k);
            if (Mathf.Abs(k - kAplicado) < 0.002f) return;
            bool cambia = (k > 0) != (kAplicado > 0) || kAplicado < 0;
            kAplicado = k;
            if (sol) sol.intensity = solBase * (1 - k);
            RenderSettings.fog = fogOnBase || k > 0;
            RenderSettings.fogColor = Color.Lerp(fogBase, niebla, k);
            RenderSettings.fogStartDistance = Mathf.Lerp(fogDesdeBase, nieblaDesde, k);
            RenderSettings.fogEndDistance = Mathf.Lerp(fogHastaBase, nieblaHasta, k);
            if (amb)
            {
                amb.sky = Color.Lerp(cieloBase, cielo, k); amb.horizon = Color.Lerp(horBase, horizonte, k); amb.ground = Color.Lerp(sueloBase, suelo_, k);
                amb.intensity = Mathf.Lerp(ambBase, ambiente, k); amb.Apply();
            }
            var cam = Camera.main;
            if (cam)
            {
                cam.farClipPlane = Mathf.Lerp(lejosBase, lejos, k * k);
                // ya abajo, más allá de la niebla no hay cielo: el fondo es la niebla misma
                cam.clearFlags = k > 0.6f ? CameraClearFlags.SolidColor : clearBase;
                cam.backgroundColor = k > 0.6f ? niebla : fondoBase;
            }
            if (cambia && luces != null) for (int i = 0; i < luces.Length; i++) if (luces[i]) luces[i].enabled = k > 0 && (apagada == null || i >= apagada.Length || !apagada[i]);
        }

        // Las lámparas de abajo respiran apenas (las de sodio zumban); los hongos laten lento.
        void Update()
        {
            GirarAspas(Time.deltaTime);
            // las llaves del tablero suben cuando el grupo tiene lámpara
            if (palancas != null && palancaBase != null && luzS != null)
                for (int i = 0; i < palancas.Length && i < palancaBase.Length; i++)
                {
                    if (!palancas[i]) continue;
                    float meta = Macetas.Luz(luzS, i) > 0 ? 1 : 0;
                    palancaA[i] = Mathf.MoveTowards(palancaA[i], meta, Time.deltaTime * 4f);
                    palancas[i].localRotation = palancaBase[i] * Quaternion.AngleAxis(PalancaArriba * Mathf.SmoothStep(0, 1, palancaA[i]), Vector3.right);
                }
            if (luces == null || kAplicado <= 0) return;
            float t = Time.time;
            for (int i = 0; i < luces.Length; i++)
            {
                var l = luces[i]; if (!l || lucesBase == null || i >= lucesBase.Length) continue;
                bool hongo = l.name.StartsWith("Hongos");
                float n = hongo ? 0.85f + 0.15f * Mathf.Sin(t * 0.9f + i * 1.7f) : 0.95f + 0.05f * Mathf.PerlinNoise(t * 3f, i * 4.1f);
                l.intensity = lucesBase[i] * n;
            }
        }

        // Una gota que cae en algún lado, cada tanto, mientras estés abajo.
        public void Gotas(float dt, float k, Sfx sfx)
        {
            if (k < 0.8f || sfx == null) return;
            gotaT -= dt;
            if (gotaT > 0) return;
            gotaT = Random.Range(3.5f, 9f);       // las de cerca suenan donde caen (GoterasVista); estas son el eco de lejos
            sfx.Gota(Random.Range(0.12f, 0.4f));
        }
    }
}
