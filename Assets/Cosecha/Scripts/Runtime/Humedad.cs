// La cueva, tanda 4 (CAPITULO2): humedad por grupo de macetas, moho y ventilación. Lógica pura con tests.
// Decidido el 16/12:
// - El moho no mata. Pasado el umbral, parte de los cogollos que maduran salen con moho y valen la mitad.
//   Lo que queda maduro sin cosechar también se va mohoseando de a poco.
// - Se combate con ventilación por grupo: primero un ventilador y después un extractor, en el tablero.
// - Los cogollos con moho se venden igual, a la mitad.
// El medidor tiende a un equilibrio (sube por la lámpara, seca por la ventilación), así un paso grande da lo mismo que
// muchos chicos. Cada lámpara nueva pide mejor ventilación: sodio sin nada pasa el umbral despacio; el ventilador
// alcanza para sodio y LED; el sol de bolsillo pide el extractor.
using UnityEngine;

namespace Cosecha
{
    public static class Humedad
    {
        public const float Umbral = 0.6f;      // por encima, aparece el moho
        public const float MohoMax = 0.6f;     // con el medidor lleno, 6 de cada 10 cogollos que maduran
        public const float MohoMult = 0.5f;    // lo que vale un cogollo con moho
        public const float ContagioT = 40f;    // con el medidor lleno, una planta madura tarda unos 40 s en mohosearse
        public const int VentMax = 2;

        public static readonly string[] Vents = { "Sin ventilación", "Ventilador", "Extractor" };
        public static readonly float[] Sube = { 0f, 0.004f, 0.006f, 0.009f };   // por nivel de lámpara (Macetas.Luces)
        public static readonly float[] Seca = { 0.005f, 0.012f, 0.03f };        // por ventilación: la cueva sola seca poco
        // [grupo][nivel que comprás - 1] (vuelta 2, sim/cueva.py): más o menos la cuarta parte de la lámpara que acompañan
        public static readonly float[][] Costo =
        {
            new[] { 1500000f, 6000000f },
            new[] { 2000000f, 7000000f },
            new[] { 2500000f, 8000000f },
            new[] { 3000000f, 9000000f },
            new[] { 3500000f, 10000000f },
            new[] { 4000000f, 11000000f },
        };

        public static string KeyVent(int g) => "vent" + g;
        public static int GrupoDe(string key) =>
            key != null && key.StartsWith("vent") && int.TryParse(key.Substring(4), out int g) && g >= 0 && g < Macetas.Grupos ? g : -1;

        public static int Vent(GameState s, int g) => Mathf.Clamp(s.Lv(KeyVent(g)), 0, VentMax);

        public static float Nivel(GameState s, int g) =>
            s.humedad != null && g >= 0 && g < s.humedad.Length ? Mathf.Clamp01(s.humedad[g]) : 0f;

        // Hacia dónde va el medidor del grupo con su lámpara y su ventilación (puede pasar de 1: llega al tope).
        public static float Equilibrio(GameState s, int g) =>
            Macetas.Activa(s, g) ? Sube[Macetas.Luz(s, g)] / Seca[Vent(s, g)] : 0f;

        // Avanza el medidor de cada grupo. Solución exacta de dh/dt = sube - seca·h: no depende del paso.
        public static void Tick(GameState s, float dt)
        {
            if (dt <= 0) return;
            Asegurar(s);
            for (int g = 0; g < Macetas.Grupos; g++)
            {
                float eq = Equilibrio(s, g), k = Seca[Vent(s, g)];
                s.humedad[g] = Mathf.Clamp01(eq + (s.humedad[g] - eq) * Mathf.Exp(-k * dt));
            }
        }

        // Chance de que un cogollo que madura salga con moho.
        public static float ProbMoho(float h) => h <= Umbral ? 0f : MohoMax * Mathf.Clamp01((h - Umbral) / (1 - Umbral));

        // Chance de que un cogollo maduro y sano se mohosee en dt segundos.
        public static float Contagio(float h, float dt) => ProbMoho(h) / MohoMax * dt / ContagioT;

        public static float Valor(GameState s, int raza, bool dorado, bool moho, bool arco = false) =>
            Economy.ValorCogollo(s, raza) * (dorado ? Economy.MultEspecial(true, arco) : moho ? MohoMult : 1f);

        // El tanque cuenta los dorados y los con moho aparte; ninguno puede pasar de lo que hay.
        public static void Acotar(GameState s)
        {
            s.gold = Mathf.Clamp(s.gold, 0, s.bag);
            s.arco = Mathf.Clamp(s.arco, 0, s.gold);
            s.moho = Mathf.Clamp(s.moho, 0, s.bag - s.gold);
        }

        // El medidor de un grupo al tope (el panel de admin, para probar el moho).
        public static void Llenar(GameState s, int g)
        {
            Asegurar(s);
            if (g >= 0 && g < s.humedad.Length) s.humedad[g] = 1f;
        }

        static void Asegurar(GameState s)
        {
            if (s.humedad == null || s.humedad.Length != Macetas.Grupos)
            {
                var h = new float[Macetas.Grupos];
                if (s.humedad != null) System.Array.Copy(s.humedad, h, Mathf.Min(h.Length, s.humedad.Length));
                s.humedad = h;
            }
        }

        // ---------- tienda (la venden en el tablero, con las lámparas) ----------
        public static bool CanBuy(GameState s, int g, out float cost, out string blocked)
        {
            blocked = null; cost = 0;
            int v = Vent(s, g);
            if (v >= VentMax) { blocked = "Al máximo"; return false; }
            if (Macetas.Luz(s, g) == 0) { blocked = "Primero prendé el grupo " + (g + 1); return false; }
            cost = Costo[g][v];
            return s.money >= cost;
        }

        public static bool TryBuy(GameState s, int g)
        {
            if (!CanBuy(s, g, out float cost, out _)) return false;
            s.money -= cost;
            s.SetLv(KeyVent(g), Vent(s, g) + 1);
            return true;
        }

        public static string Nombre(GameState s, int g) { int v = Vent(s, g); return Vents[Mathf.Min(v + 1, VentMax)]; }

        public static string Efecto(GameState s, int g)
        {
            int v = Vent(s, g);
            if (v >= VentMax) return $"La humedad se queda en {Pct(Hacia(s, g, v))}";
            if (!Macetas.Activa(s, g)) return "Seca el aire del grupo";
            return $"Con esta lámpara la humedad va a {Pct(Hacia(s, g, v))} → {Pct(Hacia(s, g, v + 1))}";
        }

        static float Hacia(GameState s, int g, int vent) => Mathf.Clamp01(Sube[Macetas.Luz(s, g)] / Seca[vent]);
        public static string Pct(float h) => Mathf.RoundToInt(Mathf.Clamp01(h) * 100) + "\u00a0%";   // sin cortar el renglón entre el número y el %
    }
}
