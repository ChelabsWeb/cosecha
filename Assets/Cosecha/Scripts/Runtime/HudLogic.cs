// Lógica pura del HUD (sin UI Toolkit ni escena), para poder testearla en EditMode:
// los tramos del tanque por raza, la frase del Gordo en el mostrador y los anillos de rebrote.
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public static class HudLogic
    {
        // ───────── tanque ─────────
        // Lo que hace un empleado por segundo, corto para la píldora del HUD: $2,4/s · $38/s · $1.235/s.
        public static string PorSegundo(float v) => "$" + Economy.Num(v < 10 ? Mathf.Round(v * 10) / 10 : Mathf.Round(v), v < 10 ? 1 : 0) + "/s";

        // La clase del USS que le pone la cara a un empleado en el HUD (UI/Emp_<Modelo>.png).
        public static string ClaseRetrato(string modelo) => "emp-pic--" + (string.IsNullOrEmpty(modelo) ? "Peon" : modelo);

        // ───────── la carga (tanque o canasta): normal, casi llena (desde el 85 %) o llena ─────────
        public enum Carga { Normal, Casi, Llena }
        public const float CasiLleno = 0.85f;   // provisorio: desde acá avisa en naranja, antes de que deje de entrar

        public static Carga EstadoCarga(int llevo, int cap)
        {
            if (cap <= 0) return Carga.Normal;
            if (llevo >= cap) return Carga.Llena;
            return llevo >= Cuantos(cap, CasiLleno) ? Carga.Casi : Carga.Normal;   // con Cuantos: 40 × 0,85 en float da 34,000001
        }

        // Cuántos hacen esa parte del tope (redondeado para arriba, sin pasarse): para el admin y las capturas.
        public static int Cuantos(int cap, float parte) => cap <= 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt(cap * parte - 0.0001f), 0, cap);
        public static int Pct(float parte) => Mathf.RoundToInt(Mathf.Clamp01(parte) * 100);

        // Lo que va al lado de la carga. En la galería: cómo se junta (vacía) o lo que vale la canasta, con los raros o
        // con a dónde llevarla si está llena. En las macetas, si traés hongos, la canasta resumida. Si no, nada.
        public static string LadoCanasta(bool galeria, bool conCanasta, int hongos, bool llena, float valor, int raros)
        {
            if (galeria)
            {
                if (hongos <= 0) return Teclas.Cosechar + " apretado: juntá";
                string v = Cifras.Hud(valor);
                if (llena) return v + " · a la jaula";
                return raros > 0 ? $"{v} · {raros} {(raros == 1 ? "raro" : "raros")}" : v;
            }
            return conCanasta && hongos > 0 ? $"Canasta {Economy.Num(hongos, 0)} · {Cifras.Hud(valor)}" : "";
        }

        // ───────── la cuadrilla plegada: hasta cuatro caras encimadas y «+3» por las demás ─────────
        public const int MaxCaras = 4;
        public static int Caras(int empleados) => Mathf.Clamp(empleados, 0, MaxCaras);
        public static int CarasDeMas(int empleados) => Mathf.Max(0, empleados - MaxCaras);

        // ───────── formas además de colores ─────────
        // La sigla de una raza o de un hongo: la inicial de la primera palabra y la de la última («Mono con Navaja» → MN).
        // Con una sola palabra, sus dos primeras letras. Las doce razas y los seis hongos dan siglas distintas (hay test).
        public static string Sigla(string nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre)) return "";
            var p = nombre.Trim().Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            string s = p.Length == 1 ? p[0].Substring(0, Mathf.Min(2, p[0].Length)) : p[0].Substring(0, 1) + p[p.Length - 1].Substring(0, 1);
            return s.ToUpperInvariant();
        }
        // ¿La letra va clara? Sobre un color oscuro (Oro Negro, Murciélago Insomne) el chocolate no se lee.
        public static bool EsOscuro(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b < 0.42f;

        // ───────── las marcas sobre el mundo no se enciman ─────────
        // Dos grupos en la misma línea de la mirada caen en el mismo lugar de la pantalla: la marca que llega después
        // sube hasta quedar arriba de las que ya están. Cada una mide ancho × alto y se apoya en su punto (x al centro).
        public static void Desencimar(Vector2[] pos, bool[] a_la_vista, float ancho, float alto)
        {
            if (pos == null || a_la_vista == null) return;
            int n = Mathf.Min(pos.Length, a_la_vista.Length);
            for (int i = 0; i < n; i++)
            {
                if (!a_la_vista[i]) continue;
                for (int vuelta = 0; vuelta < n; vuelta++)
                {
                    bool choca = false;
                    for (int j = 0; j < i; j++)
                    {
                        if (!a_la_vista[j]) continue;
                        if (Mathf.Abs(pos[i].x - pos[j].x) < ancho && Mathf.Abs(pos[i].y - pos[j].y) < alto) { pos[i].y = pos[j].y - alto; choca = true; }
                    }
                    if (!choca) break;
                }
            }
        }

        public const int MaxTramos = 24;

        public readonly struct Tramo
        {
            public readonly int raza; public readonly float frac;   // frac: parte del tanque entero (0..1)
            public Tramo(int raza, float frac) { this.raza = raza; this.frac = frac; }
        }

        // Un tramo por tanda seguida de la misma raza, en el orden en que entraron.
        // Pasado el máximo, lo que sobra se suma al último tramo para no crear elementos sin fin.
        public static List<Tramo> Tramos(IReadOnlyList<int> tank, int cap, int max = MaxTramos, List<Tramo> into = null)
        {
            var res = into ?? new List<Tramo>(); res.Clear();
            if (tank == null || cap <= 0 || max <= 0) return res;
            for (int i = 0; i < tank.Count;)
            {
                int j = i; while (j < tank.Count && tank[j] == tank[i]) j++;
                float f = (float)(j - i) / cap;
                if (res.Count >= max) { var last = res[res.Count - 1]; res[res.Count - 1] = new Tramo(last.raza, last.frac + f); }
                else res.Add(new Tramo(tank[i], f));
                i = j;
            }
            return res;
        }

        // ───────── el Gordo ─────────
        // Lo que dice el Gordo: lo último que compraste, el tanque lleno o lo próximo que te alcanza.
        // recienComprado: nombre de lo comprado hace menos de unos segundos (null si nada).
        // proximo: nombre de lo más barato que queda por comprar (null si ya no queda nada; ver Tienda.Proximo).
        // aspiAfuera: lo próximo es arreglar la aspiradora, que está en el banco del costado y no en el mostrador.
        public static string GordoFrase(string recienComprado, int bag, int cap, float money, string proximo, float proximoCosto, bool aspiAfuera = false) =>
            GordoFrase(recienComprado, bag, cap, money, proximo, proximoCosto, aspiAfuera ? Tienda.Donde(AspiRota.Item) : null, aspiAfuera);

        // donde: si lo próximo se compra en el mundo, dónde está (Tienda.Donde); null si está en el mostrador.
        public static string GordoFrase(string recienComprado, int bag, int cap, float money, string proximo, float proximoCosto, string donde, bool esAspi = false)
        {
            if (recienComprado != null) return $"¿{recienComprado}? Buena compra. Ahora a laburar, nene.";
            if (bag >= cap) return "Tenés el tanque lleno. Primero dáselo a Pistaccio.";
            if (proximo == null) return "Ya no te queda nada por comprar. Ahora, a pagar la deuda.";
            if (esAspi)
                return money >= proximoCosto ? $"Con {Economy.Money(money)} te arreglo la aspiradora. {donde}"
                                             : $"¿La aspiradora? Te faltan {Economy.Money(proximoCosto - money)}. {donde}";
            if (donde != null)
                return money >= proximoCosto ? $"Con {Economy.Money(money)} te alcanza para {proximo}. {donde}"
                                             : $"¿{proximo}? Te faltan {Economy.Money(proximoCosto - money)}. {donde}";
            if (money >= proximoCosto) return $"Con {Economy.Money(money)} te alcanza para {proximo}. ¿Qué esperás?";
            return $"¿{proximo}? Te faltan {Economy.Money(proximoCosto - money)}. Andá a cosechar.";
        }

        // ───────── anillos de rebrote ─────────
        public const float RingCerca = 6f, RingFundido = 10f, RingLejos = 14f, RingMira = 60f, RingSeparacion = 34f;

        public static bool RingCercano(float d) => d < RingCerca;

        // Opacidad: entero de cerca; a media distancia 0,8 y se funde entre 10 y 14 m; se aparta de la mira.
        public static float RingAlpha(float d, float aLaMira)
        {
            if (d > RingLejos) return 0;
            float a = RingCercano(d) ? 1 : 0.8f * (1 - Mathf.SmoothStep(0, 1, (d - RingFundido) / (RingLejos - RingFundido)));
            if (aLaMira < RingMira) a *= Mathf.Max(0, aLaMira) / RingMira;
            return a;
        }

        // Segundos que le faltan a una planta con progreso g (0..1) y rebrote total en segundos.
        public static int RingSegundos(float g, float rebrote) => Mathf.Max(0, Mathf.CeilToInt((1 - Mathf.Clamp01(g)) * rebrote));

        // Dos plantas en línea: queda el anillo de la más cercana (las ya puestas van primero).
        public static bool RingTapado(IReadOnlyList<Vector2> puestos, Vector2 p)
        {
            foreach (var q in puestos) if ((q - p).sqrMagnitude < RingSeparacion * RingSeparacion) return true;
            return false;
        }

        // La medalla no tapa lo que dice el Gordo: si se pisa con el globo va justo arriba y, si ahí no entra, al costado con más lugar.
        public static Vector2 SinPisar(Vector2 xy, Rect globo, float radio, Vector2 size, float margen)
        {
            if (globo.width <= 0 || xy.x + radio < globo.xMin || xy.x - radio > globo.xMax || xy.y + radio < globo.yMin || xy.y - radio > globo.yMax) return xy;
            if (globo.yMin - radio >= margen) return new Vector2(xy.x, globo.yMin - radio);
            return new Vector2(size.x - globo.xMax > globo.xMin ? globo.xMax + radio : globo.xMin - radio, globo.center.y);
        }

        // Dónde se dibuja una marca del mundo: en su lugar o, si queda fuera del cuadro (o atrás tuyo), contra el borde. vp: en la pantalla
        // (0..1, z = adelante); local: visto desde la cámara. rumbo: hacia dónde queda, en radianes de pantalla (0 = derecha, y para abajo).
        public static Vector2 EnBorde(Vector3 vp, Vector3 local, Vector2 size, float margen, out bool borde, out float rumbo)
        {
            Vector2 c = size * 0.5f, xy = new Vector2(vp.x * size.x, (1 - vp.y) * size.y);
            float abajo = margen * 2.2f;      // ahí van las indicaciones y lo que dice el Gordo
            borde = vp.z <= 0.1f || xy.x < margen || xy.x > size.x - margen || xy.y < margen || xy.y > size.y - abajo;
            rumbo = 0;
            if (!borde) return xy;
            // lo que está atrás se avisa abajo del cuadro, del lado que haya que girar
            Vector2 d = vp.z > 0.1f ? xy - c : new Vector2(local.x, Mathf.Max(Mathf.Abs(local.z) * 0.6f, 0.01f));
            if (d.sqrMagnitude < 1e-6f) d = Vector2.up;
            Vector2 m = c - new Vector2(margen, d.y > 0 ? abajo : margen); float k = Mathf.Min(m.x / Mathf.Max(1e-4f, Mathf.Abs(d.x)), m.y / Mathf.Max(1e-4f, Mathf.Abs(d.y)));
            rumbo = Mathf.Atan2(d.y, d.x);
            return c + d * k;
        }
    }
}
