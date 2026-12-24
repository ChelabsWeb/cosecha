// La timba del club (ROADMAP punto 5): apostás plata contra el Gordo a un d20. La casa gana un poco
// (devuelve el 95 % de lo apostado en promedio), así que es un gasto con suspenso y no una forma de hacer plata.
// Se abre cuando ya ganaste algo de plata en la chacra. Pura, sin UI: la dibuja Hud y la prueban los tests.
namespace Cosecha
{
    public enum Jugada { Pifia, Pierde, Empata, Gana, Grande, Critico }

    public static class Timba
    {
        public const int Caras = 20;
        public const float AbreCon = 300f;               // plata ganada en total para que el Gordo te invite
        public static readonly float[] Fijas = { 10, 50, 250 };
        public const float Rueda = 1.4f;                 // segundos que gira el dado antes de caer

        public static bool Abierta(GameState s) => Opciones.Actual.timba && s.earned >= AbreCon;   // y no la apagaste en las opciones

        public static Jugada Leer(int dado)
        {
            if (dado <= 1) return Jugada.Pifia;
            if (dado <= 12) return Jugada.Pierde;
            if (dado == 13) return Jugada.Empata;
            if (dado <= 18) return Jugada.Gana;
            return dado == 19 ? Jugada.Grande : Jugada.Critico;
        }

        // Cuánto vuelve por cada peso apostado (apuesta incluida).
        public static float Paga(Jugada j) => j switch
        {
            Jugada.Empata => 1f,
            Jugada.Gana => 2f,
            Jugada.Grande => 3f,
            Jugada.Critico => 5f,
            _ => 0f,
        };

        public static float Devuelve(int dado, float apuesta) => apuesta * Paga(Leer(dado));

        // Lo que se puede apostar: las fijas que te alcanzan y, si tenés más de $20, la mitad de lo que tenés.
        public static int Apuestas(GameState s, float[] into)
        {
            int n = 0;
            foreach (var f in Fijas) if (s.money >= f && n < into.Length) into[n++] = f;
            float mitad = UnityEngine.Mathf.Floor(s.money / 2f);
            if (mitad >= 20 && n < into.Length && System.Array.IndexOf(Fijas, mitad) < 0) into[n++] = mitad;
            return n;
        }

        public static bool Puede(GameState s, float apuesta) => Abierta(s) && apuesta > 0 && s.money >= apuesta;

        public static string Titulo(Jugada j) => j switch
        {
            Jugada.Pifia => "Pifia",
            Jugada.Pierde => "Perdiste",
            Jugada.Empata => "Empate",
            Jugada.Gana => "Ganaste",
            Jugada.Grande => "Ganaste el triple",
            _ => "Crítico",
        };

        // Lo que dice el Gordo cuando cae el dado. Se elige con el número de jugada para que no se repita seguido.
        static readonly string[][] Frases =
        {
            new[] { "¡Uno! La casa agradece la donación.", "Eso te pasa por apostarle al Gordo." },
            new[] { "La casa siempre gana, nene.", "Otra vez será. O no.", "Gracias por la yerba." },
            new[] { "Empate. Ni para vos ni para mí.", "Quedamos a mano. Por ahora." },
            new[] { "Bueno, ganaste. No te acostumbres.", "Mirá vos. Suerte de principiante." },
            new[] { "¿Diecinueve? Me estás tomando el pelo.", "El triple. Andá a cosechar antes de que me arrepienta." },
            new[] { "¡Veinte! ¿Quién te enseñó a tirar así?", "Ese dado lo cambio mañana." },
        };

        public static string Frase(Jugada j, int jugadas)
        {
            var f = Frases[(int)j];
            return f[((jugadas % f.Length) + f.Length) % f.Length];
        }
    }
}
