// Cómo se mueve un cuerpo con esqueleto (Rasta.fbx): qué clip pesa cuánto según la rapidez, a qué ritmo avanza el paso para
// que el pie no patine, el salto, la caída y el pase de subirse o bajarse de un vehículo. Funciones puras: las usan
// CuerpoVista y los tests.
using UnityEngine;

namespace Cosecha
{
    public struct MezclaPaso { public float quieto, camina, trota, corre; public float Suma => quieto + camina + trota + corre; }

    public static class Paso
    {
        // Lo que avanza cada clip (m/s) y lo que mide su ciclo entero, dos pasos (m). Los mide rasta.py («PISADA»): lo que
        // se corre para atrás el pie que está apoyado.
        public const float VelCamina = 0.96f, VelTrota = 5.83f, VelCorre = 8.88f;
        public const float CicloCamina = 1.28f, CicloTrota = 5.44f, CicloCorre = 5.92f;
        // En qué parte del ciclo tiene el pie izquierdo más adelante cada clip: se corren para que vayan juntos.
        public const float FaseTrota = 0.96f, FaseCorre = 0.85f;
        public const float Arranca = 0.15f, Anda = 0.9f;          // m/s: de quieto a caminando

        static float S(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }

        public static MezclaPaso Mezcla(float v)
        {
            float anda = S((v - Arranca) / (Anda - Arranca));
            float t = Mathf.Clamp01((v - VelCamina) / (VelTrota - VelCamina)), c = Mathf.Clamp01((v - VelTrota) / (VelCorre - VelTrota));
            return new MezclaPaso { quieto = 1 - anda, camina = anda * (1 - t), trota = anda * t * (1 - c), corre = anda * c };
        }

        // Metros por ciclo a esa rapidez: entre un clip y el siguiente, en proporción a lo que pesa cada uno.
        public static float Ciclo(float v) =>
            v <= VelTrota ? Mathf.Lerp(CicloCamina, CicloTrota, Mathf.InverseLerp(VelCamina, VelTrota, v))
                          : Mathf.Lerp(CicloTrota, CicloCorre, Mathf.InverseLerp(VelTrota, VelCorre, v));

        // Cuánto avanza la fase (0..1 = dos pasos) en dt.
        public static float Avanza(float fase, float v, float dt) => Mathf.Repeat(fase + v / Ciclo(v) * dt, 1f);

        // ---------- salto ----------
        public const float SaltaDesde = 0.3f;       // el clip arranca agachado: se entra cuando ya despegó
        public const float AireMinimo = 0.18f;      // menos que esto en el aire es un escalón, no un salto
        public const float CaeDesde = 0.1f, CaeDura = 0.5f;
        // Cuánto pesa el clip de caer, desde que tocó el piso: entra de golpe y se va. Corriendo casi no se nota.
        public static float Cae(float t, float v) => t < 0 || t >= CaeDura ? 0 : S(t / 0.07f) * (1 - S((t - 0.16f) / (CaeDura - 0.16f))) * Mathf.Lerp(0.8f, 0.25f, v / 4f);

        // ---------- subirse y bajarse ----------
        public const float Sube = 0.6f, Baja = 0.5f;            // segundos
        public const float Brinco = 0.22f;                      // metros que se eleva el cuerpo a mitad de camino
        public const float PiernaPorArriba = 0.62f, PiernaApoyo = 0.16f;    // y lo que se levanta cada pie
        public static float Pase(float k) => S(k);
        public static float Arco(float k, float alto) => Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) * alto;
        // ¿Qué pierna pasa por arriba del asiento? La del lado de allá: si venís de la izquierda, la derecha.
        public static bool CruzaDerecha(float ladoDeDondeViene) => ladoDeDondeViene <= 0;

        // ---------- lo que cuelga ----------
        // Un paso de un resorte amortiguado (estable aunque el cuadro sea largo).
        public static void Resorte(ref Vector3 x, ref Vector3 v, Vector3 meta, float dureza, float freno, float dt)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(dt / 0.012f)); float h = dt / n;
            for (int i = 0; i < n; i++) { v += ((meta - x) * dureza - v * freno) * h; x += v * h; }
        }
        public static void Resorte(ref float x, ref float v, float meta, float dureza, float freno, float dt)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(dt / 0.012f)); float h = dt / n;
            for (int i = 0; i < n; i++) { v += ((meta - x) * dureza - v * freno) * h; x += v * h; }
        }

        // ---------- la cara ----------
        public const float Abierto = 0.3f, Drogado = 0.62f;     // cuánto tapa el párpado
        // El parpadeo: baja y sube en un instante, cada tres o cuatro segundos (nunca parejo).
        public static float Parpadeo(float t) { float p = Mathf.Repeat(t, 3.7f), q = Mathf.Repeat(t, 5.3f); float d = Mathf.Min(p, q); return d < 0.16f ? Mathf.Sin(d / 0.16f * Mathf.PI) : 0; }
    }
}
