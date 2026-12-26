// La deuda con el Gordo en cuotas (PROGRESION.md, tanda 5). Funciones puras: las usan el juego, el HUD y los tests.
// La deuda es de $750.000, lo que antes costaba la quebrada, y se paga en 8 cuotas en el mostrador. Cada cuota pagada
// trae un texto de historia y un cuadro en la pared del club. La última cierra la chacra (y abre la cueva).
// Cada cuota tiene su plazo (24/12, pedido: «que la deuda esté más presente»): el reloj se ve en el HUD y, si se vence,
// el Gordo le suma un recargo del 10 % de la cuota, y otro cada 2 minutos que sigas sin pagar, hasta 5. También la
// engordan los encargos que no llegás a cumplir (Encargos.Multa). Recargos y multas se suman a la cuota en curso.
using UnityEngine;

namespace Cosecha
{
    public static class Deuda
    {
        public const string Key = "cuota";
        public const float Total = 4000000;   // 25/12 (línea chacra): eran 750.000 con los corrales de 16 plantas. PROVISORIO
        // El sim (15/12) las paga cada 3 min, más o menos, con el jugador bueno: 4:38 · 8:50 · 11:36 · 15:03 · 18:01 · 20:59 · 24:19 · 28:00.
        public static readonly float[] Monto = { 200, 450, 900, 2000, 6000, 25000, 120000, 3845450 };
        public static int Cuotas => Monto.Length;

        // El plazo de cada cuota, en segundos de juego. Holgado: más o menos el doble de lo que tarda el jugador bueno
        // del sim, así que jugando bien no se vence. Números provisorios.
        public static readonly float[] Plazo = { 540, 480, 420, 420, 420, 420, 480, 600 };
        public const float Recargo = 0.10f;        // de la cuota, cada vez
        public const float CadaRecargo = 120f;     // vencida, cada cuánto vuelve a sumar
        public const int MaxRecargos = 5;
        public const float Apuro = 60f;            // el reloj del HUD se pone rojo y el Gordo avisa

        // Segundos que quedan para pagar la cuota en curso (negativo si ya se venció).
        public static float Vence(GameState s) => Saldada(s) ? 0 : Plazo[Pagadas(s)] - s.cuotaT;
        public static bool Vencida(GameState s) => !Saldada(s) && s.cuotaT >= Plazo[Pagadas(s)];
        public static bool ConApuro(GameState s) => !Saldada(s) && Vence(s) <= Apuro;
        public static float MontoRecargo(GameState s) => Saldada(s) ? 0 : Mathf.Round(Monto[Pagadas(s)] * Recargo);

        // Cuántos recargos le tocan por el tiempo que lleva vencida.
        static int Tocan(GameState s) =>
            !Vencida(s) ? 0 : Mathf.Min(MaxRecargos, 1 + Mathf.FloorToInt((s.cuotaT - Plazo[Pagadas(s)]) / CadaRecargo));

        // Segundos hasta el próximo recargo de una cuota vencida (0 si ya no le suman más o no está vencida).
        public static float ProximoRecargo(GameState s) =>
            !Vencida(s) || s.recargos >= MaxRecargos ? 0 : Plazo[Pagadas(s)] + s.recargos * CadaRecargo - s.cuotaT;

        // Corre el reloj de la cuota. Devuelve lo que se le sumó de recargo en este paso (0 casi siempre).
        public static float Tick(GameState s, float dt)
        {
            if (s == null || Saldada(s)) return 0;
            s.cuotaT += Mathf.Max(0, dt);
            float r = 0;
            for (int toca = Tocan(s); s.recargos < toca; s.recargos++) r += MontoRecargo(s);
            s.multa += r;
            return r;
        }

        // «4:12», o «Vencida» cuando se pasó, para la píldora del HUD.
        public static string Reloj(GameState s) => Saldada(s) ? "" : Vencida(s) ? "Vencida" : Encargos.Reloj(Vence(s));

        // Textos de trabajo: la historia la escribe el usuario. Uno por cuota pagada (el índice es la cuota, desde 0).
        public static readonly string[] Texto =
        {
            "Primera cuota. El Gordo la cuenta dos veces y la guarda en la media.",
            "Segunda cuota. «Así me gusta, nene. Puntual como el colectivo, que no viene nunca.»",
            "Tercera cuota. El Gordo cuelga en la pared la foto de cuando el campo era suyo.",
            "Cuarta cuota. Ya vas por la mitad. El Gordo dice que la otra mitad es la difícil.",
            "Quinta cuota. El Gordo te deja usar su taza. No la de él, la otra.",
            "Sexta cuota. «¿Sabés lo que hay abajo del club, nene? Ya te vas a enterar.»",
            "Séptima cuota. Al Gordo se le escapa un abrazo. Lo disimula como puede.",
            "Deuda saldada. El Gordo te da una llave vieja: «La trampilla del costado del club. Abajo hay laburo.»",
        };

        public static int Pagadas(GameState s) => s == null ? 0 : Mathf.Clamp(s.cuotas, 0, Cuotas);
        public static bool Saldada(GameState s) => Pagadas(s) >= Cuotas;

        // Lo que hay que poner para la próxima cuota: su monto más las multas de los encargos. 0 si ya está saldada.
        public static float Proxima(GameState s) => Saldada(s) ? 0 : Monto[Pagadas(s)] + Mathf.Max(0, s.multa);

        // Todo lo que falta pagar, multas incluidas.
        public static float Resta(GameState s)
        {
            if (Saldada(s)) return 0;
            float r = Mathf.Max(0, s.multa);
            for (int i = Pagadas(s); i < Cuotas; i++) r += Monto[i];
            return r;
        }

        public static bool PuedePagar(GameState s) => s != null && !Saldada(s) && s.money >= Proxima(s);

        // Cobra la cuota y la marca. Devuelve el índice de la cuota pagada (desde 0), o -1 si no se pudo.
        public static int Pagar(GameState s)
        {
            if (!PuedePagar(s)) return -1;
            int i = Pagadas(s);
            s.money -= Proxima(s);
            s.cuotas = i + 1; s.multa = 0; s.cuotaT = 0; s.recargos = 0;
            if (Saldada(s)) s.won = true;
            return i;
        }

        // «Cuota 3 de 8», para la tienda y el HUD.
        public static string Nombre(GameState s) => Saldada(s) ? "Deuda saldada" : $"Cuota {Pagadas(s) + 1} de {Cuotas}";

        // La línea de abajo en la tienda.
        public static string Desc(GameState s)
        {
            if (Saldada(s)) return "No le debés nada al Gordo.";
            string multa = s.multa > 0 ? $" Incluye {Economy.Money(s.multa)} de multas." : "";
            if (Vencida(s)) multa += s.recargos < MaxRecargos ? " Está vencida: el Gordo le suma 10 % cada 2 minutos." : " Está vencida.";
            return Pagadas(s) == Cuotas - 1 ? "La última. Cierra la chacra." + multa
                                            : $"Quedan {Economy.Money(Resta(s))} de deuda." + multa;
        }

        // Cuánto de la próxima cuota cubre la plata que tenés (0..1), para la barra del HUD.
        public static float Avance(GameState s) => Saldada(s) ? 1 : Mathf.Clamp01(s.money / Mathf.Max(1, Proxima(s)));
    }
}
