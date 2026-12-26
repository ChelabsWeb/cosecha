// La música del juego: sale de la radio del mostrador (Radio.cs) y se escucha en toda la chacra.
// Los temas pasan solos con un fundido cruzado, como en una radio; un loop corto se repite hasta cumplir su rato al aire.
// E frente a la radio (o N desde cualquier lado) pasa al siguiente; R frente a la radio la apaga o la prende.
// M calla todo, música y efectos. El tema elegido y el apagado se acuerdan entre partidas.
// Los temas son provisorios hasta que esté la banda de sonido del autor: ver Audio/Musica/LICENCIAS.md.
using UnityEngine;

namespace Cosecha
{
    public sealed class Musica : MonoBehaviour
    {
        public AudioClip[] temas;
        public string[] nombres;
        public int inicial;            // con cuál arranca una instalación nueva
        public bool muted;

        /// <summary>Avisa el rótulo del tema cuando cambia solo (el que lo cambia a mano ya recibe el rótulo de Siguiente).</summary>
        public event System.Action<string> AlPasar;

        const string PrefTema = "cosecha.radio.tema", PrefApagada = "cosecha.radio.apagada";

        AudioSource suena, sale;      // el tema actual y el que se va apagando
        int actual = -1;
        bool pausada;                 // apagada y ya en silencio: el tema queda donde estaba
        float alAire, pico;
        readonly float[] muestras = new float[256];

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

        void Start()
        {
            int i = MusicaLogic.IndiceDe(Claves(), GameState.NoSave ? null : PlayerPrefs.GetString(PrefTema, ""), inicial);
            Prendida = GameState.NoSave || PlayerPrefs.GetInt(PrefApagada, 0) == 0;
            if (i >= 0) Poner(i);
        }

        public int Actual => actual;
        public int Total => temas == null ? 0 : temas.Length;
        public bool Prendida { get; private set; } = true;
        /// <summary>Cuánto se mueve el parlante en este cuadro, de 0 a 1.</summary>
        public float Pulso { get; private set; }
        public string Nombre(int i) => nombres != null && i >= 0 && i < nombres.Length ? nombres[i] : temas[i].name;
        /// <summary>El rótulo del tema que suena, o null si no hay temas.</summary>
        public string Rotulo => actual < 0 ? null : MusicaLogic.Rotulo(Nombre(actual), actual, Total);

        string[] Claves()
        {
            var c = new string[Total];
            for (int i = 0; i < c.Length; i++) c[i] = temas[i] ? temas[i].name : "";
            return c;
        }

        /// <summary>Pasa al tema siguiente (y prende la radio si estaba apagada). Devuelve el rótulo para avisarlo, o null si no hay temas.</summary>
        public string Siguiente()
        {
            int i = MusicaLogic.Siguiente(actual, Total);
            if (i < 0) return null;
            Prendida = true;
            Poner(i);
            Guardar();
            return Rotulo;
        }

        public void Prender(bool si)
        {
            if (Prendida == si) return;
            Prendida = si;
            Guardar();
        }

        void Poner(int i)
        {
            (suena, sale) = (sale, suena);
            if (pausada) { sale.Stop(); pausada = false; }   // el que estaba en pausa era el que ahora sale: no tiene que volver a sonar
            actual = i; alAire = 0;
            suena.clip = temas[i]; suena.volume = 0; suena.time = 0; suena.Play();
        }

        void Guardar()
        {
            if (GameState.NoSave || actual < 0) return;
            PlayerPrefs.SetString(PrefTema, temas[actual] ? temas[actual].name : "");
            PlayerPrefs.SetInt(PrefApagada, Prendida ? 0 : 1);
        }

        void Update()
        {
            if (actual < 0) return;
            float dt = Time.unscaledDeltaTime;
            if (Prendida && pausada) { suena.UnPause(); pausada = false; }
            float objetivo = MusicaLogic.Objetivo(muted, !Prendida, Ajustes.Vol(Opciones.Actual.volMusica));   // la perilla de «Música» de Opciones
            suena.volume = MusicaLogic.Fundido(suena.volume, objetivo, dt, objetivo > 0f ? MusicaLogic.Entrada : MusicaLogic.Silencio);
            if (!Prendida && !pausada && suena.volume <= 0f) { suena.Pause(); pausada = true; }
            if (sale.isPlaying)
            {
                sale.volume = MusicaLogic.Fundido(sale.volume, 0f, dt, MusicaLogic.Silencio * 2);
                if (sale.volume <= 0f) sale.Stop();
            }
            if (pausada) { Pulso = 0f; return; }

            alAire += dt;
            if (suena.clip && MusicaLogic.TocaCambiar(suena.time, suena.clip.length, alAire, Total))
            {
                Poner(MusicaLogic.Siguiente(actual, Total));
                Guardar();
                AlPasar?.Invoke(Rotulo);
            }

            suena.GetOutputData(muestras, 0);
            float suma = 0f;
            for (int k = 0; k < muestras.Length; k++) suma += muestras[k] * muestras[k];
            float p = MusicaLogic.Pulso(Mathf.Sqrt(suma / muestras.Length), ref pico, dt);
            Pulso = Mathf.Lerp(Pulso, p, 1f - Mathf.Exp(-dt * 20f));
        }
    }
}
