// El mostrador en pestañas (Herramientas · Razas · Venta, y Timba cuando el Gordo te invita): qué muestra cada una, cuánto te alcanza
// y lo próximo que conviene comprar. Pura, sin UI: la dibuja Hud y la prueban los tests de EditMode.
// Las plantas de cada raza no están acá: se compran en el cartel de su corral.
using System.Collections.Generic;

namespace Cosecha
{
    public enum Pestana { Herramientas, Razas, Venta, Timba }
    public enum EstadoRaza { Abierta, ALaVenta, Bloqueada }
    public enum EstadoEscalon { Hecho, Actual, Siguiente, Bloqueado }

    public static class Tienda
    {
        public const int Pestanas = 4;
        public static readonly string[] Titulos = { "Herramientas", "Razas", "Venta", "Timba" };

        // Los empleados entran desde el 11/12/26 (el primero es el Chef Churri); el caño y el dron, desde el 15/12 (tanda 4).
        static readonly string[] ChacraDemo = { Cotorras.Gomera, AutoGomera.Item, "rinde", "tost", "zap", Salto.Item, Vehiculos.Bici, Vehiculos.Cuatri, "fert", Economy.Abono, "emp", Cano.Item, Dron.Item };

        public static bool Visible(GameState s, Pestana p) => p < Pestana.Timba || (s != null && Timba.Abierta(s));

        // La pestaña de al lado, salteando las que no se ven (sin partida, la timba no se ve).
        public static Pestana Siguiente(Pestana p, bool atras, GameState s = null)
        {
            var q = p;
            for (int i = 0; i < Pestanas; i++)
            {
                q = (Pestana)(((int)q + (atras ? Pestanas - 1 : 1)) % Pestanas);
                if (Visible(s, q)) return q;
            }
            return p;
        }

        public static List<string> Claves(GameState s, Pestana p, List<string> into = null)
        {
            var k = into ?? new List<string>(); k.Clear();
            switch (p)
            {
                case Pestana.Herramientas:
                    if (s != null && !Deuda.Saldada(s)) k.Add(Deuda.Key);   // la cuota, siempre arriba de todo
                    foreach (var key in Economy.HerrOrder) if (Muestra(s, key)) k.Add(key);
                    foreach (var key in ChacraDemo) if (Muestra(s, key)) k.Add(key);
                    break;
                case Pestana.Razas:
                    for (int i = 0; i < Razas.Count; i++) k.Add(Economy.KeyCorral(i));
                    break;
                case Pestana.Venta:
                    k.Add(Economy.KeyMayor);
                    break;
            }
            return k;
        }

        // Visible para la herramienta actual y, si es una herramienta, todavía sin comprar.
        // La gomera no se ve hasta que bajan las cotorras (abrir Mandarina); el caño, hasta que abrís Frutilla.
        static bool Muestra(GameState s, string key) => Economy.Visible(s, key) && !(Economy.Tool(key) != null && s.Has(key))
            && (key != Cotorras.Gomera || Cotorras.Activas(s)) && (key != Cano.Item || Cano.Vende(s))
            && (key != AutoGomera.Item || Cotorras.TieneGomera(s));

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

        // Lo más barato que se puede comprar en cualquier pestaña (aunque hoy no te alcance).
        public static bool Proximo(GameState s, out string nombre, out float costo) => Proximo(s, out nombre, out costo, out string _);

        // afuera: lo próximo no está en el mostrador sino en el mundo (la aspiradora rota del banco, la manguera, un aspersor).
        public static bool Proximo(GameState s, out string nombre, out float costo, out bool afuera)
        {
            bool hay = Proximo(s, out nombre, out costo, out string clave);
            afuera = clave != null;
            return hay;
        }

        // claveAfuera: la clave de lo próximo si se compra en el mundo (null si está en el mostrador).
        public static bool Proximo(GameState s, out string nombre, out float costo, out string claveAfuera)
        {
            nombre = null; costo = float.MaxValue; claveAfuera = null;
            for (int p = 0; p <= Pestanas; p++)
                foreach (var k in p < Pestanas ? (IEnumerable<string>)Claves(s, (Pestana)p) : EnElMundo)
                {
                    if (p == Pestanas && (!Economy.Visible(s, k) || s.Has(k))) continue;
                    if (k == Deuda.Key) continue;   // la cuota no es una compra: tiene su lugar en el HUD
                    Economy.CanBuy(s, k, out float c, out string blocked);
                    if (blocked != null || c >= costo) continue;
                    costo = c; nombre = Nombre(k, s); claveAfuera = p == Pestanas ? k : null;
                }
            if (nombre == null) costo = 0;
            return nombre != null;
        }

        // Lo que se compra en el mundo y que el Gordo igual te recomienda: con E el banco y la canilla, con R el cartel.
        static readonly string[] EnElMundo =
        {
            AspiRota.Item, Riego.Item,
            Riego.KeyAspersor(0), Riego.KeyAspersor(1), Riego.KeyAspersor(2), Riego.KeyAspersor(3), Riego.KeyAspersor(4), Riego.KeyAspersor(5),
        };

        // Dónde se compra lo que no está en el mostrador, como lo dice el Gordo.
        public static string Donde(string clave)
        {
            if (clave == AspiRota.Item) return "Está en el banco, al costado del club.";
            if (clave == Riego.Item) return "Cuelga de la canilla, al lado del primer corral.";
            if (Riego.CorralDe(clave) >= 0) return "Se pide con R en el cartel del corral.";
            return null;
        }
    }
}
