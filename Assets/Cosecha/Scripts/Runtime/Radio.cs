// La radio del mostrador (25/12, pedido del usuario): la música del juego sale de ahí. Parado enfrente y mirándola,
// E pasa al tema siguiente y R la apaga o la prende; los temas también pasan solos (MusicaLogic.TocaCambiar).
// La N sigue cambiando de tema desde cualquier lado. Funciones puras; la que suena es Musica.cs y la que se ve, RadioVista.cs.
using UnityEngine;

namespace Cosecha
{
    public static class Radio
    {
        // Sobre la tapa del mostrador, del lado contrario a la tolva y lejos de la balanza y del frasco. Local al club.
        public static Vector3 Lugar(float tolvaX) => new Vector3(tolvaX >= 0 ? -LadoX : LadoX, AltoMostrador, Fondo);
        public const float LadoX = 2.0f;
        public const float AltoMostrador = 1.08f;
        public const float Fondo = 1.05f;        // a mitad de la tapa: se alcanza desde el frente sin taparle la cara al Gordo

        public const float Alcance = 2.3f;       // hasta dónde llega la mano
        public const float Pegado = 0.9f;        // tan cerca que ya no importa para dónde mirás
        public const float Cono = 0.82f;         // coseno de unos 35°: hay que estar mirándola, si no la E es del mostrador

        /// <summary>¿El jugador la tiene a mano y la está mirando? Así la E no le roba el mostrador al que está parado frente al Gordo.</summary>
        public static bool Apuntada(Vector3 jugador, Vector2 mira, Vector3 radio)
        {
            var d = new Vector2(radio.x - jugador.x, radio.z - jugador.z);
            float dist = d.magnitude;
            if (dist > Alcance) return false;
            if (dist <= Pegado) return true;
            if (mira.sqrMagnitude < 1e-6f) return false;
            return Vector2.Dot(d / dist, mira.normalized) >= Cono;
        }

        /// <summary>Lo que dice la indicación de la E.</summary>
        public static string Indicacion(bool prendida) => prendida ? "Otro tema · R apaga la radio" : "Prender la radio";

        public const string Apagada = "Radio apagada";

        /// <summary>Dónde queda la aguja del dial, de 0 (punta izquierda) a 1: cada tema es una emisora.</summary>
        public static float Dial(int tema, int total)
        {
            if (total <= 1 || tema < 0) return 0.5f;
            return Mathf.Clamp01((float)tema / (total - 1));
        }
    }
}
