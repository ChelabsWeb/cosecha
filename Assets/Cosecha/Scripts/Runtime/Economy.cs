// Economía de Cosecha: mismos valores y fórmulas que el prototipo web (cosecha-proto-v2).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public enum ToolKind { Mano, Tijeras, Aspiradora, Manguera, Gomera }   // manguera y gomera no cosechan: se sacan con 2 y 3 (Riego.cs, Cotorras.cs)

    public sealed class Upgrade
    {
        public string Key, Name; public float Base, Mult; public int Max;
        public ToolKind[] Stage;                 // null = siempre visible
        public Func<GameState, bool> Req; public string ReqText;
    }

    public sealed class ToolItem
    {
        public string Key, Name, Desc; public float Cost;
        public ToolKind[] Stage;
        public Func<GameState, bool> Req; public string ReqText;
    }

    public readonly struct Reach { public readonly int N; public readonly float R, Cone; public Reach(int n, float r, float c) { N = n; R = r; Cone = c; } }

    public static class Economy
    {
        public const float AspiCono = 1.5f;   // el cono ×1,5 aprobado el 10/12: desde el 25/12 ya viene adentro de los alcances de abajo

        // ---------- cosechar de a muchas (25/12, línea chacra, tanda 2) · PROVISORIO, a probar jugando ----------
        // Por escalón: cuántas plantas entran por corte, hasta dónde llega (m) y qué tan abierto es el abanico (radianes
        // desde la mira). Con las plantas cada 1,3 m, en el abanico entran más o menos ángulo × alcance² / 1,7.
        public static readonly Reach AlcMano = new Reach(1, 2.5f, 0.3f);
        public static readonly Reach AlcTijeras = new Reach(2, 2.8f, 0.3f), AlcPodar = new Reach(4, 2.8f, 0.3f), AlcGuadana = new Reach(8, 3.4f, 1.0f);
        public static readonly Reach AlcAspi = new Reach(8, 5.2f, 0.5f), AlcBoq = new Reach(16, 6.2f, 0.7f), AlcMoto = new Reach(32, 8.2f, 0.8f), AlcCiclon = new Reach(64, 11f, 0.9f);   // 26/12: más largos, por los corrales de 256
        public const string Guadana = "guadana", Ciclon = "ciclon";
        public const float CostoGuadana = 150, CostoCiclon = 100000;
        // Lo que lleva encima: el tanque de la aspiradora (base + paso por nivel, ×3 con el Tanque grande) y el canasto de las tijeras.
        public const int TanqueBase = 160, TanquePaso = 40, Canasto = 60, Carretilla = 150;
        public const float GoldChance = 0.025f, GoldMult = 8f, AwayMax = 7200f, AwayEff = 0.6f, Justo = 0.7f;

        static readonly ToolKind[] M = { ToolKind.Mano }, T = { ToolKind.Tijeras }, A = { ToolKind.Aspiradora }, TA = { ToolKind.Tijeras, ToolKind.Aspiradora }, MT = { ToolKind.Mano, ToolKind.Tijeras };

        public static readonly Upgrade[] Upgrades =
        {
            new Upgrade { Key = "filo", Name = "Filo", Base = 15, Mult = 2f, Max = 4, Stage = T },
            new Upgrade { Key = "tij", Name = "Succión", Base = 35, Mult = 1.8f, Max = 8, Stage = A },
            new Upgrade { Key = "moch", Name = "Tanque", Base = 70, Mult = 1.85f, Max = 8, Stage = A },
            new Upgrade { Key = "rinde", Name = "Rinde", Base = 2000, Mult = 4.3f, Max = 3, Req = s => s.Has("aspi"), ReqText = "Primero arreglá la aspiradora" },
            new Upgrade { Key = "zap", Name = "Zapatillas", Base = 25, Mult = 2.25f, Max = 5 },
            new Upgrade { Key = "fert", Name = "Fertilizante", Base = 120, Mult = 1.95f, Max = 6 },
            // 24/12, pedido: «algo que aumente la probabilidad de los dorados, como un fertilizante». Precios provisorios (no está en el sim).
            new Upgrade { Key = Abono, Name = "Abono dorado", Base = 1000, Mult = 2.7f, Max = 5 },
            new Upgrade { Key = "tost", Name = "Tostadero", Base = 1500, Mult = 3.5f, Max = 5 },
            new Upgrade { Key = "emp", Name = "Empleados", Base = 600, Mult = 2.1f, Max = 7, Req = s => s.Has("aspi"), ReqText = "Primero arreglá la aspiradora" },
        };

        public static readonly ToolItem[] Tools =
        {
            new ToolItem { Key = "guantes", Name = "Guantes", Cost = 5, Desc = "Arrancar pasa de 0,5 s a 0,35 s por cogollo", Stage = M },
            new ToolItem { Key = "bolso", Name = "Bolso más grande", Cost = 12, Desc = "El bolso pasa de 10 a 20 cogollos", Stage = M },
            new ToolItem { Key = "tijeras", Name = "Tijeras", Cost = 25, Desc = $"Un tijeretazo corta {AlcTijeras.N} plantas enteras · canasto de {Canasto}", Stage = M },
            new ToolItem { Key = "podar", Name = "Tijera de podar", Cost = 120, Desc = $"Corta {AlcPodar.N} plantas vecinas de un tijeretazo", Stage = T },
            new ToolItem { Key = Guadana, Name = "Guadaña", Cost = CostoGuadana, Desc = $"Corta en abanico: hasta {AlcGuadana.N} plantas de una pasada", Stage = T, Req = s => s.Has("podar"), ReqText = "Necesita la Tijera de podar" },
            new ToolItem { Key = "justo", Name = "Corte justo", Cost = 60, Desc = "Soltá en la zona blanca del anillo: un cogollo extra por planta", Stage = TA },
            new ToolItem { Key = "carret", Name = "Carretilla", Cost = 180, Desc = $"El canasto pasa de {Canasto} a {Carretilla} cogollos", Stage = T },
            // No va en el mostrador: está rota en un banco al costado del club y se arregla ahí con E (AspiRota.cs).
            new ToolItem { Key = "aspi", Name = "Arreglo de la aspiradora", Cost = 750, Desc = $"Aspira {AlcAspi.N} plantas a distancia · tanque de {TanqueBase} · le tira la carga a Pistaccio", Stage = MT, Req = s => s.Has("tijeras"), ReqText = "Primero comprá las tijeras" },
            new ToolItem { Key = "boq", Name = "Boquilla ancha", Cost = 300, Desc = $"Aspira {AlcBoq.N} plantas a la vez", Stage = A },
            new ToolItem { Key = "carre", Name = "Tanque grande", Cost = 5000, Desc = "Capacidad del tanque ×3", Stage = A },
            new ToolItem { Key = "moto", Name = "Turbina", Cost = 12000, Desc = $"Aspira {AlcMoto.N} plantas a la vez y llega más lejos", Stage = A, Req = s => s.Has("boq"), ReqText = "Necesita la Boquilla ancha" },
            new ToolItem { Key = Ciclon, Name = "Ciclón", Cost = CostoCiclon, Desc = $"Aspira {AlcCiclon.N} plantas de un saque: un cuarto de corral por aspirada", Stage = A, Req = s => s.Has("moto"), ReqText = "Necesita la Turbina" },
            new ToolItem { Key = Salto.Item, Name = "Zapatillas con resorte", Cost = 1200, Desc = "Con Espacio saltás las vallas de los corrales y caés con envión", Req = s => s.Lv("zap") > 0, ReqText = "Primero comprá unas Zapatillas" },
            new ToolItem { Key = Dron.Item, Name = "Dron", Cost = 30000, Desc = "Duplica el ritmo de los empleados y junta lo que quedó tirado en el pasto", Req = s => s.Lv("emp") > 0, ReqText = "Necesita al menos un empleado" },
            // Aparece en el mostrador cuando abrís Cof Cof Frutilla (Cano.cs).
            new ToolItem { Key = Cano.Item, Name = "Caño de vacío", Cost = Cano.Costo, Desc = "Un pistaccio al lado de cada corral: le tirás ahí y el caño lo lleva al club", Req = Cano.Vende, ReqText = "Primero abrí el corral de Cof Cof Frutilla" },
            // No va en el mostrador: se paga con E al lado del pistaccio dormido (Tolvas.cs).
            // No va en el mostrador: cuelga de una canilla al lado del corral 1 y se compra ahí con E (Riego.cs).
            new ToolItem { Key = Riego.Item, Name = "Manguera", Cost = Riego.Costo, Desc = $"Con la tecla 2 regás: lo mojado rebrota al doble por {Riego.DuraTexto}", Req = s => s.Has("tijeras"), ReqText = "Primero comprá las tijeras" },
            // Aparece en el mostrador cuando abrís Mandarina, que es cuando bajan las cotorras (Cotorras.cs).
            new ToolItem { Key = Cotorras.Gomera, Name = "Gomera", Cost = Cotorras.CostoGomera, Desc = "Con la tecla 3 tirás piedras: espantás las cotorras y la que cobra suelta una pluma", Req = Cotorras.Activas, ReqText = "Primero abrí el corral de Mandarina" },
            // Aparece en el mostrador cuando ya tenés la gomera.
            new ToolItem { Key = AutoGomera.Item, Name = "Gomera automática", Cost = AutoGomera.Costo, Desc = "Una gomera en un poste, entre los corrales: cuando bajan las cotorras les tira sola. Las plumas las juntás vos", Req = Cotorras.TieneGomera, ReqText = "Primero comprá la Gomera" },
            new ToolItem { Key = Tolvas.Item, Name = "Despertar al pistaccio del fondo", Cost = Tolvas.Costo, Desc = "Otra boca para descargar al final del camino, al lado de los corrales del fondo" },
            // Línea movil (Vehiculos.cs, PROGRESION.md tanda 2): quedan estacionados al costado del taller y se manejan con E.
            new ToolItem { Key = Vehiculos.Bici, Name = "Bicicleta", Cost = Vehiculos.CostoBici, Desc = Vehiculos.DescBici, Stage = A, Req = s => s.Has("aspi"), ReqText = "Primero arreglá la aspiradora" },
            new ToolItem { Key = Vehiculos.Cuatri, Name = "Cuatriciclo", Cost = Vehiculos.CostoCuatri, Desc = Vehiculos.DescCuatri, Stage = A, Req = s => s.Has(Vehiculos.Bici), ReqText = "Primero comprá la Bicicleta" },
            new ToolItem { Key = Acoplado.Item, Name = "Acoplado", Cost = Acoplado.Costo, Desc = Acoplado.Desc, Stage = A, Req = s => s.Has(Vehiculos.Cuatri), ReqText = "Primero comprá el Cuatriciclo" },
        };

        public static readonly string[] HerrOrder = { "guantes", "bolso", "tijeras", "filo", "podar", Guadana, "justo", "carret", "tij", "moch", "boq", "carre", "moto", Ciclon };
        public static readonly string[] ChacOrder = { Cotorras.Gomera, AutoGomera.Item, "rinde", "tost", "zap", Salto.Item, "fert", Abono, "emp", Cano.Item, Dron.Item };   // la quebrada salió el 15/12: la chacra la cierra la última cuota (Deuda.cs)

        static Dictionary<string, Upgrade> _up; static Dictionary<string, ToolItem> _tools;
        public static Upgrade Up(string k) { if (_up == null) { _up = new Dictionary<string, Upgrade>(); foreach (var u in Upgrades) _up[u.Key] = u; } return _up.TryGetValue(k, out var v) ? v : null; }
        public static ToolItem Tool(string k) { if (_tools == null) { _tools = new Dictionary<string, ToolItem>(); foreach (var t in Tools) _tools[t.Key] = t; } return _tools.TryGetValue(k, out var v) ? v : null; }

        // ---------- corrales (ECONOMIA.md) ----------
        // 25/12 (línea chacra): los corrales pasaron de 16 plantas a 64. 26/12 (mapa grande): a Corrales.Plantas (256), y se
        // compran de a dos surcos enteros (Compra = 32): son las mismas seis compras por corral que con 64.
        // El corral 1 arranca con la mitad y los nuevos con un cuarto, como siempre. Precios PROVISORIOS, con sim/economia.py.
        public const int SurcosPorCompra = 2;
        public const int Compra = SurcosPorCompra * Corrales.PorFila;   // plantas por compra (32)
        public const int PlantasMax = Corrales.Plantas;
        public const int PlantasInicio = PlantasMax / 2, PlantasNuevo = PlantasMax / 4;
        // Los topes de antes, por versión de la partida: 16 plantas hasta el 25/12 (CorralV 0) y 64 hasta el 26/12 (CorralV 1).
        public static readonly int[] TopesViejos = { 16, 64 };
        public const int CorralV = 2;                        // versión del tamaño de los corrales que guarda la partida
        public const float PlantaMult = 1.37f;               // de una compra a la siguiente
        public static readonly float[] PlantaBase = { 20, 130, 2000, 16000, 100000, 400000 };   // los primeros dos surcos que se compran en cada corral

        // Cuántas plantas le tocan a un corral de una partida vieja: la misma proporción del corral, redondeada para
        // arriba a compras enteras (quien tenía 8 de 16 queda con medio corral; nadie pierde plantas).
        public static int MigrarPlantas(int viejas, int version)
        {
            if (viejas <= 0) return 0;
            if (version >= TopesViejos.Length) return Mathf.Min(viejas, PlantasMax);
            int tope = TopesViejos[Mathf.Max(0, version)];
            int n = Mathf.CeilToInt(Mathf.Min(viejas, tope) * (float)PlantasMax / tope / Compra - 1e-4f) * Compra;
            return Mathf.Clamp(n, Compra, PlantasMax);
        }
        public static int Compras(int plantas) => Mathf.CeilToInt(plantas / (float)Compra);
        public static int Surcos(int plantas) => Mathf.CeilToInt(plantas / (float)Corrales.PorFila);
        public static readonly float[] Desbloqueo = { 0, 100, 4000, 45000, 400000, 1500000 };   // el corral 2 salía 150: el jugador lento pasaba 206 s juntando (vuelta 2; el simulador da 137 s con 100). El 3 y el 4 salían 6.000 y 60.000 hasta que se midieron los viajes (26/12, ECONOMIA.md). PROVISORIO
        public static readonly float[] Valor = { 1, 3, 8, 20, 50, 120 };
        public static readonly float[] RebroteBase = { 15, 22, 28, 32, 36, 40 };

        public const float TostPaso = 0.10f;   // Tostadero: cada nivel sube el precio de todos los pistachos
        public static float TostMult(int lv) => Mathf.Pow(1 + TostPaso, lv);
        // Las razas de cueva (Razas.PrimeraCueva en adelante) tienen su tabla en Macetas; los multiplicadores son los mismos.
        public static float ValorCogollo(GameState s, int raza) => (Razas.EsDeCueva(raza) ? Macetas.ValorBase(raza) : Valor[Mathf.Clamp(raza, 0, Razas.Count - 1)] * Barrido.CurtidoMult(s, raza)) * Escalon(s).Mult * TostMult(s.Lv("tost"));
        public static float Rebrote(GameState s, int raza) => (Razas.EsDeCueva(raza) ? Macetas.RebroteBase(raza) : RebroteBase[Mathf.Clamp(raza, 0, Razas.Count - 1)]) * FertMult(s.Lv("fert"));

        // ---------- dorados y multicolores ----------
        // Al madurar, una planta puede traer el cogollo de arriba especial: dorado (×8) o, uno de cada diez especiales,
        // multicolor (×20). De base es 2,5 % (2,25 % dorado y 0,25 % multicolor); el Abono dorado lo lleva a 10 %.
        public const string Abono = "abono";
        public const float AbonoPaso = 0.015f;     // lo que suma cada nivel de abono a la chance de un especial
        public const float ArcoMult = 20f;
        public const float ArcoParte = 0.1f;
        public static float ChanceEspecial(int abono) => GoldChance + AbonoPaso * Mathf.Max(0, abono);
        public static float ChanceEspecial(GameState s) => ChanceEspecial(s == null ? 0 : s.Lv(Abono));
        public static float ChanceArco(GameState s) => ChanceEspecial(s) * ArcoParte;
        // Qué brota con un número al azar en [0, 1): 0 normal, 1 dorado, 2 multicolor.
        public static int Brote(GameState s, float r) => r < ChanceArco(s) ? 2 : r < ChanceEspecial(s) ? 1 : 0;
        public static float MultEspecial(bool dorado, bool arco) => arco ? ArcoMult : dorado ? GoldMult : 1f;

        // ---------- venta por mayor ----------
        public sealed class Escalones { public string Nombre; public int Junta; public float Mult, Costo; }
        public static readonly Escalones[] Mayor =
        {
            new Escalones { Nombre = "Cogollo", Junta = 1, Mult = 1f, Costo = 0 },
            new Escalones { Nombre = "Bolsita", Junta = 5, Mult = 1.2f, Costo = 300 },
            new Escalones { Nombre = "Paquete", Junta = 25, Mult = 1.5f, Costo = 7500 },
            new Escalones { Nombre = "Ladrillo", Junta = 100, Mult = 2f, Costo = 75000 },
            new Escalones { Nombre = "Fardo", Junta = 500, Mult = 3f, Costo = 450000 },
        };
        public const string KeyMayor = "mayor";
        public static Escalones Escalon(GameState s) => Mayor[Mathf.Clamp(s.mayor, 0, Mayor.Length - 1)];
        public static int Junta(GameState s) => Escalon(s).Junta;

        // Qué se ve volar según cuántos cogollos lleva el tiro: el escalón más grande que entra (0 = un cogollo suelto).
        public static int Bulto(int n)
        {
            int b = 0;
            for (int i = 1; i < Mayor.Length; i++) if (n >= Mayor[i].Junta) b = i;
            return b;
        }

        public static string KeyPlanta(int corral) => "planta" + corral;
        public static string KeyCorral(int corral) => "corral" + corral;
        static int Corral(string key, string prefix) => key.StartsWith(prefix) && int.TryParse(key.Substring(prefix.Length), out int i) && i >= 0 && i < Razas.Count ? i : -1;

        public static float CostoPlanta(GameState s, int corral) =>
            Mathf.Round(PlantaBase[corral] * Mathf.Pow(PlantaMult, Mathf.Max(0, Compras(s.Plantas(corral)) - Compras(corral == 0 ? PlantasInicio : PlantasNuevo))));

        // Qué se compra en el cartel del corral: abrirlo (si el anterior está abierto), dos surcos más o nada.
        public static string OfertaCartel(GameState s, int c)
        {
            if (s.Plantas(c) == 0) return c > 0 && s.Plantas(c - 1) > 0 ? KeyCorral(c) : null;
            return s.Plantas(c) < PlantasMax ? KeyPlanta(c) : null;
        }

        public static string NombreCompra(string key, GameState s = null)
        {
            if (Corral(key, "planta") >= 0) return "Dos surcos nuevos";
            int c = Corral(key, "corral");
            if (c >= 0) return "Abrir el corral de " + Razas.Nombres[c];
            if (key == Deuda.Key) return s == null ? "Cuota de la deuda" : Deuda.Nombre(s);
            if (key == KeyMayor) { int n = s == null ? 1 : Mathf.Min(s.mayor + 1, Mayor.Length - 1); return "Venta por " + Mayor[n].Nombre; }
            if ((c = Riego.CorralDe(key)) >= 0) return "Aspersor para " + Razas.Nombres[c];
            return Up(key)?.Name ?? Tool(key)?.Name ?? key;
        }

        // ---------- tienda ----------
        public static bool CanBuy(GameState s, string key, out float cost, out string blocked)
        {
            if (Macetas.Es(key)) return Macetas.CanBuy(s, key, out cost, out blocked);   // el tablero de la cueva
            if (Hongos.Es(key)) return Hongos.CanBuy(s, key, out cost, out blocked);     // línea hongos: el tablero de la galería
            blocked = null;
            int c = Corral(key, "planta");
            if (c >= 0)
            {
                cost = CostoPlanta(s, c);
                if (s.Plantas(c) == 0) { blocked = "Corral cerrado"; return false; }
                if (s.Plantas(c) >= PlantasMax) { blocked = "Corral lleno"; return false; }
                return s.money >= cost;
            }
            c = Corral(key, "corral");
            if (c >= 0)
            {
                cost = Desbloqueo[c];
                if (s.Plantas(c) > 0) { blocked = "Abierto"; return false; }
                if (c > 0 && s.Plantas(c - 1) == 0) { blocked = "Primero abrí " + Razas.Nombres[c - 1]; return false; }
                return s.money >= cost;
            }
            c = Riego.CorralDe(key);
            if (c >= 0)
            {
                cost = Riego.CostoAspersor(c);
                if (s.Has(key)) { blocked = "Instalado"; return false; }
                if (!Riego.Tiene(s)) { blocked = "Primero comprá la manguera"; return false; }
                if (s.Plantas(c) == 0) { blocked = "Corral cerrado"; return false; }
                return s.money >= cost;
            }
            if (key == Deuda.Key)
            {
                cost = Deuda.Proxima(s);
                if (Deuda.Saldada(s)) { blocked = "Saldada"; return false; }
                return s.money >= cost;
            }
            if (key == KeyMayor)
            {
                bool tope = s.mayor + 1 >= Mayor.Length;
                cost = tope ? 0 : Mayor[s.mayor + 1].Costo;
                if (tope) { blocked = "Al máximo"; return false; }
                return s.money >= cost;
            }
            var up = Up(key);
            if (up != null)
            {
                cost = Cost(s, key);
                if (s.Lv(key) >= up.Max) { blocked = "Al máximo"; return false; }
                if (up.Req != null && !up.Req(s)) { blocked = up.ReqText; return false; }
                return s.money >= cost;
            }
            var t = Tool(key);
            cost = t.Cost;
            if (s.Has(key)) { blocked = "Comprado"; return false; }
            if (t.Req != null && !t.Req(s)) { blocked = t.ReqText; return false; }
            return s.money >= cost;
        }

        // Cobra y aplica la compra. Devuelve false si no se pudo.
        public static bool TryBuy(GameState s, string key)
        {
            if (!CanBuy(s, key, out float cost, out _)) return false;
            if (key == Deuda.Key) return Deuda.Pagar(s) >= 0;
            if (Macetas.Es(key)) return Macetas.TryBuy(s, key);
            if (Hongos.Es(key)) return Hongos.TryBuy(s, key);
            s.money -= cost;
            int c = Corral(key, "planta");
            if (c >= 0) s.plantas[c] = Mathf.Min(PlantasMax, s.plantas[c] + Compra);
            else if ((c = Corral(key, "corral")) >= 0) s.plantas[c] = PlantasNuevo;
            else if (key == KeyMayor) s.mayor++;
            else if (Up(key) != null) s.SetLv(key, s.Lv(key) + 1);
            else s.Give(key);
            return true;
        }

        public static ToolKind CurrentTool(GameState s) => s.Has("aspi") ? ToolKind.Aspiradora : s.Has("tijeras") ? ToolKind.Tijeras : ToolKind.Mano;

        public static bool Visible(GameState s, string key)
        {
            var st = Up(key)?.Stage ?? Tool(key)?.Stage;
            return st == null || Array.IndexOf(st, CurrentTool(s)) >= 0;
        }

        public static float CutL(int l) => 0.5f * Mathf.Pow(0.85f, l);
        public static float CutTime(GameState s)
        {
            switch (CurrentTool(s))
            {
                case ToolKind.Aspiradora: return CutL(s.Lv("tij"));
                case ToolKind.Tijeras: return CutL(s.Lv("filo"));
                default: return (s.Has("guantes") ? 0.35f : 0.5f) * YieldP(s.Lv("rinde"));
            }
        }
        public static int Capacity(GameState s, int? lvl = null)
        {
            int l = lvl ?? s.Lv("moch");
            switch (CurrentTool(s))
            {
                case ToolKind.Aspiradora: return Mathf.RoundToInt((TanqueBase + TanquePaso * l) * (s.Has("carre") ? 3 : 1) * Vehiculos.TanqueMult(s));   // el cuatriciclo carga ×1,5
                case ToolKind.Tijeras: return s.Has("carret") ? Carretilla : Canasto;
                default: return s.Has("bolso") ? 20 : 10;
            }
        }
        public static float Speed(int l) => 4f * Mathf.Pow(1.1f, l);
        public static float FertMult(int l) => Mathf.Pow(0.85f, l);
        public static int YieldP(int l) => 1 + l;
        public static float Cost(GameState s, string k) { var u = Up(k); return Mathf.Round(u.Base * Mathf.Pow(u.Mult, s.Lv(k))); }
        public static float EmpPeriod(GameState s) => s.Has("dron") ? 1.5f : 3f;

        public static Reach GetReach(GameState s)
        {
            switch (CurrentTool(s))
            {
                case ToolKind.Mano: return AlcMano;
                case ToolKind.Tijeras: return s.Has(Guadana) ? AlcGuadana : s.Has("podar") ? AlcPodar : AlcTijeras;
                default:
                    if (s.Has(Ciclon)) return AlcCiclon;
                    if (s.Has("moto")) return AlcMoto;
                    if (s.Has("boq")) return AlcBoq;
                    return AlcAspi;
            }
        }

        public static string BagName(ToolKind t) => t == ToolKind.Aspiradora ? "Tanque" : t == ToolKind.Tijeras ? "Canasto" : "Bolso";

        static readonly System.Globalization.CultureInfo UY = new System.Globalization.CultureInfo("es-UY");
        public static string Money(float v) => "$" + (v < 100 ? (Mathf.Floor(v * 100) / 100).ToString("#,0.##", UY) : Mathf.Floor(v).ToString("#,0", UY));
        public static string Num(float v, int d) => v.ToString(d == 0 ? "#,0" : "#,0." + new string('#', d), UY);
        public static string Clock(float t) { int s = Mathf.FloorToInt(t); return (s / 60) + ":" + (s % 60).ToString("00"); }

        public static string Effect(GameState s, string k)
        {
            if (k == Deuda.Key) return Deuda.Desc(s);
            if (k == KeyMayor)
            {
                var e = Escalon(s); string ahora = e.Junta == 1 ? "De a uno" : $"De a {e.Junta}";
                if (s.mayor + 1 >= Mayor.Length) return $"{ahora} · paga ×{Num(e.Mult, 1)}";
                var n = Mayor[s.mayor + 1];
                return $"{ahora} → de a {n.Junta} · paga ×{Num(n.Mult, 1)}";
            }
            if (Riego.CorralDe(k) >= 0) return "Ese corral rebrota un tercio más rápido, para siempre";
            int l = s.Lv(k); bool mx = l >= Up(k).Max;
            switch (k)
            {
                case "filo": return $"Corte {Num(CutL(l), 2)} s" + (mx ? "" : $" → {Num(CutL(l + 1), 2)} s");
                case "tij": return $"Aspirada {Num(CutL(l), 2)} s" + (mx ? "" : $" → {Num(CutL(l + 1), 2)} s");
                case "moch": return $"Capacidad {Capacity(s, l)}" + (mx ? "" : $" → {Capacity(s, l + 1)}");
                case "zap": return $"Velocidad {Num(Speed(l), 1)}" + (mx ? "" : $" → {Num(Speed(l + 1), 1)}") + " m/s";
                case "fert":
                    {
                        string Pct(int n) => n == 0 ? "normal" : $"−{Num(Mathf.Round((1 - FertMult(n)) * 100), 0)} %";
                        return $"Rebrote {Pct(l)}" + (mx ? "" : $" → {Pct(l + 1)}");
                    }
                case Abono:
                    {
                        string Pct(int n) => $"{Num(ChanceEspecial(n) * 100, 1)} %";
                        return $"Dorados {Pct(l)}" + (mx ? "" : $" → {Pct(l + 1)}") + $" · 1 de cada 10 sale multicolor (×{Num(ArcoMult, 0)})";
                    }
                case "rinde": return $"{YieldP(l)}" + (mx ? "" : $" → {YieldP(l + 1)}") + " cogollos por planta";
                case "tost":
                    {
                        string Pct(int n) => n == 0 ? "precio normal" : $"+{Num(Mathf.Round((TostMult(n) - 1) * 100), 0)} % por cogollo";
                        return Pct(l) + (mx ? "" : $" → {Pct(l + 1)}");
                    }
                case "emp": return (l == 0 ? "Nadie en la cuadrilla" : l == 1 ? "1 en la cuadrilla" : $"{l} en la cuadrilla") + (mx ? "" : $" · el próximo es {Peones.De(l).Nombre}") + $" · {Num(EmpPeriod(s), 1)} s por planta";
                default: return "";
            }
        }
    }
}
