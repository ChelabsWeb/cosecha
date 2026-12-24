// Salto de valla (Zapatillas con resorte): con Espacio frente a la valla de un corral, el jugador la pasa en arco
// y cae del otro lado con envión. Lógica pura; PlayerController la aplica.
using UnityEngine;

namespace Cosecha
{
    public static class Salto
    {
        public const string Item = "resorte";
        public const float Duracion = 0.55f;     // s en el aire
        public const float Margen = 0.4f;        // m de aire entre los pies y el borde de la valla
        public const float Alcance = 1.25f;      // m desde el jugador hasta la valla para que salte
        public const float Pasada = 0.95f;       // m que cae más allá de la valla
        public const float Mirando = 0.5f;       // coseno mínimo entre la mirada y la valla (≈60°)
        public const float AlturaMax = 1.8f;     // más alto que esto no se salta
        public const float EnvionMult = 1.5f;    // velocidad al caer, sobre la normal
        public const float EnvionDura = 1.4f;    // s hasta volver a la velocidad normal

        // ¿Se puede saltar esta valla? frente = hacia dónde mira el jugador (plano), haciaValla = del jugador a la valla.
        public static bool Puede(bool tieneResorte, bool enPiso, float distancia, float altoValla, Vector3 frente, Vector3 haciaValla)
        {
            if (!tieneResorte || !enPiso) return false;
            if (distancia > Alcance || altoValla > AlturaMax) return false;
            frente.y = 0; haciaValla.y = 0;
            if (frente.sqrMagnitude < 1e-6f || haciaValla.sqrMagnitude < 1e-6f) return false;
            return Vector3.Dot(frente.normalized, haciaValla.normalized) >= Mirando;
        }

        // Dónde cae: cruzando la valla en perpendicular. punto = donde pega el rayo, adentro = -normal de la cara tocada.
        public static Vector3 Destino(Vector3 punto, Vector3 adentro, float grosor)
        {
            adentro.y = 0;
            if (adentro.sqrMagnitude < 1e-6f) return punto;
            return punto + adentro.normalized * (grosor + Pasada);
        }

        // Posición de los pies a lo largo del salto (t de 0 a 1): avanza parejo y pasa por la cima a mitad de camino.
        public static Vector3 Arco(Vector3 desde, Vector3 hasta, float cima, float t)
        {
            t = Mathf.Clamp01(t);
            var p = Vector3.Lerp(desde, hasta, t);
            float medio = (desde.y + hasta.y) * 0.5f;
            float alto = Mathf.Max(0, cima - medio);
            p.y += 4f * alto * t * (1 - t);
            return p;
        }

        // Multiplicador de velocidad después de caer: arranca en EnvionMult y vuelve a 1 suave.
        public static float Envion(float desdeQueCayo)
        {
            if (desdeQueCayo < 0 || desdeQueCayo >= EnvionDura) return 1f;
            float k = 1 - desdeQueCayo / EnvionDura;
            return 1 + (EnvionMult - 1) * k * k;
        }
    }
}
