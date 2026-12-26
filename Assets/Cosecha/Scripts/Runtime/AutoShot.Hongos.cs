// Línea hongos (25/12). Prueba automática del .exe: Cosecha.exe -autoshot-hongos C:/carpeta
// Muestra el montacargas con sus tres paradas (la indicación con E y H arriba, la bajada derecho a los hongos, la reja
// del piso de las macetas abierta y cerrada, la llamada desde otra parada) y la galería de hongos desde varios lugares.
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
            S.cuotas = Deuda.Cuotas; S.won = true;
            foreach (var t in new[] { "tijeras", "aspi" }) S.Give(t);
            S.money = 20000000;
            var c = cv.Centro;
            // de las medidas de la galería (x a la derecha, z hacia el campo, desde el pozo) a la escena, con los pies en el piso
            Vector3 H(float x, float z, float alto = 0.05f) => new Vector3(c.x + x, hv.PisoY + alto, c.z + z);
            float t0;

            // --- arriba: la trampilla con dos paradas y, comprado el nivel, con tres
            Mirar(c + new Vector3(0.4f, 0.05f, 2.2f), c + new Vector3(0, 0.2f, 0));
            yield return Foto("hongos_01_arriba_dos_paradas.png", 1.2f);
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

            // --- la galería
            Mirar(H(0, 3.4f), H(8, 18, 2.2f));
            yield return Foto("hongos_08_galeria_desde_la_parada.png");
            Mirar(H(4, 8), H(10, 22, 1.5f));
            yield return Foto("hongos_09_galeria.png");
            Mirar(H(8, 18), H(22, 22, 2.5f));
            yield return Foto("hongos_10_centro_al_este.png");
            Mirar(H(8, 18), H(-8, 24, 2.5f));
            yield return Foto("hongos_11_centro_al_oeste.png");
            Mirar(H(8, 18), H(8, 34, 3f));
            yield return Foto("hongos_12_centro_al_fondo.png");
            Mirar(H(8, 30), H(2, 2, 2f));
            yield return Foto("hongos_13_vuelta_al_pozo.png");
            Mirar(H(8, 18), H(8, 19, 9f));
            yield return Foto("hongos_14_techo.png");
            foreach (var l in hv.luces) if (l && l.name.StartsWith("LuzCharco")) { Mirar(new Vector3(l.transform.position.x - 3.2f, hv.PisoY + 0.05f, l.transform.position.z - 2.4f), l.transform.position + Vector3.down * 0.4f); break; }
            yield return Foto("hongos_15_charco.png");
            if (hv.tableroSpot) Mirar(hv.tableroSpot.position + new Vector3(-1.6f, 0.05f, 1.2f), hv.tableroSpot.position + new Vector3(0.6f, 1.5f, 0));
            yield return Foto("hongos_16_tablero_y_cartel.png");
            Debug.Log($"[Cosecha] autoshot-hongos: fps {1f / Time.smoothDeltaTime:0}");

            // --- vuelta: la indicación junto al montacargas y H a las macetas
            Mirar(H(0.3f, 2.3f), H(0, 0, 1.2f));
            yield return Foto("hongos_17_junto_al_montacargas.png", 0.8f);
            Debug.Log($"[Cosecha] autoshot-hongos: junto al montacargas {g.NearMontacargas}, acá {g.McAca}, otra parada {g.OtraParadaDestino}");
            g.OtraParada();
            yield return new WaitForSeconds(0.3f);
            while (g.Montado) yield return null;
            Debug.Log($"[Cosecha] autoshot-hongos: en las macetas: parada {g.Mc.En}, nivel {g.NivelJugador}, en hongos {g.EnHongos}, reja {hv.Abre:0.00}, pies {g.player.transform.position}");
            yield return Foto("hongos_18_macetas_llegada.png", 1.2f);
            // de costado: la jaula apoyada sobre la reja cerrada y el marco
            var m1 = new Vector3(c.x, cv.suelo - Cueva.Hondo, c.z);
            Mirar(m1 + new Vector3(0.6f, 0.05f, 3.6f), m1 + new Vector3(0, 0.1f, 0));
            yield return Foto("hongos_19_macetas_jaula_y_marco.png");
            // la jaula baja sola a los hongos: la reja abierta y, después, cerrada
            Time.timeScale = 0.1f;
            g.Mc.IrA(Cueva.ParadaHongos);
            while (g.Mc.Prof < Cueva.Hondo + 2.2f) yield return null;
            ScreenCapture.CaptureScreenshot(P("hongos_20_reja_abierta.png"));
            yield return null;
            Time.timeScale = 1;
            while (g.Mc.Viajando) yield return null;
            Mirar(m1 + new Vector3(0.5f, 0.05f, 2.9f), m1 + new Vector3(0, -0.2f, 0));
            yield return Foto("hongos_21_reja_cerrada.png", 0.9f);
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
            yield return Foto("hongos_22_llamada.png", 0.8f);
            g.SubirDeLaCueva();
            yield return new WaitForSeconds(0.3f);
            while (g.Montado) yield return null;
            Debug.Log($"[Cosecha] autoshot-hongos: arriba: parada {g.Mc.En}, afuera {!g.Abajo}, niebla {RenderSettings.fogEndDistance:0}, sol {RenderSettings.sun?.intensity:0.00}");
            yield return Foto("hongos_23_arriba.png", 1.0f);
            Application.Quit();
        }
    }
}
