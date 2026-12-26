// Línea hud (25/12): las capturas de la interfaz, para mirarlas a 1920 × 1080 y a 1366 × 768 contra las maquetas.
// Con -autoshot-hud C:/carpeta recorre el HUD en la chacra (vacío, a medias, casi lleno, lleno, la plata en millones y
// en miles de millones, la cuota corriendo, por vencer y vencida con encargo, pegue y power ups, la cuadrilla), el cartel
// de un corral sin plata y con plata, el mostrador (sin plata, con plata, razas bloqueadas, venta, timba, raza nueva),
// la pausa, las opciones, el admin, la cueva (humedad, pedido, tablero), los hongos (canasta vacía y llena) y las dos
// mesas de la casa. Juega con una partida en blanco y no guarda nada.
using System.Collections;
using UnityEngine;

namespace Cosecha
{
    public sealed partial class AutoShot
    {
        bool modoHud;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstalarHud()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (args[i] == "-autoshot-hud")
                {
                    GameState.NoSave = true; Opciones.Actual = new Opciones(); Application.runInBackground = true;
                    var a = new GameObject("AutoShot").AddComponent<AutoShot>();
                    a.dir = i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
                    a.modoHud = true;
                }
        }

        IEnumerator RecorrerHud(Game g)
        {
            System.IO.Directory.CreateDirectory(dir);
            foreach (var x in FindObjectsByType<Gordo>(FindObjectsSortMode.None)) if (x.puesto == Puesto.Mostrador) x.enabled = false;   // que no tape con globos
            var S = g.S; var pl = g.player;
            int n = 0;
            // espera, se asegura de que el juego no quedó en pausa por perder el foco y saca la foto numerada
            IEnumerator Foto(string nombre, float antes = 0.7f, bool enPausa = false)
            {
                if (!enPausa && g.Paused) g.SetPaused(false);
                yield return new WaitForSecondsRealtime(antes);
                yield return Shot($"hud_{++n:00}_{nombre}");
                Debug.Log($"[Cosecha] autoshot-hud: {n:00} {nombre} · plata {S.money:0} · bag {S.bag}/{Economy.Capacity(S)} · {Screen.width}×{Screen.height}");
            }
            void Mirar(Vector3 desde, Vector3 hacia)
            {
                var d = hacia - (desde + Vector3.up * pl.eyeHeight);
                pl.Teleport(desde, Mathf.Atan2(d.x, d.z), Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude));
            }
            void Campo() => pl.Teleport(new Vector3(0.2f, 0, -3.5f), 0, -0.12f);
            void Llenar(float parte) { g.AdminTanqueA(parte); }

            // ───────── la chacra ─────────
            g.SetPaused(false);
            Campo();
            yield return Foto("campo_nuevo_vacio", 1.4f);
            g.TankAdd(0, HudLogic.Cuantos(Economy.Capacity(S), 0.5f));
            yield return Foto("campo_nuevo_a_medias");
            Llenar(1f);
            yield return Foto("campo_nuevo_lleno");
            g.VaciarTanque();

            // a media partida: herramientas, bolso grande, cuatro empleados y la cuota corriendo
            g.SaltearTutorial();
            foreach (var t in new[] { "guantes", "bolso", "tijeras", "aspi" }) S.Give(t);
            S.SetLv("moch", 6); S.plantas[1] = 12; S.plantas[2] = 8; S.earned = Timba.AbreCon + 100; S.papel = 1;
            S.SetLv("emp", 4);
            g.field.Sync(S, false); g.corrales?.Sync(S, false); g.cuadrilla.Sync(g, true); g.viewModel?.SwitchTool(g.Tool);
            S.money = 12480;
            yield return new WaitForSeconds(4.5f);   // que se vayan los avisos
            g.TankAdd(0, HudLogic.Cuantos(Economy.Capacity(S), 0.3f)); g.TankAdd(1, HudLogic.Cuantos(Economy.Capacity(S), 0.2f)); g.TankAdd(2, HudLogic.Cuantos(Economy.Capacity(S), 0.15f));
            yield return Foto("campo_medio");
            Llenar(HudLogic.CasiLleno);
            yield return Foto("campo_casi_lleno");
            Llenar(1f);
            yield return Foto("campo_lleno");
            g.AdminPlataJusta(Game.AdminPlatas[0]);
            yield return Foto("plata_millones", 1.6f);
            g.AdminPlataJusta(Game.AdminPlatas[1]);
            yield return Foto("plata_miles_de_millones", 1.6f);
            g.AdminPlataJusta(250000000000f);
            yield return Foto("plata_tope", 1.6f);
            g.AdminPlataJusta(0);
            yield return Foto("sin_plata", 0.6f);
            g.AdminPlataJusta(12480);

            // la cuota: por vencer (último minuto) y vencida, con un encargo encima
            Llenar(0.4f);
            g.AdminPlazo(45);
            yield return Foto("cuota_por_vencer");
            g.AdminPlazo(0); g.AdminEncargo();
            yield return Foto("cuota_vencida_y_encargo", 5f);
            // pegue y los dos power ups a la vez
            g.PegueYa(0, 40);
            g.AdminHallazgo(Hallazgo.Copo); g.ComerHallazgo();
            g.AdminHallazgo(Hallazgo.Barra); g.ComerHallazgo();
            yield return Foto("pegue_y_power_ups", 4.5f);
            // los avisos de arriba bajan si los estados llegan hasta ellos (con la plata larga y un aviso de dos renglones)
            g.AdminPlataJusta(Game.AdminPlatas[1]);
            g.hud.Toast("Aviso de prueba: este cartel largo no tiene que encimarse con los estados que van al lado de la plata.", 5f);
            yield return Foto("estados_y_aviso", 1.6f);
            g.AdminPlataJusta(12480);
            g.ToggleCuadrilla();
            yield return Foto("cuadrilla_abierta", 0.9f);
            g.ToggleCuadrilla();

            // el cartel de un corral: sin plata y con plata
            var q = Corrales.Cartel(0);
            pl.Teleport(new Vector3(q.x + 2.0f, 0, q.y - 0.6f), -75f * Mathf.Deg2Rad, -0.1f);
            S.money = 3;
            yield return Foto("cartel_sin_plata", 1.0f);
            S.money = 12480;
            yield return Foto("cartel_con_plata", 0.8f);
            q = Corrales.Cartel(3);
            pl.Teleport(new Vector3(q.x - 2.0f, 0, q.y - 0.6f), 75f * Mathf.Deg2Rad, -0.1f);
            yield return Foto("cartel_corral_cerrado", 1.0f);

            // ───────── el mostrador ─────────
            pl.Teleport(new Vector3(0.3f, 0, -6.4f), Mathf.PI, 0.05f);
            yield return Foto("indicacion_mostrador", 1.0f);
            S.money = 0;
            g.OpenShop(true);
            yield return Foto("mostrador_sin_plata", 0.9f);
            S.money = 12480; g.hud.RefreshShop();
            yield return Foto("mostrador_con_plata", 0.7f);
            g.hud.ShopAlFinal();
            yield return Foto("mostrador_abajo", 0.6f);
            g.hud.SetTab(Pestana.Razas);
            yield return Foto("mostrador_razas_bloqueadas", 0.6f);
            g.hud.SetTab(Pestana.Venta);
            yield return Foto("mostrador_venta", 0.6f);
            g.hud.SetTab(Pestana.Timba);
            yield return Foto("mostrador_timba", 0.6f);
            g.TimbaYa(20, 50);
            yield return Foto("mostrador_timba_veinte", 0.4f);
            S.money = 1898980000f; g.hud.SetTab(Pestana.Herramientas); g.hud.RefreshShop();
            yield return Foto("mostrador_miles_de_millones", 0.7f);
            S.money = 12480; g.Buy(Economy.KeyCorral(3));
            yield return Foto("raza_nueva", 0.8f);
            g.CloseNuevaRaza();
            g.OpenShop(false);

            // ───────── pausa, opciones y admin ─────────
            Campo();
            g.SetPaused(true);
            yield return Foto("pausa", 0.8f, true);
            g.OpenOpciones(true);
            string[] pestanas = { "juego", "sonido", "pantalla", "controles", "accesibilidad" };
            for (int t = 0; t < pestanas.Length; t++) { g.hud.OpcionesTab(t); yield return Foto("opciones_" + pestanas[t], 0.5f, true); }
            // todo cambiado: cada fila tiene que mostrar el valor nuevo
            g.Ajustar(o =>
            {
                o.volGeneral = 0.6f; o.volMusica = 0.25f; o.volEfectos = 0f; o.sensibilidad = 1.7f; o.invertirY = true; o.fov = 90f;
                o.calidad = Ajustes.Liviana; o.formas = true; o.menosMovimiento = true; o.alternar = true; o.interfaz = 0;
            });
            for (int t = 1; t < pestanas.Length; t++) { g.hud.OpcionesTab(t); yield return Foto("opciones_" + pestanas[t] + "_cambiado", 0.4f, true); }
            g.OpenOpciones(false); g.SetPaused(false);
            // jugando con eso puesto: campo de visión de 90 y las siglas en el tanque (tres razas mezcladas)
            g.VaciarTanque(); g.TankAdd(0, 150); g.TankAdd(1, 110); g.TankAdd(2, 60);
            yield return Foto("campo_fov_90_y_siglas", 0.9f);
            Debug.Log($"[Cosecha] autoshot-hud: opciones · fov {pl.cam.fieldOfView:0.0} · volumen general {AudioListener.volume:0.00} · sensibilidad {Ajustes.Sens(Opciones.Actual.sensibilidad):0.0}");
            // la interfaz en sus tres tamaños: el HUD, el mostrador, la pausa y las opciones
            for (int paso = 0; paso < Ajustes.Tamanos.Length; paso++)
            {
                int p = paso; string pct = Mathf.RoundToInt(Ajustes.Tamanos[p] * 100f).ToString();
                g.Ajustar(o => o.interfaz = p);
                yield return null; yield return null;
                Debug.Log($"[Cosecha] autoshot-hud: interfaz {pct} % · lienzo {g.hud.Lienzo.x:0}×{g.hud.Lienzo.y:0}");
                yield return Foto("interfaz_" + pct + "_hud", 0.6f);
                g.OpenShop(true);
                yield return Foto("interfaz_" + pct + "_mostrador", 0.8f);
                g.OpenShop(false);
                g.SetPaused(true);
                yield return Foto("interfaz_" + pct + "_pausa", 0.6f, true);
                g.OpenOpciones(true); g.hud.OpcionesTab(Hud.OpControles);
                yield return Foto("interfaz_" + pct + "_opciones", 0.5f, true);
                g.OpenOpciones(false); g.SetPaused(false);
            }
            // de vuelta a lo de fábrica: lo que sigue se saca con el tamaño que le toca a esta pantalla
            Opciones.Actual = new Opciones(); g.Ajustar(null); g.VaciarTanque(); g.hud.OpcionesTab(Hud.OpJuego);
            yield return null; yield return null;
            g.OpenAdmin(true);
            yield return Foto("admin", 0.7f);
            g.hud.AdminBajar(100000);
            yield return null; yield return null;
            g.hud.AdminIrAInterfaz();
            yield return Foto("admin_interfaz", 0.5f);
            g.OpenAdmin(false);

            // ───────── la cueva: humedad, pedido, tablero; y abajo, la canasta ─────────
            var cv = g.cueva; var hv = g.hongos;
            if (cv)
            {
                g.AdminTodoElJuego(); S = g.S;
                S.money = 30000000;
                var c0 = cv.Centro;
                Mirar(c0 + new Vector3(0.3f, 0.05f, 2.0f), c0 + new Vector3(0, 0.6f, 0));
                yield return Foto("trampilla_indicacion", 1.2f);
                g.Trampilla();
                float t0 = Time.time;
                while ((!g.EnCueva || g.Montado) && Time.time - t0 < 16f) yield return null;
                yield return Foto("cueva_llegada", 1.0f);
                // parado entre las macetas, mirando al grupo 2 (para las marcas de humedad)
                Vector3 Grupo(int gr) { var m = Vector3.zero; int k = 0; foreach (var p in g.field.cueva) if (Macetas.Grupo(p.maceta) == gr) { m += p.root.position; k++; } return k > 0 ? m / k : c0; }
                Vector3 g0 = Grupo(0), g1 = Grupo(1);
                Vector3 entre = g0 + (g0 - g1).normalized * 5f; entre.y = cv.PisoEn(entre.x, entre.z) + 0.05f;
                Mirar(entre, g1 + Vector3.up * 0.8f);
                yield return Foto("cueva_sin_problemas", 0.8f);
                S.humedad[1] = Humedad.Umbral * 0.93f;
                yield return Foto("cueva_un_grupo_casi_moho", 0.8f);
                g.AdminPedido();
                yield return Foto("cueva_pedido", 4.5f);
                g.AdminHumedad();
                yield return Foto("cueva_humedad_al_tope", 1.2f);
                Llenar(1f);
                yield return Foto("cueva_tanque_lleno", 0.6f);
                if (cv.tableroSpot)
                {
                    var tab = cv.tableroSpot.position;
                    pl.Teleport(new Vector3(tab.x, cv.PisoEn(tab.x, tab.z) + 0.05f, tab.z), pl.yaw, 0);
                    yield return Foto("tablero_indicacion", 0.8f);
                    g.OpenTablero(true);
                    yield return Foto("tablero", 0.9f);
                    g.hud.ShopAlFinal();
                    yield return Foto("tablero_abajo", 0.6f);
                    g.OpenTablero(false);
                }
                if (hv && Cueva.HongosAbiertos(S))
                {
                    pl.Teleport(new Vector3(c0.x + 4, hv.PisoY + 0.05f, c0.z + 8), 0.4f, -0.1f);
                    yield return Foto("hongos_canasta_vacia", 1.4f);
                    g.AdminCanastaLlena();
                    yield return Foto("hongos_canasta_llena", 0.8f);
                    yield return Foto("hongos_canasta_llena_sin_aviso", 4.5f);
                    // todo lo pendiente a la vez: la columna no pasa de cinco piezas
                    g.AdminTodoPendiente();
                    yield return Foto("todo_pendiente_galeria", 5.5f);
                    Mirar(entre, g1 + Vector3.up * 0.8f);
                    yield return Foto("todo_pendiente_macetas", 1.2f);
                }
            }
            else Debug.LogWarning("[Cosecha] autoshot-hud: no hay cueva, se saltea");

            // ───────── la casa: los dados del primo y el blackjack ─────────
            var casa = g.casa;
            if (casa && casa.silla && casa.bj && casa.sillaBJ)
            {
                Campo();
                yield return new WaitForSeconds(0.6f);
                S = g.S; S.money = 60000;
                g.EntrarCasa();
                yield return new WaitForSeconds(2 * Casa.Fundido + 1.2f);
                g.Sentarse();
                yield return Foto("brujo_sentado", 1.8f);
                g.ElegirModo(Modo.Ventaja);
                g.BrujoYa(Modo.Ventaja, 17, 4, 11, 50);
                yield return Foto("brujo_resultado", 1.0f);
                g.Levantarse();
                yield return new WaitForSeconds(0.6f);
                g.SentarseBJ();
                yield return Foto("blackjack_apuesta", 2.2f * Casa.Fundido + 1.6f);
                g.BjFicha(2); yield return new WaitForSeconds(0.25f);
                g.BjFicha(1); yield return new WaitForSeconds(0.25f);
                yield return Foto("blackjack_armada", 0.9f);
                g.BjCargar(new[] { new Carta(8, 0), new Carta(6, 1), new Carta(8, 2), new Carta(10, 3), new Carta(3, 1), new Carta(10, 0), new Carta(10, 2), new Carta(9, 3) });
                g.BjRepartir(); yield return Quieta(g);
                yield return Foto("blackjack_tu_mano", 0.4f);
                g.BjPlantarse();
                yield return Resultado(g);
                yield return Foto("blackjack_resultado", 0.9f);
                yield return Listo(g);
                g.LevantarseBJ();
                yield return new WaitForSeconds(0.5f);
                g.SalirCasa();
                yield return new WaitForSeconds(2 * Casa.Fundido + 1.0f);
            }
            else Debug.LogWarning("[Cosecha] autoshot-hud: no hay casa, se saltean las mesas");

            Debug.Log($"[Cosecha] autoshot-hud: listo, {n} capturas en {dir}");
            Application.Quit();
        }
    }
}
