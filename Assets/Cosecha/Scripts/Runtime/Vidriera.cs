// Lo que se ve en el mueble de cada local (28/12): los estantes, los productos y en qué estado está cada uno. Qué se vende
// sale de Tienda.Claves y Economy.CanBuy; acá se arma cómo se muestra. Pura, sin UI: la dibuja HudTienda.cs.
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public enum EstadoProd { Alcanza, Falta, Trabado, Completo }

    public sealed class Producto
    {
        public string Id;             // no cambia aunque cambie lo que se compra (la raza: primero el corral, después los surcos)
        public string Clave;          // lo que se compra; null si solo se mira
        public string Nombre, Desc, Icono;
        public string Motivo;         // por qué está trabado
        public EstadoProd Estado;
        public float Costo;
        public int Nivel, Tope;       // Tope 0: se compra una sola vez
        public int Raza = -1, Cara = -1;
        public string Verbo = "Comprar", Antes = "";   // el botón («Contratar $600») y lo que va antes del precio en la etiqueta («2 surcos · $20»)
        public bool SeCompra => Clave != null && Estado <= EstadoProd.Falta;
        public string Etiqueta => Estado == EstadoProd.Completo ? (Tope > 0 ? "Completo" : "Lo tenés") : Antes + Economy.Money(Costo);
    }

    public sealed class Estante { public string Titulo; public readonly List<Producto> Productos = new List<Producto>(); }

    public static class Vidriera
    {
        // Los estantes de una pestaña, en orden. La timba no tiene (es una mesa).
        public static List<Estante> De(GameState s, Pestana p)
        {
            var e = new List<Estante>();
            if (s == null || p == Pestana.Timba) return e;
            var claves = Tienda.Claves(s, p);
            switch (p)
            {
                case Pestana.Venta:
                    var mayor = new Estante { Titulo = "Venta por mayor" };
                    for (int i = 0; i < Economy.Mayor.Length; i++) mayor.Productos.Add(Escalon(s, i));
                    e.Add(mayor);
                    Suma(e, s, "El club", claves.FindAll(k => k != Economy.KeyMayor));
                    break;
                case Pestana.Razas:
                    var razas = new Estante { Titulo = "Razas y surcos" };
                    for (int c = 0; c < Razas.Count; c++) razas.Productos.Add(Raza(s, c));
                    e.Add(razas);
                    Suma(e, s, "Para la tierra", claves.FindAll(k => Economy.Up(k) != null));
                    break;
                case Pestana.Herramientas:
                    Suma(e, s, "Herramientas", claves.FindAll(EsHerramienta));
                    Suma(e, s, "Para andar por la chacra", claves.FindAll(k => !EsHerramienta(k)));
                    break;
                case Pestana.Riego:
                    Suma(e, s, "Aspersores", claves.FindAll(k => Riego.CorralDe(k) >= 0));
                    Suma(e, s, "Manguera y caño", claves.FindAll(k => Riego.CorralDe(k) < 0));
                    break;
                default:
                    Suma(e, s, Pueblo.Rubro(Tienda.LocalDe(p)), claves);
                    break;
            }
            return e;
        }
        static bool EsHerramienta(string k) => System.Array.IndexOf(Economy.HerrOrder, k) >= 0;

        static void Suma(List<Estante> e, GameState s, string titulo, List<string> claves)
        {
            if (claves.Count == 0) return;
            var x = new Estante { Titulo = titulo };
            foreach (var k in claves) x.Productos.Add(Uno(s, k));
            e.Add(x);
        }

        static EstadoProd Estado(bool puede, string motivo) =>
            motivo == "Al máximo" ? EstadoProd.Completo : motivo != null ? EstadoProd.Trabado : puede ? EstadoProd.Alcanza : EstadoProd.Falta;

        // Una herramienta, una mejora, un aspersor o la cuota.
        public static Producto Uno(GameState s, string k)
        {
            bool puede = Economy.CanBuy(s, k, out float costo, out string motivo);
            var up = Economy.Up(k); var tool = Economy.Tool(k); int asp = Riego.CorralDe(k);
            var p = new Producto
            {
                Id = k, Clave = k, Costo = costo, Estado = Estado(puede, motivo), Icono = Icono(k),
                Nombre = asp >= 0 ? "Aspersor" : Tienda.Nombre(k, s), Desc = tool != null ? tool.Desc : Economy.Effect(s, k),
                Raza = asp, Nivel = s.Lv(k), Tope = up != null ? up.Max : 0,
            };
            // un aspersor es de un corral: en el estante va con el nombre de la raza, así no son todos iguales
            if (asp >= 0) { p.Nombre = Razas.Nombres[asp]; p.Desc = "Aspersor para ese corral: rebrota un tercio más rápido, para siempre"; }
            if (p.Estado == EstadoProd.Trabado) p.Motivo = motivo;
            if (k == "emp")      // el próximo que contratás, con su nombre y su foto; con todos adentro, la cuadrilla
            {
                bool todos = s.Lv(k) >= up.Max;
                p.Cara = Mathf.Min(s.Lv(k), up.Max - 1); p.Verbo = "Contratar";
                p.Nombre = todos ? "Cuadrilla completa" : Peones.De(p.Cara).Nombre;
                p.Desc = todos ? "Están los siete trabajando" : $"Cosecha solo, una planta cada {Economy.Num(Economy.EmpPeriod(s), 1)} s, y descarga en Pistaccio";
            }
            return p;
        }

        // Un escalón de la venta por mayor. Se compran de a uno: los que siguen esperan al anterior.
        public static Producto Escalon(GameState s, int i)
        {
            var e = Economy.Mayor[i]; bool toca = i == s.mayor + 1;
            return new Producto
            {
                Id = Economy.KeyMayor + i, Clave = toca ? Economy.KeyMayor : null, Nombre = e.Nombre, Icono = "mayor" + i, Costo = e.Costo,
                Estado = i <= s.mayor ? EstadoProd.Completo : !toca ? EstadoProd.Trabado : s.money >= e.Costo ? EstadoProd.Alcanza : EstadoProd.Falta,
                Desc = i == 0 ? "De a uno, al precio de siempre" : $"Juntás {e.Junta} iguales y cada cogollo vale ×{Economy.Num(e.Mult, 1)}",
                Motivo = i > s.mayor + 1 ? "Primero comprá " + ConArticulo(Economy.Mayor[i - 1].Nombre) : null,
            };
        }
        static string ConArticulo(string escalon) => (escalon == "Bolsita" ? "la " : "el ") + escalon.ToLowerInvariant();

        // Una raza: cerrada, a la venta, o abierta y vendiendo los surcos que le faltan (los mismos del cartel del corral).
        public static Producto Raza(GameState s, int c)
        {
            var est = Tienda.Raza(s, c); int n = s.Plantas(c);
            bool lleno = n >= Economy.PlantasMax, surcos = est == EstadoRaza.Abierta && !lleno;
            string k = surcos ? Economy.KeyPlanta(c) : Economy.KeyCorral(c);
            bool puede = Economy.CanBuy(s, k, out float costo, out string motivo);
            return new Producto
            {
                Id = "raza" + c, Clave = lleno ? null : k, Nombre = Razas.Nombres[c], Raza = c, Costo = costo,
                Estado = lleno ? EstadoProd.Completo : Estado(puede, motivo), Motivo = est == EstadoRaza.Bloqueada ? motivo : null,
                Verbo = surcos ? "Comprar" : "Abrir", Antes = surcos ? $"{Economy.SurcosPorCompra} surcos · " : "Abrir · ",
                Nivel = Economy.Surcos(n), Tope = n > 0 ? Economy.Surcos(Economy.PlantasMax) : 0,
                Desc = lleno ? $"Corral lleno, con {n} plantas"
                     : surcos ? $"Sumás {Economy.SurcosPorCompra} surcos. Tenés {Economy.Surcos(n)} de {Economy.Surcos(Economy.PlantasMax)}"
                     : $"Abre el corral. Cada cogollo vale {Economy.Money(Economy.Valor[c])} y rebrota en {Economy.Num(Economy.Rebrote(s, c), 0)} s",
            };
        }

        // El dibujo de cada cosa (UI/Local/Ic_<nombre>.png, clase «ic--<nombre>» de Hud.uss). El empleado y las razas van con foto.
        public static string Icono(string k) => k == "emp" ? null : Riego.CorralDe(k) >= 0 ? "aspersor" : k.ToLowerInvariant();

        // Cuántos por renglón según cuántos hay en el estante. Solo en el mueble va en más renglones, y se ve más grande.
        public static int Columnas(int n, bool solo = false) => n <= 2 ? 2 : n == 3 || n == 6 ? 3 : n == 5 ? (solo ? 3 : 5) : n == 4 && solo ? 2 : 4;
        public static int Filas(int n, bool solo = false) => n <= 0 ? 0 : (n + Columnas(n, solo) - 1) / Columnas(n, solo);

        // Cuánto mide la foto de cada producto para que entre todo sin tener que bajar; si no hay lugar, queda en el mínimo.
        public const float FotoMin = 66f, FotoMax = 190f, BajoFoto = 82f, Placa = 44f;
        public static float Foto(List<Estante> e, float alto)
        {
            int filas = 0; foreach (var x in e) filas += Filas(x.Productos.Count, e.Count == 1);
            if (filas == 0) return FotoMax;
            float placas = e.Count > 1 ? e.Count * Placa : 0;
            return Mathf.Clamp(Mathf.Floor((alto - placas) / filas - BajoFoto), FotoMin, FotoMax);
        }

        // El mueble mide 1104 de ancho en el lienzo de 1920; con la interfaz grande nunca pasa del 68 %, así se sigue viendo quién atiende.
        public const float AnchoMueble = 1104f, ParteMueble = 0.68f;
        public static float Ancho(float lienzo) => Mathf.Min(AnchoMueble, lienzo * ParteMueble);
        public static float Libre(float lienzo) => lienzo <= 0 ? 0.42f : 1f - Ancho(lienzo) / lienzo;

        // Lo mismo, ya dibujado: «resto» es lo que ocupa de verdad todo lo que no es foto (un nombre puede ir en dos renglones).
        public static float FotoMedida(int filas, float alto, float resto) => filas <= 0 ? FotoMax : Mathf.Clamp(Mathf.Floor((alto - resto) / filas), FotoMin, FotoMax);

        public static Producto Buscar(List<Estante> e, string id)
        {
            if (id != null) foreach (var x in e) foreach (var p in x.Productos) if (p.Id == id) return p;
            return null;
        }

        // Al abrir queda elegido lo más barato que te alcanza; si no te alcanza nada, lo más barato. La cuota no: no es una compra.
        public static string Elegida(List<Estante> e)
        {
            Producto mejor = null;
            foreach (var x in e)
                foreach (var p in x.Productos)
                    if (p.SeCompra && p.Clave != Deuda.Key && (mejor == null || p.Costo < mejor.Costo)) mejor = p;
            return mejor?.Id;
        }

        // ───────── la libreta del fiado ─────────
        // Cada cuota: pagada, la que toca o las que faltan.
        public static EstadoEscalon Cuota(GameState s, int i)
        {
            int p = Deuda.Pagadas(s);
            return i < p ? EstadoEscalon.Hecho : i > p ? EstadoEscalon.Bloqueado : EstadoEscalon.Actual;
        }
        public static string LibretaResta(GameState s)
        {
            if (Deuda.Saldada(s)) return "Saldada";
            int faltan = Deuda.Cuotas - Deuda.Pagadas(s);
            return $"Quedan {Economy.Money(Deuda.Resta(s))} en {faltan} {(faltan == 1 ? "cuota" : "cuotas")}";
        }
        public static string LibretaCuota(GameState s)
        {
            if (Deuda.Saldada(s)) return "No le debés nada al Gordo.";
            string t = $"La cuota {Deuda.Pagadas(s) + 1} es de {Economy.Money(Deuda.Proxima(s))}";
            if (s.multa > 0) t += $", con {Economy.Money(s.multa)} de multas";
            t += Deuda.Vencida(s) ? ". Está vencida." : $". Vence en {Deuda.Reloj(s)}.";
            return Deuda.Vencida(s) && s.recargos < Deuda.MaxRecargos ? t + " El Gordo le suma 10 % cada 2 minutos." : t;
        }
    }
}
