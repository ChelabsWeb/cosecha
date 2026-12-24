// El panel de admin (F1): atajos para probar el juego sin jugarlo entero (24/12, pedido del usuario para que su
// hermano testee). Funciones puras sobre la partida: Game las llama y después pone el mundo de acuerdo
// (Game.AdminSync). Lo dibuja HudAdmin.cs.
// Todo pasa por las reglas de la tienda (Economy.CanBuy): lo que el mostrador bloquea, acá también. Así ningún
// atajo deja una partida que jugando no se pueda tener.
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public static class Admin
    {
        public static readonly float[] Montos = { 100, 1000, 10000, 100000 };

        public static void Plata(GameState s, float v) => s.money = Mathf.Max(0, s.money + v);

        // ¿La tienda lo vendería si alcanzara la plata? (orden de los corrales, requisitos, topes)
        public static bool Puede(GameState s, string key, out float costo)
        {
            Economy.CanBuy(s, key, out costo, out string bloqueado);
            return bloqueado == null;
        }

        // Lo compra sin tocar la plata.
        public static bool Gratis(GameState s, string key)
        {
            if (!Puede(s, key, out float costo)) return false;
            float antes = s.money;
            s.money = Mathf.Max(antes, costo);
            bool ok = Economy.TryBuy(s, key);
            s.money = antes;
            return ok;
        }

        // Lo sube hasta donde la tienda deje. Devuelve cuántas compras hizo.
        public static int AlMaximo(GameState s, string key)
        {
            int n = 0;
            while (n < Tope && Gratis(s, key)) n++;
            return n;
        }
        const int Tope = 2000;   // ninguna clave tiene tantos niveles: corta si una compra no avanzara

        // ---------- la deuda ----------
        public static bool Cuota(GameState s) => Gratis(s, Deuda.Key);
        public static int Saldar(GameState s) => AlMaximo(s, Deuda.Key);

        // ---------- corrales ----------
        // El próximo corral cerrado, en el orden en que se abren; -1 si están los seis.
        public static int ProximoCorral(GameState s)
        {
            for (int c = 0; c < Razas.Count; c++) if (s.Plantas(c) == 0) return c;
            return -1;
        }

        // Los corrales abiertos pasan al máximo de plantas. Devuelve cuántas plantas sumó.
        public static int LlenarCorrales(GameState s)
        {
            int n = 0;
            for (int c = 0; c < Razas.Count; c++)
                if (s.Plantas(c) > 0 && s.Plantas(c) < Economy.PlantasMax) { n += Economy.PlantasMax - s.Plantas(c); s.plantas[c] = Economy.PlantasMax; }
            return n;
        }

        // ---------- la casa del Gordo ----------
        // Abre con plata ganada en total (Timba.AbreCon): se la anota como ganada, sin dársela.
        public static bool AbrirCasa(GameState s)
        {
            if (s.earned >= Timba.AbreCon) return false;
            s.earned = Timba.AbreCon;
            return true;
        }

        // ---------- las listas del panel ----------
        public static List<string> Herramientas() { var l = new List<string>(); foreach (var t in Economy.Tools) l.Add(t.Key); return l; }
        public static List<string> Mejoras() { var l = new List<string>(); foreach (var u in Economy.Upgrades) l.Add(u.Key); return l; }
        public static List<string> Aspersores() { var l = new List<string>(); for (int c = 0; c < Razas.Count; c++) l.Add(Riego.KeyAspersor(c)); return l; }
        public static List<string> DeLaCueva()
        {
            var l = new List<string>();
            for (int g = 0; g < Macetas.Grupos; g++) l.Add(Macetas.KeyLuz(g));
            for (int g = 0; g < Macetas.Grupos; g++) l.Add(Humedad.KeyVent(g));
            l.Add(Macetas.KeyCarga);
            return l;
        }

        // Todo lo que se compra, menos las cuotas: lo de la chacra y, con la cueva abierta, lo de abajo.
        public static List<string> Compras(GameState s)
        {
            var l = Herramientas(); l.AddRange(Mejoras());
            for (int c = 0; c < Razas.Count; c++) { l.Add(Economy.KeyCorral(c)); l.Add(Economy.KeyPlanta(c)); }
            l.Add(Economy.KeyMayor);
            l.AddRange(Aspersores());
            if (Cueva.Abierta(s)) l.AddRange(DeLaCueva());
            return l;
        }

        // Desbloquea todo: da vueltas por la lista comprando gratis hasta que la tienda no venda nada más
        // (una compra puede destrabar otra: las tijeras, la aspiradora; un corral, el siguiente).
        public static int Todo(GameState s)
        {
            int n = 0; bool algo;
            do
            {
                algo = false;
                foreach (var k in Compras(s))
                {
                    int c = AlMaximo(s, k);
                    if (c > 0) { n += c; algo = true; }
                }
            } while (algo && n < Tope);
            return n;
        }
    }
}
