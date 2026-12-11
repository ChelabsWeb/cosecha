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

        // Empleados y dron quedan fuera de la demo (decisión del 10/12/26); el resto de la chacra sí va.
        static readonly string[] ChacraDemo = { "rinde", "zap", "fert", "campo" };

        public static bool Visible(GameState s, Pestana p) => p != Pestana.Timba || (s != null && Timba.Abierta(s));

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
        static bool Muestra(GameState s, string key) => Economy.Visible(s, key) && !(Economy.Tool(key) != null && s.Has(key));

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
        public static bool Proximo(GameState s, out string nombre, out float costo)
        {
            nombre = null; costo = float.MaxValue;
            for (int p = 0; p < Pestanas; p++)
                foreach (var k in Claves(s, (Pestana)p))
                {
                    Economy.CanBuy(s, k, out float c, out string blocked);
                    if (blocked != null || c >= costo) continue;
                    costo = c; nombre = Nombre(k, s);
                }
            if (nombre == null) costo = 0;
            return nombre != null;
        }
    }
}
