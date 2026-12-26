// Línea hongos (25/12). Prueba automática del .exe: Cosecha.exe -autoshot-hongos C:/carpeta
// Muestra el montacargas con sus tres paradas (la indicación con E y H arriba, la bajada derecho a los hongos, la reja
// del piso de las macetas abierta y cerrada, la llamada desde otra parada), la galería de hongos desde varios lugares,
// el cultivo (el primer cantero, uno recién comprado que brota, todo abierto y maduro, cada especie de cerca), la
// canasta juntando de a muchos, los raros, la venta por la jaula, el tablero con su sección «Hongos» y el panel de admin.
// Juega con una partida en blanco y no guarda nada.
using System.Collections;
using UnityEngine;

namespace Cosecha
{
    public sealed class AutoShotHongos : MonoBehaviour
    {
        string dir;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (args[i] == "-autoshot-hongos")
                {
                    GameState.NoSave = true; Opciones.Actual = new Opciones(); Application.runInBackground = true;
                    var a = new GameObject("AutoShotHongos").AddComponent<AutoShotHongos>();
                    a.dir = i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
                }
        }

        string P(string n) => System.IO.Path.Combine(dir, n);
        Game g;

        // pies en «desde», los ojos a la altura de siempre mirando «hacia»
        void Mirar(Vector3 desde, Vector3 hacia)
        {
            if (g.Paused) g.SetPaused(false);   // si la ventana perdió el foco, el juego se pausó solo
            var d = hacia - (desde + Vector3.up * g.player.eyeHeight);
            g.player.Teleport(desde, Mathf.Atan2(d.x, d.z), Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude));
        }

        IEnumerator Foto(string nombre, float antes = 0.6f)
        {
            yield return new WaitForSeconds(antes);
            ScreenCapture.CaptureScreenshot(P(nombre));
            yield return new WaitForSeconds(0.3f);
        }

        IEnumerator Start()
        {
            yield return null; yield return null;
            g = Game.I;
            System.IO.Directory.CreateDirectory(dir);
            g.ResetGame();
            var cv = g.cueva; var hv = g.hongos;
            if (!cv || !hv) { Debug.LogWarning("[Cosecha] autoshot-hongos: no hay cueva o galería"); Application.Quit(); yield break; }
            g.SetPaused(false);
            var S = g.S;
            S.cuotas = Deuda.Cuotas; S.won = true; S.tutoFuera = true;
            foreach (var t in new[] { "tijeras", "aspi" }) S.Give(t);
            S.money = 20000000;
            var c = cv.Centro;
            // de las medidas de la galería (x a la derecha, z hacia el campo, desde el pozo) a la escena, con los pies en el piso
            Vector3 H(float x, float z, float alto = 0.05f) => new Vector3(c.x + x, hv.PisoY + alto, c.z + z);
            float t0;

            // --- arriba: la trampilla con dos paradas y, comprado el nivel, con tres
            Mirar(c + new Vector3(0.3f, 0.05f, 1.75f), c + new Vector3(0, 0.2f, 0));
            yield return Foto("hongos_01_arriba_dos_paradas.png", 6f);
            Debug.Log($"[Cosecha] autoshot-hongos: paradas {Cueva.Paradas(S)}, compra del nivel {g.Buy(Macetas.KeyNivel)}, paradas {Cueva.Paradas(S)}, plata {S.money}");
            yield return Foto("hongos_02_arriba_tres_paradas.png", 1.0f);

            // --- H: derecho a los hongos. Se abren las tapas, te subís, pasa la reja de las macetas y sigue
            t0 = Time.time;
            g.OtraParada();
            while (!g.Montado && Time.time - t0 < 6f) yield return null;
            Debug.Log($"[Cosecha] autoshot-hongos: subido {g.Montado} a los {Time.time - t0:0.00} s, destino {g.Mc.Destino:0.0}");
            g.player.yaw = 0; g.player.pitch = -0.2f;
            while (g.Mc.Prof < Cueva.Hondo - 9f && g.Montado) yield return null;
            Time.timeScale = 0.12f;
            g.player.pitch = -1.1f;
            while (g.Mc.Prof < Cueva.Hondo - 5.5f && g.Montado) yield return null;
            ScreenCapture.CaptureScreenshot(P("hongos_03_llegando_a_la_reja.png"));
            Debug.Log($"[Cosecha] autoshot-hongos: prof {g.Mc.Prof:0.0}, por la reja {g.Mc.PorLaReja}, reja {hv.Abre:0.00}");
            g.player.pitch = -0.05f;
            while (g.Mc.Prof < Cueva.Hondo - 1.6f && g.Montado) yield return null;
            ScreenCapture.CaptureScreenshot(P("hongos_04_pasando_las_macetas.png"));
            while (g.Mc.Prof < Cueva.Hondo + 6f && g.Montado) yield return null;
            g.player.pitch = 1.2f;
            yield return null; yield return null;
            ScreenCapture.CaptureScreenshot(P("hongos_05_reja_desde_abajo.png"));
            Time.timeScale = 1;
            g.player.pitch = -0.1f;
            while (g.Mc.Prof < Cueva.HondoHongos - 14f && g.Montado) yield return null;
            ScreenCapture.CaptureScreenshot(P("hongos_06_pozo_de_abajo.png"));
            while (g.Montado) yield return null;
            Debug.Log($"[Cosecha] autoshot-hongos: llegó a los {Time.time - t0:0.00} s, parada {g.Mc.En}, nivel {g.NivelJugador}, en hongos {g.EnHongos}, pies {g.player.transform.position}, niebla {RenderSettings.fogEndDistance:0}, lejos {Camera.main.farClipPlane:0}");
            yield return Foto("hongos_07_llegada.png", 1.4f);

            // --- la galería recién abierta: un solo cantero de champiñón
            Mirar(H(0, 3.4f), H(8, 18, 2.2f));
            yield return Foto("hongos_08_galeria_desde_la_parada.png");
            Mirar(H(4, 8), H(10, 22, 1.5f));
            yield return Foto("hongos_09_galeria.png");
            Mirar(H(-1.5f, 9.2f), H(-3.1f, 12.5f, 0.3f));
            yield return Foto("hongos_10_primer_cantero.png");
            Debug.Log($"[Cosecha] autoshot-hongos: plantados {Hongos.Plantados(S)}, maduros {g.Cultivo.Maduros(S)}, rinde {Hongos.Rinde(S):0} $/s");
            Mirar(H(8, 18), H(22, 22, 2.5f));
            yield return Foto("hongos_11_centro_al_este.png");
            Mirar(H(8, 18), H(8, 34, 3f));
            yield return Foto("hongos_12_centro_al_fondo.png");
            Mirar(H(8, 30), H(2, 2, 2f));
            yield return Foto("hongos_13_vuelta_al_pozo.png");
            Mirar(H(8, 18), H(8, 19, 9f));
            yield return Foto("hongos_14_techo.png");
            foreach (var l in hv.luces) if (l && l.name.StartsWith("LuzCharco")) { Mirar(new Vector3(l.transform.position.x - 3.2f, hv.PisoY + 0.05f, l.transform.position.z - 2.4f), l.transform.position + Vector3.down * 0.4f); break; }
            yield return Foto("hongos_15_charco.png");

            // --- el tablero de abajo: la sección «Hongos» arriba de todo
            if (hv.tableroSpot) Mirar(hv.tableroSpot.position + new Vector3(2.4f, 0.05f, -0.3f), hv.tableroSpot.position + new Vector3(-0.45f, 1.6f, -0.7f));
            yield return Foto("hongos_16_tablero_y_cartel.png");
            if (hv.tableroSpot) Mirar(hv.tableroSpot.position + new Vector3(0.7f, 0.05f, 0.1f), hv.tableroSpot.position + new Vector3(-0.45f, 1.3f, 0));
            yield return new WaitForSeconds(0.4f);
            Debug.Log($"[Cosecha] autoshot-hongos: junto al tablero de los hongos {g.NearTableroHongos}");
            yield return Foto("hongos_17_tablero_indicacion.png", 0.3f);
            g.OpenTablero(true);
            yield return Foto("hongos_18_tablero_hongos.png", 1.0f);
            S.money = 400000;
            g.Buy(Hongos.KeyEspecie(0));
            yield return Foto("hongos_19_tablero_compra.png", 0.8f);
            g.hud.ShopAlFinal();
            yield return Foto("hongos_20_tablero_abajo.png", 0.6f);
            g.OpenTablero(false);
            // el cantero recién comprado brota de cero
            Mirar(H(-1.5f, 9.2f), H(-1.5f, 12.6f, 0.3f));
            yield return Foto("hongos_21_cantero_nuevo_brotando.png", 2.5f);

            // --- todo comprado y maduro: más de cien hongos a la vista
            S.money = 1e9f;
            int compras = 0;
            for (int v = 0; v < 6; v++) foreach (var k in Hongos.Compras) while (g.Buy(k)) compras++;
            g.AdminHongosMaduros();
            Debug.Log($"[Cosecha] autoshot-hongos: {compras} compras, plantados {Hongos.Plantados(S)}, maduros {g.Cultivo.Maduros(S)}, canasta {Hongos.Cap(S)}, abanico {Hongos.Radio(S)} m, humedad {Hongos.Pct(Hongos.Humedad(S))}, rinde {Hongos.Rinde(S):0} $/s");
            Mirar(H(0, 3.4f), H(8, 18, 0.6f));
            yield return Foto("hongos_22_todo_desde_la_parada.png", 1.0f);
            Mirar(H(8, 9.5f), H(8, 20, 0.2f));
            yield return Foto("hongos_23_todo_desde_el_frente.png");
            Mirar(H(8, 18), H(-3, 14.5f, 0.2f));
            yield return Foto("hongos_24_pasillo_oeste.png");
            Mirar(H(8, 18), H(19, 21.5f, 0.2f));
            yield return Foto("hongos_25_pasillo_este.png");
            Debug.Log($"[Cosecha] autoshot-hongos: con todo a la vista, fps {1f / Time.smoothDeltaTime:0}");
            string[] claves = Hongos.Claves;
            for (int e = 0; e < Hongos.Especies; e++)
            {
                var zona = hv.Lugar(Cultivo.Indice(e, 0, 5)); var otra = hv.Lugar(Cultivo.Indice(e, 3, 5));
                var medio = (zona + otra) / 2; bool fila1 = medio.z - c.z < 18f;
                Mirar(new Vector3(medio.x - 0.4f, hv.PisoY + 0.05f, medio.z + (fila1 ? 3.9f : -3.9f)), medio + Vector3.up * 0.25f);
                yield return Foto($"hongos_{26 + e}_{claves[e]}.png", 0.5f);
            }
            {
                var p = hv.Lugar(Cultivo.Indice(2, 0, 2));
                Mirar(new Vector3(p.x + 0.3f, hv.PisoY + 0.05f, p.z - 1.5f), p + Vector3.up * 0.05f);
                yield return Foto("hongos_32_orejas_de_cerca.png", 0.5f);
                p = hv.Lugar(Cultivo.Indice(5, 0, 5));
                Mirar(new Vector3(p.x + 0.4f, hv.PisoY + 0.05f, p.z - 1.7f), p + Vector3.up * 0.3f);
                yield return Foto("hongos_33_rey_de_cerca.png", 0.5f);
            }

            // --- los raros: uno dorado y uno gigante en el primer cantero
            g.AdminHongosRaros();
            {
                var p = hv.Lugar(0); var q = hv.Lugar(1);
                Mirar(new Vector3((p.x + q.x) / 2, hv.PisoY + 0.05f, Mathf.Min(p.z, q.z) - 1.7f), (p + q) / 2 + Vector3.up * 0.2f);
            }
            yield return Foto("hongos_34_dorado_y_gigante.png", 0.8f);

            // --- la canasta: con el abanico chico (como recién empezás) y con el grande
            S.SetLv(Hongos.KeyAbanico, 0); S.SetLv(Hongos.KeyCanasta, 0);
            Mirar(H(-1.5f, 10.4f), H(-1.5f, 14f, 0.3f));
            yield return new WaitForSeconds(0.5f);
            int antes = Hongos.EnCanasta(S);
            g.forzarCanasta = true;
            yield return new WaitForSeconds(0.1f);
            ScreenCapture.CaptureScreenshot(P("hongos_35_juntando_abanico_chico.png"));
            yield return new WaitForSeconds(0.5f);
            Debug.Log($"[Cosecha] autoshot-hongos: abanico chico ({Hongos.Radio(S)} m): de una parada entraron {Hongos.EnCanasta(S) - antes}, valen {S.canastaValor:0}, raros {S.canastaRaros}");
            yield return Foto("hongos_36_canasta_con_raros.png", 0.4f);
            // caminando por el pasillo con el clic apretado
            for (float x = -4f; x <= 1.5f; x += 0.5f) { Mirar(H(x, 13.6f), H(x + 3f, 13.6f, 0.3f)); yield return new WaitForSeconds(0.12f); }
            Debug.Log($"[Cosecha] autoshot-hongos: canasta {Hongos.EnCanasta(S)}/{Hongos.Cap(S)}, llena {Hongos.Llena(S)}");
            Mirar(H(1.5f, 13.6f), H(8f, 13.6f, 0.3f));
            yield return Foto("hongos_37_canasta_llena.png", 0.9f);
            g.forzarCanasta = false;
            S.SetLv(Hongos.KeyAbanico, 3); S.SetLv(Hongos.KeyCanasta, 3);
            Mirar(H(3.6f, 13.6f), H(8f, 13.6f, 0.3f));
            yield return new WaitForSeconds(0.5f);
            antes = Hongos.EnCanasta(S);
            g.forzarCanasta = true;
            yield return new WaitForSeconds(0.12f);
            ScreenCapture.CaptureScreenshot(P("hongos_38_juntando_abanico_grande.png"));
            yield return new WaitForSeconds(0.4f);
            Debug.Log($"[Cosecha] autoshot-hongos: abanico grande ({Hongos.Radio(S)} m): de una parada entraron {Hongos.EnCanasta(S) - antes}");
            // una vuelta entera por el pasillo del medio y los costados
            t0 = Time.time;
            foreach (var z in new[] { 18f, 11f, 25f })
                for (float x = -5f; x <= 21f; x += 1f) { Mirar(H(x, z), H(x + 3f, z, 0.3f)); yield return new WaitForSeconds(0.07f); }
            g.forzarCanasta = false;
            Debug.Log($"[Cosecha] autoshot-hongos: una vuelta en {Time.time - t0:0.0} s: canasta {Hongos.EnCanasta(S)}/{Hongos.Cap(S)}, vale {S.canastaValor:0}, quedan maduros {g.Cultivo.Maduros(S)} de {Hongos.Plantados(S)}");
            Mirar(H(8, 9.5f), H(8, 20, 0.2f));
            yield return Foto("hongos_39_despues_de_la_vuelta.png", 0.6f);
            yield return Foto("hongos_40_rebrotando.png", 5f);

            // --- la venta: a la jaula con R, sube sola, vende y vuelve
            Mirar(H(0.3f, 2.3f), H(0, 0, 1.2f));
            yield return Foto("hongos_41_junto_al_montacargas.png", 0.8f);
            Debug.Log($"[Cosecha] autoshot-hongos: junto al montacargas {g.NearMontacargas}, acá {g.McAca}, otra parada {g.OtraParadaDestino}");
            float plata = S.money; int llevaba = Hongos.EnCanasta(S);
            g.MandarCarga();
            yield return Foto("hongos_42_carga_mandada.png", 0.7f);
            t0 = Time.time;
            while (g.Carga.Enviada && Time.time - t0 < 40f) yield return null;
            Debug.Log($"[Cosecha] autoshot-hongos: mandó {llevaba} hongos, cobró {S.money - plata:0} en {Time.time - t0:0.0} s, vendidos {S.hongosVendidos}, canasta {Hongos.EnCanasta(S)}, jaula en {g.Mc.En}");
            yield return Foto("hongos_43_vendido.png", 0.4f);

            // --- el panel de admin: la sección de los hongos
            g.OpenAdmin(true);
            yield return new WaitForSeconds(0.4f);
            g.hud.AdminBajar(100000);
            yield return Foto("hongos_44_admin.png", 0.6f);
            g.OpenAdmin(false);

            // --- vuelta: H a las macetas, la reja y la llamada
            Mirar(H(0.3f, 2.3f), H(0, 0, 1.2f));
            yield return new WaitForSeconds(0.5f);
            g.OtraParada();
            yield return new WaitForSeconds(0.3f);
            while (g.Montado) yield return null;
            Debug.Log($"[Cosecha] autoshot-hongos: en las macetas: parada {g.Mc.En}, nivel {g.NivelJugador}, en hongos {g.EnHongos}, reja {hv.Abre:0.00}, pies {g.player.transform.position}");
            yield return Foto("hongos_45_macetas_llegada.png", 1.2f);
            // de costado: la jaula apoyada sobre la reja cerrada y el marco
            var m1 = new Vector3(c.x, cv.suelo - Cueva.Hondo, c.z);
            Mirar(m1 + new Vector3(0.6f, 0.05f, 3.6f), m1 + new Vector3(0, 0.1f, 0));
            yield return Foto("hongos_46_macetas_jaula_y_marco.png");
            // la jaula baja sola a los hongos: la reja abierta y, después, cerrada
            Time.timeScale = 0.1f;
            g.Mc.IrA(Cueva.ParadaHongos);
            while (g.Mc.Prof < Cueva.Hondo + 2.2f) yield return null;
            ScreenCapture.CaptureScreenshot(P("hongos_47_reja_abierta.png"));
            yield return null;
            Time.timeScale = 1;
            while (g.Mc.Viajando) yield return null;
            Mirar(m1 + new Vector3(0.5f, 0.05f, 2.9f), m1 + new Vector3(0, -0.2f, 0));
            yield return Foto("hongos_48_reja_cerrada.png", 0.9f);
            Debug.Log($"[Cosecha] autoshot-hongos: jaula en {g.Mc.En}, vos en {g.NivelJugador}, junto {g.NearMontacargas}, acá {g.McAca}");
            // parado arriba de la reja: aguanta
            Mirar(m1 + new Vector3(0, 0.05f, 0.2f), m1 + new Vector3(0, 0, 6f));
            yield return new WaitForSeconds(0.8f);
            Debug.Log($"[Cosecha] autoshot-hongos: parado en la reja, pies {g.player.transform.position.y - m1.y:0.00} m sobre el piso");
            // E: la llamás, llega (y te corre de encima de la reja) y subís al campo
            g.SubirDeLaCueva();
            yield return new WaitForSeconds(0.2f);
            while (g.Mc.Viajando) yield return null;
            Debug.Log($"[Cosecha] autoshot-hongos: llamada: jaula en {g.Mc.En}, pies {g.player.transform.position - m1}");
            yield return Foto("hongos_49_llamada.png", 0.8f);
            // con la canasta cargada, subir al campo la vende al llegar
            g.AdminCanastaLlena();
            plata = S.money;
            g.SubirDeLaCueva();
            yield return new WaitForSeconds(0.3f);
            while (g.Montado) yield return null;
            Debug.Log($"[Cosecha] autoshot-hongos: arriba: parada {g.Mc.En}, afuera {!g.Abajo}, niebla {RenderSettings.fogEndDistance:0}, sol {RenderSettings.sun?.intensity:0.00}, cobró {S.money - plata:0}, canasta {Hongos.EnCanasta(S)}");
            yield return Foto("hongos_50_arriba.png", 1.0f);
            Application.Quit();
        }
    }
}
