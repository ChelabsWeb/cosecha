// Prueba automática del .exe: Cosecha.exe -autoshot C:/carpeta
// Arranca sin pausa, hace hablar al Gordo y saca capturas (globo de cerca, subtítulo de lejos). Después cierra.
// Con -autoshot-ui C:/carpeta recorre la interfaz: pausa de inicio, mostrador, indicación de tecla, pausa con X.
// Con -autoshot-corrales C:/carpeta recorre los corrales: vista general, cartel, compra de planta y de corral, paquete a la tolva.
// Con -autoshot-fumar C:/carpeta recorre la fumada (porro, pitada, anillos) y el pegue de cada raza.
// Las pruebas juegan con una partida en blanco y no guardan nada.
using System.Collections;
using UnityEngine;

namespace Cosecha
{
    public sealed class AutoShot : MonoBehaviour
    {
        string dir; bool ui, corrales, fumar;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (args[i] == "-autoshot" || args[i] == "-autoshot-ui" || args[i] == "-autoshot-corrales" || args[i] == "-autoshot-fumar")
                {
                    GameState.NoSave = true; Application.runInBackground = true;
                    var a = new GameObject("AutoShot").AddComponent<AutoShot>();
                    a.dir = i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
                    a.ui = args[i] == "-autoshot-ui"; a.corrales = args[i] == "-autoshot-corrales"; a.fumar = args[i] == "-autoshot-fumar";
                }
        }

        IEnumerator Start()
        {
            yield return null; yield return null;
            var g = Game.I; var gordo = FindAnyObjectByType<Gordo>();
            g.ResetGame();
            if (ui) { yield return RecorrerInterfaz(g, gordo); yield break; }
            if (corrales) { yield return RecorrerCorrales(g, gordo); yield break; }
            if (fumar) { yield return RecorrerFumar(g, gordo); yield break; }
            g.SetPaused(false);
            g.player.Teleport(new Vector3(0.3f, 0, -6.4f), Mathf.PI, 0.05f);
            yield return new WaitForSeconds(1.5f);
            gordo.SayNow("lento");
            yield return new WaitForSeconds(0.9f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, "run_gordo_hablando.png"));
            yield return new WaitForSeconds(1.6f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, "run_gordo_globo.png"));
            yield return new WaitForSeconds(4f);
            g.player.Teleport(new Vector3(-7.8f, 0, 6.85f), 88f * Mathf.Deg2Rad, -0.1f);
            yield return new WaitForSeconds(0.5f);
            gordo.SayNow("lento");
            yield return new WaitForSeconds(2.5f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, "run_subtitulo.png"));
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        IEnumerator RecorrerFumar(Game g, Gordo gordo)
        {
            g.SetPaused(false);
            // mirando el corral 1 con el Gordo de costado
            var q0 = Corrales.Planta(0, 0);
            g.player.Teleport(new Vector3(q0.x, 0, q0.y - 3.2f), 0, -0.12f);
            yield return new WaitForSeconds(1f);
            yield return Shot("fu_0_sin_pegue");

            // la fumada en tiempo real, cuadro a cuadro: armado, tres pitadas y la colilla
            g.FumarYa(1, false);
            var f = g.FumadaActual;
            float[] arma = { 0.14f, 0.42f, 0.62f, 0.9f, 1.18f, 1.32f, 1.45f, 1.75f };
            for (int i = 0; i < arma.Length; i++) { yield return Hasta(() => f.estado != Fumada.Estado.Armando || f.t >= arma[i]); yield return Shot($"fu_1_arma_{i}_{arma[i]:0.00}"); }
            yield return Hasta(() => f.EnLaMano);
            yield return new WaitForSeconds(1.3f);
            yield return Shot("fu_2_en_la_mano");
            float[] pita = { 0.2f, 0.5f, 0.9f, 1.15f, 1.4f, 1.7f };
            for (int n = 0; n < Fumada.Pitadas; n++)
            {
                yield return Hasta(() => f.EnLaMano);
                f.Pitar();
                if (n == 1) for (int i = 0; i < pita.Length; i++) { yield return Hasta(() => f.estado != Fumada.Estado.Pitando || f.t >= pita[i]); yield return Shot($"fu_3_pitada_{i}_{pita[i]:0.00}"); }
                if (n == 1) { yield return Hasta(() => f.EnLaMano); yield return new WaitForSeconds(0.25f); yield return Shot("fu_4_despues_de_pitar"); }
            }
            float[] tira = { 0.08f, 0.2f, 0.32f, 0.45f };
            yield return Hasta(() => f.estado == Fumada.Estado.Tirando);
            for (int i = 0; i < tira.Length; i++) { yield return Hasta(() => f.estado != Fumada.Estado.Tirando || f.t >= tira[i]); yield return Shot($"fu_5_tira_{i}_{tira[i]:0.00}"); }
            yield return new WaitForSeconds(1.2f);
            yield return Shot("fu_6_colilla");
            g.player.Teleport(g.player.transform.position, 0, -0.75f);   // mirar al piso: la colilla humeando
            yield return new WaitForSeconds(0.6f);
            yield return Shot("fu_6_colilla_piso");
            g.PegueYa(-1, 0);
            yield return new WaitForSeconds(2.5f);

            // el pegue de cada raza, entero
            for (int r = 0; r < Razas.Count; r++)
            {
                if (r == 4)
                {   // Abuelo Sigma: mirar al Gordo cabezón (primero sin pegue, para comparar)
                    g.player.Teleport(new Vector3(0.3f, 0, -6.4f), Mathf.PI, 0.05f);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot("fu_7_pegue_4_gordo_antes");
                }
                else g.player.Teleport(new Vector3(q0.x, 0, q0.y - 3.2f), 0, -0.12f);
                g.PegueYa(r, Fumar.Duracion / 2);
                yield return new WaitForSeconds(r == 2 ? 2.2f : 0.9f);
                yield return Shot($"fu_7_pegue_{r}_{Razas.Keys[r]}");
                g.PegueYa(-1, 0);
                yield return new WaitForSeconds(0.3f);
            }
            Debug.Log("[Cosecha] autoshot-fumar listo");
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        static IEnumerator Hasta(System.Func<bool> cond, float max = 8f)
        {
            float t0 = Time.time;
            while (!cond() && Time.time - t0 < max) yield return null;
        }

        // Captura sincrónica al final del cuadro: la foto muestra exactamente el estado de ese momento.
        IEnumerator Shot(string name)
        {
            yield return null; yield return null;
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Destroy(tex);
        }

        IEnumerator RecorrerCorrales(Game g, Gordo gordo)
        {
            gordo.enabled = false;
            g.SetPaused(false);
            // 1) partida nueva: solo el corral 1 con 8 plantas, el resto cerrado
            g.player.Teleport(new Vector3(0.2f, 0, -3.5f), 0, -0.12f);
            yield return new WaitForSeconds(1.2f);
            yield return Shot("corrales_1_inicio");

            // 2) frente al cartel del corral 1: la indicación ofrece una planta nueva
            var q = Corrales.Cartel(0);
            g.player.Teleport(new Vector3(q.x + 2.0f, 0, q.y - 0.6f), -75f * Mathf.Deg2Rad, -0.1f);   // desde el camino, de frente al cartel
            g.S.money = 20;
            yield return new WaitForSeconds(0.8f);
            yield return Shot("corrales_2_cartel");
            g.Buy(Economy.OfertaCartel(g.S, 0)); g.Buy(Economy.OfertaCartel(g.S, 0));
            yield return new WaitForSeconds(0.6f);
            yield return Shot("corrales_3_plantas_nuevas");

            // 3) abrir el corral 2: la tranquera gira
            q = Corrales.Cartel(1);
            g.player.Teleport(new Vector3(q.x - 2.0f, 0, q.y - 0.6f), 75f * Mathf.Deg2Rad, -0.1f);
            g.S.money = 120;
            yield return new WaitForSeconds(0.8f);
            yield return Shot("corrales_4_cartel_cerrado");
            g.Buy(Economy.OfertaCartel(g.S, 1));
            var t = Corrales.Tranquera(1);
            g.player.Teleport(new Vector3(t.x - 1.3f, 0, t.y - 2.6f), 35f * Mathf.Deg2Rad, -0.15f);
            yield return new WaitForSeconds(0.35f);
            yield return Shot("corrales_5_tranquera_abriendo");
            yield return new WaitForSeconds(1.4f);
            yield return Shot("corrales_6_corral_abierto");

            // 4) a mitad de la chacra: cuatro corrales abiertos, vista desde el camino
            for (int c = 0; c < 4; c++) g.S.plantas[c] = c < 2 ? 16 : 10;
            g.field.Sync(g.S, false); g.corrales.Sync(g.S, false);
            g.player.Teleport(new Vector3(0, 0, 0.5f), 0, -0.2f);
            yield return new WaitForSeconds(1f);
            yield return Shot("corrales_7_mitad");
            g.player.Teleport(new Vector3(0, 0, 23.5f), Mathf.PI, -0.25f);
            yield return new WaitForSeconds(1f);
            yield return Shot("corrales_8_desde_el_fondo");

            // 6) el mostrador con la venta por mayor (escalón bolsita comprado)
            g.S.mayor = 2; g.S.money = 3000; g.S.Give("guantes"); g.S.Give("bolso"); g.S.Give("tijeras"); g.S.Give("aspi");
            g.player.Teleport(new Vector3(0.3f, 0, -6.4f), Mathf.PI, 0.05f);
            g.OpenShop(true); g.hud.RefreshShop();
            yield return new WaitForSeconds(0.8f);
            yield return Shot("corrales_9_mostrador");
            Debug.Log($"[Cosecha] autoshot-corrales: plantas={string.Join(",", g.S.plantas)} visibles={g.field.plants.Count} junta={Economy.Junta(g.S)} plata={g.S.money}");
            Application.Quit();
        }

        IEnumerator RecorrerInterfaz(Game g, Gordo gordo)
        {
            gordo.enabled = false;                       // que no tape las capturas con globos
            g.SetPaused(true);
            yield return new WaitForSeconds(1f);
            yield return Shot("ui_1_pausa_inicio");

            g.SetPaused(false);
            g.player.Teleport(new Vector3(0.3f, 0, -6.4f), Mathf.PI, 0.05f);
            yield return new WaitForSeconds(1.2f);
            yield return Shot("ui_2_prompt_mostrador");

            g.S.money = 32; g.S.time = 90;
            g.OpenShop(true);
            yield return new WaitForSeconds(0.8f);
            yield return Shot("ui_3_mostrador_mano");

            g.S.Give("guantes"); g.S.Give("bolso"); g.S.Give("tijeras"); g.S.SetLv("filo", 4); g.S.SetLv("zap", 1);
            g.S.money = 75;
            g.hud.RefreshShop();
            yield return new WaitForSeconds(0.8f);
            yield return Shot("ui_4_mostrador_tijeras");

            // pestañas del mostrador y la pantalla de raza nueva
            g.hud.SetTab(Pestana.Razas);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("ui_4b_mostrador_razas");
            g.S.mayor = 1; g.hud.SetTab(Pestana.Venta); g.hud.RefreshShop();
            yield return new WaitForSeconds(0.5f);
            yield return Shot("ui_4c_mostrador_venta");
            g.S.money = 1200; g.Buy(Economy.KeyCorral(1));
            yield return new WaitForSeconds(0.6f);
            yield return Shot("ui_4d_raza_nueva");
            g.CloseNuevaRaza(); g.hud.SetTab(Pestana.Razas);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("ui_4e_mostrador_razas_abierta");
            // timba: la pestaña aparece con la plata ganada; un 20 y un 1
            g.S.earned = 1000; g.S.money = 400; g.hud.SetTab(Pestana.Timba); g.hud.RefreshShop();
            yield return new WaitForSeconds(0.5f);
            yield return Shot("ui_4f_timba");
            g.TimbaYa(20, 50);
            yield return new WaitForSeconds(0.25f);
            yield return Shot("ui_4g_timba_critico");
            g.TimbaYa(1, 50);
            yield return new WaitForSeconds(0.25f);
            yield return Shot("ui_4h_timba_pifia");
            g.Timbear(10);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("ui_4i_timba_rodando");
            yield return new WaitForSeconds(1.4f);
            g.hud.SetTab(Pestana.Herramientas);

            g.Escape();        // Esc con el mostrador abierto: lo cierra
            yield return new WaitForSeconds(0.5f);
            yield return Shot("ui_5_esc_cierra");

            g.Escape();        // Esc sin paneles: abre la pausa (con X)
            yield return new WaitForSeconds(0.8f);
            yield return Shot("ui_6_pausa_con_x");

            // anillos de rebrote: plantas del corral 1 a medio crecer, vistas desde el camino
            g.SetPaused(false);
            var pl = g.field.plants;
            for (int i = 0; i < pl.Count && i < 8; i++) { pl[i].g = 0.08f + 0.11f * i; pl[i].res = null; }
            var q0 = Corrales.Planta(0, 0);
            g.player.Teleport(new Vector3(q0.x, 0, q0.y - 3.2f), 0, -0.18f);
            yield return new WaitForSeconds(0.6f);
            yield return Shot("ui_7_rebrote");

            // cobro con jugo: venta por mayor (×1,5) con el tanque mezclado
            g.S.mayor = 2; g.S.money = 940; g.S.bag = 0; g.TankAdd(0, 9); g.TankAdd(1, 7); g.TankAdd(2, 5);
            // de frente a la tolva, a 3,5 m del lado del mostrador, para que entre el monto con el ×1,5
            var sale = g.hopperMouth.position + Vector3.up * 0.9f;
            var away = g.shopSpot.position - g.hopperMouth.position; away.y = 0;
            var spot = g.hopperMouth.position + away.normalized * 3.5f; spot.y = 0;
            g.player.Teleport(spot, 0, 0);
            yield return null;
            var aim = sale - g.player.cam.transform.position;
            g.player.Teleport(spot, Mathf.Atan2(aim.x, aim.z), Mathf.Atan2(aim.y, new Vector2(aim.x, aim.z).magnitude) - 0.08f);
            yield return new WaitForSeconds(0.5f);
            g.S.money += 144; g.hud.SaleFloat(sale, 144);
            yield return new WaitForSeconds(0.08f);
            yield return Shot("ui_8_cobro");
            Debug.Log($"[Cosecha] autoshot-ui: pausa={g.Paused} mostrador={g.ShopOpen}");
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }
    }
}
