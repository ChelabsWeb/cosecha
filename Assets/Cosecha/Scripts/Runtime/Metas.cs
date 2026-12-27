// Las metas de cogollos (ROADMAP §9, tanda G3, 26/12): 100, 250, 500, 1.000, 2.500… hasta mil millones. Cuentan todo lo
// vendido (GameState.sold), también lo que venden los empleados. Conviven con la deuda: no tienen plazo y no bloquean nada.
// Al llegar a una cobrás un premio en plata y el cogollo de oro de la plaza crece. Funciones puras: las usan el juego, el
// HUD, el cartel (MetasVista.cs) y los tests. El simulador (sim/economia.py) usa los mismos números.
using UnityEngine;

namespace Cosecha
{
    public static class Metas
    {
        public const int Cuantas = 22;             // la última: 1.000.000.000 (GameState.sold es un int)
        public const float Parte = 0.10f;          // el premio: esta parte de todo lo que ganaste hasta ahí. PROVISORIO
        static readonly int[] Mantisa = { 100, 250, 500 };

        // Cuántos cogollos pide la meta i (desde 0).
        public static int Cogollos(int i)
        {
            i = Mathf.Clamp(i, 0, Cuantas - 1);
            int n = Mantisa[i % 3];
            for (int k = i / 3; k > 0; k--) n *= 10;
            return n;
        }

        public static int Cumplidas(GameState s) => s == null ? 0 : Mathf.Clamp(s.metas, 0, Cuantas);
        public static bool Todas(GameState s) => Cumplidas(s) >= Cuantas;
        public static int Proxima(GameState s) => Todas(s) ? 0 : Cogollos(Cumplidas(s));
        public static bool Llego(GameState s) => s != null && !Todas(s) && s.sold >= Proxima(s);
        // Cuánto de la próxima meta llevás vendido (0..1).
        public static float Avance(GameState s) => s == null ? 0 : Todas(s) ? 1 : Mathf.Clamp01((float)((double)s.sold / Proxima(s)));

        // Cuántas metas hay con esos cogollos ya vendidos: para las partidas de antes, que no las traen anotadas.
        public static int Pasadas(int vendidos)
        {
            int n = 0; while (n < Cuantas && vendidos >= Cogollos(n)) n++;
            return n;
        }

        public static float Premio(GameState s) => s == null || Todas(s) ? 0 : Redondo(Parte * Mathf.Max(0, s.earned));

        // Dos cifras que se leen de un vistazo: 384,7 → 380 · 11.582 → 12.000.
        public static float Redondo(float v)
        {
            if (!(v > 1)) return 1;
            double paso = System.Math.Pow(10, System.Math.Max(0, System.Math.Floor(System.Math.Log10(v)) - 1));
            return (float)(System.Math.Round(v / paso, System.MidpointRounding.AwayFromZero) * paso);
        }

        // Da por cumplida la próxima meta y paga el premio. Devuelve cuál fue (desde 0), o -1 si todavía no llegó.
        public static int Cumplir(GameState s, out float premio)
        {
            premio = 0;
            if (!Llego(s)) return -1;
            premio = Premio(s);
            s.money += premio; s.earned += premio;
            return s.metas++;
        }

        // ---------- el cogollo de oro del cartel ----------
        public const float AltoInicio = 0.85f, AltoPaso = 0.1f;   // metros
        public static float Alto(int cumplidas) => AltoInicio + AltoPaso * Mathf.Clamp(cumplidas, 0, Cuantas);

        // ---------- textos ----------
        public static string Aviso(int meta, float premio) => $"Meta cumplida: {Cifras.Cantidad(Cogollos(meta))} cogollos vendidos. Cobraste {Economy.Money(premio)}.";
        public static string Cartel(GameState s) => Todas(s) ? "Todas las metas cumplidas" : "Próxima meta: " + Cifras.Cantidad(Proxima(s));
        public static string Festejo(int meta) => $"¡Llegaste a {Cifras.Cantidad(Cogollos(meta))}!";
        // En el HUD: «642 de 1.000».
        public static string Dato(GameState s) => s == null || Todas(s) ? "" : $"{Cifras.Cantidad(s.sold)} de {Cifras.Cantidad(Proxima(s))}";
    }
}
