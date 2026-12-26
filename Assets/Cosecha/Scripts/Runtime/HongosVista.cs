// La galería de hongos en escena (línea hongos, 25/12): la reja del piso de las macetas, que se abre para que pase
// la jaula; la penumbra azul verdosa de abajo (pisa la luz de la cueva según lo hondo que estés, sin tocar
// CuevaVista) y las luces de los hongos gigantes y los charcos. La arma SceneBuilder.BuildHongos con
// CuevaHongos.fbx (cueva_hongos.py).
using UnityEngine;

namespace Cosecha
{
    public sealed partial class HongosVista : MonoBehaviour
    {
        [Header("La reja del pozo, en el piso de las macetas")]
        public Transform rejaIzq, rejaDer;
        public float signoIzq = 1, signoDer = -1;        // hacia dónde levantaría cada hoja (giro sobre su Z local); cuelgan al revés
        public Collider[] rejaChoque;                    // se pisa cuando está cerrada

        [Header("Luces de la galería (hongos gigantes, charcos y el pozo de abajo)")]
        public Light[] luces;
        public float[] lucesBase;
        public Transform tableroSpot;                    // parado acá se abre el tablero de los hongos
        public float suelo;                              // altura del suelo en la boca (la de CuevaVista)

        [Header("Ambiente de la galería: sin lámparas, penumbra azul verdosa")]
        public Color niebla = new Color(0.016f, 0.07f, 0.085f);
        public float nieblaDesde = 10f, nieblaHasta = 82f, lejos = 90f;
        public Color cielo = new Color(0.1f, 0.3f, 0.34f), horizonte = new Color(0.07f, 0.2f, 0.26f), suelo_ = new Color(0.06f, 0.2f, 0.2f);
        public float ambiente = 0.85f;

        public float Abre { get; private set; }          // la reja: 0 cerrada, 1 colgando abierta
        public float PisoY => suelo - Cueva.HondoHongos;

        float kAplicado = -1;
        AmbientSetup amb;

        // La reja y sus choques, según por dónde anda la jaula.
        public void Sync(Montacargas mc, float dt)
        {
            float meta = mc.PorLaReja ? 1 : 0;
            Abre = dt <= 0 ? meta : Mathf.MoveTowards(Abre, meta, dt / Cueva.RejaTarda);
            float a = Cueva.AnguloReja(Abre);
            if (rejaIzq) rejaIzq.localRotation = Quaternion.AngleAxis(-signoIzq * a, Vector3.forward);
            if (rejaDer) rejaDer.localRotation = Quaternion.AngleAxis(-signoDer * a, Vector3.forward);
            if (rejaChoque != null) foreach (var c in rejaChoque) if (c && c.enabled != Abre < 0.05f) c.enabled = Abre < 0.05f;
        }

        // Luz y niebla: k = Cueva.HundidoHongos(profundidad del jugador). Con k = 0 queda la luz de la cueva tal cual.
        public void Ambiente(float k, CuevaVista cv)
        {
            k = Mathf.Clamp01(k);
            if (Mathf.Abs(k - kAplicado) < 0.002f) return;
            bool nunca = kAplicado < 0, cambia = (k > 0) != (kAplicado > 0) || nunca;
            kAplicado = k;
            if (cambia && luces != null) foreach (var l in luces) if (l) l.enabled = k > 0;
            if (nunca && k <= 0) return;                 // todavía no bajaste: no se toca nada
            if (!cv) return;
            RenderSettings.fogColor = Color.Lerp(cv.niebla, niebla, k);
            RenderSettings.fogStartDistance = Mathf.Lerp(cv.nieblaDesde, nieblaDesde, k);
            RenderSettings.fogEndDistance = Mathf.Lerp(cv.nieblaHasta, nieblaHasta, k);
            if (!amb) amb = FindAnyObjectByType<AmbientSetup>();
            if (amb)
            {
                amb.sky = Color.Lerp(cv.cielo, cielo, k); amb.horizon = Color.Lerp(cv.horizonte, horizonte, k); amb.ground = Color.Lerp(cv.suelo_, suelo_, k);
                amb.intensity = Mathf.Lerp(cv.ambiente, ambiente, k); amb.Apply();
            }
            var cam = Camera.main;
            if (cam) { cam.farClipPlane = Mathf.Lerp(cv.lejos, lejos, k); cam.backgroundColor = Color.Lerp(cv.niebla, niebla, k); }
        }

        // Los hongos gigantes laten lento, cada luz a su ritmo.
        void Update()
        {
            if (kAplicado <= 0 || luces == null || lucesBase == null) return;
            float t = Time.time;
            for (int i = 0; i < luces.Length && i < lucesBase.Length; i++)
                if (luces[i]) luces[i].intensity = lucesBase[i] * (0.86f + 0.14f * Mathf.Sin(t * (0.5f + 0.07f * i) + i * 1.7f));
        }
    }
}
