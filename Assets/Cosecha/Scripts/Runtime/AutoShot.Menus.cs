// Las capturas de los menús «el local» (28/12): con -autoshot-menus C:/carpeta recorre el inicio, la pausa, los cinco
// locales en sus estados (sin plata, a media partida, elegido, trabado, recién comprado, completo), la libreta, la timba,
// la raza nueva, opciones, admin y tablero, y los principales con la interfaz en sus tres tamaños. No guarda nada.
// De paso prueba lo que se puede probar sin mouse: elegir, comprar, la libreta con Esc y que la cámara vuelva a los ojos.
using System.Collections;
using UnityEngine;

namespace Cosecha
{
    public sealed partial class AutoShot
    {
        bool modoMenus;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstalarMenus()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (args[i] == "-autoshot-menus")
                {
                    GameState.NoSave = true; Opciones.Actual = new Opciones(); Application.runInBackground = true;
                    var a = new GameObject("AutoShot").AddComponent<AutoShot>();
                    a.dir = i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
                    a.modoMenus = true;
                }
        }

        IEnumerator RecorrerMenus(Game g)
        {
            System.IO.Directory.CreateDirectory(dir);
            var S = g.S; var pl = g.player; var hud = g.hud; int n = 0;
            void Mal(string que) => Debug.LogError("[Cosecha] RECORRIDO ROTO: " + que);
            IEnumerator Foto(string nombre, float antes = 0.6f)
            {
                yield return new WaitForSecondsRealtime(antes);
                yield return Shot($"menu_{++n:00}_{nombre}");
                Debug.Log($"[Cosecha] autoshot-menus: {n:00} {nombre} · lienzo {hud.Lienzo.x:0}×{hud.Lienzo.y:0}");
            }
            g.SetPaused(true);
            yield return Foto("inicio", 1.2f);
            g.SetPaused(false);
            pl.Teleport(new Vector3(0.9f, 0, -6.2f), Mathf.PI + 0.3f, 0.05f);
            S.money = 3; S.time = 60;
            g.AbrirLocal(Local.Ferreteria); yield return Foto("ferreteria_primera_vez", 0.9f);
            g.OpenShop(true); yield return Foto("club_sin_plata", 0.9f);
            g.OpenShop(false);

            // a media partida
            g.SaltearTutorial();
            foreach (var k in new[] { "guantes", "bolso", "tijeras", "aspi", Riego.Item }) S.Give(k);
            for (int c = 1; c < 4; c++) S.plantas[c] = Economy.PlantasNuevo;
            S.SetLv("moch", 3); S.SetLv("zap", 2); S.SetLv("tij", 8); S.SetLv("emp", 1); S.cuotas = 2; S.mayor = 1; S.multa = 90; S.earned = Timba.AbreCon + 100; S.papel = 1;
            S.money = 9000;
            g.field.Sync(S, false); g.corrales?.Sync(S, false); g.cuadrilla.Sync(g, true); g.viewModel?.SwitchTool(g.Tool);
            g.SetPaused(true); yield return Foto("pausa", 0.8f); g.SetPaused(false);
            g.OpenShop(true); yield return Foto("club", 1.0f);
            hud.Elegir("mayor4"); yield return Foto("club_trabado", 0.3f);
            hud.Elegir("tost"); yield return Foto("club_elegido", 0.3f);
            float antes = S.money; hud.ComprarElegido();
            if (S.Lv("tost") != 1 || S.money >= antes) Mal("el botón no compró el tostadero");
            yield return Foto("club_recien_comprado", 0.4f);
            hud.VerLibreta(true); yield return Foto("libreta", 0.4f);
            int cuotas = S.cuotas; hud.ComprarElegido();
            if (S.cuotas != cuotas + 1) Mal("la libreta no pagó la cuota");
            yield return Foto("libreta_pagada", 0.4f);
            g.Escape();
            if (hud.LibretaAbierta || !g.ShopOpen) Mal("Esc tenía que cerrar solo la libreta");
            S.money = 9000; hud.SetTab(Pestana.Timba); yield return Foto("timba", 0.5f);
            g.TimbaYa(20, 50); yield return Foto("timba_veinte", 0.4f);
            foreach (var l in Pueblo.Nuevos) { S.money = 9000; g.AbrirLocal(l); yield return Foto(l.ToString().ToLowerInvariant(), 0.9f); if (hud.VidrieraSobra > 1f) Mal($"en {l} no entra todo: sobran {hud.VidrieraSobra:0} px"); }
            g.AbrirLocal(Local.Ferreteria); S.money = 9000; hud.RefreshShop();
            hud.Elegir("boq"); hud.ComprarElegido();
            if (!S.Has("boq")) Mal("no compró la boquilla");
            yield return Foto("ferreteria_recien_comprada", 0.5f);
            hud.Elegir("tij"); yield return Foto("ferreteria_completo", 0.3f);
            hud.ShopAlFinal(); yield return Foto("ferreteria_abajo", 0.3f);
            S.money = 1898980000f; hud.RefreshShop(); hud.Elegir(Economy.Ciclon); yield return Foto("ferreteria_millones", 0.4f);
            g.AbrirLocal(Local.Vivero); hud.Elegir("raza4"); hud.ComprarElegido();
            yield return Foto("raza_nueva", 0.8f);
            if (!g.NuevaRazaOpen) Mal("comprar un corral no abrió la raza nueva");
            g.CloseNuevaRaza(); yield return Foto("vivero_abierto", 0.4f);
            // con casi todo comprado queda lugar de sobra
            foreach (var k in Economy.HerrOrder) if (Economy.Tool(k) != null) S.Give(k);
            foreach (var k in new[] { Vehiculos.Bici, Vehiculos.Cuatri, Acoplado.Item, Dron.Item }) S.Give(k);
            g.AbrirLocal(Local.Taller); yield return Foto("taller_vacio", 0.5f);
            g.OpenShop(false); yield return new WaitForSeconds(0.7f);
            if (g.MirandoLocal || pl.arriba > 0.001f) Mal("la cámara no volvió a los ojos");
            yield return Foto("vuelta_al_juego", 0.2f);

            g.SetPaused(true); g.OpenOpciones(true);
            for (int t = 0; t < 5; t++) { hud.OpcionesTab(t); yield return Foto("opciones_" + t, 0.4f); }
            g.OpenOpciones(false); g.SetPaused(false);
            g.OpenAdmin(true); yield return Foto("admin", 0.6f); g.OpenAdmin(false);
            S.cuotas = Deuda.Cuotas;
            g.OpenTablero(true); yield return Foto("tablero", 0.8f); hud.ShopAlFinal(); yield return Foto("tablero_abajo", 0.4f); g.OpenTablero(false);
            S.cuotas = 3; S.money = 9000;
            foreach (var k in Economy.HerrOrder) S.tools.Remove(k);
            S.Give("tijeras"); S.Give(Cotorras.Gomera);
            for (int paso = 1; paso < Ajustes.Tamanos.Length; paso++)
            {
                int p = paso; string pct = Mathf.RoundToInt(Ajustes.Tamanos[p] * 100f).ToString();
                g.Ajustar(o => o.interfaz = p); yield return null; yield return null;
                g.OpenShop(true); yield return Foto(pct + "_club", 0.9f);
                hud.VerLibreta(true); yield return Foto(pct + "_libreta", 0.4f);
                g.AbrirLocal(Local.Ferreteria); yield return Foto(pct + "_ferreteria", 0.9f);
                g.AbrirLocal(Local.Vivero); yield return Foto(pct + "_vivero", 0.9f);
                g.OpenShop(false); g.SetPaused(true); yield return Foto(pct + "_pausa", 0.5f);
                g.OpenOpciones(true); hud.OpcionesTab(Hud.OpControles); yield return Foto(pct + "_opciones", 0.4f);
                g.OpenOpciones(false); g.SetPaused(false);
                g.ShowNuevaRaza(2); yield return Foto(pct + "_raza_nueva", 0.4f); g.CloseNuevaRaza();
            }
            Debug.Log($"[Cosecha] autoshot-menus: listo, {n} capturas en {dir}");
            Application.Quit();
        }
    }
}
