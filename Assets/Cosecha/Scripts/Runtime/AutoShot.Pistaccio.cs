// Línea mascota: las capturas de Pistaccio (Pistaccio.cs, PistaccioVista.cs).
// Con -autoshot-pistaccio C:/carpeta lo muestra en su cajón al lado del club: desde el camino, desde el mostrador
// y de cerca desde la altura del jugador; cada reacción (habla, contento, susto, dormido) de cerca; los disparadores de
// verdad (una carga tirada a la tolva, las cotorras, la bocina, el saludo al volver, dormirse y despertarse); en tercera
// persona al lado del rastafari; la tarjeta del panel de admin; y lo que cuesta en cuadros por segundo.
using System.Collections;
using UnityEngine;

namespace Cosecha
{
    public sealed partial class AutoShot
    {
        bool pistaccio;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstalarPistaccio()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (args[i] == "-autoshot-pistaccio")
                {
                    GameState.NoSave = true; Opciones.Actual = new Opciones(); Application.runInBackground = true;
                    var a = new GameObject("AutoShot").AddComponent<AutoShot>();
                    a.dir = i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
                    a.pistaccio = true;
                }
        }

        IEnumerator RecorrerPistaccio(Game g)
        {
            System.IO.Directory.CreateDirectory(dir);
            var pl = g.player; var pv = g.pistaccio;
            if (!pv || !pv.modelo) { Debug.LogWarning("[Cosecha] autoshot-pistaccio: no está Pistaccio en la escena"); Application.Quit(); yield break; }
            g.SetPaused(false);
            Vector3 Piso(Vector3 p) { p.y = GroundShape.Height(p.x, p.z) + 0.05f; return p; }
            void Mirar(Vector3 desde, Vector3 hacia)
            {
                var d = hacia - (desde + Vector3.up * pl.eyeHeight);
                pl.Teleport(desde, Mathf.Atan2(d.x, d.z), Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude));
            }
            float fov = pl.baseFov;
            void Zoom(bool si) { pl.baseFov = si ? 40f : fov; if (g.viewModel) g.viewModel.gameObject.SetActive(!si); }
            Vector3 el = pv.Pos, cara = el + Vector3.up * Pistaccio.AltoOjos * Pistaccio.EscalaGrande;
            string Estado() => $"{g.Pista.reaccion} (t {g.Pista.t:0.00}, fuerza {g.Pista.fuerza:0.00}) · cerca={g.Pista.cerca} · girado {pv.Giro:0}° · boca {pv.Pose.boca:0.0}° · párpado {pv.Pose.parpado:0}° · inclina {pv.Pose.inclina:0.0}° · salta {pv.Pose.sube * 100:0.0} cm";
            Debug.Log($"[Cosecha] autoshot-pistaccio: armado={pv.Armado} en {el:F2}; la boca de la tolva en {g.HopperPos:F2}; ojos del jugador a {pl.eyeHeight:0.00} m, los de él a {cara.y:0.00} m");

            // 1) desde el camino, llegando al club: todavía no te tiene cerca
            Mirar(Piso(new Vector3(0.4f, 0, -0.6f)), cara);
            yield return new WaitForSeconds(1.0f); yield return Shot("pi_01_desde_el_camino");
            Debug.Log($"[Cosecha] autoshot-pistaccio: desde el camino (a {Vector3.Distance(pl.transform.position, el):0.0} m) · {Estado()}");

            // 2) desde el mostrador: al llegar saluda (habla)
            Vector3 mostrador = Piso(g.shopSpot ? g.shopSpot.position : new Vector3(0, 0, -6.7f));
            Mirar(mostrador, cara);
            yield return new WaitForSeconds(0.38f); yield return Shot("pi_02_desde_el_mostrador_saluda");
            Debug.Log($"[Cosecha] autoshot-pistaccio: desde el mostrador (a {Vector3.Distance(pl.transform.position, el):0.0} m), tiene que estar saludando · {Estado()}");
            yield return new WaitForSeconds(2.2f); yield return Shot("pi_03_desde_el_mostrador_quieto");
            Debug.Log($"[Cosecha] autoshot-pistaccio: después del saludo · {Estado()}");

            // 3) de cerca, desde la altura del jugador, parado frente a la tolva (donde se tira la carga)
            Vector3 frente = Piso(new Vector3(el.x - 0.4f, 0, el.z + 3.6f));
            Mirar(frente, cara);
            yield return new WaitForSeconds(1.6f); yield return Shot("pi_04_frente_a_la_tolva");
            Vector3 costado = Piso(new Vector3(el.x + 2.6f, 0, el.z + 2.0f));
            Mirar(costado, cara);
            yield return new WaitForSeconds(1.4f); yield return Shot("pi_05_del_otro_costado");
            Debug.Log($"[Cosecha] autoshot-pistaccio: del costado de los vehículos, tiene que haber girado a su derecha · {Estado()}");
            Mirar(frente, cara);
            yield return new WaitForSeconds(1.3f);
            Zoom(true);
            yield return new WaitForSeconds(0.2f); yield return Shot("pi_06_cara_quieto");

            // 4) las cuatro reacciones, de cerca (con zoom) y como se ven jugando
            g.PistaccioForzar(Reaccion.Habla);
            // en el pico de la segunda sílaba (1,5 / Silabas), que es cuando más abre la boca
            while (g.Pista.reaccion == Reaccion.Habla && g.Pista.t < 1.5f / Pistaccio.Silabas - 0.02f) yield return null;
            yield return Shot("pi_07_habla_boca_abierta");
            Debug.Log($"[Cosecha] autoshot-pistaccio: habla · {Estado()}");
            yield return new WaitForSeconds(0.06f); yield return Shot("pi_08_habla_boca_cerrando");
            yield return new WaitForSeconds(1.6f);

            g.PistaccioForzar(Reaccion.Contento, 1f);
            yield return new WaitForSeconds(0.44f); yield return Shot("pi_09_contento_en_el_aire");
            Debug.Log($"[Cosecha] autoshot-pistaccio: contento (carga grande) · {Estado()}");
            Zoom(false);
            yield return new WaitForSeconds(0.25f); yield return Shot("pi_10_contento_jugando");
            yield return new WaitForSeconds(2.6f);
            Zoom(true);
            g.PistaccioForzar(Reaccion.Contento, 0.25f);
            yield return new WaitForSeconds(0.16f); yield return Shot("pi_11_contento_chico");
            Debug.Log($"[Cosecha] autoshot-pistaccio: contento (un cogollo) · {Estado()}");
            yield return new WaitForSeconds(2.2f);

            g.PistaccioForzar(Reaccion.Susto);
            yield return new WaitForSeconds(0.1f); yield return Shot("pi_12_susto_sobresalto");
            Debug.Log($"[Cosecha] autoshot-pistaccio: susto · {Estado()} · señal {Pistaccio.SenalSusto(g.Pista):0.00}");
            yield return new WaitForSeconds(0.45f); yield return Shot("pi_13_susto_temblando");
            Zoom(false);
            g.PistaccioForzar(Reaccion.Susto);
            yield return new WaitForSeconds(0.3f); yield return Shot("pi_14_susto_jugando");
            yield return new WaitForSeconds(2.4f);

            Zoom(true);
            g.PistaccioForzar(Reaccion.Dormido);
            yield return new WaitForSeconds(4.3f); yield return Shot("pi_15_dormido");
            Debug.Log($"[Cosecha] autoshot-pistaccio: dormido con el jugador al lado (sigue durmiendo) · {Estado()}");
            Zoom(false);
            yield return new WaitForSeconds(0.8f); yield return Shot("pi_16_dormido_jugando");

            // 5) se despierta: te vas lejos y volvés (abre los ojos y saluda)
            pl.Teleport(Piso(new Vector3(0, 0, 14f)), Mathf.PI, -0.1f);
            yield return new WaitForSeconds(0.6f);
            Debug.Log($"[Cosecha] autoshot-pistaccio: lejos · {Estado()}");
            Mirar(frente, cara);
            Zoom(true);
            yield return new WaitForSeconds(0.22f); yield return Shot("pi_17_despertando");
            Debug.Log($"[Cosecha] autoshot-pistaccio: al volver se despierta y saluda · {Estado()} · despierta={g.Pista.despierta}");
            yield return new WaitForSeconds(2.4f);
            Zoom(false);

            // 6) una carga de verdad: el tanque lleno tirado a la tolva
            Vector3 tiro = Piso(new Vector3(g.HopperPos.x + 0.6f, 0, g.HopperPos.z + 4.2f));
            Mirar(tiro, g.HopperPos + Vector3.up * 0.2f);
            g.AdminTanque();
            yield return new WaitForSeconds(0.5f);
            int veces = g.Pista.veces, vendidos = g.S.sold; float mayor = 0;
            Debug.Log($"[Cosecha] autoshot-pistaccio: con carga al lado abre la boca: {pv.Come.abre:0.00} (tiene que dar 1), es la tuya={g.PistaTuya == pv}");
            yield return Shot("pi_17b_espera_con_la_boca_abierta");
            g.forzarTiro = true;
            for (int i = 0; i < 14; i++) { yield return new WaitForSeconds(0.12f); if (i == 4) yield return Shot("pi_18_tirando_la_carga"); if (i == 8) yield return Shot("pi_18b_tragando"); }
            g.forzarTiro = false;
            for (float t = 0; t < 5f && pv.Come.mastica <= 0; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(0.3f); mayor = g.Pista.fuerza; yield return Shot("pi_19_mastica_y_festeja");
            if (pv.Come.mastica <= 0 || g.Pista.reaccion != Reaccion.Contento) Debug.LogWarning($"[Cosecha] RECORRIDO ROTO: después de comer no mastica ({pv.Come.mastica:0.00}) o no festeja ({g.Pista.reaccion})");
            yield return new WaitForSeconds(0.25f); yield return Shot("pi_19b_masticando");
            Debug.Log($"[Cosecha] autoshot-pistaccio: tirando el tanque entraron {g.S.sold - vendidos} cogollos; festejos arrancados {g.Pista.veces - veces}, fuerza más alta {mayor:0.00} · {Estado()}");
            yield return new WaitForSeconds(3.0f);

            // 7) las cotorras lo asustan (hace falta la raza con cotorras: se desbloquea la chacra)
            g.AdminTodo(); g.AdminMadurar();
            yield return new WaitForSeconds(0.6f);
            Mirar(frente, cara);
            yield return new WaitForSeconds(3.2f);
            veces = g.Pista.veces;
            g.AdminCotorras();
            float espera = 0; while (g.Pista.reaccion != Reaccion.Susto && espera < 4f) { espera += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.25f); yield return Shot("pi_20_susto_por_las_cotorras");
            Debug.Log($"[Cosecha] autoshot-pistaccio: llamadas las cotorras (activas={Cotorras.Activas(g.S)}), tardó {espera:0.0} s en asustarse · {Estado()}");
            yield return new WaitForSeconds(2.6f);

            // 8) la bocina del cuatri al lado
            g.AdminVehiculo(Vehiculo.Cuatri);
            yield return new WaitForSeconds(0.3f);
            g.Subirse(Vehiculo.Cuatri);
            yield return new WaitForSeconds(0.5f);
            var ojo = pl.cameraPivot.position; var dd = cara - ojo; pl.yaw = Mathf.Atan2(dd.x, dd.z); pl.pitch = Mathf.Atan2(dd.y, new Vector2(dd.x, dd.z).magnitude);
            g.PistaccioBocinaPrueba();
            yield return new WaitForSeconds(0.3f); yield return Shot("pi_21_susto_por_la_bocina");
            Debug.Log($"[Cosecha] autoshot-pistaccio: bocina a {Vector3.Distance(pl.transform.position, el):0.0} m · {Estado()}");
            g.Bajarse();
            yield return new WaitForSeconds(2.4f);

            // 9) en tercera persona, al lado del rastafari
            g.SetTercera(true);
            Vector3 alLado = Piso(new Vector3(el.x - 1.5f, 0, el.z + 2.0f));
            pl.Teleport(alLado, Mathf.Atan2(el.x - alLado.x, el.z - alLado.z), -0.12f);
            yield return new WaitForSeconds(1.6f); yield return Shot("pi_22_tercera_con_el_rasta");
            Debug.Log($"[Cosecha] autoshot-pistaccio: tercera persona, cuerpo a la vista={(g.cuerpo ? g.cuerpo.Visible : false)}, cámara a {pl.LargoCamara:0.00} m · {Estado()}");
            g.PistaccioForzar(Reaccion.Contento, 0.8f);
            yield return new WaitForSeconds(0.42f); yield return Shot("pi_23_tercera_contento");
            yield return new WaitForSeconds(2.6f);
            // de frente los dos: la cámara del otro lado (el cuerpo parado no gira)
            pl.yaw += Mathf.PI * 0.8f; pl.pitch = -0.05f;
            yield return new WaitForSeconds(1.0f); yield return Shot("pi_24_tercera_de_frente");
            g.SetTercera(false);
            yield return new WaitForSeconds(0.6f);

            // 9b) el del fondo: dormido, despertándose y comiendo; y uno del caño
            var fo = g.tolvaFondo ? g.tolvaFondo.vista : null;
            if (fo)
            {
                g.S.tools.Remove(Tolvas.Item); g.tolvaFondo.Sync(g.S, false); g.S.bag = 0;
                Vector3 fp = fo.Pos, fcara = fp + Vector3.up * Pistaccio.AltoOjos * Pistaccio.EscalaGrande;
                Mirar(Piso(fp + new Vector3(0.7f, 0, -3.2f)), fcara);
                yield return new WaitForSeconds(3.2f); yield return Shot("pi_30_fondo_dormido");
                Debug.Log($"[Cosecha] autoshot-pistaccio: el del fondo, sin despertar: {fo.Estado.reaccion} (tiene que dormir con vos al lado), se puede despertar={g.NearTolvaRota}");
                Mirar(Piso(fp + new Vector3(0.3f, 0, -2.4f)), fcara);
                g.S.money = Mathf.Max(g.S.money, Tolvas.Costo * 2);
                yield return new WaitForSeconds(0.4f); yield return Shot("pi_31_fondo_cartel");
                bool ok = g.Buy(Tolvas.Item);
                yield return new WaitForSeconds(0.25f); yield return Shot("pi_32_fondo_se_despierta");
                Debug.Log($"[Cosecha] autoshot-pistaccio: despertado={ok} · {fo.Estado.reaccion}");
                yield return new WaitForSeconds(2.4f);
                Mirar(Piso(fp + new Vector3(0.4f, 0, -2.3f)), fcara);   // más lejos, la boca del caño queda más cerca que él
                g.AdminTanque();
                yield return new WaitForSeconds(0.6f); yield return Shot("pi_33_fondo_boca_abierta");
                g.S.bag = 0;
            }
            var pc = g.cano ? g.cano.Pista(0) : null;
            if (pc && pc.gameObject.activeInHierarchy)
            {
                Vector3 cp = pc.Pos, ccara = cp + Vector3.up * Pistaccio.AltoOjos * Pistaccio.EscalaCano, fr = pc.transform.forward;
                Vector3 lado = new Vector3(cp.x > 0 ? -1f : 1f, 0, 0);
                Mirar(Piso(cp + fr * 2.3f + lado * 0.9f), ccara);
                yield return new WaitForSeconds(1.0f); yield return Shot("pi_40_cano_quieto");
                g.AdminTanque();
                yield return new WaitForSeconds(0.7f); yield return Shot("pi_41_cano_boca_abierta");
                int canos = g.S.canos; g.forzarTiro = true; yield return new WaitForSeconds(0.7f); yield return Shot("pi_42_cano_come"); g.forzarTiro = false;
                yield return new WaitForSeconds(0.9f); yield return Shot("pi_43_cano_mastica");
                Debug.Log($"[Cosecha] autoshot-pistaccio: caño, entraron {g.S.canos - canos} tiros · {pc.Estado.reaccion} mastica {pc.Come.mastica:0.00}");
                if (g.S.canos == canos) Debug.LogWarning("[Cosecha] RECORRIDO ROTO: no le entró nada al pistaccio del caño");
                g.S.bag = 0;
                Mirar(Piso(new Vector3(0, 0, cp.z - 7f)), new Vector3(0, 1.4f, cp.z + 6f));
                yield return new WaitForSeconds(0.5f); yield return Shot("pi_44_cano_camino");
            }
            else Debug.LogWarning("[Cosecha] RECORRIDO ROTO: no está el pistaccio del caño");

            // 10) cuánto cuesta: los cuadros por segundo mirándolo, con él y sin él
            Mirar(frente, cara);
            yield return new WaitForSeconds(1.0f);
            float Fps(float[] acc) => acc[1] > 0 ? acc[0] / acc[1] : 0;
            var con = new float[2]; var sin = new float[2];
            string tandas = "";
            for (int vuelta = 0; vuelta < 4; vuelta++)
            {
                // alterna el orden (con, sin, sin, con…) para que una deriva de la máquina no se le cargue a ninguno
                for (int paso = 0; paso < 2; paso++)
                {
                    bool esta = (vuelta % 2 == 0) == (paso == 0);
                    pv.gameObject.SetActive(esta); yield return new WaitForSeconds(0.5f);
                    var acc = new float[2];
                    for (float t = 0; t < 2.5f; t += Time.unscaledDeltaTime) { acc[0] += 1; acc[1] += Time.unscaledDeltaTime; yield return null; }
                    var total = esta ? con : sin; total[0] += acc[0]; total[1] += acc[1];
                    tandas += $" {(esta ? "con" : "sin")} {Fps(acc):0.0}";
                }
            }
            pv.gameObject.SetActive(true);
            Debug.Log($"[Cosecha] autoshot-pistaccio: cuadros por segundo mirándolo: con él {Fps(con):0.0}, sin él {Fps(sin):0.0} ({Screen.width}×{Screen.height}; vsync {QualitySettings.vSyncCount}, tope {Application.targetFrameRate}) · tandas:{tandas}");

            // 11) con vos abajo se duerme enseguida: un rato en la casa del Gordo y, al salir, se despierta y saluda
            if (g.casa)
            {
                g.AdminCasa();
                yield return new WaitForSeconds(0.3f);
                g.EntrarCasa();
                yield return new WaitForSeconds(Casa.Fundido * 2f + Pistaccio.DuermeAbajo + 1.5f);
                Debug.Log($"[Cosecha] autoshot-pistaccio: en la casa={g.EnCasa}, después de {Pistaccio.DuermeAbajo + 1.5f:0.0} s adentro · {Estado()} (tiene que estar dormido)");
                g.SalirCasa();
                yield return new WaitForSeconds(Casa.Fundido * 2f + 0.25f);
                var o2 = pl.cameraPivot.position; var d2 = cara - o2; pl.yaw = Mathf.Atan2(d2.x, d2.z); pl.pitch = Mathf.Atan2(d2.y, new Vector2(d2.x, d2.z).magnitude);
                yield return new WaitForSeconds(0.15f); yield return Shot("pi_24b_saliendo_de_la_casa");
                Debug.Log($"[Cosecha] autoshot-pistaccio: recién salido de la casa, a {Vector3.Distance(pl.transform.position, el):0.0} m · {Estado()} · despierta={g.Pista.despierta}");
                yield return new WaitForSeconds(2.2f);
            }

            // 12) la tarjeta del panel de admin
            g.ToggleAdmin();
            yield return new WaitForSecondsRealtime(0.5f);
            g.hud.AdminVerPistaccio();
            yield return new WaitForSecondsRealtime(0.3f); yield return Shot("pi_25_admin");
            g.AdminPistaccio(Reaccion.Dormido);
            yield return new WaitForSecondsRealtime(0.3f);
            Debug.Log($"[Cosecha] autoshot-pistaccio: pedido desde el admin con el panel abierto: sigue {g.Pista.reaccion} (arranca al cerrar)");
            g.ToggleAdmin();
            yield return new WaitForSeconds(2.0f); yield return Shot("pi_26_admin_lo_durmio");
            Debug.Log($"[Cosecha] autoshot-pistaccio: cerrado el panel · {Estado()}");

            Debug.Log("[Cosecha] autoshot-pistaccio: fin");
            Application.Quit();
        }
    }
}
