// Lo pendiente en el HUD (HUD_PASADA.md, tanda 2): las fichas que van debajo de la carga. Lógica pura, con tests.
// Hay seis cosas que pueden estar pendientes: la cuota del Gordo, su encargo, el pedido del pizarrón, la humedad de las
// macetas, la carga del acoplado (Acoplado.cs) y la próxima meta de cogollos (Metas.cs). Cada una tiene un estado (normal, lista, aviso o urgente) y se ven como mucho tres, ordenadas por
// apuro: primero lo urgente, después lo que avisa, después lo que está listo y al final lo que solo corre; a igual
// estado, lo que vence antes. Así la columna de la izquierda no pasa de cinco piezas (plata, carga y tres fichas).
// - La cuota: corriendo, lista (te alcanza: «pagala en el mostrador»), por vencer (último minuto) y vencida.
// - La humedad va por excepción: mientras ningún grupo se acerca al umbral no hay ficha. Los seis medidores quedan
//   en el tablero.
// - El acoplado aparece cuando tiene algo adentro; lleno pasa a «lista»: hasta que lo volcás, esa plata no la tenés.
// - La meta no apura nunca: va última y, si hay otras tres cosas, deja su lugar. Aparece con la primera venta.
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public static class Pendientes
    {
        public enum Tipo { Cuota, Encargo, Pedido, Moho, Acoplado, Meta }
        public enum Estado { Normal, Lista, Aviso, Urgente }   // de menos a más apuro

        public const int Tope = 3;                 // fichas a la vista
        public const float EncargoApuro = 20f;     // segundos: el encargo avisa
        public const float HumedadCerca = 0.85f;   // parte del umbral desde la que un grupo avisa. Provisorio
        public const float SinReloj = float.PositiveInfinity;

        public readonly struct Ficha
        {
            public readonly Tipo Tipo; public readonly Estado Estado;
            public readonly float Segundos;   // lo que le queda (negativo si ya venció); SinReloj si no corre contra el reloj
            public Ficha(Tipo tipo, Estado estado, float segundos = SinReloj) { Tipo = tipo; Estado = estado; Segundos = segundos; }
        }

        // ───────── la cuota ─────────
        public static Estado Cuota(bool vencida, bool conApuro, bool alcanza) =>
            vencida ? Estado.Urgente : conApuro ? Estado.Aviso : alcanza ? Estado.Lista : Estado.Normal;

        public static Estado Cuota(GameState s) => Cuota(Deuda.Vencida(s), Deuda.ConApuro(s), Deuda.PuedePagar(s));

        // Lo que dice al lado de «Cuota 3 de 8»: el estado nunca va solo en el color.
        // En la pausa hay lugar para decirlo entero: «vence en 2:14».
        public static string CuotaPausa(GameState s)
        {
            if (s == null || Deuda.Saldada(s)) return "";
            return Cuota(s) == Estado.Normal ? "vence en " + Encargos.Reloj(Deuda.Vence(s)) : CuotaDato(s);
        }

        public static string CuotaDato(GameState s)
        {
            if (s == null || Deuda.Saldada(s)) return "";
            switch (Cuota(s))
            {
                case Estado.Urgente:
                    float r = Deuda.ProximoRecargo(s);
                    return r > 0 ? $"vencida · suma {Mathf.RoundToInt(Deuda.Recargo * 100)} % en {Encargos.Reloj(r)}" : "vencida";
                case Estado.Aviso: return (Deuda.PuedePagar(s) ? "pagala ya · " : "vence en ") + Encargos.Reloj(Deuda.Vence(s));
                case Estado.Lista: return "pagala en el club";
                default: return Encargos.Reloj(Deuda.Vence(s));
            }
        }

        // La barra (cuánto de la cuota cubre tu plata) solo acompaña mientras falta juntar.
        public static bool CuotaConBarra(GameState s) => s != null && !Deuda.Saldada(s) && !Deuda.Vencida(s) && !Deuda.PuedePagar(s);

        // ───────── el encargo y el pedido ─────────
        public static Estado Encargo(float resta) => resta < EncargoApuro ? Estado.Aviso : Estado.Normal;
        public static Estado Pedido(int noches) => noches <= 1 ? Estado.Aviso : Estado.Normal;
        // «10 de Zorrino»: lo que pide el Gordo, sin el «Traeme» (eso lo grita él).
        public static string EncargoTitulo(GameState s) => Encargos.Hay(s) ? $"{s.encPide} de {Razas.Nombres[Encargos.Raza(s)]}" : "";
        public static string EncargoCuenta(GameState s) => Encargos.Hay(s) ? $"{Mathf.Min(s.encLleva, s.encPide)}/{s.encPide}" : "";

        // ───────── la humedad, por excepción ─────────
        public static Estado DeHumedad(float h) =>
            h > Humedad.Umbral ? Estado.Urgente : h >= Humedad.Umbral * HumedadCerca ? Estado.Aviso : Estado.Normal;

        // Cómo están los grupos prendidos: el peor, y cuáles tienen moho o están cerca (una máscara de bits por grupo).
        public readonly struct Grupos
        {
            public readonly int Peor; public readonly float Nivel; public readonly int ConMoho, Cerca;
            public Grupos(int peor, float nivel, int conMoho, int cerca) { Peor = peor; Nivel = nivel; ConMoho = conMoho; Cerca = cerca; }
            public Estado Estado => ConMoho != 0 ? Estado.Urgente : Cerca != 0 ? Estado.Aviso : Estado.Normal;
            public int Marcados => ConMoho != 0 ? ConMoho : Cerca;   // los que nombra la ficha
            public bool Tiene(int grupo) => (Marcados & (1 << grupo)) != 0;
        }

        public static Grupos Humedades(GameState s)
        {
            int peor = -1, moho = 0, cerca = 0; float nivel = 0;
            if (s != null)
                for (int g = 0; g < Macetas.Grupos; g++)
                {
                    if (Macetas.Luz(s, g) <= 0) continue;
                    float h = Humedad.Nivel(s, g);
                    var e = DeHumedad(h);
                    if (e == Estado.Urgente) moho |= 1 << g; else if (e == Estado.Aviso) cerca |= 1 << g;
                    if (e != Estado.Normal && (peor < 0 || h > nivel)) { peor = g; nivel = h; }
                }
            return new Grupos(peor, nivel, moho, cerca);
        }

        public static int Cuantos(int mascara) { int n = 0; for (; mascara != 0; mascara &= mascara - 1) n++; return n; }

        // «1», «1 y 3», «1, 2 y 4»: los grupos de la máscara, contados desde 1.
        public static string Enumerar(int mascara)
        {
            int n = Cuantos(mascara), i = 0; var sb = new System.Text.StringBuilder();
            for (int g = 0; g < 32 && i < n; g++)
            {
                if ((mascara & (1 << g)) == 0) continue;
                if (i > 0) sb.Append(i == n - 1 ? " y " : ", ");
                sb.Append(g + 1); i++;
            }
            return sb.ToString();
        }

        public static string MohoTitulo(Grupos g)
        {
            if (g.Estado == Estado.Normal) return "";
            return Cuantos(g.Marcados) == 1 ? "Grupo " + (g.Peor + 1) : g.Estado == Estado.Urgente ? "Moho" : "Humedad";
        }

        public static string MohoDato(Grupos g)
        {
            if (g.Estado == Estado.Normal) return "";
            if (Cuantos(g.Marcados) > 1) return "grupos " + Enumerar(g.Marcados);
            return Humedad.Pct(g.Nivel) + (g.Estado == Estado.Urgente ? " · moho" : " · casi moho");
        }

        // ───────── cuáles se ven y en qué orden ─────────
        // Menor que cero: «a» va antes que «b».
        public static int Comparar(Ficha a, Ficha b)
        {
            if (a.Estado != b.Estado) return b.Estado.CompareTo(a.Estado);
            if (a.Segundos != b.Segundos) return a.Segundos.CompareTo(b.Segundos);
            return a.Tipo.CompareTo(b.Tipo);
        }

        // Todo lo que hay pendiente, ordenado por apuro. enCueva: el pedido y la humedad solo se ven abajo.
        public static List<Ficha> Todos(GameState s, bool enCueva, List<Ficha> en = null)
        {
            var l = en ?? new List<Ficha>(); l.Clear();
            if (s == null) return l;
            if (!Deuda.Saldada(s)) Poner(l, new Ficha(Tipo.Cuota, Cuota(s), Deuda.Vence(s)));
            if (Encargos.Hay(s)) Poner(l, new Ficha(Tipo.Encargo, Encargo(s.encResta), s.encResta));
            if (enCueva && Rancho.Hay(s)) Poner(l, new Ficha(Tipo.Pedido, Pedido(s.ranNoches)));
            if (enCueva) { var e = Humedades(s).Estado; if (e != Estado.Normal) Poner(l, new Ficha(Tipo.Moho, e)); }
            if (!enCueva && Cosecha.Acoplado.Carga(s) > 0) Poner(l, new Ficha(Tipo.Acoplado, Cosecha.Acoplado.Lleno(s) ? Estado.Lista : Estado.Normal));
            if (s.sold > 0 && !Metas.Todas(s)) Poner(l, new Ficha(Tipo.Meta, Estado.Normal));
            return l;
        }

        // Las que se ven: las Tope más apuradas.
        public static List<Ficha> Lista(GameState s, bool enCueva, List<Ficha> en = null)
        {
            var l = Todos(s, enCueva, en);
            if (l.Count > Tope) l.RemoveRange(Tope, l.Count - Tope);
            return l;
        }

        public static int Sobran(int cuantas) => Mathf.Max(0, cuantas - Tope);

        // Para el admin y las capturas: todo lo pendiente a la vez. Deja sin pagar y vencida la cuota en curso (si la
        // deuda estaba saldada, vuelve a deber la última), pide un encargo y, si la cueva tiene algún grupo prendido,
        // escribe un pedido en el pizarrón y moja los grupos. Devuelve cuántas cosas quedaron pendientes.
        public static int Forzar(GameState s, float r01)
        {
            if (s == null) return 0;
            if (Deuda.Saldada(s)) s.cuotas = Deuda.Cuotas - 1;
            s.cuotaT = Mathf.Max(s.cuotaT, Deuda.Plazo[Deuda.Pagadas(s)] + 1);
            Deuda.Tick(s, 0);   // el primer recargo, como cuando se vence jugando
            if (!s.Has("aspi")) s.Give("aspi");   // el Gordo encarga recién con la aspiradora
            Admin.Encargo(s, r01);
            Admin.Pedido(s, r01);
            Admin.Humedecer(s);
            return Todos(s, true).Count;
        }

        // Inserta en su lugar (son seis como mucho: no hace falta ordenar después).
        static void Poner(List<Ficha> l, Ficha f)
        {
            int i = 0; while (i < l.Count && Comparar(l[i], f) <= 0) i++;
            l.Insert(i, f);
        }
    }
}
