// La mesa del brujo en la casa (ROADMAP §8, «Timba»): vos y el primo del Gordo, disfrazado de brujo, tiran d20 en la bandeja.
// Gana el más alto y el empate es de la casa. Cuatro maneras de tirar, todas con la casa ganando un poco (90-96 %):
//   normal ×2 (47,5 %) · con ventaja, el mejor de dos ×1,5 (64 %) · con desventaja, el peor de dos ×3 (31 %)
//   · a todo o nada, solo el 20 natural ×18 (5 %).
// Pura, sin UI: la dibuja MesaBrujo/Hud y la prueban los tests.
namespace Cosecha
{
    public enum Modo { Normal, Ventaja, Desventaja, TodoONada }

    public readonly struct TiradaBrujo
    {
        public readonly Modo Modo; public readonly int A, B, Gordo, Tuyo; public readonly bool Gano; public readonly float Apuesta, Pago;
        public TiradaBrujo(Modo m, int a, int b, int gordo, int tuyo, bool gano, float apuesta, float pago)
        { Modo = m; A = a; B = b; Gordo = gordo; Tuyo = tuyo; Gano = gano; Apuesta = apuesta; Pago = pago; }
    }

    public static class Brujo
    {
        public const int Caras = 20;

        public static float Paga(Modo m) => m switch { Modo.Ventaja => 1.5f, Modo.Desventaja => 3f, Modo.TodoONada => 18f, _ => 2f };
        public static int Dados(Modo m) => m == Modo.Ventaja || m == Modo.Desventaja ? 2 : 1;
        public static int Tuyo(Modo m, int a, int b) => m == Modo.Ventaja ? System.Math.Max(a, b) : m == Modo.Desventaja ? System.Math.Min(a, b) : a;
        public static bool Gana(Modo m, int a, int b, int gordo) => m == Modo.TodoONada ? a == Caras : Tuyo(m, a, b) > gordo;

        // Chance exacta de ganar, recorriendo todas las tiradas.
        public static double Chance(Modo m)
        {
            int n = Dados(m) == 2 ? Caras : 1; long gana = 0, total = 0;
            for (int a = 1; a <= Caras; a++)
                for (int b = 1; b <= n; b++)
                    for (int g = 1; g <= Caras; g++) { total++; if (Gana(m, a, n == 1 ? a : b, g)) gana++; }
            return (double)gana / total;
        }

        public static bool Puede(GameState s, float apuesta) => Timba.Puede(s, apuesta);

        // Cobra la apuesta, mira quién ganó y paga. b se ignora si el modo tira un solo dado.
        public static TiradaBrujo Resolver(GameState s, Modo m, float apuesta, int a, int b, int gordo)
        {
            if (Dados(m) == 1) b = a;
            bool gano = Gana(m, a, b, gordo);
            float pago = gano ? apuesta * Paga(m) : 0;
            s.money += pago - apuesta; s.brujo++; s.brujoNeto += pago - apuesta;
            return new TiradaBrujo(m, a, b, gordo, Tuyo(m, a, b), gano, apuesta, pago);
        }

        public static string Nombre(Modo m) => m switch
        {
            Modo.Ventaja => "Con ventaja",
            Modo.Desventaja => "Con desventaja",
            Modo.TodoONada => "A todo o nada",
            _ => "Normal",
        };

        public static string Explica(Modo m) => m switch
        {
            Modo.Ventaja => "Tirás dos y te quedás con el mejor · paga ×1,5",
            Modo.Desventaja => "Tirás dos y te quedás con el peor · paga ×3",
            Modo.TodoONada => "Solo gana el 20 natural · paga ×18",
            _ => "Un dado cada uno, gana el más alto · paga ×2",
        };

        static readonly string[] Gano =
        {
            "Los astros están de tu lado. Por hoy.", "Mmm. Eso no estaba en mi bola de cristal.", "Tomá, llevátelo antes de que lo hechice.",
        };
        static readonly string[] Perdio =
        {
            "El empate es de la casa. Está escrito en el pergamino.", "Lo vi venir. Literalmente: soy brujo.", "Tus dados no tienen magia, nene.", "Otra tirada y te leo la suerte gratis.",
        };
        public static string Frase(bool gano, int n) { var f = gano ? Gano : Perdio; return f[((n % f.Length) + f.Length) % f.Length]; }
    }
}
