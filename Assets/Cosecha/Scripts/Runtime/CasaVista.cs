// La sala de la casa en la escena (Casa.cs, casa.py): luz de adentro, velas que titilan y los d20 de la mesa del brujo.
// Al entrar se apaga el sol, la luz ambiente pasa a la de la sala y la cámara corta cerca (el campo queda arriba);
// al salir vuelve todo como estaba. Los dados caen en la bandeja con física de verdad (BandejaDados, en DadoFisico.cs).
using UnityEngine;

namespace Cosecha
{
    public sealed class CasaVista : MonoBehaviour
    {
        [Header("Lugares (de Casa.fbx)")]
        public Transform entrada, salida, silla, bandeja;
        public Vector2 bandejaTam = new Vector2(0.62f, 0.42f);
        [Header("Afuera: la puerta del club")]
        public Transform puertaClub;                 // en la puerta, con forward hacia afuera
        [Header("Luz")]
        public Light[] luces;
        public Transform[] llamas;
        public Color ambienteCielo = new Color(0.38f, 0.29f, 0.46f), ambienteHorizonte = new Color(0.52f, 0.36f, 0.28f), ambienteSuelo = new Color(0.26f, 0.17f, 0.13f);
        [Header("Mesa del brujo")]
        public Gordo brujo;                          // el primo del Gordo, con túnica, gorro y barba
        public Transform dadoA, dadoB, dadoBrujo;    // los dos tuyos (el segundo, con ventaja o desventaja) y el del Gordo
        [Header("Mesa de blackjack (ROADMAP §8.11)")]
        public Transform sillaBJ, crupier;           // tu banqueta y donde se para el Gordo a repartir
        public Gordo gordo;                          // el Gordo, de crupier
        public BlackjackVista bj;

        // Cada mesa tiene su dueño (Casa.Atiende): el primo en la de los dados y el Gordo en la de blackjack.
        public Gordo Quien(bool blackjack) => Casa.Atiende(blackjack) == Puesto.Crupier ? gordo : brujo;

        public bool Adentro { get; private set; }
        public event System.Action<float> Bote;      // un dado pegó en el paño (fuerza 0..1), para el sonido

        // ---------- luz de adentro ----------
        float[] lucesBase; Vector3[] llamasBase;
        float solBase; bool niebla; float lejos = -1;
        Color cielo, horizonte, suelo; float ambInt;
        AmbientSetup amb;

        void Awake()
        {
            lucesBase = new float[luces?.Length ?? 0];
            for (int i = 0; i < lucesBase.Length; i++) if (luces[i]) { lucesBase[i] = luces[i].intensity; luces[i].enabled = false; }
            llamasBase = new Vector3[llamas?.Length ?? 0];
            for (int i = 0; i < llamasBase.Length; i++) if (llamas[i]) llamasBase[i] = llamas[i].localScale;
            PrepDados();
        }

        public void Interior(bool on)
        {
            if (on == Adentro) return;
            Adentro = on;
            var sol = RenderSettings.sun;
            var cam = Camera.main;
            if (!amb) amb = FindAnyObjectByType<AmbientSetup>();
            if (on)
            {
                if (sol) { solBase = sol.intensity; sol.intensity = 0; }
                niebla = RenderSettings.fog; RenderSettings.fog = false;
                if (cam) { lejos = cam.farClipPlane; cam.farClipPlane = 25f; }
                if (amb)
                {
                    cielo = amb.sky; horizonte = amb.horizon; suelo = amb.ground; ambInt = amb.intensity;
                    amb.sky = ambienteCielo; amb.horizon = ambienteHorizonte; amb.ground = ambienteSuelo; amb.intensity = 1f; amb.Apply();
                }
            }
            else
            {
                if (sol) sol.intensity = solBase;
                RenderSettings.fog = niebla;
                if (cam && lejos > 0) cam.farClipPlane = lejos;
                if (amb) { amb.sky = cielo; amb.horizon = horizonte; amb.ground = suelo; amb.intensity = ambInt; amb.Apply(); }
            }
            foreach (var l in luces) if (l) l.enabled = on;
        }

        void Update()
        {
            if (!Adentro) return;
            float t = Time.time;
            // cada vela titila a su ritmo: ruido lento + algún parpadeo corto
            for (int i = 0; i < lucesBase.Length; i++)
            {
                if (!luces[i]) continue;
                float n = Mathf.PerlinNoise(t * 2.3f, i * 7.1f), p = Mathf.PerlinNoise(t * 11f, i * 3.3f + 50);
                luces[i].intensity = lucesBase[i] * (0.82f + 0.26f * n - 0.12f * Mathf.Max(0, p - 0.7f) * 3);
            }
            for (int i = 0; i < llamasBase.Length; i++)
            {
                if (!llamas[i]) continue;
                float n = Mathf.PerlinNoise(t * 3.1f, i * 5.7f + 20), w = Mathf.PerlinNoise(t * 1.7f, i * 2.9f + 90) - 0.5f;
                var s = llamasBase[i];
                llamas[i].localScale = new Vector3(s.x * (1 - 0.12f * n), s.y * (0.85f + 0.35f * n), s.z * (1 - 0.12f * n));
                llamas[i].localRotation = Quaternion.Euler(w * 14f, 0, w * 10f);
            }
        }

        // ---------- los d20 ----------
        // Dados de verdad (DadoFisico.cs, ROADMAP §8.24): caen con física en la bandeja y sale la cara que queda arriba.
        BandejaDados mesa;
        float boteT;

        void PrepDados()
        {
            if (!bandeja || !dadoA || !dadoBrujo) return;
            var ds = new[] { dadoA, dadoB, dadoBrujo };
            var caras = new Vector3[ds.Length][];
            for (int i = 0; i < ds.Length; i++) caras[i] = ds[i] ? Caras(ds[i]) : null;
            if (caras[0] == null || caras[2] == null) { Debug.LogWarning("[Cosecha] D20.fbx sin sus caras"); return; }
            if (caras[1] == null) ds[1] = null;
            mesa = new BandejaDados(bandeja, bandejaTam, ds, caras);
            mesa.Golpe += Golpe;
            // al principio los dados descansan en la bandeja con un número cualquiera
            mesa.Reposar(0, 20, Lugar(0, 1), Random.Range(0f, 360f)); mesa.Reposar(2, 1, Lugar(2, 1), Random.Range(0f, 360f));
        }

        // El centro de cada cara, por número y en metros, sacado de los empties CaraNN del FBX.
        static Vector3[] Caras(Transform t)
        {
            var cara = new Vector3[Brujo.Caras + 1]; int n = 0; float esc = t.lossyScale.x;
            foreach (Transform c in t)
            {
                string nombre = c.name; int punto = nombre.IndexOf('.'); if (punto > 0) nombre = nombre.Substring(0, punto);
                if (!nombre.StartsWith("Cara") || !int.TryParse(nombre.Substring(4), out int k) || k < 1 || k > Brujo.Caras) continue;
                if (cara[k] == Vector3.zero) n++;
                cara[k] = c.localPosition * esc;
            }
            return n == Brujo.Caras ? cara : null;
        }

        void OnDestroy() { mesa?.Destruir(); mesa = null; }

        void FixedUpdate() { mesa?.Paso(Time.fixedDeltaTime); }

        // Cada golpe contra el paño, la madera u otro dado suena según la fuerza (sin amontonarse).
        void Golpe(float v)
        {
            if (v < 0.25f || Time.time < boteT) return;
            boteT = Time.time + 0.045f;
            Bote?.Invoke(Mathf.Clamp01(v / 2.4f));
        }

        // Lugares en la bandeja: tres columnas (dado A, dado B, el del brujo), con fila 0 cerca tuyo y 1 lejos.
        Vector3 Lugar(int col, int fila)
        {
            var c = bandeja.position; var r = bandeja.right; var f = bandeja.forward;   // forward: hacia el brujo
            float x = (col - 1) * bandejaTam.x * 0.3f, z = (fila == 0 ? -0.18f : 0.16f) * bandejaTam.y;
            return c + r * x + f * z;
        }

        public bool Rodando => mesa != null && mesa.Rodando;

        // Tira: tus dados salen de tu borde y el del brujo del suyo, un poquito después. El número lo decide la física.
        public void Tirar(Modo m) => mesa?.Tirar(m);

        // La vista de arriba (mientras ruedan, o fija con Tab): la cámara sobre la bandeja, casi a pique, con el brujo
        // arriba de la pantalla.
        public Vector3 ArribaOjo => bandeja.position + Vector3.up * Casa.ArribaAlto - bandeja.forward * Casa.ArribaAtras;
        public Quaternion ArribaRot => Quaternion.LookRotation(bandeja.position - bandeja.forward * Casa.ArribaFoco - ArribaOjo, bandeja.forward);

        // Para la interfaz: dónde está cada dado (0: el tuyo, 1: el segundo tuyo, 2: el del brujo), si se ve y su número.
        public bool DadoVisible(int i) => mesa != null && mesa.Visible(i);
        public bool DadoQuieto(int i) => mesa != null && mesa.Quieto(i);
        public Vector3 DadoPos(int i) => mesa != null ? mesa.Pos(i) : Vector3.zero;
        public int DadoNum(int i) => mesa?.Numero(i) ?? 0;
        public float DadoRadio => mesa?.Inradio ?? 0.03f;

        // Las capturas: los dados ya quietos con los números pedidos.
        public void Mostrar(Modo m, int a, int b, int gordo)
        {
            if (mesa == null) return;
            bool dos = Brujo.Dados(m) == 2;
            mesa.Reposar(0, a, Lugar(dos ? 0 : 1, 0), 25f);
            if (dos) mesa.Reposar(1, b, Lugar(0, 0) + bandeja.right * bandejaTam.x * 0.3f, 140f); else mesa.Guardar(1);
            mesa.Reposar(2, gordo, Lugar(2, 1), 70f);
        }
    }
}
