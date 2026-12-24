// Los encargos del Gordo (PROGRESION.md, tanda 5). Funciones puras: las usan el juego, el HUD y los tests.
// Desde que arreglás la aspiradora, cada dos minutos, más o menos, el Gordo pide una cantidad de una raza con plazo
// («Traeme 30 de Gasolina en 2 min»). Cuentan los cogollos de esa raza que tirás vos a la tolva o al caño (también los
// que junta el dron), no los de los peones. Si llegás, cobrás un premio arriba de lo de la tolva; si no, la mitad del
// premio se suma a la deuda (Deuda.Proxima). El tamaño sale de tu propio ritmo, así el lento no queda castigado de más.
// En la casa el reloj se frena. Con la deuda saldada no hay más encargos.
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public enum EventoEncargo { Nada, Nuevo, Cumplido, Vencido }

    public static class Encargos
    {
        public const float Primera = 60f;      // segundos con la aspiradora hasta el primero
        public const float Entre = 120f;       // de que termina uno (cumplido o vencido) hasta el siguiente
        public const float Plazo = 120f;
        public const float Mide = 40f;         // pide lo que juntás en 40 s a tu ritmo
        public const float Tau = 90f;          // ventana del ritmo (media exponencial)
        public const int Minimo = 10;
        public const float Extra = 1.5f;       // premio: 1,5 veces lo que vale en la tolva lo que pide (el sim da +20 % de ingreso)
        public const float MultaFrac = 0.5f;   // si no llegás: la mitad del premio, a la deuda
        public const float Tope = 0.6f;        // nunca más del 60 % de lo que da el corral en el plazo

        public static bool Activos(GameState s) => s != null && s.Has("aspi") && !Deuda.Saldada(s);
        public static bool Hay(GameState s) => s != null && s.encRaza > 0;
        public static int Raza(GameState s) => Hay(s) ? s.encRaza - 1 : -1;
        public static int Falta(GameState s) => Hay(s) ? Mathf.Max(0, s.encPide - s.encLleva) : 0;
        public static float Avance(GameState s) => Hay(s) && s.encPide > 0 ? Mathf.Clamp01((float)s.encLleva / s.encPide) : 0;

        // ───────── el ritmo del jugador ─────────
        // Media exponencial de cogollos por segundo: entra suma n/Tau, el tiempo la hace decaer.
        public static float Decae(float ritmo, float dt) => ritmo * Mathf.Exp(-Mathf.Max(0, dt) / Tau);
        public static float Suma(float ritmo, int n) => ritmo + Mathf.Max(0, n) / Tau;

        // Lo que da un corral en el plazo: lo que ya está maduro más lo que rebrota.
        public static float DaElCorral(int plantas, int porPlanta, float rebrote) =>
            plantas * porPlanta * (1 + Plazo / Mathf.Max(1, rebrote));

        // Cuánto pide: lo que juntás en Mide segundos, sin pasarse de lo que da el corral, redondeado a 5 y con un mínimo.
        public static int Pedido(float ritmo, int plantas, int porPlanta, float rebrote)
        {
            float n = Mathf.Min(Mathf.Max(0, ritmo) * Mide, Tope * DaElCorral(plantas, porPlanta, rebrote));
            return Mathf.Max(Minimo, Mathf.RoundToInt(n / 5f) * 5);
        }

        public static float Premio(GameState s, int raza, int n) => Mathf.Round(Extra * n * Economy.ValorCogollo(s, raza));
        public static float Multa(float premio) => Mathf.Round(premio * MultaFrac);

        // De qué raza: al azar entre los corrales abiertos, sin repetir la del encargo anterior si hay otra.
        public static int ElegirRaza(IReadOnlyList<int> plantas, int anterior, float r01)
        {
            var abiertas = new List<int>();
            for (int c = 0; c < plantas.Count; c++) if (plantas[c] > 0 && c != anterior) abiertas.Add(c);
            if (abiertas.Count == 0) for (int c = 0; c < plantas.Count; c++) if (plantas[c] > 0) abiertas.Add(c);
            if (abiertas.Count == 0) return -1;
            return abiertas[Mathf.Min(abiertas.Count - 1, (int)(Mathf.Clamp01(r01) * abiertas.Count))];
        }

        // Arma el encargo nuevo en la partida. Devuelve la raza, o -1 si no hay corral.
        public static int Nuevo(GameState s, float r01)
        {
            int raza = ElegirRaza(s.plantas, s.encUltima - 1, r01);
            if (raza < 0) return -1;
            s.encRaza = raza + 1; s.encUltima = raza + 1;
            s.encPide = Pedido(s.encRitmo, s.Plantas(raza), Economy.YieldP(s.Lv("rinde")), Economy.Rebrote(s, raza));
            s.encLleva = 0; s.encResta = Plazo; s.encEspera = 0;
            s.encPremio = Premio(s, raza, s.encPide);
            return raza;
        }

        // Entraron n cogollos de una raza a la tolva o al caño, tirados por el jugador (o juntados por el dron).
        // Suma al ritmo y al encargo; si lo completa, paga el premio y devuelve true.
        public static bool Entrega(GameState s, int raza, int n)
        {
            if (s == null || n <= 0) return false;
            s.encRitmo = Suma(s.encRitmo, n);
            if (!Hay(s) || raza != Raza(s)) return false;
            s.encLleva += n;
            if (s.encLleva < s.encPide) return false;
            s.money += s.encPremio; s.earned += s.encPremio;
            s.encHechos++; Cerrar(s);
            return true;
        }

        // Un tiro del jugador con varias razas: n de la raza del encargo y otros que solo suman al ritmo.
        public static bool Entrega(GameState s, int raza, int n, int otros)
        {
            if (s == null) return false;
            s.encRitmo = Suma(s.encRitmo, otros);
            return Entrega(s, raza, n);
        }

        // Corre el reloj. r01: azar para la raza del próximo. enCasa: en la casa no corre nada.
        public static EventoEncargo Tick(GameState s, float dt, bool enCasa, float r01)
        {
            if (s == null) return EventoEncargo.Nada;
            s.encRitmo = Decae(s.encRitmo, dt);
            if (!Activos(s)) { if (Hay(s)) Cerrar(s); return EventoEncargo.Nada; }
            if (enCasa) return EventoEncargo.Nada;
            if (Hay(s))
            {
                s.encResta -= dt;
                if (s.encResta > 0) return EventoEncargo.Nada;
                s.multa += Multa(s.encPremio); s.encFallados++; Cerrar(s);
                return EventoEncargo.Vencido;
            }
            s.encEspera += dt;
            float toca = s.encHechos + s.encFallados == 0 ? Primera : Entre;
            if (s.encEspera < toca) return EventoEncargo.Nada;
            return Nuevo(s, r01) >= 0 ? EventoEncargo.Nuevo : EventoEncargo.Nada;
        }

        static void Cerrar(GameState s) { s.encRaza = 0; s.encLleva = 0; s.encResta = 0; s.encEspera = 0; }

        // ───────── textos ─────────
        public static string Frase(GameState s) => Hay(s) ? $"Traeme {s.encPide} de {Razas.Nombres[Raza(s)]}" : "";
        public static string Reloj(float seg) { int t = Mathf.Max(0, Mathf.CeilToInt(seg)); return $"{t / 60}:{t % 60:00}"; }
        public static string Grito(GameState s) => Hay(s) ? $"{Frase(s)} en {Mathf.RoundToInt(Plazo / 60)} minutos. Te pago {Economy.Money(s.encPremio)} arriba." : "";
    }
}
