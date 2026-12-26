// Línea cueva (vuelta 2): las goteras de abajo. Cada una suelta una gota cada tanto; la gota cae del techo al charco
// y ahí salpica y suena. No toca la plata ni la humedad de las macetas: es ambiente.
// La lógica va acá, sin escena; GoterasVista.cs mueve las gotas.
using UnityEngine;

namespace Cosecha
{
    public static class Goteras
    {
        public const float G = 9.8f;                       // caen como cualquier cosa
        public const float EsperaMin = 2.2f, EsperaMax = 6.5f;   // segundos entre gota y gota
        public const float Oye = 16f;                      // más lejos que esto no se escucha
        public const float Despierta = 30f;                // más lejos que esto la gotera ni se mueve (la otra galería queda a 35 m)

        public static float Dura(float alto) => Mathf.Sqrt(2 * Mathf.Max(0, alto) / G);
        public static float Baja(float t) => 0.5f * G * t * t;
        public static float Espera(float azar) => Mathf.Lerp(EsperaMin, EsperaMax, Mathf.Clamp01(azar));
        // Fuerte al lado, nada a los Oye metros: cae rápido para que se note de dónde viene.
        public static float Volumen(float distancia) { float k = Mathf.Clamp01(1 - distancia / Oye); return k * k; }
    }

    public sealed class Gotera
    {
        public readonly float alto;                        // del techo al charco
        public float Espera { get; private set; }
        public float Cayendo { get; private set; } = -1;   // segundos que lleva cayendo; -1, todavía cuelga
        public bool EnElAire => Cayendo >= 0;
        public float Caida => EnElAire ? Mathf.Min(alto, Goteras.Baja(Cayendo)) : 0;   // metros que bajó

        public Gotera(float alto, float azar) { this.alto = Mathf.Max(0.1f, alto); Espera = Goteras.Espera(azar) * Mathf.Clamp01(azar); }

        // Verdadero en el cuadro en que la gota pega en el charco. azar (0 a 1) decide cuánto tarda la próxima.
        public bool Tick(float dt, float azar)
        {
            if (EnElAire)
            {
                Cayendo += dt;
                if (Cayendo < Goteras.Dura(alto)) return false;
                Cayendo = -1; Espera = Goteras.Espera(azar);
                return true;
            }
            Espera -= dt;
            if (Espera <= 0) Cayendo = 0;
            return false;
        }
    }
}
