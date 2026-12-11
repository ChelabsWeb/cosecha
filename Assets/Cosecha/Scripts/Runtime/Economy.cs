// Economía de Cosecha: mismos valores y fórmulas que el prototipo web (cosecha-proto-v2).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public enum ToolKind { Mano, Tijeras, Aspiradora }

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
        public const float AspiCono = 1.5f;
        public const float GoldChance = 0.025f, GoldMult = 8f, AwayMax = 7200f, AwayEff = 0.6f, Justo = 0.7f;

        static readonly ToolKind[] M = { ToolKind.Mano }, T = { ToolKind.Tijeras }, A = { ToolKind.Aspiradora }, TA = { ToolKind.Tijeras, ToolKind.Aspiradora }, MT = { ToolKind.Mano, ToolKind.Tijeras };

        public static readonly Upgrade[] Upgrades =
        {
            new Upgrade { Key = "filo", Name = "Filo", Base = 15, Mult = 1.6f, Max = 4, Stage = T },
            new Upgrade { Key = "tij", Name = "Succión", Base = 30, Mult = 1.6f, Max = 8, Stage = A },
            new Upgrade { Key = "moch", Name = "Tanque", Base = 45, Mult = 1.7f, Max = 8, Stage = A },
            new Upgrade { Key = "rinde", Name = "Rinde", Base = 700, Mult = 4f, Max = 3, Req = s => s.Has("aspi"), ReqText = "Primero arreglá la aspiradora" },
            new Upgrade { Key = "zap", Name = "Zapatillas", Base = 25, Mult = 1.8f, Max = 5 },
            new Upgrade { Key = "fert", Name = "Fertilizante", Base = 60, Mult = 1.8f, Max = 6 },
            new Upgrade { Key = "emp", Name = "Empleados", Base = 1200, Mult = 1.7f, Max = 6, Req = s => s.Has("aspi"), ReqText = "Primero arreglá la aspiradora" },
        };

        public static readonly ToolItem[] Tools =
        {
            new ToolItem { Key = "guantes", Name = "Guantes", Cost = 5, Desc = "Arrancar pasa de 0,5 s a 0,35 s por cogollo", Stage = M },
            new ToolItem { Key = "bolso", Name = "Bolso más grande", Cost = 12, Desc = "El bolso pasa de 10 a 20 cogollos", Stage = M },
            new ToolItem { Key = "tijeras", Name = "Tijeras", Cost = 25, Desc = "Un tijeretazo corta la planta entera · canasto de 30", Stage = M },
            new ToolItem { Key = "podar", Name = "Tijera de podar", Cost = 60, Desc = "Corta 2 plantas vecinas de un tijeretazo", Stage = T },
            new ToolItem { Key = "justo", Name = "Corte justo", Cost = 40, Desc = "Soltá en la zona blanca del anillo: un cogollo extra por planta", Stage = TA },
            new ToolItem { Key = "carret", Name = "Carretilla", Cost = 90, Desc = "El canasto pasa de 30 a 60 cogollos", Stage = T },
            new ToolItem { Key = "aspi", Name = "Arreglo de la aspiradora", Cost = 300, Desc = "Aspira 3 plantas a distancia · tanque de 40 · dispara a la tolva", Stage = MT, Req = s => s.Has("tijeras"), ReqText = "Primero comprá las tijeras" },
            new ToolItem { Key = "boq", Name = "Boquilla ancha", Cost = 150, Desc = "Aspira 5 plantas a la vez", Stage = A },
            new ToolItem { Key = "carre", Name = "Tanque grande", Cost = 1800, Desc = "Capacidad del tanque ×3", Stage = A },
            new ToolItem { Key = "moto", Name = "Turbina", Cost = 4000, Desc = "Aspira 8 plantas a la vez y llega más lejos", Stage = A, Req = s => s.Has("boq"), ReqText = "Necesita la Boquilla ancha" },
            new ToolItem { Key = "dron", Name = "Dron", Cost = 9000, Desc = "Duplica el ritmo de los empleados", Req = s => s.Lv("emp") > 0, ReqText = "Necesita al menos un empleado" },
            new ToolItem { Key = "campo", Name = "Segunda zona: la quebrada", Cost = 500000, Desc = "Fin de la demo" },
        };

        public static readonly string[] HerrOrder = { "guantes", "bolso", "tijeras", "filo", "podar", "justo", "carret", "aspi", "tij", "moch", "boq", "carre", "moto" };
        public static readonly string[] ChacOrder = { "rinde", "zap", "fert", "emp", "dron", "campo" };

        static Dictionary<string, Upgrade> _up; static Dictionary<string, ToolItem> _tools;
        public static Upgrade Up(string k) { if (_up == null) { _up = new Dictionary<string, Upgrade>(); foreach (var u in Upgrades) _up[u.Key] = u; } return _up.TryGetValue(k, out var v) ? v : null; }
        public static ToolItem Tool(string k) { if (_tools == null) { _tools = new Dictionary<string, ToolItem>(); foreach (var t in Tools) _tools[t.Key] = t; } return _tools.TryGetValue(k, out var v) ? v : null; }

        // ---------- corrales (ECONOMIA.md) ----------
        public const int PlantasInicio = 8, PlantasNuevo = 4, PlantasMax = 16;
        public const float PlantaMult = 1.17f;
        public static readonly float[] PlantaBase = { 6, 25, 160, 650, 2400, 8000 };
        public static readonly float[] Desbloqueo = { 0, 100, 1200, 5000, 18000, 60000 };
        public static readonly float[] Valor = { 1, 3, 8, 20, 50, 120 };
        public static readonly float[] RebroteBase = { 15, 22, 28, 32, 36, 40 };

        public static float ValorCogollo(GameState s, int raza) => Valor[Mathf.Clamp(raza, 0, Razas.Count - 1)] * Escalon(s).Mult;
        public static float Rebrote(GameState s, int raza) => RebroteBase[Mathf.Clamp(raza, 0, Razas.Count - 1)] * FertMult(s.Lv("fert"));

        // ---------- venta por mayor ----------
        public sealed class Escalones { public string Nombre; public int Junta; public float Mult, Costo; }
        public static readonly Escalones[] Mayor =
        {
            new Escalones { Nombre = "De a uno", Junta = 1, Mult = 1f, Costo = 0 },
            new Escalones { Nombre = "Puñado", Junta = 5, Mult = 1.2f, Costo = 150 },
            new Escalones { Nombre = "Bolsita", Junta = 25, Mult = 1.5f, Costo = 2500 },
            new Escalones { Nombre = "Paquete", Junta = 100, Mult = 2f, Costo = 20000 },
            new Escalones { Nombre = "Frasco", Junta = 500, Mult = 3f, Costo = 100000 },
        };
        public const string KeyMayor = "mayor";
        public static Escalones Escalon(GameState s) => Mayor[Mathf.Clamp(s.mayor, 0, Mayor.Length - 1)];
        public static int Junta(GameState s) => Escalon(s).Junta;

        public static string KeyPlanta(int corral) => "planta" + corral;
        public static string KeyCorral(int corral) => "corral" + corral;
        static int Corral(string key, string prefix) => key.StartsWith(prefix) && int.TryParse(key.Substring(prefix.Length), out int i) && i >= 0 && i < Razas.Count ? i : -1;

        public static float CostoPlanta(GameState s, int corral) =>
            Mathf.Round(PlantaBase[corral] * Mathf.Pow(PlantaMult, s.Plantas(corral) - (corral == 0 ? PlantasInicio : PlantasNuevo)));

        // Qué se compra en el cartel del corral: abrirlo (si el anterior está abierto), una planta más o nada.
        public static string OfertaCartel(GameState s, int c)
        {
            if (s.Plantas(c) == 0) return c > 0 && s.Plantas(c - 1) > 0 ? KeyCorral(c) : null;
            return s.Plantas(c) < PlantasMax ? KeyPlanta(c) : null;
        }

        public static string NombreCompra(string key, GameState s = null)
        {
            if (Corral(key, "planta") >= 0) return "Planta nueva";
            int c = Corral(key, "corral");
            if (c >= 0) return "Abrir el corral de " + Razas.Nombres[c];
            if (key == KeyMayor) { int n = s == null ? 1 : Mathf.Min(s.mayor + 1, Mayor.Length - 1); return "Venta por " + Mayor[n].Nombre; }
            return Up(key)?.Name ?? Tool(key)?.Name ?? key;
        }

        // ---------- tienda ----------
        public static bool CanBuy(GameState s, string key, out float cost, out string blocked)
        {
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
            s.money -= cost;
            int c = Corral(key, "planta");
            if (c >= 0) s.plantas[c]++;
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
                case ToolKind.Aspiradora: return (40 + 10 * l) * (s.Has("carre") ? 3 : 1);
                case ToolKind.Tijeras: return s.Has("carret") ? 60 : 30;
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
                case ToolKind.Mano: return new Reach(1, 2.5f, 0.3f);
                case ToolKind.Tijeras: return new Reach(s.Has("podar") ? 2 : 1, 2.8f, 0.3f);
                default:
                    // cono ×1,5 (aprobado el 10/12/26): con el de antes la aspiradora rendía menos que las tijeras
                    if (s.Has("moto")) return new Reach(8, 6.2f, 0.4f * AspiCono);
                    if (s.Has("boq")) return new Reach(5, 5f, 0.33f * AspiCono);
                    return new Reach(3, 4.6f, 0.27f * AspiCono);
            }
        }

        public static string BagName(ToolKind t) => t == ToolKind.Aspiradora ? "Tanque" : t == ToolKind.Tijeras ? "Canasto" : "Bolso";

        static readonly System.Globalization.CultureInfo UY = new System.Globalization.CultureInfo("es-UY");
        public static string Money(float v) => "$" + (v < 100 ? (Mathf.Floor(v * 100) / 100).ToString("#,0.##", UY) : Mathf.Floor(v).ToString("#,0", UY));
        public static string Num(float v, int d) => v.ToString(d == 0 ? "#,0" : "#,0." + new string('#', d), UY);
        public static string Clock(float t) { int s = Mathf.FloorToInt(t); return (s / 60) + ":" + (s % 60).ToString("00"); }

        public static string Effect(GameState s, string k)
        {
            if (k == KeyMayor)
            {
                var e = Escalon(s); string ahora = e.Junta == 1 ? "De a uno" : $"De a {e.Junta}";
                if (s.mayor + 1 >= Mayor.Length) return $"{ahora} · paga ×{Num(e.Mult, 1)}";
                var n = Mayor[s.mayor + 1];
                return $"{ahora} → de a {n.Junta} · paga ×{Num(n.Mult, 1)}";
            }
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
                case "rinde": return $"{YieldP(l)}" + (mx ? "" : $" → {YieldP(l + 1)}") + " cogollos por planta";
                case "emp": return $"{l} empleados" + (mx ? "" : $" → {l + 1}") + $" · uno cada {Num(EmpPeriod(s), 1)} s";
                default: return "";
            }
        }
    }
}
