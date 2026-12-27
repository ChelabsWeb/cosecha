// El pueblo (ROADMAP §9, tanda G2, 26/12): una tienda para cada cosa. Alrededor de una plaza, del lado del camino que queda
// libre frente al primer corral, van la ferretería, el vivero, el local de riego y el taller. El club del Gordo queda donde
// estaba y se queda con la venta y la deuda. Por ahora son cajas con cartel, para probar tamaños y distancias.
// Dónde está cada local, qué ocupa, por dónde se lo rodea y cuál tenés al alcance. Funciones puras: las usan el editor
// (terreno, edificios), el juego y los tests. Qué vende cada uno está en Tienda.cs.
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public enum Local { Ninguno = -1, Club, Ferreteria, Vivero, Riego, Taller }

    public static class Pueblo
    {
        public const int Cuantos = 5;
        // Los que se construyen acá: el club ya existe (SceneBuilder.BuildClub).
        public static readonly Local[] Nuevos = { Local.Ferreteria, Local.Vivero, Local.Riego, Local.Taller };

        static readonly string[] Nombres = { "Club", "Ferretería", "Vivero", "Riego", "Taller" };
        static readonly string[] Rubros = { "Venta y deuda", "Herramientas y calzado", "Razas y fertilizante", "Manguera y aspersores", "Vehículos y dron" };
        static readonly string[] Lugares = { "en el club", "en la ferretería", "en el vivero", "en el local de riego", "en el taller" };
        public static string Nombre(Local l) => l == Local.Ninguno ? "" : Nombres[(int)l];
        public static string Rubro(Local l) => l == Local.Ninguno ? "" : Rubros[(int)l];
        public static string En(Local l) => l == Local.Ninguno ? "" : Lugares[(int)l];

        // ---------- medidas (m), con el frente hacia +z local, como el club ----------
        public const float Ancho = 5.4f, Fondo = 3.6f, Alto = 3f;                                  // el edificio, de z = -Fondo a 0
        public const float MostradorAncho = 4.4f, MostradorDesde = 0.8f, MostradorHasta = 1.8f, MostradorAlto = 1.08f;
        public const float LugarZ = 2.6f, Alcance = 2.6f;                                          // dónde te parás y a cuántos metros abre

        // El origen de cada local (el medio de la pared del frente) y hacia dónde mira.
        static readonly Vector2[] Origen = { new Vector2(0, -9.3f), new Vector2(14, 1.5f), new Vector2(14, 9.5f), new Vector2(14, 17.5f), new Vector2(9.5f, 26.5f) };
        static readonly Vector2[] Frentes = { Vector2.up, Vector2.left, Vector2.left, Vector2.left, Vector2.down };
        public static Vector2 OrigenDe(Local l) => Origen[(int)l];
        public static Vector2 Frente(Local l) => Frentes[(int)l];
        // De la planta del local (x a su derecha, z hacia adelante) al mundo.
        public static Vector2 Punto(Local l, float x, float z)
        {
            var f = Frentes[(int)l];
            return Origen[(int)l] + new Vector2(f.y, -f.x) * x + f * z;
        }
        public static Vector2 Mostrador(Local l) => Punto(l, 0, LugarZ);

        // ---------- la plaza ----------
        public static readonly Rect Plaza = Rect.MinMaxRect(2.6f, -1.5f, 13.4f, 25.6f);
        public static readonly Vector2 Isla = new Vector2(6.84f, 11f);   // el cantero del medio, con el cartel de las metas (Metas.cs): entre la línea recta del club a riego y la del club al taller
        public const float IslaR = 2.4f;
        // El cartel de las metas: la cara de adelante mira al club y al primer corral, la de atrás a los locales y al norte.
        public static readonly Vector2 MetasFrente = new Vector2(-0.72f, -0.69f).normalized;
        public const float MetasBase = 1.2f, MetasTabla = 4.55f, MetasAlto = 1.95f, MetasPoste = MetasTabla + MetasAlto / 2;   // el zócalo (de diámetro), la altura del centro de la tabla, su alto y hasta dónde llega. La tabla va por encima de los carteles: más baja tapaba el del taller
        public static readonly Rect MetasPlanta = new Rect(Isla.x - MetasBase / 2, Isla.y - MetasBase / 2, MetasBase, MetasBase);
        static readonly Rect Estacionamiento = Rect.MinMaxRect(3f, 24f, 6f, 29.4f);   // la bici y el cuatri (Vehiculos.Lugar)
        // Cuánta tierra pisada hay (0..1): la plaza y lo que ocupan los locales, menos el cantero.
        public static float Tierra(float x, float z)
        {
            if (x < 0 || x > 20 || z < -5 || z > 34) return 0;
            float w = Mathf.Max(Borde(Plaza, x, z, 1.4f), Borde(Estacionamiento, x, z, 0.9f));
            for (int i = 0; i < Nuevos.Length; i++) w = Mathf.Max(w, Borde(Plantas[i], x, z, 0.9f));
            return Mathf.Min(w, Mathf.Clamp01((Vector2.Distance(new Vector2(x, z), Isla) - IslaR) / 0.7f));
        }
        static float Borde(Rect r, float x, float z, float suave)
        {
            float dx = Mathf.Max(r.xMin - x, x - r.xMax, 0), dz = Mathf.Max(r.yMin - z, z - r.yMax, 0);
            return 1 - Mathf.Clamp01(Mathf.Sqrt(dx * dx + dz * dz) / suave);
        }

        // ---------- lo que ocupan ----------
        static readonly Rect[] Plantas = System.Array.ConvertAll(Nuevos, l => Huella(l, Ancho, -Fondo, MostradorHasta));
        static Rect Huella(Local l, float ancho, float z0, float z1)
        {
            Vector2 a = Punto(l, -ancho / 2, z0), b = Punto(l, ancho / 2, z1);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }
        // Edificio y mostrador, vistos de arriba.
        public static Rect Planta(Local l) => Plantas[(int)l - 1];
        // ¿Ahí hay un local o el zócalo de las metas?
        public static bool Ocupa(Vector2 p, float margen)
        {
            foreach (var r in Plantas) if (Adentro(r, p, margen)) return true;
            return Adentro(MetasPlanta, p, margen);
        }
        static bool Adentro(Rect r, Vector2 p, float margen) => p.x > r.xMin - margen && p.x < r.xMax + margen && p.y > r.yMin - margen && p.y < r.yMax + margen;

        // Las cajas que frenan a los cogollos sueltos (Bloqueos.cs): primero el club y su mostrador, después los locales y el cartel de las metas.
        public static Bounds[] Cajas()
        {
            var c = new List<Bounds> { new Bounds(new Vector3(0, 1.75f, -12.4f), new Vector3(10.3f, 3.5f, 6.2f)), new Bounds(new Vector3(0, 0.54f, -8.45f), new Vector3(6.3f, 1.08f, 1.9f)) };
            foreach (var l in Nuevos)
            {
                c.Add(Caja(Huella(l, Ancho, -Fondo, 0), Alto));
                c.Add(Caja(Huella(l, MostradorAncho, MostradorDesde, MostradorHasta), MostradorAlto));
            }
            c.Add(Caja(MetasPlanta, 0.45f));
            c.Add(Caja(new Rect(Isla.x - 0.15f, Isla.y - 0.15f, 0.3f, 0.3f), MetasPoste));
            return c.ToArray();
        }
        // La base va enterrada: el piso ondula unos centímetros y nada tiene que pasar por abajo.
        static Bounds Caja(Rect r, float alto) => new Bounds(new Vector3(r.center.x, alto / 2 - 0.15f, r.center.y), new Vector3(r.width, alto + 0.3f, r.height));

        // ---------- atender ----------
        // El local que tenés al alcance del mostrador, sin contar el club (Game.NearShop lo mide con su propio lugar).
        public static Local Cerca(Vector2 p)
        {
            var mejor = Local.Ninguno; float d = Alcance;
            foreach (var l in Nuevos) { float m = Vector2.Distance(p, Mostrador(l)); if (m < d) { d = m; mejor = l; } }
            return mejor;
        }

        // ---------- rodearlo ----------
        // Los empleados caminan derecho del corral al pistaccio: si en el medio hay un local o el cartel, primero van hasta la esquina del
        // camino, de donde se ve todo.
        public const float MargenPaso = 0.5f;
        public static readonly Vector2 Esquina = new Vector2(3f, 33f);
        public static Vector2 Rumbo(Vector2 de, Vector2 a)
        {
            foreach (var r in Plantas) if (Corta(r, MargenPaso, de, a)) return Esquina;
            return Corta(MetasPlanta, MargenPaso, de, a) ? Esquina : a;
        }
        // ¿El tramo a→b pasa por el rectángulo, agrandado con el margen?
        public static bool Corta(Rect r, float margen, Vector2 a, Vector2 b)
        {
            float t0 = 0, t1 = 1; Vector2 d = b - a;
            for (int i = 0; i < 2; i++)
            {
                float min = r.min[i] - margen, max = r.max[i] + margen;
                if (Mathf.Abs(d[i]) < 1e-6f) { if (a[i] <= min || a[i] >= max) return false; continue; }
                float u = (min - a[i]) / d[i], v = (max - a[i]) / d[i];
                t0 = Mathf.Max(t0, Mathf.Min(u, v)); t1 = Mathf.Min(t1, Mathf.Max(u, v));
            }
            return t0 < t1;
        }

        // El segundo renglón del cartel: el rubro, o cuántas cosas te alcanzan.
        public static string Cartel(Local l, int alcanzan) =>
            alcanzan <= 0 ? Rubro(l) : alcanzan == 1 ? "Te alcanza para una cosa" : $"Te alcanza para {alcanzan} cosas";
    }
}
