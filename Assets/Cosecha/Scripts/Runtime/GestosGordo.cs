// Los gestos del Gordo (y del primo) atrás del mostrador: qué hace con la derecha según lo que dice, y cómo toma mate.
// Funciones puras, en sus propios ejes (x = su derecha, y = arriba, z = adelante): las dibuja Gordo.Cuerpo.cs.
using UnityEngine;

namespace Cosecha
{
    public enum GestoGordo { Puno, Golpe, Senala, Revolea }

    public struct ManoGordo
    {
        public Vector3 pos;         // desde el hombro; con «apoyada», desde donde descansa
        public Vector3 dir, pulgar; // hacia dónde van los nudillos y el pulgar
        public bool apoyada;        // la mano no cambia de giro: sube y baja donde está
    }

    public static class GestosGordo
    {
        static float S(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }

        // Cada frase tiene los suyos: los enojos golpean o sacuden el puño, los avisos señalan, las quejas revolean la mano.
        public static GestoGordo De(string categoria, int azar)
        {
            GestoGordo Uno(params GestoGordo[] g) => g[Mathf.Abs(azar) % g.Length];
            switch (categoria)
            {
                case "lento": return Uno(GestoGordo.Puno, GestoGordo.Golpe, GestoGordo.Senala);
                case "quieto": case "cuota_vencida": case "encargo_mal": case "b_cara": return Uno(GestoGordo.Golpe, GestoGordo.Puno);
                case "mostrador": case "cuota_apuro": case "bj_sienta": return GestoGordo.Golpe;
                case "lleno": case "dorado": case "cotorras": case "cotorras_gomera": case "brujo_sienta": return GestoGordo.Senala;
                case "venta": case "cuota": case "encargo_bien": case "deuda_saldada": case "salto": return GestoGordo.Puno;
                default: return Uno(GestoGordo.Revolea, GestoGordo.Senala, GestoGordo.Puno);
            }
        }

        // ---------- el golpe en la mesa: dos seguidos y uno más, al rato ----------
        public static readonly float[] Golpes = { 0.32f, 0.62f, 1.25f };
        public const float Alza = 0.17f, Levanta = 0.2f, Baja = 0.07f;     // metros que levanta el puño, y segundos en subir y en caer
        public static float AltoGolpe(float t)
        {
            float a = 0;
            foreach (float g in Golpes) a = Mathf.Max(a, t < g ? S((t - g + Levanta + Baja) / Levanta) * (1 - Mathf.Clamp01((t - g + Baja) / Baja)) : 0);
            return a * Alza;
        }
        // ¿Pegó entre un cuadro y el otro?
        public static bool Pega(float antes, float ahora) { foreach (float g in Golpes) if (antes < g && ahora >= g) return true; return false; }

        // La derecha a los t segundos de empezar a hablar. habla: 0..1, mientras sale el texto. jugador: hacia dónde está, en sus ejes.
        public static ManoGordo Mano(GestoGordo g, float t, float habla, Vector3 jugador)
        {
            float s = Mathf.Sin(t * 13f) * habla;
            switch (g)
            {
                case GestoGordo.Golpe: return new ManoGordo { apoyada = true, pos = Vector3.up * AltoGolpe(t) };
                case GestoGordo.Senala:
                    Vector3 d = new Vector3(Mathf.Clamp(jugador.x, -0.6f, 0.6f), Mathf.Clamp(jugador.y, -0.3f, 0.3f), 1).normalized;
                    return new ManoGordo { pos = new Vector3(-0.04f, -0.02f, 0.02f) + d * (0.56f + 0.05f * Mathf.Sin(t * 9f) * habla), dir = d, pulgar = Vector3.up };
                case GestoGordo.Revolea:
                    float w = Mathf.Sin(t * 5.5f) * (0.3f + 0.7f * habla);
                    return new ManoGordo { pos = new Vector3(0.26f + 0.05f * w, 0.02f + 0.06f * Mathf.Abs(w), 0.42f), dir = new Vector3(0.5f + 0.25f * w, 0.45f, 0.75f).normalized, pulgar = new Vector3(0.8f, -0.1f, -0.5f) };
                default:
                    return new ManoGordo { pos = new Vector3(0.1f, 0.12f + 0.055f * s, 0.42f + 0.02f * s), dir = new Vector3(-0.1f, 0.95f, 0.25f + 0.12f * s).normalized, pulgar = new Vector3(0, 0.2f, -1) };
            }
        }

        // ---------- el mate ----------
        public const float Lleva = 0.75f, Chupa = 1.5f, Sorbo = Lleva + Chupa + 0.75f;      // segundos: en total, un sorbo
        public const float Inclina = 24f;                   // grados que se vuelca hacia él
        // Cuánto está en la boca (0 = apoyado en el mostrador).
        public static float Mate(float t) => t < 0 || t >= Sorbo ? 0 : S(t / Lleva) * (1 - S((t - Lleva - Chupa) / (Sorbo - Lleva - Chupa)));
        public static float Espera(float azar) => 9f + 14f * azar;      // segundos entre un mate y otro
    }
}
