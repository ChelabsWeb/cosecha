// La cueva, tanda 5 (CAPITULO2, ROADMAP §8.20): el rancho del rincón, con la cama y el pizarrón de pedidos.
// Lógica pura con tests. Decidido el 16/12:
// - El NPC todavía no existe (su historia la escribe el usuario). Mientras tanto los pedidos salen escritos en el
//   pizarrón del rancho, que después va a ser su mostrador.
// - La cama hace pasar una noche fija (Noche segundos): crece todo, arriba y abajo, y la humedad sube como si
//   estuvieras. Al despertar se guarda la partida.
// - Los pedidos tienen plazo en noches dormidas, no en minutos: despierto no te apura ningún reloj.
// Un pedido pide una raza de cueva de las que tenés abiertas (25/12; antes, de las de arriba) y se cumple tirando a la jaula cogollos sanos de esa raza
// (los con moho no cuentan). Al completarlo se cobra el premio, aparte de lo que paga la jaula al vender.
// El primero aparece al prender el primer grupo; después, uno nuevo cada mañana si no hay otro corriendo.
using UnityEngine;

namespace Cosecha
{
    // Lo que pasó con el pedido al amanecer.
    public struct Amanecer
    {
        public bool vencio, nuevo;
    }

    public static class Rancho
    {
        public const float Noche = 300f;      // segundos de juego que pasan al dormir
        // Después de dormir no tenés sueño por un rato (vuelta 2, sim/cueva.py): sin esto la cama era una máquina de
        // cosechas, una noche entera cada 12 segundos. Dura lo que una noche, así dormir rinde una vez cada tanto.
        public const float Desvelo = 300f;
        public const float Paso = 1f;         // de a cuánto se adelanta la noche (el moho se sortea por paso)
        public const int Plazo = 2;           // noches que aguanta un pedido
        public const int Cosechas = 2;        // pide lo que dan dos cosechas de un grupo con tu mejor lámpara
        public const int Minimo = 10;
        public const float Extra = 1.5f;      // premio: 1,5 veces lo que vale en la jaula (como los encargos del Gordo)

        public const float AlcanceCama = 1.5f, AlcancePizarron = 1.7f;

        // El sueño: se va a negro, queda negro un rato (ahí pasa la noche) y vuelve la luz.
        public const float SuenoIda = 0.9f, SuenoNegro = 2.4f, SuenoVuelta = 1.1f;
        public const float SuenoTotal = SuenoIda + SuenoNegro + SuenoVuelta;

        public static int Pasos(float t) => t <= 0 ? 0 : Mathf.CeilToInt(t / Paso - 1e-4f);

        // ───────── el desvelo ─────────
        // Las partidas de antes no traen el campo: vale 0 y se puede dormir.
        public static bool Desvelado(GameState s) => s != null && s.sinSueno > 0;
        public static void Tick(GameState s, float dt) { if (s != null && s.sinSueno > 0 && dt > 0) s.sinSueno = Mathf.Max(0, s.sinSueno - dt); }
        public static string FraseDesvelo(GameState s)
        {
            int seg = Mathf.CeilToInt(s.sinSueno);
            return seg > 60 ? $"Recién te levantaste. En {Mathf.CeilToInt(seg / 60f)} minutos te vuelve el sueño."
                            : "Todavía no tenés sueño. Dale un minuto más.";
        }

        /// <summary>Lo que dice la cama al acercarse: la tecla para dormir, o por qué todavía no se puede (sin tecla).</summary>
        public static string PromptCama(GameState s, out bool conTecla)
        {
            conTecla = !Desvelado(s);
            return conTecla ? "Dormir hasta mañana" : FraseDesvelo(s);
        }

        // Negro de 0 a 1 según cuánto va del sueño.
        public static float Negro(float t)
        {
            if (t <= 0 || t >= SuenoTotal) return 0;
            float u = t < SuenoIda ? t / SuenoIda : t < SuenoIda + SuenoNegro ? 1 : (SuenoTotal - t) / SuenoVuelta;
            return u * u * (3 - 2 * u);
        }

        // Verdadero en el cuadro en que el sueño llega al negro total (ahí se adelanta la noche).
        public static bool CruzaNegro(float antes, float ahora) => antes < SuenoIda && ahora >= SuenoIda;

        // ───────── el pizarrón ─────────
        public static int LuzMax(GameState s)
        {
            int m = 0;
            for (int g = 0; g < Macetas.Grupos; g++) m = Mathf.Max(m, Macetas.Luz(s, g));
            return m;
        }

        // Hay pedidos desde que prendés el primer grupo.
        public static bool Abierto(GameState s) => s != null && LuzMax(s) > 0;
        public static bool Hay(GameState s) => s != null && s.ranRaza > 0;
        public static int Raza(GameState s) => Hay(s) ? s.ranRaza - 1 : -1;
        public static int Falta(GameState s) => Hay(s) ? Mathf.Max(0, s.ranPide - s.ranLleva) : 0;
        public static float Avance(GameState s) => Hay(s) && s.ranPide > 0 ? Mathf.Clamp01((float)s.ranLleva / s.ranPide) : 0;

        // Cuánto pide: dos cosechas de un grupo entero con la mejor lámpara que tengas, redondeado a 5.
        public static int Pedido(GameState s)
        {
            int l = Mathf.Clamp(LuzMax(s), 1, Macetas.LuzMax);
            int porPlanta = Economy.YieldP(s.Lv("rinde")) + Macetas.Extra[l];
            int n = Cosechas * Macetas.PorGrupo * porPlanta;
            return Mathf.Max(Minimo, Mathf.RoundToInt(n / 5f) * 5);
        }

        public static float Premio(GameState s, int raza, int n) => Mathf.Round(Extra * n * Economy.ValorCogollo(s, raza));

        // De qué raza: al azar entre las de cueva abiertas, sin repetir la del pedido anterior si hay otra.
        public static int ElegirRaza(GameState s, float r01)
        {
            var abiertas = new int[Razas.Cueva];
            for (int i = 0; i < Razas.Cueva; i++) abiertas[i] = Macetas.Abierta(s, Razas.PrimeraCueva + i) ? 1 : 0;
            int i0 = Encargos.ElegirRaza(abiertas, s.ranUltima - 1 - Razas.PrimeraCueva, r01);
            return i0 < 0 ? -1 : Razas.PrimeraCueva + i0;
        }

        // Una partida de antes de las razas de cueva puede traer un pedido de una raza de la chacra, que abajo ya no
        // crece: pasa a la primera de cueva, con la misma cuenta y el premio recalculado. Verdadero si lo cambió.
        public static bool Migrar(GameState s)
        {
            if (s.ranUltima > 0 && !Razas.EsDeCueva(s.ranUltima - 1)) s.ranUltima = 0;
            if (!Hay(s) || Razas.EsDeCueva(s.ranRaza - 1)) return false;
            s.ranRaza = Razas.PrimeraCueva + 1;
            s.ranPremio = Premio(s, Razas.PrimeraCueva, s.ranPide);
            return true;
        }

        // Arma un pedido nuevo: una raza de cueva de las abiertas, sin repetir la del anterior si hay otra.
        public static int Nuevo(GameState s, float r01)
        {
            int raza = ElegirRaza(s, r01);
            if (raza < 0) return -1;
            s.ranRaza = raza + 1; s.ranUltima = raza + 1;
            s.ranPide = Pedido(s); s.ranLleva = 0; s.ranNoches = Plazo;
            s.ranPremio = Premio(s, raza, s.ranPide);
            return raza;
        }

        // El primero de todos: aparece solo, apenas prendés un grupo. Los demás llegan con la mañana.
        public static bool Primero(GameState s, float r01)
        {
            if (!Abierto(s) || Hay(s) || s.ranHechos + s.ranFallados > 0) return false;
            return Nuevo(s, r01) >= 0;
        }

        // Entraron a la jaula n cogollos sanos de una raza, tirados por vos. Si completan el pedido, paga y da verdadero.
        public static bool Entrega(GameState s, int raza, int n)
        {
            if (s == null || n <= 0 || !Hay(s) || raza != Raza(s)) return false;
            s.ranLleva += n;
            if (s.ranLleva < s.ranPide) return false;
            s.money += s.ranPremio; s.earned += s.ranPremio;
            s.ranHechos++; Cerrar(s);
            return true;
        }

        // Dormiste una noche: el pedido pierde una noche (y se borra si no le queda ninguna) y, si el pizarrón quedó
        // vacío, aparece uno nuevo.
        public static Amanecer Dormir(GameState s, float r01)
        {
            var a = new Amanecer();
            if (s == null) return a;
            s.noches++;
            s.sinSueno = Desvelo;
            if (Hay(s))
            {
                s.ranNoches--;
                if (s.ranNoches <= 0) { s.ranFallados++; Cerrar(s); a.vencio = true; }
            }
            if (!Hay(s) && Abierto(s)) a.nuevo = Nuevo(s, r01) >= 0;
            return a;
        }

        static void Cerrar(GameState s) { s.ranRaza = 0; s.ranLleva = 0; s.ranNoches = 0; }

        // ───────── textos ─────────
        public static string Frase(GameState s) => Hay(s) ? $"{s.ranPide} de {Razas.Nombres[Raza(s)]}" : "";
        public static string Queda(GameState s) => !Hay(s) ? "" : s.ranNoches <= 1 ? "vence si dormís" : $"{s.ranNoches} noches";
        public static string Cuenta(GameState s) => Hay(s) ? $"{Mathf.Min(s.ranLleva, s.ranPide)}/{s.ranPide}" : "";

        // Lo que dice el pizarrón, en tiza (renglones cortos: es un pizarrón chico).
        public static string Tiza(GameState s)
        {
            if (!Abierto(s)) return "Pedidos\nPrendé un grupo\nde macetas";
            if (!Hay(s)) return "Pedidos\nMañana hay más";
            return $"Pedido\n{s.ranPide} de {Razas.Nombres[Raza(s)]}\n{Cuenta(s)} · {Queda(s)}";
        }
    }
}
