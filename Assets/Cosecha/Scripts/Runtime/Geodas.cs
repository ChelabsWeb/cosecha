// Línea cueva (enjambre, 25/12): las geodas de la galería. Piedras redondas metidas en la pared, con tres puntitas
// de cristal que asoman. A los golpes (E) se parten y sueltan plata; de vez en cuando sale una dorada, que paga mucho
// más. Con el tiempo la pared vuelve a soltar otra en el mismo hueco. Pariente de los hallazgos de arriba (Hallazgos.cs).
// Acá va la cuenta, sin escena.
using UnityEngine;

namespace Cosecha
{
    public static class Geodas
    {
        // ---------- números provisorios, juntos para ajustarlos de una ----------
        public const int Max = 30;             // huecos que entran en la partida (un bit por hueco)
        public const int Golpes = 3;           // golpes para partir una
        public const float Alcance = 2.3f;     // desde dónde le llegás
        public const float Vuelve = 150f;      // segundos de juego para que un hueco vacío vuelva a tener geoda (de a uno)
        // Lo que paga, en cogollos de tu mejor raza de cueva (vuelta 2, sim/cueva.py): pocos, pero cada nivel de
        // lámpara que tengas prendido le suma la mitad de eso. Así crece con la galería: siempre vale unas cuantas
        // veces tu tiempo (un premio lindo) y nunca pasa del 5 al 8 % de lo que ganás.
        public const float PagaMin = 6f, PagaMax = 16f;
        public const float PorLuz = 0.5f;
        public const int DoradaCada = 8;       // una de cada tantas sale dorada
        public const float Dorada = 6f;        // y paga esto por encima de una común

        public static bool Rota(GameState s, int i) => i >= 0 && i < Max && (s.geoRotas & (1 << i)) != 0;
        public static int Rotas(GameState s, int huecos)
        {
            int n = 0; for (int i = 0; i < Mathf.Min(huecos, Max); i++) if (Rota(s, i)) n++;
            return n;
        }

        public static bool EsDorada(float r01) => r01 < 1f / DoradaCada;

        // Cuánto más paga por lo armada que está la galería: 1 sin nada, 10 con las dieciocho lámparas.
        public static float PorGaleria(GameState s)
        {
            int niveles = 0;
            for (int g = 0; g < Macetas.Grupos; g++) niveles += Macetas.Luz(s, g);
            return 1 + PorLuz * niveles;
        }

        public static float Premio(GameState s, float r01, bool dorada) =>
            Mathf.Round(Mathf.Lerp(PagaMin, PagaMax, Mathf.Clamp01(r01)) * PorGaleria(s) * Economy.ValorCogollo(s, Macetas.MejorRaza(s)) * (dorada ? Dorada : 1f));

        // La parte y cobra. Devuelve lo que pagó (0 si ya estaba rota o no existe).
        public static float Romper(GameState s, int i, float rPremio, float rDorada, out bool dorada)
        {
            dorada = false;
            if (i < 0 || i >= Max || Rota(s, i)) return 0;
            dorada = EsDorada(rDorada);
            float premio = Premio(s, rPremio, dorada);
            s.geoRotas |= 1 << i;
            s.geodas++;
            s.money += premio; s.earned += premio;
            return premio;
        }

        // El reloj de la pared: con huecos vacíos, cada «Vuelve» segundos se llena uno (el de número más bajo).
        // Devuelve cuál volvió, o -1.
        public static int Tick(GameState s, float dt, int huecos)
        {
            if (Rotas(s, huecos) == 0) { s.geoT = 0; return -1; }
            s.geoT += dt;
            if (s.geoT < Vuelve) return -1;
            s.geoT = 0;
            for (int i = 0; i < Mathf.Min(huecos, Max); i++) if (Rota(s, i)) { s.geoRotas &= ~(1 << i); return i; }
            return -1;
        }

        // El panel de admin: todas enteras otra vez. Devuelve cuántas volvieron.
        public static int Reponer(GameState s, int huecos) { int n = Rotas(s, huecos); s.geoRotas = 0; s.geoT = 0; return n; }

        public static string Frase(int faltan) => faltan >= Golpes ? "Picar la geoda" : faltan == 1 ? "Un golpe más" : $"{faltan} golpes más";
    }

    // Los golpes que le llevás dados a una geoda: cambiar de geoda empieza de nuevo.
    public sealed class Picada
    {
        public int geoda = -1, golpes;
        public int Faltan(int i) => i == geoda ? Mathf.Max(0, Geodas.Golpes - golpes) : Geodas.Golpes;

        // Un golpe. Verdadero si con este se parte.
        public bool Golpe(int i)
        {
            if (i != geoda) { geoda = i; golpes = 0; }
            golpes++;
            if (golpes < Geodas.Golpes) return false;
            geoda = -1; golpes = 0;
            return true;
        }
    }
}
