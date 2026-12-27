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

        // ---------- las metas de cogollos ----------
        // Lo vendido pasa a ser justo lo que pide la próxima meta (Metas.cs).
        public static bool Meta(GameState s)
        {
            if (Metas.Todas(s)) return false;
            s.sold = Mathf.Max(s.sold, Metas.Proxima(s));
            return true;
        }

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

        // ---------- el papel de armar ----------
        // El Gordo lo tira a los tres minutos de partida (Fumar.PapelEn): acá, ya.
        public static bool Papel(GameState s)
        {
            if (s.papel > 0) return false;
            s.papel = 1;
            return true;
        }

        // ---------- la cuadrilla ----------
        public static bool RitmoFalta(GameState s)
        {
            for (int i = 0; i < Peones.Cuantos(s); i++) if (Peones.Ritmo(s, i) < Peones.RitmoMax) return true;
            return false;
        }

        // El ritmo de cada contratado, hasta el tope, sin cobrarlo. Devuelve cuántos niveles subió.
        public static int RitmoAlMaximo(GameState s)
        {
            int n = 0; float antes = s.money;
            for (int i = 0; i < Peones.Cuantos(s); i++)
                while (Peones.Ritmo(s, i) < Peones.RitmoMax)
                {
                    s.money = Mathf.Max(antes, Peones.CostoRitmo(s, i));
                    if (!Peones.MejorarRitmo(s, i)) break;
                    n++;
                }
            s.money = antes;
            return n;
        }

        // ---------- lo que llega solo con el tiempo ----------
        // Un encargo del Gordo ya, sin esperar el reloj. Solo con la deuda en pie y sin otro en curso (Encargos.Activos).
        public static bool Encargo(GameState s, float r01) => Encargos.Activos(s) && !Encargos.Hay(s) && Encargos.Nuevo(s, r01) >= 0;

        // Un pedido en el pizarrón del rancho, sin dormir. Pide un grupo de macetas prendido (Rancho.Abierto).
        public static bool Pedido(GameState s, float r01) => Rancho.Abierto(s) && !Rancho.Hay(s) && Rancho.Nuevo(s, r01) >= 0;

        // El medidor de humedad al tope en los grupos prendidos, para ver el moho aunque tengan ventilación.
        // Devuelve cuántos grupos mojó.
        public static int Humedecer(GameState s)
        {
            int n = 0;
            for (int g = 0; g < Macetas.Grupos; g++)
                if (Macetas.Activa(s, g)) { Humedad.Llenar(s, g); n++; }
            return n;
        }

        // ---------- las listas del panel ----------
        public static List<string> Herramientas() { var l = new List<string>(); foreach (var t in Economy.Tools) l.Add(t.Key); return l; }
        public static List<string> Mejoras() { var l = new List<string>(); foreach (var u in Economy.Upgrades) l.Add(u.Key); return l; }
        public static List<string> Aspersores() { var l = new List<string>(); for (int c = 0; c < Razas.Count; c++) l.Add(Riego.KeyAspersor(c)); return l; }
        public static List<string> DeLaCueva()
        {
            var l = new List<string>();
            for (int i = 1; i < Razas.Cueva; i++) l.Add(Macetas.KeySemilla(i));   // las razas de cueva (la primera viene sola)
            for (int g = 0; g < Macetas.Grupos; g++) l.Add(Macetas.KeyLuz(g));
            for (int g = 0; g < Macetas.Grupos; g++) l.Add(Humedad.KeyVent(g));
            l.Add(Macetas.KeyCarga);
            return l;
        }

        // Línea hongos: la parada de abajo del montacargas y todo lo del tablero de la galería.
        public static List<string> DeLosHongos() { var l = new List<string> { Macetas.KeyNivel }; l.AddRange(Hongos.Compras); return l; }

        // Todo lo que se compra, menos las cuotas: lo de la chacra y, con la cueva abierta, lo de abajo.
        public static List<string> Compras(GameState s)
        {
            var l = Herramientas(); l.AddRange(Mejoras());
            for (int c = 0; c < Razas.Count; c++) { l.Add(Economy.KeyCorral(c)); l.Add(Economy.KeyPlanta(c)); }
            l.Add(Economy.KeyMayor);
            l.AddRange(Aspersores());
            if (Cueva.Abierta(s)) { l.AddRange(DeLaCueva()); l.AddRange(DeLosHongos()); }
            return l;
        }

        // Línea chacra, vuelta 2: la tierra de cada corral abierto, curtida al tope. Devuelve cuántos corrales cambió.
        public static int Curtir(GameState s)
        {
            int n = 0;
            for (int c = 0; c < Razas.Count; c++) if (s.Plantas(c) > 0 && Barrido.CurtirA(s, c, Barrido.CurtidoMax)) n++;
            return n;
        }

        public static string CurtidoResumen(GameState s)
        {
            var l = new List<string>();
            for (int c = 0; c < Razas.Count; c++) if (s.Plantas(c) > 0) l.Add(Barrido.CurtidoNivel(s, c).ToString());
            return (l.Count == 1 ? "nivel " : "niveles ") + string.Join("·", l);
        }

        // El juego entero de un toque: da la deuda por saldada (eso abre la cueva), abre la casa del Gordo y compra
        // todo, arriba y abajo. Devuelve cuántas cosas cambió.
        public static int TodoElJuego(GameState s)
        {
            int n = Saldar(s);
            if (AbrirCasa(s)) n++;
            n += Todo(s);
            return n + Macetas.Repartir(s);   // una raza de cueva distinta en cada grupo, para verlas todas
        }

        // Desbloquea la chacra (y la cueva, si ya está abierta): da vueltas por la lista comprando gratis hasta que la tienda no venda nada más
        // (una compra puede destrabar otra: las tijeras, la aspiradora; un corral, el siguiente). Al final, lo que
        // no pasa por el mostrador: el ritmo de cada empleado y el papel de armar.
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
            n += RitmoAlMaximo(s);
            if (Papel(s)) n++;
            n += Curtir(s);
            return n;
        }
    }
}
