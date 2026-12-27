// Qué vende cada local del pueblo (Pueblo.cs), cuánto te alcanza y lo próximo que conviene comprar. Hasta el 26/12 era todo un solo
// mostrador en pestañas; ahora cada local abre lo suyo y solo el club tiene dos (Venta y Timba, cuando el Gordo te invita).
// Pura, sin UI: la dibuja Hud y la prueban los tests de EditMode.
using System.Collections.Generic;

namespace Cosecha
{
    public enum Pestana { Venta, Timba, Herramientas, Razas, Riego, Taller }
    public enum EstadoRaza { Abierta, ALaVenta, Bloqueada }
    public enum EstadoEscalon { Hecho, Actual, Siguiente, Bloqueado }

    public static class Tienda
    {
        public const int Pestanas = 6;
        public static readonly string[] Titulos = { "Venta", "Timba", "Herramientas", "Razas", "Riego", "Taller" };

        public static Local LocalDe(Pestana p) =>
            p <= Pestana.Timba ? Local.Club : p == Pestana.Herramientas ? Local.Ferreteria : p == Pestana.Razas ? Local.Vivero : p == Pestana.Riego ? Local.Riego : Local.Taller;
        // Lo que muestra un local apenas lo abrís.
        public static Pestana Primera(Local l) =>
            l == Local.Ferreteria ? Pestana.Herramientas : l == Local.Vivero ? Pestana.Razas : l == Local.Riego ? Pestana.Riego : l == Local.Taller ? Pestana.Taller : Pestana.Venta;

        // Lo que vende cada uno además de las herramientas (Economy.HerrOrder), las razas y la venta por mayor.
        static readonly string[] DelClub = { "tost", "emp" };
        static readonly string[] DeFerreteria = { Cotorras.Gomera, AutoGomera.Item, "zap", Salto.Item };
        static readonly string[] DeVivero = { "fert", Economy.Abono, "rinde" };
        static readonly string[] DeTaller = { Vehiculos.Bici, Vehiculos.Cuatri, Acoplado.Item, Dron.Item };

        public static bool Visible(GameState s, Pestana p) => p != Pestana.Timba || (s != null && Timba.Abierta(s));

        // La pestaña de al lado en el mismo local, salteando las que no se ven (sin partida, la timba no se ve).
        public static Pestana Siguiente(Pestana p, bool atras, GameState s = null)
        {
            var q = p;
            for (int i = 0; i < Pestanas; i++)
            {
                q = (Pestana)(((int)q + (atras ? Pestanas - 1 : 1)) % Pestanas);
                if (LocalDe(q) == LocalDe(p) && Visible(s, q)) return q;
            }
            return p;
        }

        public static List<string> Claves(GameState s, Pestana p, List<string> into = null)
        {
            var k = into ?? new List<string>(); k.Clear();
            void Suma(string[] claves) { foreach (var key in claves) if (Muestra(s, key)) k.Add(key); }
            switch (p)
            {
                case Pestana.Venta:
                    if (s != null && !Deuda.Saldada(s)) k.Add(Deuda.Key);   // la cuota, siempre arriba de todo
                    k.Add(Economy.KeyMayor);
                    Suma(DelClub);
                    break;
                case Pestana.Herramientas:
                    Suma(Economy.HerrOrder);
                    Suma(DeFerreteria);
                    break;
                case Pestana.Razas:
                    // los surcos de un corral abierto también se venden acá (Hud.RazaRow), pero no cuentan como novedad
                    for (int i = 0; i < Razas.Count; i++) k.Add(Economy.KeyCorral(i));
                    Suma(DeVivero);
                    break;
                case Pestana.Riego:
                    // la manguera y los aspersores se siguen pudiendo comprar también en la canilla y en el cartel del corral
                    if (Muestra(s, Riego.Item)) k.Add(Riego.Item);
                    for (int c = 0; c < Razas.Count; c++)
                        if (s != null && s.Plantas(c) > 0 && !Riego.ConAspersor(s, c)) k.Add(Riego.KeyAspersor(c));
                    if (Muestra(s, Cano.Item)) k.Add(Cano.Item);
                    break;
                case Pestana.Taller:
                    Suma(DeTaller);
                    break;
            }
            return k;
        }

        // Visible para la herramienta actual y, si es una herramienta, todavía sin comprar.
        // La gomera no se ve hasta que bajan las cotorras (abrir Mandarina); el caño, hasta que abrís Frutilla.
        static bool Muestra(GameState s, string key) => Economy.Visible(s, key) && !(Economy.Tool(key) != null && s.Has(key))
            && (key != Cotorras.Gomera || Cotorras.Activas(s)) && (key != Cano.Item || Cano.Vende(s))
            && (key != AutoGomera.Item || Cotorras.TieneGomera(s));

        // Cuántas cosas te alcanzan en un local, con todas sus pestañas: va en su cartel.
        public static int Alcanzan(GameState s, Local l)
        {
            int n = 0;
            for (int p = 0; p < Pestanas; p++) if (LocalDe((Pestana)p) == l && Visible(s, (Pestana)p)) n += Alcanzan(s, (Pestana)p);
            return n;
        }

        public static int Alcanzan(GameState s, Pestana p)
        {
            int n = 0;
            foreach (var k in Claves(s, p)) if (Economy.CanBuy(s, k, out _, out _)) n++;
            return n;
        }

        public static EstadoRaza Raza(GameState s, int c)
        {
            if (s.Plantas(c) > 0) return EstadoRaza.Abierta;
            return c == 0 || s.Plantas(c - 1) > 0 ? EstadoRaza.ALaVenta : EstadoRaza.Bloqueada;
        }

        public static EstadoEscalon Escalon(GameState s, int i)
        {
            if (i < s.mayor) return EstadoEscalon.Hecho;
            if (i == s.mayor) return EstadoEscalon.Actual;
            return i == s.mayor + 1 ? EstadoEscalon.Siguiente : EstadoEscalon.Bloqueado;
        }

        // Cómo lo nombra el Gordo: una raza por su nombre; lo demás, como figura en la tienda.
        public static string Nombre(string key, GameState s)
        {
            for (int i = 0; i < Razas.Count; i++) if (key == Economy.KeyCorral(i)) return Razas.Nombres[i];
            return Economy.Up(key)?.Name ?? Economy.Tool(key)?.Name ?? Economy.NombreCompra(key, s);
        }

        // Lo más barato que se puede comprar en cualquier local (aunque hoy no te alcance).
        public static bool Proximo(GameState s, out string nombre, out float costo) => Proximo(s, out nombre, out costo, out string _);

        // afuera: lo próximo no se compra en el mostrador del Gordo sino en otro local o en el mundo.
        public static bool Proximo(GameState s, out string nombre, out float costo, out bool afuera)
        {
            bool hay = Proximo(s, out nombre, out costo, out string clave);
            afuera = clave != null;
            return hay;
        }

        // claveAfuera: la clave de lo próximo si no lo vende el Gordo (null si está en su mostrador).
        public static bool Proximo(GameState s, out string nombre, out float costo, out string claveAfuera)
        {
            string mejor = null; float min = float.MaxValue; bool club = false;
            for (int p = 0; p < Pestanas; p++) if (Barato(s, Claves(s, (Pestana)p), ref mejor, ref min)) club = LocalDe((Pestana)p) == Local.Club;
            if (Economy.Visible(s, AspiRota.Item) && !s.Has(AspiRota.Item) && Barato(s, new[] { AspiRota.Item }, ref mejor, ref min)) club = false;
            nombre = mejor != null ? Nombre(mejor, s) : null; costo = mejor != null ? min : 0; claveAfuera = club ? null : mejor;
            return mejor != null;
        }

        // Lo próximo dentro de un solo local.
        public static bool ProximoEn(GameState s, Local l, out string nombre, out float costo)
        {
            string mejor = null; float min = float.MaxValue;
            for (int p = 0; p < Pestanas; p++) if (LocalDe((Pestana)p) == l) Barato(s, Claves(s, (Pestana)p), ref mejor, ref min);
            nombre = mejor != null ? Nombre(mejor, s) : null; costo = mejor != null ? min : 0;
            return mejor != null;
        }

        // Si en la lista hay algo disponible más barato que lo que se traía, lo cambia. Devuelve si cambió.
        static bool Barato(GameState s, IEnumerable<string> claves, ref string mejor, ref float min)
        {
            bool cambio = false;
            foreach (var k in claves)
            {
                if (k == Deuda.Key) continue;   // la cuota no es una compra: tiene su lugar en el HUD
                Economy.CanBuy(s, k, out float c, out string blocked);
                if (blocked != null || c >= min) continue;
                min = c; mejor = k; cambio = true;
            }
            return cambio;
        }

        // Dónde se compra lo que no vende el Gordo, como lo dice él.
        public static string Donde(string clave)
        {
            if (clave == null) return null;
            if (clave == AspiRota.Item) return "Está en el banco, al costado del club.";
            if (clave == Riego.Item) return "Cuelga de la canilla, al lado del primer corral.";
            if (Riego.CorralDe(clave) >= 0) return "Se pide con R en el cartel del corral.";
            var l = Vende(clave);
            return l == Local.Ninguno || l == Local.Club ? null : "Está " + Pueblo.En(l) + ".";
        }

        // Qué local vende una clave, la tenga a la vista o no (Ninguno: se compra en el mundo).
        public static Local Vende(string clave)
        {
            bool En(string[] lista) => System.Array.IndexOf(lista, clave) >= 0;
            if (clave == Deuda.Key || clave == Economy.KeyMayor || En(DelClub)) return Local.Club;
            if (En(Economy.HerrOrder) || En(DeFerreteria)) return Local.Ferreteria;
            if (En(DeVivero)) return Local.Vivero;
            if (En(DeTaller)) return Local.Taller;
            if (clave == Riego.Item || clave == Cano.Item || Riego.CorralDe(clave) >= 0) return Local.Riego;
            for (int c = 0; c < Razas.Count; c++) if (clave == Economy.KeyCorral(c) || clave == Economy.KeyPlanta(c)) return Local.Vivero;
            return Local.Ninguno;
        }
    }
}
