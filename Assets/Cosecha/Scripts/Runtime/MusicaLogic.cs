// Lógica pura de la música (sin AudioSource), para poder testearla en EditMode:
// qué tema sigue, cuánto sube o baja el volumen en cada cuadro, cuándo le toca entrar al que sigue (la música sale de
// la radio del mostrador, Radio.cs: los temas pasan solos, como en una radio) y el rótulo que avisa el tema.
using UnityEngine;

namespace Cosecha
{
    public static class MusicaLogic
    {
        public const float Volumen = 0.35f;     // la música va de fondo: por debajo de los efectos
        public const float Entrada = 2.5f;      // segundos que tarda en aparecer al arrancar o al cambiar de tema
        public const float Silencio = 0.4f;     // segundos que tarda en callarse con M
        public const float Cruce = Entrada;     // cuánto antes del final de un tema entra el que sigue
        public const float MinimoAlAire = 150f; // un loop corto (hay de 30 s) se repite hasta cumplir esto antes de dar paso

        /// <summary>El tema que sigue, dando la vuelta al final. -1 si no hay temas.</summary>
        public static int Siguiente(int actual, int total)
        {
            if (total <= 0) return -1;
            if (actual < 0) return 0;
            return (actual + 1) % total;
        }

        /// <summary>Un paso del fundido: lleva el volumen hacia el objetivo y tarda <paramref name="segundos"/> en recorrer el volumen pleno.</summary>
        public static float Fundido(float actual, float objetivo, float dt, float segundos, float pleno = Volumen)
        {
            if (segundos <= 0f) return objetivo;
            return Mathf.MoveTowards(actual, objetivo, pleno * dt / segundos);
        }

        /// <summary>A qué volumen tiene que llegar: nada si se calló todo con M o si la radio está apagada; si no, el de fondo por la perilla de «Música» de Opciones (0 a 1).</summary>
        public static float Objetivo(bool callada, bool apagada, float perilla = 1f) => callada || apagada ? 0f : Volumen * Mathf.Clamp01(perilla);

        /// <summary>¿Le toca entrar al tema que sigue? Cuando al que suena le queda menos que el cruce y ya cumplió su rato al aire.</summary>
        public static bool TocaCambiar(float tiempo, float largo, float alAire, int total)
        {
            if (total <= 1 || largo <= 0f) return false;
            return tiempo >= largo - Cruce && alAire + Cruce >= MinimoAlAire;
        }

        /// <summary>El tema guardado, buscado por su clave (el nombre del archivo, que no cambia si se agregan temas). Si ya no está, el de arranque.</summary>
        public static int IndiceDe(string[] claves, string clave, int porDefecto)
        {
            int n = claves == null ? 0 : claves.Length;
            if (n == 0) return -1;
            if (!string.IsNullOrEmpty(clave)) for (int i = 0; i < n; i++) if (claves[i] == clave) return i;
            return Mathf.Clamp(porDefecto, 0, n - 1);
        }

        /// <summary>Cuánto se mueve el parlante, de 0 a 1: la fuerza de este cuadro contra el pico reciente, así no depende del volumen.</summary>
        public static float Pulso(float fuerza, ref float pico, float dt)
        {
            pico = Mathf.Max(pico * Mathf.Exp(-dt / PicoDura), fuerza);
            return pico < 1e-4f ? 0f : Mathf.Clamp01(fuerza / pico);
        }
        public const float PicoDura = 4f;       // segundos que el pico tarda en olvidarse: un pasaje suave vuelve a mover el parlante

        public static string Rotulo(string nombre, int indice, int total) => $"Radio: {nombre} ({indice + 1} de {total})";
    }
}
