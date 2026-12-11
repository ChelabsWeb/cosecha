// Lógica pura de la música (sin AudioSource), para poder testearla en EditMode:
// qué tema sigue, cuánto sube o baja el volumen en cada cuadro y el rótulo que avisa el tema.
using UnityEngine;

namespace Cosecha
{
    public static class MusicaLogic
    {
        public const float Volumen = 0.35f;     // la música va de fondo: por debajo de los efectos
        public const float Entrada = 2.5f;      // segundos que tarda en aparecer al arrancar o al cambiar de tema
        public const float Silencio = 0.4f;     // segundos que tarda en callarse con M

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

        public static string Rotulo(string nombre, int indice, int total) => $"Música: {nombre} ({indice + 1} de {total})";
    }
}
