// Blackjack con el Gordo en la mesa de la casa (ROADMAP §8.11). Reglas de casino completas:
// - zapato de 6 mazos con carta de corte al 75 %: cuando sale la carta de corte, se mezcla antes de la mano que sigue;
// - el Gordo se planta con 17 blando y espía la tapada si muestra un As o una figura (si tiene blackjack, se termina ahí);
// - con un As arriba ofrece seguro (la mitad de la apuesta, paga 2 a 1), o pago parejo si tenés blackjack;
// - blackjack paga 3 a 2; separar pares del mismo valor hasta 4 manos; los Ases separados reciben una sola carta y
//   no se vuelven a separar; 21 en una mano separada no es blackjack;
// - doblar con las dos primeras cartas, también después de separar; rendirse (te devuelve la mitad) solo de entrada.
// Pura, sin UI: la dibuja BlackjackVista, la mueve Game (el Gordo saca de a una carta) y la prueban los tests.
using System.Collections.Generic;

namespace Cosecha
{
    public readonly struct Carta
    {
        public readonly int Valor;   // 1 = as … 11 J, 12 Q, 13 K
        public readonly int Palo;    // 0 pica, 1 corazón, 2 diamante, 3 trébol
        public readonly int Id;      // orden de salida del zapato (para seguir cada carta en la mesa); 0 si no salió
        public Carta(int valor, int palo, int id = 0) { Valor = valor; Palo = palo; Id = id; }
        public bool Roja => Palo == 1 || Palo == 2;
        public string Nombre => Valor == 1 ? "A" : Valor == 11 ? "J" : Valor == 12 ? "Q" : Valor == 13 ? "K" : Valor.ToString();
    }

    public enum FaseBJ { Apuesta, Seguro, Juega, Gordo, Fin }
    public enum ResultadoBJ { Ninguno, Blackjack, Gana, GordoSePasa, Empata, Pierde, TePasaste, Rendido }

    // Una de tus manos (más de una si separaste).
    public sealed class ManoBJ
    {
        public readonly List<Carta> Cartas = new List<Carta>();
        public float Apuesta { get; internal set; }
        public bool Doblada { get; internal set; }
        public bool Rendida { get; internal set; }
        public bool Separada { get; internal set; }   // vino de separar: 21 con dos cartas no es blackjack
        public bool Ases { get; internal set; }       // Ases separados: una sola carta y listo
        public bool Lista { get; internal set; }      // ya no se juega más
        public ResultadoBJ Resultado { get; internal set; }
        public float Pago { get; internal set; }      // lo que volvió (apuesta incluida)

        public int Puntos => Blackjack.Puntos(Cartas);
        public bool Blanda { get { Blackjack.Puntos(Cartas, out bool b); return b; } }
        public bool SePaso => Puntos > 21;
        public bool EsBlackjack => !Separada && Cartas.Count == 2 && Puntos == 21;
    }

    public sealed class Blackjack
    {
        public const int Mazos = 6;
        public const float Corte = 0.75f;          // la carta de corte, a esta altura del zapato
        public const int MaxManos = 4;
        public const float Minimo = 10, Maximo = 100000;
        public const float PagaBlackjack = 2.5f;   // apuesta incluida: 3 a 2
        public const float PagaSeguro = 3f;        // apuesta incluida: 2 a 1
        public const float PasoGordo = 0.6f;       // segundos entre carta y carta del Gordo

        public readonly List<ManoBJ> Manos = new List<ManoBJ>();
        public readonly List<Carta> Gordo = new List<Carta>();
        public FaseBJ Fase { get; private set; } = FaseBJ.Apuesta;
        public int Activa { get; private set; }    // la mano que estás jugando
        public ManoBJ ManoActiva => Fase == FaseBJ.Juega && Activa < Manos.Count ? Manos[Activa] : null;
        public bool Tapada { get; private set; }   // la segunda del Gordo, boca abajo hasta que le toca
        public float Seguro { get; private set; }  // lo que pusiste de seguro (0 si no)
        public float PagoSeguro { get; private set; }
        public float Puesto { get; private set; }  // todo lo que pusiste en la ronda: manos, dobles, separadas y seguro
        public float Pago { get; private set; }    // todo lo que volvió al terminar (apuestas incluidas)
        public int Rondas { get; private set; }    // rondas repartidas (para rotar las frases)
        public bool Mezclo { get; private set; }   // esta ronda arrancó con el zapato recién mezclado
        public int EnZapato => zapato.Count - sacadas;
        public int TotalZapato => zapato.Count;
        public bool PasoElCorte => sacadas >= corte;

        readonly System.Random rng;
        readonly List<Carta> zapato = new List<Carta>(52 * Mazos);
        int sacadas, corte, serie;
        readonly Queue<Carta> forzadas = new Queue<Carta>();
        GameState s;

        public Blackjack(int seed) { rng = new System.Random(seed); Mezclar(); Mezclo = false; }

        // Para tests y capturas: las próximas cartas salen en este orden (vos, Gordo, vos, Gordo, y después en orden).
        public void Cargar(IEnumerable<Carta> orden) { forzadas.Clear(); foreach (var c in orden) forzadas.Enqueue(c); }

        public static int ValorDe(Carta c) => c.Valor >= 10 ? 10 : c.Valor == 1 ? 11 : c.Valor;

        public static int Puntos(IList<Carta> mano, out bool blanda)
        {
            int t = 0, ases = 0;
            foreach (var c in mano) { t += ValorDe(c); if (c.Valor == 1) ases++; }
            while (t > 21 && ases > 0) { t -= 10; ases--; }
            blanda = ases > 0;
            return t;
        }
        public static int Puntos(IList<Carta> mano) => Puntos(mano, out _);
        public static bool EsBlackjack(IList<Carta> m) => m.Count == 2 && Puntos(m) == 21;

        public int PuntosGordo => Puntos(Gordo);
        // Lo que se ve del Gordo: con la tapada, solo la de arriba.
        public int PuntosGordoVisibles => Gordo.Count == 0 ? 0 : Tapada ? ValorDe(Gordo[0]) : Puntos(Gordo);
        public bool EnMano => Fase == FaseBJ.Seguro || Fase == FaseBJ.Juega || Fase == FaseBJ.Gordo;
        public ResultadoBJ Resultado
        {
            get
            {
                if (Fase != FaseBJ.Fin || Manos.Count == 0) return ResultadoBJ.Ninguno;
                if (Manos.Count == 1) return Manos[0].Resultado;
                float neto = Pago - Puesto;
                return neto > 0.001f ? ResultadoBJ.Gana : neto < -0.001f ? ResultadoBJ.Pierde : ResultadoBJ.Empata;
            }
        }

        public static bool Abierta(GameState s) => Timba.Abierta(s);
        public static bool ApuestaValida(float a) => a >= Minimo && a <= Maximo;
        public bool PuedeRepartir(GameState state, float apuesta) => !EnMano && Abierta(state) && ApuestaValida(apuesta) && state.money >= apuesta;

        public bool Repartir(GameState state, float apuesta)
        {
            if (!PuedeRepartir(state, apuesta)) return false;
            s = state;
            Mezclo = false;
            if (PasoElCorte) Mezclar();
            Manos.Clear(); Gordo.Clear();
            var m = new ManoBJ { Apuesta = apuesta };
            Manos.Add(m);
            s.money -= apuesta; Puesto = apuesta; Pago = 0; Seguro = 0; PagoSeguro = 0; Activa = 0;
            m.Cartas.Add(Sacar()); Gordo.Add(Sacar()); m.Cartas.Add(Sacar()); Gordo.Add(Sacar());
            Tapada = true; Rondas++;
            if (Gordo[0].Valor == 1) { Fase = FaseBJ.Seguro; return true; }   // con un As arriba, primero el seguro
            Espiar();
            return true;
        }

        // Seguro: la mitad de la apuesta a que el Gordo tiene blackjack. Con blackjack propio es el pago parejo.
        public float CostoSeguro => Manos.Count > 0 ? Manos[0].Apuesta / 2f : 0;
        public bool PuedeAsegurar(GameState state) => Fase == FaseBJ.Seguro && state.money >= CostoSeguro;
        public bool PagoParejo => Fase == FaseBJ.Seguro && Manos.Count > 0 && Manos[0].EsBlackjack;

        public bool Asegurar(GameState state, bool si)
        {
            if (Fase != FaseBJ.Seguro) return false;
            if (si && !PuedeAsegurar(state)) return false;
            s = state;
            if (si) { Seguro = CostoSeguro; s.money -= Seguro; Puesto += Seguro; }
            Espiar();
            return true;
        }

        // El Gordo mira la tapada si muestra As o figura. Con blackjack se termina todo; si no, sigue la mano.
        void Espiar()
        {
            bool mira = ValorDe(Gordo[0]) >= 10;
            if (mira && EsBlackjack(Gordo))
            {
                Tapada = false;
                if (Seguro > 0) PagoSeguro = Seguro * PagaSeguro;
                var m = Manos[0];
                Cerrar(m, m.EsBlackjack ? ResultadoBJ.Empata : ResultadoBJ.Pierde);
                Terminar();
                return;
            }
            if (Manos[0].EsBlackjack)
            {
                Tapada = false;
                Cerrar(Manos[0], ResultadoBJ.Blackjack);
                Terminar();
                return;
            }
            Fase = FaseBJ.Juega; Activa = 0;
            if (Manos[0].Puntos == 21) Siguiente();
        }

        public bool Pedir()
        {
            var m = ManoActiva;
            if (m == null || m.Ases) return false;
            m.Cartas.Add(Sacar());
            if (m.Puntos >= 21) Siguiente();   // pasado, o 21: no hay nada más que pedir
            return true;
        }

        public bool Plantarse()
        {
            if (ManoActiva == null) return false;
            Siguiente();
            return true;
        }

        public bool PuedeDoblar(GameState state)
        {
            var m = ManoActiva;
            return m != null && m.Cartas.Count == 2 && !m.Ases && state.money >= m.Apuesta;
        }

        public bool Doblar(GameState state)
        {
            if (!PuedeDoblar(state)) return false;
            var m = ManoActiva;
            state.money -= m.Apuesta; Puesto += m.Apuesta; m.Apuesta *= 2; m.Doblada = true;
            m.Cartas.Add(Sacar());
            Siguiente();
            return true;
        }

        public bool PuedeSeparar(GameState state)
        {
            var m = ManoActiva;
            return m != null && m.Cartas.Count == 2 && !m.Ases && Manos.Count < MaxManos
                   && ValorDe(m.Cartas[0]) == ValorDe(m.Cartas[1]) && state.money >= m.Apuesta;
        }

        // Separa la mano activa en dos: la segunda carta pasa a una mano nueva (justo a la derecha) con la misma apuesta.
        // La activa recibe su segunda carta enseguida; la nueva, cuando le toca.
        public bool Separar(GameState state)
        {
            if (!PuedeSeparar(state)) return false;
            var m = ManoActiva;
            state.money -= m.Apuesta; Puesto += m.Apuesta;
            var nueva = new ManoBJ { Apuesta = m.Apuesta, Separada = true };
            nueva.Cartas.Add(m.Cartas[1]); m.Cartas.RemoveAt(1);
            m.Separada = true;
            if (m.Cartas[0].Valor == 1) { m.Ases = true; nueva.Ases = true; }
            Manos.Insert(Activa + 1, nueva);
            m.Cartas.Add(Sacar());
            if (m.Ases || m.Puntos == 21) Siguiente();
            return true;
        }

        public bool PuedeRendirse => Fase == FaseBJ.Juega && Manos.Count == 1 && !Manos[0].Separada && Manos[0].Cartas.Count == 2;

        public bool Rendirse()
        {
            if (!PuedeRendirse) return false;
            Manos[0].Rendida = true;
            Siguiente();
            return true;
        }

        // Cierra la mano activa y pasa a la próxima (que recibe su segunda carta). Sin más manos, le toca al Gordo,
        // salvo que no quede ninguna viva: entonces destapa y se cobra.
        void Siguiente()
        {
            if (Activa < Manos.Count) Manos[Activa].Lista = true;
            Activa++;
            while (Activa < Manos.Count)
            {
                var m = Manos[Activa];
                if (m.Cartas.Count == 1) m.Cartas.Add(Sacar());
                if (m.Ases || m.Puntos == 21) { m.Lista = true; Activa++; continue; }
                return;   // sigue en Juega con esta mano
            }
            bool viva = false;
            foreach (var m in Manos) if (!m.SePaso && !m.Rendida) viva = true;
            if (!viva)
            {
                Tapada = false;
                Cobrar();
                return;
            }
            Fase = FaseBJ.Gordo;
        }

        // Un paso del Gordo: destapa, o saca una carta, o se planta y se cobra. Devuelve true mientras sigue jugando.
        public bool GordoPaso(GameState state)
        {
            if (Fase != FaseBJ.Gordo) return false;
            s = state;
            if (Tapada) { Tapada = false; return true; }
            if (PuntosGordo < 17) { Gordo.Add(Sacar()); return true; }
            Cobrar();
            return false;
        }

        void Cobrar()
        {
            int g = PuntosGordo;
            foreach (var m in Manos)
            {
                int v = m.Puntos;
                Cerrar(m, m.Rendida ? ResultadoBJ.Rendido
                        : v > 21 ? ResultadoBJ.TePasaste
                        : g > 21 ? ResultadoBJ.GordoSePasa
                        : v > g ? ResultadoBJ.Gana
                        : v == g ? ResultadoBJ.Empata
                        : ResultadoBJ.Pierde);
            }
            Terminar();
        }

        static void Cerrar(ManoBJ m, ResultadoBJ r) { m.Resultado = r; m.Lista = true; m.Pago = m.Apuesta * Paga(r); }

        public static float Paga(ResultadoBJ r) => r switch
        {
            ResultadoBJ.Blackjack => PagaBlackjack,
            ResultadoBJ.Gana => 2f,
            ResultadoBJ.GordoSePasa => 2f,
            ResultadoBJ.Empata => 1f,
            ResultadoBJ.Rendido => 0.5f,
            _ => 0f,
        };

        void Terminar()
        {
            Fase = FaseBJ.Fin;
            float p = PagoSeguro;
            foreach (var m in Manos) p += m.Pago;
            Pago = p;
            s.money += Pago; s.bj++; s.bjNeto += Pago - Puesto;
        }

        void Mezclar()
        {
            zapato.Clear();
            for (int d = 0; d < Mazos; d++)
                for (int p = 0; p < 4; p++)
                    for (int v = 1; v <= 13; v++) zapato.Add(new Carta(v, p));
            for (int i = zapato.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (zapato[i], zapato[j]) = (zapato[j], zapato[i]); }
            sacadas = 0;
            // la carta de corte con un poco de juego, como cuando la pone alguien
            corte = (int)(zapato.Count * Corte) + rng.Next(-8, 9);
            Mezclo = true;
        }

        Carta Sacar()
        {
            Carta c;
            if (forzadas.Count > 0) c = forzadas.Dequeue();
            else
            {
                if (sacadas >= zapato.Count) Mezclar();   // no pasa con la carta de corte, pero por las dudas
                c = zapato[sacadas++];
            }
            return new Carta(c.Valor, c.Palo, ++serie);
        }

        public static string Titulo(ResultadoBJ r) => r switch
        {
            ResultadoBJ.Blackjack => "¡Blackjack!",
            ResultadoBJ.Gana => "Ganaste",
            ResultadoBJ.GordoSePasa => "El Gordo se pasó",
            ResultadoBJ.Empata => "Empate",
            ResultadoBJ.Pierde => "Perdiste",
            ResultadoBJ.TePasaste => "Te pasaste",
            ResultadoBJ.Rendido => "Te rendiste",
            _ => "Blackjack con el Gordo",
        };

        static readonly string[][] Frases =
        {
            new[] { "Pedí carta o plantate. No tengo todo el día.", "Vos decís. Yo reparto." },
            new[] { "¿Blackjack de entrada? Ese zapato lo quemo.", "As y figura. Mirá que no me gusta perder." },
            new[] { "Ganaste. Contá bien, que te estoy mirando.", "Bien jugado. No te agrandes." },
            new[] { "Me pasé. Pasa en las mejores familias.", "Me fui de mambo. Cobrá y no digas nada." },
            new[] { "Empate. Ni vos ni yo.", "Mismos puntos. Te devuelvo lo tuyo." },
            new[] { "La casa gana, nene.", "Te faltó una. O te sobró coraje." },
            new[] { "Te pasaste. Eso es por angurriento.", "Veintidós no es veintiuno, campeón." },
            new[] { "Te rendiste. La mitad es tuya, la otra mitad es mía.", "Sabia retirada. Cobarde, pero sabia." },
        };

        public static string Frase(ResultadoBJ r, int n)
        {
            var f = Frases[(int)r];
            return f[((n % f.Length) + f.Length) % f.Length];
        }
    }

    // Las fichas de la mesa: tu plata a la vista. Siete valores, de la más chica a la más grande. La de $5 no se apuesta
    // (la mesa arranca en $10): aparece en los pagos de 3 a 2 y en el seguro, que pueden terminar en 5.
    public static class Fichas
    {
        public static readonly float[] Valores = { 5, 10, 50, 250, 1000, 5000, 25000 };
        public const int PrimeraApostable = 1;
        public static int Apostables => Valores.Length - PrimeraApostable;

        // Cuántas de cada valor arman el monto (de las grandes para abajo). Lo que no llega a $5 queda afuera.
        public static int[] Desglose(float monto)
        {
            var n = new int[Valores.Length];
            float resto = monto + 0.001f;
            for (int i = Valores.Length - 1; i >= 0; i--)
            {
                n[i] = (int)(resto / Valores[i]);
                resto -= n[i] * Valores[i];
            }
            return n;
        }

        public static float Suma(int[] n) { float t = 0; for (int i = 0; i < n.Length; i++) t += n[i] * Valores[i]; return t; }

        // La apuesta que se arma con fichas, sin pasarte de la plata ni del máximo de la mesa.
        public static bool PuedeSumar(float armada, int ficha, float plata)
        {
            if (ficha < PrimeraApostable || ficha >= Valores.Length) return false;
            float a = armada + Valores[ficha];
            return a <= plata && a <= Blackjack.Maximo;
        }
    }
}
