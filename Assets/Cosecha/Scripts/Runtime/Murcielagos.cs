// Línea cueva (vuelta 2): los murciélagos de abajo. Cuelgan del techo en colonias; cuando pasás cerca (o pasa la
// vagoneta) se largan, dan vueltas un rato y vuelven a colgarse. No tocan la plata ni las plantas: son ambiente.
// La lógica va acá, sin escena; MurcielagosVista.cs los dibuja.
using UnityEngine;

namespace Cosecha
{
    public enum Bicho { Colgado, Saliendo, Volando, Volviendo }

    public static class Murcielagos
    {
        public const float Susto = 5.5f;       // a esta distancia, mirando de arriba, se asustan
        public const float SustoAlto = 10f;    // y con este desnivel como mucho (la otra galería queda 35 m más abajo)
        public const float Salida = 0.9f;      // lo que tardan en soltarse y entrar en la ronda
        public const float Vuelo = 7f;         // segundos dando vueltas
        public const float VueloMax = 16f;     // si seguís ahí abajo, igual se cansan
        public const float Vuelta = 1.5f;      // lo que tardan en volver a colgarse
        public const float Calma = 6f;         // recién colgados, este rato no se asustan
        public const float Oye = 18f;
        public const float Baja = 0.5f, Sube = 0.45f;   // cuánto se mueve la ronda para abajo y para arriba de su centro

        public static bool Asusta(Vector3 percha, Vector3 quien)
        {
            float dx = percha.x - quien.x, dz = percha.z - quien.z, dy = percha.y - quien.y;
            return dx * dx + dz * dz < Susto * Susto && dy > -1f && dy < SustoAlto;
        }

        // Dónde va el bicho a los t segundos de ronda: una vuelta que se abre y se cierra, subiendo y bajando un poco.
        public static Vector3 Ronda(Vector3 centro, float radio, float fase, float t)
        {
            float sentido = Mathf.Sin(fase * 7.3f) >= 0 ? 1 : -1;
            float a = fase + sentido * t * (1.7f + 0.5f * Mathf.Sin(fase * 3.1f));
            float r = radio * (0.7f + 0.3f * Mathf.Sin(1.3f * t + fase * 5f));
            float y = (Baja + Sube) * 0.5f * Mathf.Sin(2.1f * t + fase * 2f) + (Sube - Baja) * 0.5f;
            return new Vector3(centro.x + Mathf.Cos(a) * r, centro.y + y, centro.z + Mathf.Sin(a) * r);
        }

        public static float Volumen(float distancia) { float k = Mathf.Clamp01(1 - distancia / Oye); return k * k; }
    }

    public sealed class Murcielago
    {
        public readonly Vector3 percha, centro;
        public readonly float radio, fase, demora;
        public Bicho Estado { get; private set; } = Bicho.Colgado;
        public Vector3 Pos { get; private set; }
        public Vector3 Rumbo { get; private set; } = Vector3.forward;   // hacia dónde va (para girarlo)
        float t, ronda, calma; Vector3 desde; bool avisar;

        public Murcielago(Vector3 percha, Vector3 centro, float radio, float fase, float demora)
        {
            this.percha = percha; this.centro = centro; this.radio = radio; this.fase = fase; this.demora = Mathf.Max(0, demora);
            Pos = percha;
        }

        public void Espantar() { if (Estado == Bicho.Colgado) { calma = 0; Soltar(); } }
        void Soltar() { Estado = Bicho.Saliendo; t = -demora; ronda = 0; avisar = true; }

        // Verdadero en el cuadro en que se suelta del techo. susto: hay alguien cerca de su percha.
        public bool Tick(float dt, bool susto)
        {
            var antes = Pos; bool salio = false;
            switch (Estado)
            {
                case Bicho.Colgado:
                    calma -= dt;
                    if (susto && calma <= 0) Soltar();
                    break;
                case Bicho.Saliendo:
                    t += dt;
                    if (t < 0) break;                         // cada uno se larga a su tiempo: que no salgan todos juntos
                    if (avisar) { salio = true; avisar = false; }
                    ronda += dt;
                    float u = Mathf.Clamp01(t / Murcielagos.Salida);
                    Pos = Vector3.Lerp(percha, Murcielagos.Ronda(centro, radio, fase, ronda), u * u * (3 - 2 * u));
                    if (u >= 1) Estado = Bicho.Volando;
                    break;
                case Bicho.Volando:
                    ronda += dt;
                    Pos = Murcielagos.Ronda(centro, radio, fase, ronda);
                    if (ronda >= Murcielagos.VueloMax || (!susto && ronda >= Murcielagos.Vuelo)) { Estado = Bicho.Volviendo; t = 0; desde = Pos; }
                    break;
                case Bicho.Volviendo:
                    t += dt;
                    float v = Mathf.Clamp01(t / Murcielagos.Vuelta);
                    Pos = Vector3.Lerp(desde, percha, v * v * (3 - 2 * v));
                    if (v >= 1) { Estado = Bicho.Colgado; Pos = percha; calma = Murcielagos.Calma; }
                    break;
            }
            var d = Pos - antes;
            if (d.sqrMagnitude > 1e-8f) Rumbo = d.normalized;
            return salio;
        }
    }
}
