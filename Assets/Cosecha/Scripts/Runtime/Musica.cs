// Música provisoria de fondo: un tema en loop que entra de a poco. M la calla junto con los efectos.
// N pasa al tema siguiente con un fundido cruzado (solo mientras se elige la música; ver Audio/Musica/LICENCIAS.md).
using UnityEngine;

namespace Cosecha
{
    public sealed class Musica : MonoBehaviour
    {
        public AudioClip[] temas;
        public string[] nombres;
        public bool muted;

        AudioSource suena, sale;      // el tema actual y el que se va apagando
        int actual = -1;

        void Awake()
        {
            suena = Fuente();
            sale = Fuente();
        }

        AudioSource Fuente()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.loop = true; s.playOnAwake = false; s.spatialBlend = 0; s.volume = 0; s.priority = 0; s.ignoreListenerPause = true;
            return s;
        }

        void Start() { Siguiente(); }

        public int Actual => actual;
        public string Nombre(int i) => nombres != null && i >= 0 && i < nombres.Length ? nombres[i] : temas[i].name;

        /// <summary>Pasa al tema siguiente y devuelve el rótulo para avisarlo, o null si no hay temas.</summary>
        public string Siguiente()
        {
            int n = temas == null ? 0 : temas.Length;
            int i = MusicaLogic.Siguiente(actual, n);
            if (i < 0) return null;
            (suena, sale) = (sale, suena);
            actual = i;
            suena.clip = temas[i]; suena.volume = 0; suena.Play();
            return MusicaLogic.Rotulo(Nombre(i), i, n);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float objetivo = muted ? 0f : MusicaLogic.Volumen;
            suena.volume = MusicaLogic.Fundido(suena.volume, objetivo, dt, muted ? MusicaLogic.Silencio : MusicaLogic.Entrada);
            if (sale.isPlaying)
            {
                sale.volume = MusicaLogic.Fundido(sale.volume, 0f, dt, MusicaLogic.Silencio * 2);
                if (sale.volume <= 0f) sale.Stop();
            }
        }
    }
}
