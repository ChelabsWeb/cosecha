// La galería de hongos (línea hongos, 25/12): el segundo nivel de la cueva, 95 m abajo. Lógica pura: lo que se guarda
// va en GameState (Lv / SetLv para las compras; la canasta en su bloque).
//
// - Seis especies, de la más barata a la más cara. Cada una tiene su zona con hasta 4 canteros de 12 hongos (la Oreja de
//   Gordo crece en troncos): 48 por especie, 288 con todo abierto. Se abren en orden; el primer cantero de Champiñón
//   viene con el nivel.
// - Crecen solos y a oscuras. Acá la humedad es buena: el riego (rociador → nebulizador → lluvia fina) los apura.
// - Se juntan de a muchos: con la canasta en la mano y el clic apretado, todo lo maduro que quede en el abanico de
//   adelante entra. La canasta y el abanico se agrandan con compras.
// - No van al tanque de la aspiradora: la canasta tiene su cuenta. Se venden por el montacargas, como la carga de las macetas.
// - Cada tanto sale uno raro: gigante (vale ×4) o dorado (vale ×20).
// - Los números son de la vuelta 2 (26/12), medidos con sim/cueva.py; el porqué está en ECONOMIA_CUEVA.md. Provisorios.
using UnityEngine;

namespace Cosecha
{
    public static class Hongos
    {
        public const int Especies = 6, CanterosMax = 4, PorCantero = 12;
        public const int PorEspecie = CanterosMax * PorCantero, Total = Especies * PorEspecie;
        public const int Normal = 0, Gigante = 1, Dorado = 2;

        public static readonly string[] Claves = { "champi", "gota", "oreja", "sombrero", "melena", "rey" };
        public static readonly string[] Nombres = { "Champiñón Tímido", "Gota Azul", "Oreja de Gordo", "Sombrero Rojo", "Melena de Brujo", "Rey del Sótano" };
        public static readonly string[] Frases =
        {
            "Blanco, chato y con vergüenza. El que paga las cuentas.",
            "Brilla sola. De noche no hace falta velador.",
            "Crece de costado en los troncos. Cualquier parecido es coincidencia.",
            "El de los cuentos. No lo pruebes.",
            "Una bola peluda. Dicen que se peina sola.",
            "Grande, dorado y con corona. Manda él.",
        };
        public static readonly Color[] Colores =
        {
            new Color32(0xfb, 0xf1, 0xdc, 255), new Color32(0x58, 0xc8, 0xff, 255), new Color32(0xff, 0xa0, 0x4a, 255),
            new Color32(0xf0, 0x40, 0x2c, 255), new Color32(0xff, 0xfa, 0xf0, 255), new Color32(0xff, 0xd7, 0x5a, 255),
        };

        // ───────── los números de los hongos (vuelta 2, 26/12; sim/cueva.py y ECONOMIA_CUEVA.md) ─────────
        // Tardan lo mismo que las macetas (un minuto y medio): mientras crecen unos se cosechan los otros, y la ronda
        // que más rinde es la que pasa por las dos galerías. Con todo comprado cada galería deja cerca de la mitad.
        // El hongo se vende tal cual (no lleva los multiplicadores del mostrador): por eso el número es grande.
        public static readonly float[] Valor = { 60000f, 78000f, 100000f, 130000f, 170000f, 220000f }; // $ por hongo
        public static readonly float[] Crece = { 84f, 88f, 92f, 96f, 100f, 104f };                     // segundos sin riego
        // [especie][cantero que comprás]: el primero de cada especie la desbloquea (el de Champiñón viene con el nivel)
        public static readonly float[][] CostoCantero =
        {
            new[] { 0f, 3000000f, 3500000f, 4000000f },
            new[] { 8000000f, 8500000f, 9000000f, 10000000f },
            new[] { 13000000f, 13500000f, 14000000f, 16000000f },
            new[] { 20000000f, 21000000f, 22000000f, 24000000f },
            new[] { 28000000f, 29000000f, 31000000f, 34000000f },
            new[] { 38000000f, 40000000f, 42000000f, 46000000f },
        };
        public static readonly string[] Riegos = { "Sin riego", "Rociador", "Nebulizador", "Lluvia fina" };
        public static readonly float[] RiegoVel = { 1f, 1.1f, 1.2f, 1.3f };                           // crecen tantas veces más rápido
        public static readonly float[] RiegoHumedad = { 0.55f, 0.7f, 0.85f, 0.98f };                  // lo que marca el medidor
        public static readonly float[] CostoRiego = { 12000000f, 24000000f, 45000000f };
        public static readonly string[] Canastas = { "Canasta de mimbre", "Canasta honda", "Canasto de feria", "Canasto del Gordo" };
        public static readonly int[] CanastaCap = { 60, 150, 400, 1000 };
        public static readonly float[] CostoCanasta = { 2000000f, 8000000f, 18000000f };
        public static readonly float[] AbanicoRadio = { 2.2f, 3f, 4f, 5.2f };                         // metros
        public static readonly float[] AbanicoMedio = { 35f, 45f, 55f, 70f };                         // grados a cada lado
        public static readonly float[] CostoAbanico = { 5000000f, 12000000f, 24000000f };
        public const float GiganteProb = 0.03f, DoradoProb = 0.006f;                                  // al rebrotar
        public const float GiganteMult = 4f, DoradoMult = 20f;

        public const string KeyRiego = "hongoriego", KeyCanasta = "hongocanasta", KeyAbanico = "hongoabanico";
        public static string KeyEspecie(int e) => "hongo" + e;

        // ───────── estado ─────────
        public static bool Abierto(GameState s) => Cueva.HongosAbiertos(s);
        // Canteros armados de una especie (0 = todavía cerrada). El primero de Champiñón viene con el nivel.
        public static int Canteros(GameState s, int e)
        {
            if (e < 0 || e >= Especies || !Abierto(s)) return 0;
            return Mathf.Clamp(s.Lv(KeyEspecie(e)) + (e == 0 ? 1 : 0), 0, CanterosMax);
        }
        public static bool Desbloqueada(GameState s, int e) => Canteros(s, e) > 0;
        public static int Plantados(GameState s, int e) => Canteros(s, e) * PorCantero;
        public static int Plantados(GameState s) { int n = 0; for (int e = 0; e < Especies; e++) n += Plantados(s, e); return n; }
        public static int Riego(GameState s) => Mathf.Clamp(s.Lv(KeyRiego), 0, RiegoVel.Length - 1);
        public static float Humedad(GameState s) => RiegoHumedad[Riego(s)];
        public static float Tarda(GameState s, int e) => Crece[Mathf.Clamp(e, 0, Especies - 1)] / RiegoVel[Riego(s)];
        public static int Cap(GameState s) => CanastaCap[Mathf.Clamp(s.Lv(KeyCanasta), 0, CanastaCap.Length - 1)];
        public static float Radio(GameState s) => AbanicoRadio[Mathf.Clamp(s.Lv(KeyAbanico), 0, AbanicoRadio.Length - 1)];
        public static float MedioAngulo(GameState s) => AbanicoMedio[Mathf.Clamp(s.Lv(KeyAbanico), 0, AbanicoMedio.Length - 1)];

        // Lo que rinde la galería en $ por segundo si juntás todo apenas madura (cuenta los raros).
        public static float Rinde(GameState s)
        {
            float v = 0;
            for (int e = 0; e < Especies; e++) v += Plantados(s, e) * Valor[e] / Tarda(s, e);
            return v * RaroMedio;
        }
        public static float RaroMedio => 1 + GiganteProb * (GiganteMult - 1) + DoradoProb * (DoradoMult - 1);

        // ───────── la canasta ─────────
        public static void AlDia(GameState s)
        {
            if (s.canasta != null && s.canasta.Length == Especies) return;
            var c = new int[Especies];
            if (s.canasta != null) System.Array.Copy(s.canasta, c, Mathf.Min(c.Length, s.canasta.Length));
            s.canasta = c;
        }
        public static int EnCanasta(GameState s) { AlDia(s); int n = 0; foreach (int c in s.canasta) n += c; return n; }
        public static bool Llena(GameState s) => EnCanasta(s) >= Cap(s);
        public static float ValorDe(int e, int raro) =>
            Valor[Mathf.Clamp(e, 0, Especies - 1)] * (raro == Dorado ? DoradoMult : raro == Gigante ? GiganteMult : 1f);

        // Un hongo a la canasta. Falso si no entra (o la especie no existe).
        public static bool Guardar(GameState s, int e, int raro)
        {
            if (e < 0 || e >= Especies || Llena(s)) return false;
            s.canasta[e]++; s.canastaValor += ValorDe(e, raro); s.hongos++;
            if (raro == Gigante) { s.canastaRaros++; s.hongosGig++; }
            else if (raro == Dorado) { s.canastaRaros++; s.hongosOro++; }
            return true;
        }

        // La canasta se vuelca (en la jaula): devuelve cuántos hongos eran y cuánto valen.
        public static int Vaciar(GameState s, out float valor)
        {
            int n = EnCanasta(s);
            valor = s.canastaValor;
            for (int e = 0; e < Especies; e++) s.canasta[e] = 0;
            s.canastaValor = 0; s.canastaRaros = 0;
            return n;
        }

        // De los n bultos de la jaula, cuántos son hongos (la cuenta nunca pasa de lo que hay).
        public static int DeLaCarga(int n, int hongos) => Mathf.Clamp(hongos, 0, Mathf.Max(0, n));
        // Lo que lleva la jaula, dicho en palabras: cogollos, hongos o las dos cosas.
        public static string CargaTexto(int n, int hongos)
        {
            int h = DeLaCarga(n, hongos), c = Mathf.Max(0, n) - h;
            string hs = h == 1 ? "1 hongo" : $"{h} hongos", cs = c == 1 ? "1 cogollo" : $"{c} cogollos";
            return h == 0 ? cs : c == 0 ? hs : $"{cs} y {hs}";
        }

        // Qué sale al rebrotar: casi siempre uno normal.
        public static int Sortear(double azar) => azar < DoradoProb ? Dorado : azar < DoradoProb + GiganteProb ? Gigante : Normal;

        // ───────── el abanico ─────────
        // El hongo en «p» entra si está a menos de «radio» de tus pies y a menos de «medio» grados de donde mirás.
        // Pegado a los pies (medio metro) entra siempre: lo que pisás, lo juntás.
        public static bool EnAbanico(Vector2 pies, Vector2 mira, Vector2 p, float radio, float medio)
        {
            Vector2 d = p - pies; float l2 = d.sqrMagnitude;
            if (l2 > radio * radio) return false;
            if (l2 < 0.25f) return true;
            if (mira.sqrMagnitude < 1e-6f) return false;
            return Vector2.Dot(d.normalized, mira.normalized) >= Mathf.Cos(medio * Mathf.Deg2Rad);
        }

        // ───────── tienda (la sección «Hongos» del tablero) ─────────
        public static int EspecieDe(string key) =>
            key != null && key.Length == 6 && key.StartsWith("hongo") && key[5] >= '0' && key[5] < '0' + Especies ? key[5] - '0' : -1;
        public static bool Es(string key) => EspecieDe(key) >= 0 || key == KeyRiego || key == KeyCanasta || key == KeyAbanico;
        public static readonly string[] Compras = { KeyEspecie(0), KeyEspecie(1), KeyEspecie(2), KeyEspecie(3), KeyEspecie(4), KeyEspecie(5), KeyRiego, KeyCanasta, KeyAbanico };

        static float[] Costos(string key) => key == KeyRiego ? CostoRiego : key == KeyCanasta ? CostoCanasta : key == KeyAbanico ? CostoAbanico : null;

        public static bool CanBuy(GameState s, string key, out float cost, out string blocked)
        {
            blocked = null; cost = 0;
            if (!Es(key)) { blocked = "No existe"; return false; }
            if (!Abierto(s)) { blocked = "Primero abrí la galería de hongos"; return false; }
            int e = EspecieDe(key);
            if (e >= 0)
            {
                int n = Canteros(s, e);
                if (n >= CanterosMax) { blocked = "Al máximo"; return false; }
                if (e > 0 && !Desbloqueada(s, e - 1)) { blocked = "Primero " + Nombres[e - 1]; return false; }
                cost = CostoCantero[e][n];
                return s.money >= cost;
            }
            var c = Costos(key); int l = s.Lv(key);
            if (l >= c.Length) { blocked = "Al máximo"; return false; }
            cost = c[l];
            return s.money >= cost;
        }

        public static bool TryBuy(GameState s, string key)
        {
            if (!CanBuy(s, key, out float cost, out _)) return false;
            s.money -= cost;
            s.SetLv(key, s.Lv(key) + 1);
            return true;
        }

        public static bool AlMaximo(GameState s, string key)
        {
            int e = EspecieDe(key);
            if (e >= 0) return s.Lv(key) + (e == 0 ? 1 : 0) >= CanterosMax;
            var c = Costos(key);
            return c != null && s.Lv(key) >= c.Length;
        }
        // Hasta dónde llega el nivel guardado de cada compra (para el panel de admin).
        public static int NivelMax(string key)
        {
            int e = EspecieDe(key);
            if (e >= 0) return e == 0 ? CanterosMax - 1 : CanterosMax;
            var c = Costos(key);
            return c != null ? c.Length : 0;
        }

        public static string Nombre(GameState s, string key)
        {
            int e = EspecieDe(key);
            if (e >= 0) { int n = Canteros(s, e); return n == 0 || n >= CanterosMax ? Nombres[e] : Nombres[e] + (e == 2 ? " · más troncos" : " · otro cantero"); }
            if (key == KeyRiego) return Riegos[Mathf.Min(Riego(s) + 1, Riegos.Length - 1)];
            if (key == KeyCanasta) return Canastas[Mathf.Min(s.Lv(KeyCanasta) + 1, Canastas.Length - 1)];
            if (key == KeyAbanico) return "Brazo más largo";
            return key;
        }

        public static string Pct(float h) => Mathf.RoundToInt(h * 100) + " %";

        public static string Efecto(GameState s, string key)
        {
            int e = EspecieDe(key);
            if (e >= 0)
            {
                int n = Canteros(s, e);
                string paga = $"{Economy.Money(Valor[e])} cada uno · madura en {Economy.Num(Tarda(s, e), 0)} s";
                if (n == 0) return $"{Frases[e]} {paga}";
                return n >= CanterosMax ? $"{n * PorCantero} hongos · {paga}" : $"{n * PorCantero} → {(n + 1) * PorCantero} hongos · {paga}";
            }
            if (key == KeyRiego)
            {
                int l = Riego(s);
                return l + 1 >= RiegoVel.Length ? $"Humedad {Pct(RiegoHumedad[l])} · crecen ×{Economy.Num(RiegoVel[l], 1)}"
                                                : $"Humedad {Pct(RiegoHumedad[l])} → {Pct(RiegoHumedad[l + 1])} · crecen ×{Economy.Num(RiegoVel[l + 1], 1)}";
            }
            if (key == KeyCanasta)
            {
                int l = Mathf.Clamp(s.Lv(KeyCanasta), 0, CanastaCap.Length - 1);
                return l + 1 >= CanastaCap.Length ? $"Entran {CanastaCap[l]} hongos" : $"Entran {CanastaCap[l]} → {CanastaCap[l + 1]} hongos";
            }
            if (key == KeyAbanico)
            {
                int l = Mathf.Clamp(s.Lv(KeyAbanico), 0, AbanicoRadio.Length - 1);
                return l + 1 >= AbanicoRadio.Length ? $"Juntás a {Economy.Num(AbanicoRadio[l], 1)} m, en un abanico de {AbanicoMedio[l] * 2:0}°"
                                                    : $"Juntás a {Economy.Num(AbanicoRadio[l], 1)} → {Economy.Num(AbanicoRadio[l + 1], 1)} m y el abanico se abre a {AbanicoMedio[l + 1] * 2:0}°";
            }
            return "";
        }
    }

    // El cultivo en marcha: cuánto creció cada hongo (0 recién cortado, 1 maduro) y si le tocó ser raro. Desde la
    // vuelta 2 se guarda (Guardar / Cargar): antes, al cargar la partida estaba todo maduro y recargar era plata gratis.
    // El hongo i es de la especie i / 48, del cantero (i % 48) / 12.
    public sealed class Cultivo
    {
        public readonly float[] g = new float[Hongos.Total];
        public readonly byte[] raro = new byte[Hongos.Total];
        readonly System.Random azar;

        public Cultivo(int semilla = 7) { azar = new System.Random(semilla); Reset(); }

        public static int Especie(int i) => i / Hongos.PorEspecie;
        public static int Cantero(int i) => i % Hongos.PorEspecie / Hongos.PorCantero;
        public static int Indice(int especie, int cantero, int k) => especie * Hongos.PorEspecie + cantero * Hongos.PorCantero + k;

        public bool Activo(GameState s, int i) => i >= 0 && i < Hongos.Total && Cantero(i) < Hongos.Canteros(s, Especie(i));
        public bool Maduro(int i) => g[i] >= 1f;

        public void Tick(GameState s, float dt)
        {
            if (dt <= 0) return;
            for (int e = 0; e < Hongos.Especies; e++)
            {
                int n = Hongos.Plantados(s, e); if (n == 0) continue;
                float paso = dt / Hongos.Tarda(s, e); int i0 = e * Hongos.PorEspecie;
                for (int k = 0; k < n; k++) if (g[i0 + k] < 1f) g[i0 + k] = Mathf.Min(1f, g[i0 + k] + paso);
            }
        }

        // Junta el hongo i si está maduro y entra en la canasta. Vuelve a brotar de cero y se sortea si sale raro.
        public bool Juntar(GameState s, int i)
        {
            if (!Activo(s, i) || !Maduro(i)) return false;
            if (!Hongos.Guardar(s, Especie(i), raro[i])) return false;
            g[i] = 0; raro[i] = (byte)Hongos.Sortear(azar.NextDouble());
            return true;
        }

        // El abanico: junta todo lo maduro que quede adelante. «lugares» es dónde está cada hongo (x, z). En «cuales»,
        // si viene, queda cada uno que entró: el índice en los 16 bits de abajo y, arriba, si era raro
        // (Cultivo.Cual y Cultivo.Tipo los separan). Corta cuando la canasta se llena.
        public int Barrer(GameState s, Vector2[] lugares, Vector2 pies, Vector2 mira, System.Collections.Generic.List<int> cuales = null)
        {
            int n = 0; float radio = Hongos.Radio(s), medio = Hongos.MedioAngulo(s);
            for (int e = 0; e < Hongos.Especies; e++)
            {
                int m = Hongos.Plantados(s, e), i0 = e * Hongos.PorEspecie;
                for (int k = 0; k < m; k++)
                {
                    int i = i0 + k;
                    if (g[i] < 1f || i >= lugares.Length || !Hongos.EnAbanico(pies, mira, lugares[i], radio, medio)) continue;
                    if (Hongos.Llena(s)) return n;
                    int r = raro[i];
                    if (!Juntar(s, i)) continue;
                    cuales?.Add(i | (r << 16));
                    n++;
                }
            }
            return n;
        }

        public static int Cual(int marca) => marca & 0xffff;
        public static int Tipo(int marca) => marca >> 16;

        public int Maduros(GameState s)
        {
            int n = 0;
            for (int i = 0; i < Hongos.Total; i++) if (Activo(s, i) && Maduro(i)) n++;
            return n;
        }

        // Todo maduro de una (panel de admin).
        public void Madurar() { for (int i = 0; i < g.Length; i++) g[i] = 1f; }
        // El hongo i sale raro (panel de admin y pruebas).
        public void Poner(int i, int tipo) { if (i >= 0 && i < raro.Length) raro[i] = (byte)tipo; }

        public void Reset() { for (int i = 0; i < g.Length; i++) { g[i] = 1f; raro[i] = Hongos.Normal; } }

        // Un cantero recién armado arranca de cero y sin raros: lo ves crecer.
        public void Plantar(int especie, int cantero)
        {
            if (especie < 0 || especie >= Hongos.Especies || cantero < 0 || cantero >= Hongos.CanterosMax) return;
            for (int k = 0; k < Hongos.PorCantero; k++) { int i = Indice(especie, cantero, k); g[i] = 0; raro[i] = Hongos.Normal; }
        }

        // El dorado maduro más cercano a «pies» a menos de «radio» (-1 si no hay): el que chispea para que no se te pase.
        public int DoradoCerca(GameState s, Vector2[] lugares, Vector2 pies, float radio)
        {
            int cual = -1; float mejor = radio * radio;
            for (int i = 0; i < Hongos.Total && lugares != null && i < lugares.Length; i++)
            {
                if (raro[i] != Hongos.Dorado || !Maduro(i) || !Activo(s, i)) continue;
                float d = (lugares[i] - pies).sqrMagnitude;
                if (d < mejor) { mejor = d; cual = i; }
            }
            return cual;
        }

        // ───────── guardado (línea cueva, vuelta 2) ─────────
        // Un byte por hongo en la partida: 255 es maduro, menos es lo que lleva crecido. El tipo va aparte.
        public const byte MaduroGuardado = 255;
        public void Guardar(GameState s)
        {
            if (s.hongoG == null || s.hongoG.Length != Hongos.Total) s.hongoG = new byte[Hongos.Total];
            if (s.hongoRaro == null || s.hongoRaro.Length != Hongos.Total) s.hongoRaro = new byte[Hongos.Total];
            for (int i = 0; i < Hongos.Total; i++)
            {
                s.hongoG[i] = g[i] >= 1f ? MaduroGuardado : (byte)Mathf.Clamp(Mathf.FloorToInt(g[i] * MaduroGuardado), 0, MaduroGuardado - 1);
                s.hongoRaro[i] = raro[i];
            }
        }

        // Lee el cultivo de la partida. Falso si no lo trae (una de antes, o una nueva): queda todo maduro, como era.
        public bool Cargar(GameState s)
        {
            if (s == null || s.hongoG == null || s.hongoG.Length != Hongos.Total) { Reset(); return false; }
            bool tipos = s.hongoRaro != null && s.hongoRaro.Length == Hongos.Total;
            for (int i = 0; i < Hongos.Total; i++)
            {
                g[i] = s.hongoG[i] >= MaduroGuardado ? 1f : s.hongoG[i] / (float)MaduroGuardado;
                raro[i] = tipos && s.hongoRaro[i] <= Hongos.Dorado ? s.hongoRaro[i] : (byte)Hongos.Normal;
            }
            return true;
        }
    }
}
