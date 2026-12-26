// La cueva, nivel 1 (CAPITULO2 tandas 2 y 3): macetas bajo lámparas y el montacargas como tolva.
// Lógica pura: lo que se guarda va en GameState con Lv / SetLv.
//
// - Seis grupos de dieciséis macetas (25/12, la galería grande: antes eran tres de cinco). Cada grupo tiene su
//   lámpara (sin lámpara, sodio, LED, sol de bolsillo) y la raza que le elegiste. Sin lámpara o sin raza no crece nada.
// - Abajo crecen las seis razas de cueva (Razas 6 a 11), no las de la chacra. La primera viene con la cueva; las otras
//   se abren en el tablero, en orden y de la más barata a la más cara, y cada grupo elige entre las abiertas.
// - La luz acelera el rebrote y suma cogollos por planta.
// - Abajo no hay tolva: tirás a la jaula del montacargas, la mandás arriba con R y la carga se vende al llegar.
// - Los números son de la vuelta 2 (26/12), medidos con sim/cueva.py; el porqué de cada uno está en ECONOMIA_CUEVA.md.
//   Siguen siendo provisorios. Si se toca uno acá, tocar el mismo en el simulador.
using UnityEngine;

namespace Cosecha
{
    public static class Macetas
    {
        public const int Grupos = 6, PorGrupo = 16, Total = Grupos * PorGrupo;
        public const int LuzMax = 3;

        public static readonly string[] Luces = { "Sin lámpara", "Lámpara de sodio", "LED de cultivo", "Sol de bolsillo" };
        // ---------- los números de las macetas (vuelta 2, 26/12; sim/cueva.py y ECONOMIA_CUEVA.md) ----------
        // La lámpara mejor apura poco el rebrote y suma cogollos por planta: una ronda entera (macetas, hongos y los
        // viajes) dura un minuto y medio, y con rebrotes más cortos las macetas solas te ocupaban todo el tiempo.
        public static readonly float[] Vel = { 0f, 1f, 1.1f, 1.2f };   // el rebrote, tantas veces más rápido
        public static readonly int[] Extra = { 0, 0, 2, 4 };          // cogollos de más por planta
        // [grupo][nivel que comprás - 1]. El primer grupo casi se regala: uno solo no paga el viaje, tres sí.
        public static readonly float[][] CostoLuz =
        {
            new[] { 400000f, 6000000f, 24000000f },
            new[] { 1200000f, 8000000f, 28000000f },
            new[] { 2000000f, 10000000f, 32000000f },
            new[] { 3000000f, 12000000f, 36000000f },
            new[] { 4000000f, 14000000f, 40000000f },
            new[] { 5000000f, 16000000f, 44000000f },
        };

        // cogollos por viaje de la jaula: el doble que con quince macetas (un grupo de dieciséis llena la primera de una)
        public static readonly int[] Capacidad = { 80, 240, 600, 1600 };
        public static readonly float[] CostoCarga = { 600000f, 4000000f, 12000000f };
        public static readonly float[] CostoNivel = { 20000000f, 40000000f };   // niveles 2 (los hongos) y 3 de la cueva

        // ---------- las razas de cueva ----------
        // Lo que vale un cogollo antes de los multiplicadores del mostrador (Mono con Navaja, la mejor de arriba: 120).
        // Arrancan altas para que bajar convenga desde el tercer grupo, y la escalera es corta (la última vale el
        // triple que la primera): lo que más sube el ingreso abajo son los grupos y las lámparas, no la semilla.
        public static readonly float[] ValorCueva = { 3000f, 3900f, 5000f, 6200f, 7600f, 9200f };
        // Segundos que tarda en rebrotar con sodio. Abajo el fertilizante de la chacra no cuenta (ver Rebrote).
        public static readonly float[] RebroteCueva = { 90f, 92f, 94f, 96f, 98f, 100f };
        // Lo que cuesta abrir cada una en el tablero. La primera viene con la cueva.
        public static readonly float[] CostoSemilla = { 0f, 8000000f, 16000000f, 28000000f, 44000000f, 64000000f };

        public const string KeyCarga = "carga", KeyNivel = "nivelcueva";
        public static string KeyLuz(int g) => "luz" + g;
        static string KeyRaza(int g) => "raza" + g;                 // guarda raza + 1 (0 = sin elegir)
        public static string KeySemilla(int i) => "semilla" + i;    // i: 0 a 5, la raza de cueva Razas.PrimeraCueva + i

        public static int Grupo(int maceta) => Mathf.Clamp(maceta / PorGrupo, 0, Grupos - 1);
        public static int Luz(GameState s, int g) => Mathf.Clamp(s.Lv(KeyLuz(g)), 0, LuzMax);
        // El aviso de la primera bajada de cada sesión: con alguna lámpara prendida ya no manda a prenderlas.
        public static string AvisoLlegada(GameState s)
        {
            for (int g = 0; g < Grupos; g++) if (Luz(s, g) > 0) return "La cueva, nivel 1.";
            return "La cueva, nivel 1. Las macetas esperan sus lámparas.";
        }
        // La raza del grupo, siempre de cueva. Las partidas de antes guardaban una de la chacra: pasan a la primera.
        public static int Raza(GameState s, int g)
        {
            int v = s.Lv(KeyRaza(g)) - 1;
            return v < 0 ? -1 : Razas.EsDeCueva(v) ? v : Razas.PrimeraCueva;
        }

        static int Cv(int raza) => Mathf.Clamp(raza - Razas.PrimeraCueva, 0, Razas.Cueva - 1);
        public static float ValorBase(int raza) => ValorCueva[Cv(raza)];
        public static float RebroteBase(int raza) => RebroteCueva[Cv(raza)];
        // Abierta: la primera siempre; las demás, con sus semillas compradas.
        public static bool Abierta(GameState s, int raza) =>
            Razas.EsDeCueva(raza) && (raza == Razas.PrimeraCueva || s.Lv(KeySemilla(raza - Razas.PrimeraCueva)) > 0);
        public static int Abiertas(GameState s) { int n = 0; for (int r = Razas.PrimeraCueva; r < Razas.Total; r++) if (Abierta(s, r)) n++; return n; }
        public static int SemillaDe(string key) =>
            key != null && key.StartsWith("semilla") && int.TryParse(key.Substring(7), out int i) && i >= 0 && i < Razas.Cueva ? i : -1;

        // Pone al día una partida de antes de las razas de cueva: los grupos que tenían una raza de la chacra pasan a
        // la primera de cueva. Devuelve cuántos cambió.
        public static int Migrar(GameState s)
        {
            int n = 0;
            for (int g = 0; g < Grupos; g++)
            {
                int v = s.Lv(KeyRaza(g)) - 1;
                if (v >= 0 && !Razas.EsDeCueva(v)) { s.SetLv(KeyRaza(g), Razas.PrimeraCueva + 1); n++; }
            }
            return n;
        }
        public static bool Activa(GameState s, int g) => Luz(s, g) > 0 && Raza(s, g) >= 0;
        public static int Cap(GameState s) => Capacidad[Mathf.Clamp(s.Lv(KeyCarga), 0, Capacidad.Length - 1)];
        public static int Niveles(GameState s) => 1 + s.Lv(KeyNivel);

        // Segundos que tarda en rebrotar una planta del grupo (infinito sin luz). Solo cuentan la raza y la lámpara:
        // el fertilizante de arriba no llega a las macetas (con él rebrotaban en 6 s y no había tiempo para otra cosa).
        public static float Rebrote(GameState s, int g)
        {
            int l = Luz(s, g), r = Raza(s, g);
            return l <= 0 || r < 0 ? float.PositiveInfinity : RebroteBase(r) / Vel[l];
        }

        // La raza de cueva más cara que tenés abierta: con esa arranca un grupo al prenderle la lámpara.
        public static int MejorRaza(GameState s)
        {
            for (int r = Razas.Total - 1; r > Razas.PrimeraCueva; r--) if (Abierta(s, r)) return r;
            return Razas.PrimeraCueva;
        }

        // Elegir la raza de un grupo: solo las de cueva que abriste, y solo si el grupo tiene lámpara. Verdadero si cambió.
        public static bool Elegir(GameState s, int g, int raza)
        {
            if (g < 0 || g >= Grupos || !Razas.EsDeCueva(raza)) return false;
            if (Luz(s, g) == 0 || !Abierta(s, raza) || Raza(s, g) == raza) return false;
            s.SetLv(KeyRaza(g), raza + 1);
            return true;
        }

        // Una raza de cueva distinta en cada grupo prendido, en orden (el panel de admin, para verlas todas a la vez).
        // Devuelve cuántos grupos cambió.
        public static int Repartir(GameState s)
        {
            int n = 0;
            for (int g = 0; g < Grupos; g++) if (Elegir(s, g, Razas.PrimeraCueva + g % Razas.Cueva)) n++;
            return n;
        }

        // ---------- tienda (el tablero eléctrico) ----------
        public static bool Es(string key) => GrupoDe(key) >= 0 || Humedad.GrupoDe(key) >= 0 || SemillaDe(key) >= 0 || key == KeyCarga || key == KeyNivel;
        public static int GrupoDe(string key) =>
            key != null && key.StartsWith("luz") && int.TryParse(key.Substring(3), out int g) && g >= 0 && g < Grupos ? g : -1;

        public static bool CanBuy(GameState s, string key, out float cost, out string blocked)
        {
            blocked = null; cost = 0;
            if (Humedad.GrupoDe(key) >= 0) return Humedad.CanBuy(s, Humedad.GrupoDe(key), out cost, out blocked);
            int g = GrupoDe(key);
            if (g >= 0)
            {
                int l = Luz(s, g);
                if (l >= LuzMax) { blocked = "Al máximo"; return false; }
                if (g > 0 && Luz(s, g - 1) == 0) { blocked = "Primero prendé el grupo " + g; return false; }
                cost = CostoLuz[g][l];
                return s.money >= cost;
            }
            int sem = SemillaDe(key);
            if (sem >= 0)
            {
                int raza = Razas.PrimeraCueva + sem;
                if (Abierta(s, raza)) { blocked = "Al máximo"; return false; }
                if (!Abierta(s, raza - 1)) { blocked = "Primero abrí " + Razas.Nombres[raza - 1]; return false; }
                cost = CostoSemilla[sem];
                return s.money >= cost;
            }
            if (key == KeyCarga)
            {
                int l = s.Lv(KeyCarga);
                if (l >= CostoCarga.Length) { blocked = "Al máximo"; return false; }
                cost = CostoCarga[l];
                return s.money >= cost;
            }
            if (key == KeyNivel)
            {
                int l = s.Lv(KeyNivel);
                if (l >= CostoNivel.Length) { blocked = "Al máximo"; return false; }
                cost = CostoNivel[l];
                // 25/12 (línea hongos): el nivel 2 es la galería de hongos y ya se vende; el 3 se ve pero todavía no
                if (l >= 1) { blocked = "Se construye en la próxima tanda"; return false; }
                return s.money >= cost;
            }
            blocked = "No existe";
            return false;
        }

        // Cobra y aplica. Al prender un grupo por primera vez arranca con la raza de cueva más cara que tenés abierta.
        public static bool TryBuy(GameState s, string key)
        {
            if (Humedad.GrupoDe(key) >= 0) return Humedad.TryBuy(s, Humedad.GrupoDe(key));
            if (!CanBuy(s, key, out float cost, out _)) return false;
            s.money -= cost;
            int g = GrupoDe(key);
            if (g >= 0)
            {
                s.SetLv(KeyLuz(g), Luz(s, g) + 1);
                if (Raza(s, g) < 0) s.SetLv(KeyRaza(g), MejorRaza(s) + 1);
            }
            else s.SetLv(key, s.Lv(key) + 1);
            return true;
        }

        public static string Nombre(GameState s, string key)
        {
            if (Humedad.GrupoDe(key) >= 0) return Humedad.Nombre(s, Humedad.GrupoDe(key));
            int g = GrupoDe(key);
            if (g >= 0) { int l = Luz(s, g); return l >= LuzMax ? Luces[LuzMax] : Luces[l + 1]; }
            if (SemillaDe(key) >= 0) return Razas.Nombres[Razas.PrimeraCueva + SemillaDe(key)];
            if (key == KeyCarga) return "Montacargas más grande";
            if (key == KeyNivel) return Niveles(s) >= 3 ? "Nivel 3" : Niveles(s) == 1 ? "Abrir la galería de hongos" : "Abrir el nivel " + (Niveles(s) + 1);
            return key;
        }

        public static string Efecto(GameState s, string key)
        {
            if (Humedad.GrupoDe(key) >= 0) return Humedad.Efecto(s, Humedad.GrupoDe(key));
            int g = GrupoDe(key);
            if (g >= 0)
            {
                int l = Luz(s, g);
                if (l >= LuzMax) return $"Rebrote ×{Economy.Num(Vel[l], 1)} · +{Extra[l]} cogollos por planta";
                if (l == 0) return $"Prende las {PorGrupo} macetas del grupo";
                return $"Rebrote ×{Economy.Num(Vel[l], 1)} → ×{Economy.Num(Vel[l + 1], 1)}" + (Extra[l + 1] > 0 ? $" · +{Extra[l + 1]} " + (Extra[l + 1] == 1 ? "cogollo" : "cogollos") + " por planta" : "");
            }
            if (SemillaDe(key) >= 0)
            {
                int raza = Razas.PrimeraCueva + SemillaDe(key);
                return $"{Economy.Money(Economy.ValorCogollo(s, raza))} el cogollo · rebrota en {Economy.Num(RebroteBase(raza), 0)} s con sodio";
            }
            if (key == KeyCarga)
            {
                int l = s.Lv(KeyCarga);
                return l + 1 >= Capacidad.Length ? $"Lleva {Capacidad[l]} cogollos por viaje" : $"Lleva {Capacidad[l]} → {Capacidad[l + 1]} cogollos por viaje";
            }
            if (key == KeyNivel) return Niveles(s) == 1 ? "El montacargas baja una parada más, a 95 m: ahí se cultivan hongos" : "Otra galería, más abajo";
            return "";
        }
    }

    // La carga de la jaula: lo que tiraste adentro, cuánto vale y el viaje de venta.
    public sealed class Carga
    {
        public int N { get; private set; }
        public float Valor { get; private set; }
        public bool Enviada { get; private set; }     // va (o viene) en un viaje sin vos

        // Mientras no esté llena, entra el bulto entero (aunque se pase): el tope es para el próximo.
        public bool Entra(GameState s) => !Enviada && N < Macetas.Cap(s);
        public bool Lleno(GameState s) => N >= Macetas.Cap(s);

        public bool Cargar(GameState s, int n, float valor)
        {
            if (!Entra(s) || n <= 0) return false;
            N += n; Valor += valor;
            return true;
        }

        // Se manda arriba: solo si hay algo. Devuelve falso si está vacía o ya va.
        public bool Mandar()
        {
            if (Enviada || N <= 0) return false;
            Enviada = true;
            return true;
        }

        // Llegó arriba: se vende todo. Devuelve lo cobrado (y la cantidad) y la jaula queda vacía para volver.
        public float Vender(out int n)
        {
            n = N; float v = Valor;
            N = 0; Valor = 0;
            return v;
        }

        // Volvió abajo: ya se puede cargar de nuevo.
        public void Volvio() => Enviada = false;

        public void Reset() { N = 0; Valor = 0; Enviada = false; }

        // Lo que quedó en la jaula al cerrar el juego (vuelta 2: antes se perdía). Vuelve quieta, lista para mandar.
        public void Poner(int n, float valor) { N = Mathf.Max(0, n); Valor = N > 0 ? Mathf.Max(0, valor) : 0; Enviada = false; }
    }
}
