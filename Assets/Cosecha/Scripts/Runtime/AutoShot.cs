// Prueba automática del .exe: Cosecha.exe -autoshot C:/carpeta
// Arranca sin pausa, hace hablar al Gordo y saca capturas (globo de cerca, subtítulo de lejos). Después cierra.
// Con -autoshot-ui C:/carpeta recorre la interfaz: pausa de inicio, mostrador, indicación de tecla, pausa con X.
// Con -autoshot-corrales C:/carpeta recorre los corrales: vista general, cartel, compra de planta y de corral, paquete a la tolva.
// Con -autoshot-fumar C:/carpeta recorre la fumada (porro, pitada, anillos) y el pegue de cada raza.
// Con -autoshot-salto C:/carpeta muestra la mano sin y con guante y un salto de valla cuadro a cuadro.
// Con -autoshot-hallazgos C:/carpeta muestra el copo y la barra entre las plantas, la indicación, comer y vender.
// Con -autoshot-tolva C:/carpeta muestra la tolva rota del fondo, el arreglo, un fardo que entra y la cuadrilla descargando ahí.
// Con -autoshot-aspi C:/carpeta muestra el banco de la aspiradora rota: sin tijeras, sin plata, con plata y el arreglo.
// Con -autoshot-brujo C:/carpeta recorre la casa: la puerta cerrada y abierta, el fundido, la sala, la banqueta, la mesa
// del brujo con ventaja (dados en el aire y quietos), un veinte natural y la salida.
// Con -autoshot-bj C:/carpeta juega en la mesa de blackjack de la casa con cartas cargadas: fichas, reparto, separar, seguro.
// Con -autoshot-riego C:/carpeta muestra la canilla, la compra de la manguera, el riego con los charcos y el aspersor del corral.
// Con -autoshot-cotorras C:/carpeta muestra la bandada que baja a Mandarina, las cotorras picoteando, una que se corre,
// la gomera en el mostrador y en la mano, estirada, la pedrada con la pluma y la bandada que se va.
// Con -autoshot-cano C:/carpeta muestra el caño de vacío (mostrador, bocas, tiro a la boca, el bulto por el caño, la
// bajada a la tolva) y el dron (sale del club, baja la garra, engancha un cogollo tirado, lo lleva y lo suelta).
// Con -autoshot-deuda C:/carpeta muestra la cuota en el HUD y en el mostrador, el recibo que se clava en el pizarrón,
// un encargo que se cumple, otro que se vence (la multa va a la cuota) y la deuda saldada.
// Con -autoshot-cueva C:/carpeta muestra la trampilla con candado y abierta, la bajada en el montacargas (mirando arriba y
// abajo), el nivel 1 de la cueva desde varios lugares y la subida.
// Con -autoshot-tutorial C:/carpeta muestra los primeros pasos: la tarjeta en cada paso, el salteo con T y la fila de Opciones.
// Con -autoshot-tiro C:/carpeta muestra el tiro a la tolva en cámara lenta: salida, vuelo, trago y golpe; después un fardo y una ráfaga.
// Con -autoshot-admin C:/carpeta muestra el panel de admin (F1): partida nueva, una compra suelta, todo desbloqueado y el mundo que queda.
// Las pruebas juegan con una partida en blanco y no guardan nada.
using System.Collections;
using UnityEngine;

namespace Cosecha
{
    public sealed partial class AutoShot : MonoBehaviour
    {
        string dir; bool ui, corrales, fumar, salto, peones, hallazgos, remates, tolva, aspi, tiro, bj, brujo, riego, cotorras, cano, deuda, cueva, macetas, humedad, rancho, agarre, tutorial, plantel, admin;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (args[i] == "-autoshot" || args[i] == "-autoshot-ui" || args[i] == "-autoshot-corrales" || args[i] == "-autoshot-fumar" || args[i] == "-autoshot-salto" || args[i] == "-autoshot-peones" || args[i] == "-autoshot-hallazgos" || args[i] == "-autoshot-remates" || args[i] == "-autoshot-tolva" || args[i] == "-autoshot-aspi" || args[i] == "-autoshot-tiro" || args[i] == "-autoshot-bj" || args[i] == "-autoshot-brujo" || args[i] == "-autoshot-riego" || args[i] == "-autoshot-cotorras" || args[i] == "-autoshot-cano" || args[i] == "-autoshot-deuda" || args[i] == "-autoshot-cueva" || args[i] == "-autoshot-macetas" || args[i] == "-autoshot-humedad" || args[i] == "-autoshot-rancho" || args[i] == "-autoshot-agarre" || args[i] == "-autoshot-tutorial" || args[i] == "-autoshot-plantel" || args[i] == "-autoshot-admin")
                {
                    GameState.NoSave = true; Opciones.Actual = new Opciones(); Application.runInBackground = true;
                    var a = new GameObject("AutoShot").AddComponent<AutoShot>();
                    a.dir = i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
                    a.ui = args[i] == "-autoshot-ui"; a.corrales = args[i] == "-autoshot-corrales"; a.fumar = args[i] == "-autoshot-fumar"; a.salto = args[i] == "-autoshot-salto"; a.peones = args[i] == "-autoshot-peones"; a.hallazgos = args[i] == "-autoshot-hallazgos"; a.remates = args[i] == "-autoshot-remates"; a.tolva = args[i] == "-autoshot-tolva"; a.aspi = args[i] == "-autoshot-aspi"; a.tiro = args[i] == "-autoshot-tiro"; a.bj = args[i] == "-autoshot-bj"; a.brujo = args[i] == "-autoshot-brujo"; a.riego = args[i] == "-autoshot-riego"; a.cotorras = args[i] == "-autoshot-cotorras"; a.cano = args[i] == "-autoshot-cano"; a.deuda = args[i] == "-autoshot-deuda"; a.cueva = args[i] == "-autoshot-cueva"; a.macetas = args[i] == "-autoshot-macetas"; a.humedad = args[i] == "-autoshot-humedad"; a.rancho = args[i] == "-autoshot-rancho"; a.agarre = args[i] == "-autoshot-agarre"; a.tutorial = args[i] == "-autoshot-tutorial"; a.plantel = args[i] == "-autoshot-plantel"; a.admin = args[i] == "-autoshot-admin";
                }
        }

        IEnumerator Start()
        {
            yield return null; yield return null;
            var g = Game.I; Gordo gordo = null;
            foreach (var x in FindObjectsByType<Gordo>(FindObjectsSortMode.None)) if (x.puesto == Puesto.Mostrador) gordo = x;   // el del mostrador, no los de la casa
            g.ResetGame();
            if (chacra != null) { yield return RecorrerChacraModo(g); yield break; }   // AutoShot.Chacra.cs
            if (movil != null) { yield return RecorrerMovil(g); yield break; }
            if (radio) { yield return RecorrerRadio(g); yield break; }   // AutoShot.Radio.cs
            if (cuerpo) { yield return RecorrerCuerpo(g); yield break; }   // AutoShot.Cuerpo.cs
            if (equipo) { yield return RecorrerEquipo(g); yield break; }
            if (elGordo) { yield return RecorrerGordo(g, gordo); yield break; }
            if (convite) { yield return RecorrerConvite(g); yield break; }   // AutoShot.Convite.cs
            if (billetazo) { yield return RecorrerBilletazo(g); yield break; }   // AutoShot.Billetazo.cs
            if (isla) { yield return RecorrerIsla(g); yield break; }   // AutoShot.Isla.cs
            if (pistaccio) { yield return RecorrerPistaccio(g); yield break; }   // AutoShot.Pistaccio.cs
            if (modoHud) { yield return RecorrerHud(g); yield break; }   // AutoShot.Hud.cs
            if (modoMenus) { yield return RecorrerMenus(g); yield break; }   // AutoShot.Menus.cs
            if (ui) { yield return RecorrerInterfaz(g, gordo); yield break; }
            if (corrales) { yield return RecorrerCorrales(g, gordo); yield break; }
            if (fumar) { yield return RecorrerFumar(g, gordo); yield break; }
            if (salto) { yield return RecorrerSalto(g); yield break; }
            if (peones) { yield return RecorrerPeones(g); yield break; }
            if (admin) { yield return RecorrerAdmin(g); yield break; }
            if (plantel) { yield return RecorrerPlantel(g); yield break; }
            if (remates) { yield return RecorrerRemates(g); yield break; }
            if (tolva) { yield return RecorrerTolva(g); yield break; }
            if (aspi) { yield return RecorrerAspi(g); yield break; }
            if (riego) { yield return RecorrerRiego(g); yield break; }
            if (cotorras) { yield return RecorrerCotorras(g); yield break; }
            if (cano) { yield return RecorrerCano(g); yield break; }
            if (deuda) { yield return RecorrerDeuda(g); yield break; }
            if (modoCueva != null) { yield return RecorrerLineaCueva(g); yield break; }   // AutoShot.Galeria.cs
            if (cueva) { yield return RecorrerCueva(g); yield break; }
            if (macetas) { yield return RecorrerMacetas(g); yield break; }
            if (humedad) { yield return RecorrerHumedad(g); yield break; }
            if (rancho) { yield return RecorrerRancho(g); yield break; }
            if (agarre) { yield return RecorrerAgarre(g); yield break; }
            if (tutorial) { yield return RecorrerTutorial(g); yield break; }
            if (tiro) { yield return RecorrerTiro(g); yield break; }
            if (bj) { yield return RecorrerBlackjack(g); yield break; }
            if (brujo) { yield return RecorrerBrujo(g); yield break; }
            if (hallazgos) { yield return RecorrerHallazgos(g); yield break; }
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

        // La cueva, tanda 1 (ROADMAP §8.17).
        IEnumerator RecorrerCueva(Game g)
        {
            string P(string n) => System.IO.Path.Combine(dir, n);
            var cv = g.cueva;
            if (!cv) { Debug.LogWarning("[Cosecha] autoshot-cueva: no hay cueva"); Application.Quit(); yield break; }
            g.SetPaused(false);
            var c = cv.Centro;
            // pies en «desde», los ojos a la altura de siempre mirando «hacia»
            void Mirar(Vector3 desde, Vector3 hacia)
            {
                var d = hacia - (desde + Vector3.up * g.player.eyeHeight);
                g.player.Teleport(desde, Mathf.Atan2(d.x, d.z), Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude));
            }
            // de las coordenadas de Blender (cueva.py) a las de la escena
            Vector3 B(float bx, float by, float bz) => c + new Vector3(-bx, bz, -by);
            float t0;
            Mirar(c + new Vector3(-1.5f, 0.05f, 8.5f), c + Vector3.up * 1.2f);
            yield return new WaitForSeconds(1.6f);
            ScreenCapture.CaptureScreenshot(P("cueva_01_lejos.png"));
            yield return new WaitForSeconds(0.3f);
            Mirar(c + new Vector3(0.4f, 0.05f, 2.2f), c + new Vector3(0, 0.2f, 0));
            yield return new WaitForSeconds(0.8f);
            ScreenCapture.CaptureScreenshot(P("cueva_02_candado.png"));
            yield return new WaitForSeconds(0.3f);
            g.Trampilla();   // con candado: el aviso
            yield return new WaitForSeconds(0.6f);
            ScreenCapture.CaptureScreenshot(P("cueva_03_aviso.png"));
            yield return new WaitForSeconds(0.3f);
            g.S.cuotas = Deuda.Cuotas; g.S.won = true;
            yield return new WaitForSeconds(1.3f);
            ScreenCapture.CaptureScreenshot(P("cueva_04_sin_candado.png"));
            yield return new WaitForSeconds(0.3f);
            Mirar(c + new Vector3(-0.6f, 0.05f, 4.2f), c + new Vector3(0, 0.4f, 0));
            yield return new WaitForSeconds(0.6f);
            ScreenCapture.CaptureScreenshot(P("cueva_05_castillete.png"));
            yield return new WaitForSeconds(0.3f);
            Mirar(c + new Vector3(0.3f, 0.05f, 2.0f), c + new Vector3(0, 0.6f, 0));
            yield return new WaitForSeconds(0.3f);
            t0 = Time.time;
            g.Trampilla();   // sube del guardado, abre las tapas, te subís y baja
            yield return new WaitForSeconds(1.15f);
            ScreenCapture.CaptureScreenshot(P("cueva_05b_sube.png"));
            while (!g.Montado && Time.time - t0 < 5f) yield return null;
            Debug.Log($"[Cosecha] AutoShot cueva: subido {g.Montado} a los {Time.time - t0:0.00} s, viaja {g.Mc.Viajando}");
            yield return new WaitForSeconds(Cueva.Subida + 0.35f);
            g.player.yaw = 0; g.player.pitch = -0.1f;
            yield return new WaitForSeconds(0.25f);
            ScreenCapture.CaptureScreenshot(P("cueva_06_arranca.png"));
            yield return new WaitForSeconds(0.25f);
            g.player.pitch = 1.3f;
            yield return new WaitForSeconds(0.9f);
            ScreenCapture.CaptureScreenshot(P("cueva_07_mirando_arriba.png"));
            Debug.Log($"[Cosecha] AutoShot cueva: a {Time.time - t0:0.0} s, prof {g.Mc.Prof:0.0} m, sol {RenderSettings.sun?.intensity:0.00}, niebla {RenderSettings.fogEndDistance:0}");
            g.player.pitch = -0.35f; g.player.yaw = 0.8f;
            yield return new WaitForSeconds(1.0f);
            ScreenCapture.CaptureScreenshot(P("cueva_08_pozo.png"));
            g.player.pitch = -0.05f; g.player.yaw = 0;
            while (g.Montado) yield return null;
            Debug.Log($"[Cosecha] AutoShot cueva: llegó a los {Time.time - t0:0.00} s, abajo {g.Mc.Abajo}, en la cueva {g.EnCueva}, pies {g.player.transform.position}");
            yield return new WaitForSeconds(1.2f);
            ScreenCapture.CaptureScreenshot(P("cueva_09_llegada.png"));
            yield return new WaitForSeconds(0.3f);
            // línea cueva (vuelta 2): estas cuatro tenían las coordenadas de la galería chica de antes; ahora salen de
            // dónde están de verdad la boca, los grupos y el salón (los mismos lugares que -autoshot-galeria)
            var salonV = SalonC(g); var bocaV = PieC(g, c + new Vector3(0.3f, 0, 9.6f));
            var alFondo = new Vector3(salonV.x - bocaV.x, 0, salonV.z - bocaV.z).normalized;
            Mirar(PieC(g, c + new Vector3(0, 0, 2.4f)), bocaV + Vector3.up * 1.5f);
            yield return new WaitForSeconds(0.6f);
            ScreenCapture.CaptureScreenshot(P("cueva_10_galeria.png"));
            yield return new WaitForSeconds(0.3f);
            Mirar(bocaV, salonV + Vector3.up * 2.2f);
            yield return new WaitForSeconds(0.6f);
            ScreenCapture.CaptureScreenshot(P("cueva_11_macetas.png"));
            yield return new WaitForSeconds(0.3f);
            Mirar(PieC(g, salonV + alFondo * 12.5f), salonV + Vector3.up * 2.6f);
            yield return new WaitForSeconds(0.6f);
            ScreenCapture.CaptureScreenshot(P("cueva_12_rincon.png"));
            yield return new WaitForSeconds(0.3f);
            Mirar(PieC(g, salonV), salonV - alFondo * 5f + Vector3.up * 8f);
            yield return new WaitForSeconds(0.6f);
            ScreenCapture.CaptureScreenshot(P("cueva_13_techo.png"));
            yield return new WaitForSeconds(0.3f);
            // hongos: el primer grupo, de cerca
            Transform hongo = null, ver = null;
            foreach (var t in cv.GetComponentsInChildren<Transform>()) { if (t.name == "Hongos0") hongo = t; if (t.name == "HongosVer0") ver = t; }
            if (hongo && ver)
            {
                Mirar(ver.position + Vector3.up * 0.06f, hongo.position + Vector3.down * 0.2f);
                yield return new WaitForSeconds(0.6f);
                ScreenCapture.CaptureScreenshot(P("cueva_14_hongos.png"));
                yield return new WaitForSeconds(0.3f);
            }
            // vuelta: a la plataforma y arriba
            Mirar(B(0, -1.4f, -HondoPies(cv)), B(0, 3f, -58.4f));
            yield return new WaitForSeconds(0.5f);
            Debug.Log($"[Cosecha] AutoShot cueva: junto al montacargas {g.NearMontacargas}");
            ScreenCapture.CaptureScreenshot(P("cueva_15_volver.png"));
            yield return new WaitForSeconds(0.3f);
            t0 = Time.time;
            g.SubirDeLaCueva();
            yield return new WaitForSeconds(Cueva.Subida + 3.2f);
            g.player.pitch = 0.9f;
            yield return new WaitForSeconds(0.4f);
            ScreenCapture.CaptureScreenshot(P("cueva_16_subiendo.png"));
            g.player.pitch = 0;
            while (g.Montado) yield return null;
            yield return null;
            Debug.Log($"[Cosecha] AutoShot cueva: arriba a los {Time.time - t0:0.00} s, sol {RenderSettings.sun?.intensity:0.00}, pies {g.player.transform.position}, afuera {!g.Abajo}");
            yield return new WaitForSeconds(1.0f);
            ScreenCapture.CaptureScreenshot(P("cueva_17_arriba.png"));
            // te bajás y te alejás: se guarda solo
            Mirar(c + new Vector3(0.5f, 0.05f, 4.6f), c + new Vector3(0, 0.6f, 0));
            yield return new WaitForSeconds(2.6f);
            Debug.Log($"[Cosecha] AutoShot cueva: alejado, guardado {g.Mc.Guardado}, tapas {cv.Abre:0.00}");
            ScreenCapture.CaptureScreenshot(P("cueva_18_guardado.png"));
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        static float HondoPies(CuevaVista cv) => Cueva.Hondo - 0.06f;

        // La cueva, tanda 5 (Rancho.cs): el rancho de lejos, el pizarrón con el pedido, adentro con la cama, cumplir el
        // pedido tirando a la jaula, dormir (el negro, la mañana con lo que creció) y un pedido que se vence.
        IEnumerator RecorrerRancho(Game g)
        {
            string P(string n) => System.IO.Path.Combine(dir, n);
            var cv = g.cueva; var rv = g.rancho;
            if (!cv || !rv) { Debug.LogWarning("[Cosecha] autoshot-rancho: no hay cueva o rancho"); Application.Quit(); yield break; }
            g.SetPaused(false);
            var S = g.S;
            S.cuotas = Deuda.Cuotas; S.won = true;
            for (int c = 0; c < Razas.Count; c++) S.plantas[c] = Economy.PlantasMax;
            foreach (var t in new[] { "tijeras", "aspi", "boq", "moto", "carre" }) S.Give(t);
            S.SetLv("rinde", 3); S.SetLv("fert", 6); S.SetLv("tost", 5); S.SetLv("moch", 8); S.mayor = Economy.Mayor.Length - 1;
            S.money = 30000000;
            g.field.Sync(S, false); g.viewModel?.SwitchTool(g.Tool);
            var c0 = cv.Centro;
            void Mirar(Vector3 desde, Vector3 hacia)
            {
                if (g.Paused) g.SetPaused(false);   // si la ventana perdió el foco, el juego se pausó solo
                var d = hacia - (desde + Vector3.up * g.player.eyeHeight);
                g.player.Teleport(desde, Mathf.Atan2(d.x, d.z), Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude));
            }
            Vector3 Pie(Vector3 p) { p.y = cv.PisoEn(p.x, p.z) + 0.05f; return p; }
            Vector3 Grupo(int gr) { var m = Vector3.zero; int n = 0; foreach (var p in g.field.cueva) if (Macetas.Grupo(p.maceta) == gr) { m += p.root.position; n++; } return n > 0 ? m / n : c0; }
            Mirar(c0 + new Vector3(0.3f, 0.05f, 2.0f), c0 + new Vector3(0, 0.6f, 0));
            yield return new WaitForSeconds(0.4f);
            g.Trampilla();
            float t0 = Time.time;
            while ((!g.EnCueva || g.Montado) && Time.time - t0 < 14f) yield return null;
            yield return new WaitForSeconds(0.6f);
            Debug.Log($"[Cosecha] AutoShot rancho: antes de prender, pizarrón abierto {Rancho.Abierto(S)}, pedido {Rancho.Hay(S)}");
            // prender dos grupos: aparece el primer pedido, y el grupo 1 pasa a la raza que piden
            g.Buy(Macetas.KeyLuz(0)); g.Buy(Macetas.KeyLuz(1)); g.Buy(Macetas.KeyLuz(1));
            yield return Hasta(() => Rancho.Hay(S), 2f);
            int raza = Rancho.Raza(S);
            g.ElegirRazaCueva(0, raza);
            Debug.Log($"[Cosecha] AutoShot rancho: primer pedido {Rancho.Frase(S)} (premio {S.ranPremio:0}, {S.ranNoches} noches), pizarrón «{Rancho.Tiza(S).Replace('\n', '/')}»");
            var ro = rv.transform.position; var fr = rv.despertar ? rv.despertar.forward : rv.transform.forward; fr.y = 0; fr.Normalize();
            var lado = new Vector3(-fr.z, 0, fr.x);
            // 1. el rancho de lejos, desde la sala
            Mirar(Pie(ro + fr * 5.6f + lado * 1.2f), ro + Vector3.up * 1.2f);
            yield return new WaitForSeconds(1.0f);
            ScreenCapture.CaptureScreenshot(P("rancho_01_lejos.png"));
            yield return new WaitForSeconds(0.2f);
            // 2. el pizarrón de cerca, con el pedido escrito
            var tz = rv.tiza ? rv.tiza.transform.position : ro + Vector3.up * 1.4f;
            Mirar(Pie(rv.pizarron.position), tz);
            yield return new WaitForSeconds(0.8f);
            ScreenCapture.CaptureScreenshot(P("rancho_02_pizarron.png"));
            Debug.Log($"[Cosecha] AutoShot rancho: frente al pizarrón {g.NearPizarron}, tiza a {Vector3.Distance(g.player.cam.transform.position, tz):0.00} m");
            yield return new WaitForSeconds(0.2f);
            // 3. adentro, frente a la cama
            var camaR = PlantField.FindDeep(rv.transform, "Cama"); var cb = camaR && camaR.GetComponent<Renderer>() ? camaR.GetComponent<Renderer>().bounds.center : rv.cama.position;
            Mirar(Pie(rv.despertar ? rv.despertar.position + fr * 0.45f + lado * 0.25f : rv.cama.position), cb + Vector3.up * 0.05f);
            yield return new WaitForSeconds(0.8f);
            ScreenCapture.CaptureScreenshot(P("rancho_03_cama.png"));
            Debug.Log($"[Cosecha] AutoShot rancho: frente a la cama {g.NearCama}");
            yield return new WaitForSeconds(0.2f);
            // 4. cumplir el pedido: cosechar el grupo 1 (sin moho) y tirar a la jaula, dos veces
            var g0 = Grupo(0);
            var pj = c0 + new Vector3(0, 0, Cueva.Plat / 2 + 2.2f); pj.y = cv.PisoEn(pj.x, pj.z) + 0.05f;
            for (int vuelta = 0; vuelta < 3 && Rancho.Hay(S); vuelta++)
            {
                S.humedad[0] = 0;
                foreach (var p in g.field.cuevaActivas) if (Macetas.Grupo(p.maceta) == 0) { p.g = 0.999f; p.moho = 0; }
                yield return null; yield return null;
                Mirar(Pie(g0 + AfueraC(g, 0) * 3.0f), g0 + Vector3.up * 0.45f);   // desde afuera del grupo: ahora son 16 macetas
                yield return new WaitForSeconds(0.3f);
                g.forzarAspirar = true;
                float tA = Time.time;
                while (Time.time - tA < 3.2f) yield return null;
                g.forzarAspirar = false;
                int tk = S.bag;
                Mirar(pj, g.JaulaBoca);
                yield return new WaitForSeconds(0.4f);
                // la última vuelta completa el pedido (con lo que da un grupo, llenarlo lleva varias cosechas)
                if (vuelta == 2 && Rancho.Hay(S)) S.ranLleva = Mathf.Max(S.ranLleva, S.ranPide - 2);
                int llevaAntes = S.ranLleva; bool habia = Rancho.Hay(S);
                g.forzarTiro = true;
                float tT = Time.time;
                while (S.bag > 0 && Time.time - tT < 6f) yield return null;
                g.forzarTiro = false;
                yield return new WaitForSeconds(1.4f);
                Debug.Log($"[Cosecha] AutoShot rancho: vuelta {vuelta + 1}: aspiró {tk}, el pedido pasó de {llevaAntes} a {(Rancho.Hay(S) ? S.ranLleva : -1)}/{S.ranPide}, cumplidos {S.ranHechos}, jaula {g.Carga.N}");
                if (vuelta == 0) ScreenCapture.CaptureScreenshot(P("rancho_04_jaula.png"));
                if (habia && !Rancho.Hay(S)) ScreenCapture.CaptureScreenshot(P("rancho_05_cumplido.png"));
                yield return new WaitForSeconds(0.3f);
                if (g.Carga.Lleno(S)) { g.MandarCarga(); yield return Hasta(() => g.Mc.Abajo && !g.Carga.Enviada, 30f); }
            }
            // 5. dormir: el grupo 2 (LED, sin ventilar) recién cosechado, para que madure y se mohosee de noche
            foreach (var p in g.field.cuevaActivas) if (Macetas.Grupo(p.maceta) == 1) { p.g = 0.3f; p.moho = 0; }
            S.humedad[1] = 0.5f;
            Mirar(Pie(rv.cama.position), cb);
            yield return new WaitForSeconds(0.5f);
            float plata = S.money; int noches = S.noches;
            if (g.Paused) g.SetPaused(false); S.sinSueno = 0; g.Dormir();
            yield return new WaitForSeconds(Rancho.SuenoIda + 0.8f);
            ScreenCapture.CaptureScreenshot(P("rancho_06_noche.png"));
            yield return Hasta(() => !g.Durmiendo, 8f);
            yield return new WaitForSeconds(0.6f);
            ScreenCapture.CaptureScreenshot(P("rancho_07_manana.png"));
            var (ar, ab, mo) = g.UltimaNoche;
            Debug.Log($"[Cosecha] AutoShot rancho: durmió {S.noches - noches} noche; maduraron {ab} abajo y {ar} arriba, {mo} cogollos con moho; humedad 2 {Humedad.Pct(Humedad.Nivel(S, 1))}; pedido nuevo {g.UltimoAmanecer.nuevo} ({Rancho.Frase(S)}, {S.ranNoches} noches); plata igual {Mathf.Approximately(plata, S.money)}");
            // vuelta 2: recién levantado no hay sueño; la cama no te deja y te lo dice
            int otra = S.noches; g.Dormir();
            yield return new WaitForSeconds(0.7f);
            ScreenCapture.CaptureScreenshot(P("rancho_07b_desvelo.png"));
            Debug.Log($"[Cosecha] AutoShot rancho: recién levantado: desvelado {Rancho.Desvelado(S)} (faltan {S.sinSueno:0} s), durmiendo {g.Durmiendo}, noches de más {S.noches - otra}; «{Rancho.FraseDesvelo(S)}»");
            yield return new WaitForSeconds(4.3f);
            // 6. dos noches más sin cumplir: el pedido se vence y llega otro
            int fallados = S.ranFallados;
            // la primera noche trajo uno nuevo (el de antes se cumplió): a la segunda le queda una, a la tercera vence
            for (int k = 0; k < 2; k++) { if (g.Paused) g.SetPaused(false); S.sinSueno = 0; g.Dormir(); yield return Hasta(() => !g.Durmiendo, 8f); yield return new WaitForSeconds(0.2f); }
            yield return new WaitForSeconds(0.4f);
            ScreenCapture.CaptureScreenshot(P("rancho_08_vencido.png"));
            Debug.Log($"[Cosecha] AutoShot rancho: después de dos noches más, vencidos {S.ranFallados - fallados}, pedido {Rancho.Frase(S)} ({S.ranNoches} noches), noches dormidas {S.noches}");
            yield return new WaitForSeconds(5f);
            // 7. la galería con el rancho al fondo, desde la parada
            Mirar(Pie(c0 + new Vector3(0, 0, Cueva.Plat / 2 + 1.0f) + (ro - c0).normalized * 0.5f), ro + Vector3.up * 1.4f);
            yield return new WaitForSeconds(0.8f);
            ScreenCapture.CaptureScreenshot(P("rancho_09_galeria.png"));
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        // La cueva, tanda 4 (Humedad.cs): la humedad en el HUD, el moho en las plantas y en lo cosechado, el tablero con la
        // ventilación, el ventilador y el extractor andando, y lo que paga la jaula con cogollos con moho.
        // El agarre de lo cortado (bug del 23/12: cogollos que quedan en el piso). Corta una planta con cada herramienta,
        // normal y con corte justo, quieto, soltando enseguida o dándose vuelta, y cuenta adónde fue cada cogollo.
        // Después prueba levantar cogollos tirados en el pasto, adelante y a los pies.
        IEnumerator RecorrerAgarre(Game g)
        {
            g.SetPaused(false);
            var S = g.S; S.money = 1e7f;
            Plant planta = null;
            foreach (var p in g.field.plants) if (p.root && p.root.gameObject.activeInHierarchy) { planta = p; break; }
            if (planta == null) { Debug.Log("[Cosecha] AutoShot agarre: no hay plantas"); Application.Quit(); yield break; }
            var top = planta.Top; var fuera = new Vector3(-top.x, 0, -top.z); if (fuera.sqrMagnitude < 0.01f) fuera = Vector3.forward; fuera.Normalize();
            void Mirar(Vector3 desde, Vector3 a, float giro = 0)
            {
                if (g.Paused) g.SetPaused(false);
                var d = a - (desde + Vector3.up * g.player.eyeHeight);
                g.player.Teleport(desde, Mathf.Atan2(d.x, d.z) + giro, Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude));
            }
            Vector3 desdeP = top + fuera * 1.3f; desdeP.y = GroundShape.Height(desdeP.x, desdeP.z);
            int perdidosTotal = 0;
            string P(string f) => System.IO.Path.Combine(dir, f);
            IEnumerator Corte(string nombre, bool justo, int modo)
            {
                foreach (var p in g.field.plants) if (p.root && p.root.gameObject.activeInHierarchy) { p.g = 1; p.res = null; }
                g.VaciarTanque(); g.LimpiarSueltos();
                Mirar(desdeP, top + Vector3.down * 0.2f);
                yield return new WaitForSeconds(0.4f);
                int c0 = g.cogollosCortados; int cuts0 = S.cuts;
                g.forzarAspirar = true;
                float t0 = Time.time;
                while (Time.time - t0 < 5f && (justo ? g.prog < 0.84f : S.cuts == cuts0)) yield return null;
                if (modo == 0 && !justo) { float t1 = Time.time; while (Time.time - t1 < 1.2f) yield return null; }
                g.forzarAspirar = false;
                if (modo == 2) Mirar(desdeP, top, Mathf.PI);
                if (nombre.Contains("tijeras_justo_quieto")) { yield return new WaitForSeconds(0.25f); ScreenCapture.CaptureScreenshot(P("agarre_" + nombre + ".png")); }
                float tw = Time.time; while (Time.time - tw < 4.5f) yield return null;
                int cortados = g.cogollosCortados - c0, adentro = S.bag, piso = g.SueltosQuietos, aire = g.SueltosVolando;
                int perdidos = cortados - adentro - piso - aire; perdidosTotal += piso + aire + Mathf.Max(0, perdidos);
                Debug.Log($"[Cosecha] AutoShot agarre: {nombre,-28} cortó {S.cuts - cuts0} plantas, {cortados,2} cogollos → tanque {adentro,2}, piso {piso,2}, aire {aire}, borrados {perdidos}");
                if (piso > 0 && nombre.Contains("aspi")) { Mirar(desdeP, top + Vector3.down * 1.2f); yield return null; ScreenCapture.CaptureScreenshot(P("agarre_" + nombre + ".png")); yield return new WaitForSeconds(0.2f); }
            }
            IEnumerator Piso(string nombre, bool aLosPies)
            {
                foreach (var p in g.field.plants) p.g = 0;   // que no se corte nada de al lado
                g.VaciarTanque(); g.LimpiarSueltos();
                var pos = desdeP + fuera * 3f; pos.y = GroundShape.Height(pos.x, pos.z);
                var adelante = -fuera; var lado = new Vector3(-adelante.z, 0, adelante.x);
                for (int k = 0; k < 6; k++)
                {
                    var q = aLosPies ? pos + adelante * (0.35f + 0.1f * k) + lado * (k % 2 == 0 ? 0.35f : -0.35f)
                                     : pos + adelante * (1.0f + 0.25f * k) + lado * ((k % 3) - 1) * 0.4f;
                    q.y = GroundShape.Height(q.x, q.z) + 0.06f; g.SoltarSuelto(q, 1);
                }
                // mirando al frente (a los pies) o un poco para abajo (adelante), como se mira caminando
                g.player.Teleport(pos, Mathf.Atan2(adelante.x, adelante.z), aLosPies ? -0.1f : -0.3f);
                yield return new WaitForSeconds(0.3f);
                g.forzarAspirar = true;
                float t0 = Time.time; while (Time.time - t0 < 3f) yield return null;
                g.forzarAspirar = false;
                yield return new WaitForSeconds(1f);
                Debug.Log($"[Cosecha] AutoShot agarre: {nombre,-28} 6 en el pasto → tanque {S.bag}, quedaron {g.SueltosQuietos}");
            }
            yield return Corte("mano", false, 0);
            yield return Piso("mano_piso_adelante", false);
            yield return Piso("mano_piso_a_los_pies", true);
            S.Give("tijeras"); g.viewModel?.SwitchTool(g.Tool);
            yield return Corte("tijeras", false, 0);
            yield return Corte("tijeras_suelta", false, 1);
            yield return Corte("tijeras_se_da_vuelta", false, 2);
            S.Give("justo");
            yield return Corte("tijeras_justo_quieto", true, 0);
            yield return Corte("tijeras_justo_se_da_vuelta", true, 2);
            yield return Piso("tijeras_piso_adelante", false);
            yield return Piso("tijeras_piso_a_los_pies", true);
            S.Give(AspiRota.Item); g.viewModel?.SwitchTool(g.Tool);
            yield return new WaitForSeconds(0.5f);
            yield return Corte("aspi", false, 0);
            yield return Corte("aspi_suelta", false, 1);
            yield return Corte("aspi_se_da_vuelta", false, 2);
            yield return Corte("aspi_justo_quieto", true, 0);
            yield return Corte("aspi_justo_se_da_vuelta", true, 2);
            // una cosecha grande: motoaspiradora (8 plantas por corte) con rinde alto, soltando enseguida
            S.Give("boq"); S.Give("moto"); S.SetLv("rinde", 3);
            yield return Corte("moto_rinde_suelta", false, 1);
            yield return Corte("moto_rinde_justo", true, 2);
            yield return Piso("aspi_piso_adelante", false);
            yield return Piso("aspi_piso_a_los_pies", true);
            Debug.Log($"[Cosecha] AutoShot agarre: en total quedaron afuera {perdidosTotal} cogollos cortados");
            Application.Quit();
        }

        IEnumerator RecorrerHumedad(Game g)
        {
            string P(string n) => System.IO.Path.Combine(dir, n);
            var cv = g.cueva;
            if (!cv) { Debug.LogWarning("[Cosecha] autoshot-humedad: no hay cueva"); Application.Quit(); yield break; }
            g.SetPaused(false);
            var S = g.S;
            S.cuotas = Deuda.Cuotas; S.won = true;
            for (int c = 0; c < Razas.Count; c++) S.plantas[c] = Economy.PlantasMax;
            foreach (var t in new[] { "tijeras", "aspi", "boq", "moto", "carre" }) S.Give(t);
            S.SetLv("rinde", 3); S.SetLv("fert", 6); S.SetLv("tost", 5); S.SetLv("moch", 8); S.mayor = Economy.Mayor.Length - 1;
            S.money = 1e8f;   // vuelta 2: las lámparas salen bastante más
            g.field.Sync(S, false); g.viewModel?.SwitchTool(g.Tool);
            var c0 = cv.Centro;
            void Mirar(Vector3 desde, Vector3 hacia)
            {
                var d = hacia - (desde + Vector3.up * g.player.eyeHeight);
                g.player.Teleport(desde, Mathf.Atan2(d.x, d.z), Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude));
            }
            Vector3 Pie(Vector3 p) { p.y = cv.PisoEn(p.x, p.z) + 0.05f; return p; }
            Vector3 Grupo(int gr) { var m = Vector3.zero; int n = 0; foreach (var p in g.field.cueva) if (Macetas.Grupo(p.maceta) == gr) { m += p.root.position; n++; } return n > 0 ? m / n : c0; }
            Mirar(c0 + new Vector3(0.3f, 0.05f, 2.0f), c0 + new Vector3(0, 0.6f, 0));
            yield return new WaitForSeconds(0.4f);
            g.Trampilla();
            float t0 = Time.time;
            while ((!g.EnCueva || g.Montado) && Time.time - t0 < 14f) yield return null;
            yield return new WaitForSeconds(0.6f);
            // sodio, LED y sol; la humedad de cada uno ya subida
            g.Buy(Macetas.KeyLuz(0)); g.Buy(Macetas.KeyLuz(1)); g.Buy(Macetas.KeyLuz(1)); g.Buy(Macetas.KeyLuz(2)); g.Buy(Macetas.KeyLuz(2)); g.Buy(Macetas.KeyLuz(2));
            g.ElegirRazaCueva(1, 2); g.ElegirRazaCueva(2, 3);
            S.humedad[0] = 0.42f; S.humedad[1] = 0.78f; S.humedad[2] = 0.97f;
            foreach (var p in g.field.cuevaActivas) p.g = 0.999f;   // maduran el próximo cuadro y tiran el moho con la humedad de su grupo
            yield return new WaitForSeconds(0.5f);
            int mh = 0; foreach (var p in g.field.cuevaActivas) for (int s = 0; s < 31; s++) if ((p.moho & (1 << s)) != 0) mh++;
            Debug.Log($"[Cosecha] AutoShot humedad: humedad {Humedad.Pct(Humedad.Nivel(S, 0))}/{Humedad.Pct(Humedad.Nivel(S, 1))}/{Humedad.Pct(Humedad.Nivel(S, 2))}, equilibrio {Humedad.Equilibrio(S, 0):0.00}/{Humedad.Equilibrio(S, 1):0.00}/{Humedad.Equilibrio(S, 2):0.00}, cogollos con moho en las plantas {mh}");
            var g0 = Grupo(0); var g1 = Grupo(1); var g2 = Grupo(2);
            // el grupo del sol, con moho, y la píldora de la humedad
            var pg2 = Pie(g2 + AfueraC(g, 2) * 3.2f);   // línea cueva (vuelta 2): desde afuera del grupo, que ahora tiene 16 macetas
            Mirar(pg2, g2 + Vector3.up * 0.45f);
            yield return new WaitForSeconds(1.0f);
            ScreenCapture.CaptureScreenshot(P("humedad_01_moho.png"));
            yield return new WaitForSeconds(0.2f);
            // el tablero con la ventilación
            var tab = cv.palancas != null && cv.palancas.Length > 1 && cv.palancas[1] ? cv.palancas[1].position : cv.tableroSpot.position;
            var fuera = new Vector3(c0.x - tab.x, 0, c0.z - tab.z).normalized;
            var frenteTab = Pie(tab + fuera * 1.9f);
            Mirar(frenteTab, tab + Vector3.down * 0.1f);
            yield return new WaitForSeconds(0.4f);
            g.OpenTablero(true);
            yield return new WaitForSeconds(0.3f);
            g.hud?.ShopAlFinal();
            yield return new WaitForSeconds(0.4f);
            ScreenCapture.CaptureScreenshot(P("humedad_02_tablero.png"));
            yield return new WaitForSeconds(0.2f);
            bool v0 = g.Buy(Humedad.KeyVent(0)), v1 = g.Buy(Humedad.KeyVent(1)), v2 = g.Buy(Humedad.KeyVent(2)) && g.Buy(Humedad.KeyVent(2));
            yield return new WaitForSeconds(0.3f);
            g.hud?.ShopAlFinal();
            yield return new WaitForSeconds(0.4f);
            ScreenCapture.CaptureScreenshot(P("humedad_03_tablero_comprado.png"));
            yield return new WaitForSeconds(0.2f);
            Debug.Log($"[Cosecha] AutoShot humedad: compró ventilación {v0}/{v1}/{v2} → {Humedad.Vent(S, 0)}/{Humedad.Vent(S, 1)}/{Humedad.Vent(S, 2)}, equilibrio {Humedad.Equilibrio(S, 0):0.00}/{Humedad.Equilibrio(S, 1):0.00}/{Humedad.Equilibrio(S, 2):0.00}, plata {S.money:0}");
            g.OpenTablero(false);
            yield return new WaitForSeconds(0.3f);
            // el ventilador y el extractor, andando
            for (int gr = 0; gr < Macetas.Grupos; gr++)
            {
                var vp = cv.VentPos != null && gr < cv.VentPos.Length ? cv.VentPos[gr] : Grupo(gr);
                var c = Grupo(gr); var dv = new Vector3(c.x - vp.x, 0, c.z - vp.z).normalized; var lado = new Vector3(-dv.z, 0, dv.x);
                Mirar(Pie(vp - dv * 2.4f + lado * 1.3f), vp + Vector3.up * 0.9f);   // del lado de afuera: adelante están las macetas
                yield return new WaitForSeconds(1.0f);
                ScreenCapture.CaptureScreenshot(P($"humedad_04_vent{gr + 1}.png"));
                yield return new WaitForSeconds(0.2f);
                Debug.Log($"[Cosecha] AutoShot humedad: ventilación {gr + 1} en {vp}, a {new Vector2(vp.x - c.x, vp.z - c.z).magnitude:0.00} m del grupo, activa {cv.ventilacion[gr] && cv.ventilacion[gr].gameObject.activeSelf}");
            }
            // cosechar el grupo del sol: salen cogollos con moho
            Mirar(Pie(g2 + AfueraC(g, 2) * 3.0f), g2 + Vector3.up * 0.5f);
            yield return new WaitForSeconds(0.4f);
            int antes = S.bag, mAntes = S.moho;
            g.forzarAspirar = true;
            float tA = Time.time;
            while (Time.time - tA < 1.2f) yield return null;
            ScreenCapture.CaptureScreenshot(P("humedad_05_aspira.png"));
            while (Time.time - tA < 3.4f) yield return null;
            g.forzarAspirar = false;
            Debug.Log($"[Cosecha] AutoShot humedad: aspiró {S.bag - antes} cogollos, {S.moho - mAntes} con moho (tanque {S.bag}, dorados {S.gold}, moho {S.moho})");
            // a la jaula: lo que vale la carga con moho
            var pj = c0 + new Vector3(0, 0, Cueva.Plat / 2 + 2.2f); pj.y = cv.PisoEn(pj.x, pj.z) + 0.05f;
            Mirar(pj, g.JaulaBoca);
            yield return new WaitForSeconds(0.5f);
            int nTk = S.bag;
            g.forzarTiro = true;
            float tT = Time.time;
            while (S.bag > 0 && Time.time - tT < 6f) yield return null;
            g.forzarTiro = false;
            yield return new WaitForSeconds(1.5f);
            ScreenCapture.CaptureScreenshot(P("humedad_06_jaula.png"));
            Debug.Log($"[Cosecha] AutoShot humedad: tiró {nTk - S.bag}, en la jaula {g.Carga.N} (${g.Carga.Valor:0}), moho en el tanque {S.moho}");
            // la galería, de lejos
            Mirar(Pie(c0 + new Vector3(0, 0, 2.4f)), (g0 + g1) / 2 + Vector3.up * 0.8f);
            yield return new WaitForSeconds(0.8f);
            ScreenCapture.CaptureScreenshot(P("humedad_07_galeria.png"));
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        // La cueva, tandas 2 y 3 (Macetas.cs): el tablero, las lámparas por nivel, cosechar abajo y la jaula como tolva.
        IEnumerator RecorrerMacetas(Game g)
        {
            string P(string n) => System.IO.Path.Combine(dir, n);
            var cv = g.cueva;
            if (!cv) { Debug.LogWarning("[Cosecha] autoshot-macetas: no hay cueva"); Application.Quit(); yield break; }
            g.SetPaused(false);
            var S = g.S;
            // la chacra terminada: deuda saldada, las seis razas, aspiradora completa, venta por fardo
            S.cuotas = Deuda.Cuotas; S.won = true;
            for (int c = 0; c < Razas.Count; c++) S.plantas[c] = Economy.PlantasMax;
            foreach (var t in new[] { "tijeras", "aspi", "boq", "moto", "carre" }) S.Give(t);
            S.SetLv("rinde", 3); S.SetLv("fert", 6); S.SetLv("tost", 5); S.SetLv("moch", 8); S.mayor = Economy.Mayor.Length - 1;
            S.money = 1e8f;   // vuelta 2: las lámparas salen bastante más
            g.field.Sync(S, false); g.viewModel?.SwitchTool(g.Tool);
            var c0 = cv.Centro;
            void Mirar(Vector3 desde, Vector3 hacia)
            {
                var d = hacia - (desde + Vector3.up * g.player.eyeHeight);
                g.player.Teleport(desde, Mathf.Atan2(d.x, d.z), Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude));
            }
            Vector3 B(float bx, float by, float bz) => c0 + new Vector3(-bx, bz, -by);
            float abajo = -Cueva.Hondo + 0.06f;
            // bajar
            Mirar(c0 + new Vector3(0.3f, 0.05f, 2.0f), c0 + new Vector3(0, 0.6f, 0));
            yield return new WaitForSeconds(0.4f);
            g.Trampilla();
            float t0 = Time.time;
            while ((!g.EnCueva || g.Montado) && Time.time - t0 < 14f) yield return null;
            yield return new WaitForSeconds(0.6f);
            Debug.Log($"[Cosecha] AutoShot macetas: abajo {g.EnCueva}, jaula toma {g.JaulaToma}, plantas activas {g.field.cuevaActivas.Count}");
            // el tablero, en la pared de la parada
            var ts = cv.tableroSpot ? cv.tableroSpot.position : B(0, -2.9f, -60);
            var tab = cv.palancas != null && cv.palancas.Length > 1 && cv.palancas[1] ? cv.palancas[1].position : ts;
            var fuera = new Vector3(c0.x - tab.x, 0, c0.z - tab.z).normalized;   // del tablero hacia la jaula
            Vector3 Pie(Vector3 p) { p.y = cv.PisoEn(p.x, p.z) + 0.05f; return p; }
            var frenteTab = Pie(tab + fuera * 1.9f);
            Mirar(frenteTab, tab + Vector3.down * 0.1f);
            yield return new WaitForSeconds(0.8f);
            ScreenCapture.CaptureScreenshot(P("macetas_01_tablero.png"));
            yield return new WaitForSeconds(0.3f);
            Debug.Log($"[Cosecha] AutoShot macetas: junto al tablero {g.NearTablero}");
            g.OpenTablero(true);
            yield return new WaitForSeconds(0.6f);
            ScreenCapture.CaptureScreenshot(P("macetas_02_menu.png"));
            yield return new WaitForSeconds(0.3f);
            bool b0 = g.Buy(Macetas.KeyLuz(0));
            yield return new WaitForSeconds(0.6f);
            ScreenCapture.CaptureScreenshot(P("macetas_03_menu_prendido.png"));
            yield return new WaitForSeconds(0.2f);
            Debug.Log($"[Cosecha] AutoShot macetas: compró la luz 0 {b0}, raza {Macetas.Raza(S, 0)}, activas {g.field.cuevaActivas.Count}, plata {S.money:0}");
            g.OpenTablero(false);
            yield return new WaitForSeconds(0.3f);   // al cerrar el menú se re-traba el mouse: apuntar después
            Mirar(frenteTab, tab + Vector3.down * 0.1f);
            yield return new WaitForSeconds(0.9f);
            ScreenCapture.CaptureScreenshot(P("macetas_04_llave.png"));
            // el primer grupo, recién prendido: plantas chicas bajo la luz naranja
            Vector3 Grupo(int gr) { var m = Vector3.zero; int n = 0; foreach (var p in g.field.cueva) if (Macetas.Grupo(p.maceta) == gr) { m += p.root.position; n++; } return n > 0 ? m / n : c0; }
            var g0 = Grupo(0);
            var haciaG0 = AfueraC(g, 0);   // línea cueva (vuelta 2): del grupo 1 hacia afuera del salón; ahora son 16 macetas por grupo
            Mirar(Pie(g0 + haciaG0 * 3.4f), g0 + Vector3.up * 0.55f);
            yield return new WaitForSeconds(1.2f);
            ScreenCapture.CaptureScreenshot(P("macetas_05_grupo1_chico.png"));
            yield return new WaitForSeconds(0.2f);
            foreach (var p in g.field.cuevaActivas) p.g = 1;
            yield return new WaitForSeconds(0.8f);
            ScreenCapture.CaptureScreenshot(P("macetas_06_grupo1_maduro.png"));
            // los tres grupos con las tres luces: LED violeta, sodio naranja, sol blanco
            g.Buy(Macetas.KeyLuz(0)); g.Buy(Macetas.KeyLuz(1)); g.Buy(Macetas.KeyLuz(2)); g.Buy(Macetas.KeyLuz(2)); g.Buy(Macetas.KeyLuz(2));
            g.ElegirRazaCueva(1, 2); g.ElegirRazaCueva(2, 3);
            foreach (var p in g.field.cuevaActivas) p.g = 1;
            Debug.Log($"[Cosecha] AutoShot macetas: luces {Macetas.Luz(S, 0)}/{Macetas.Luz(S, 1)}/{Macetas.Luz(S, 2)}, razas {Macetas.Raza(S, 0)}/{Macetas.Raza(S, 1)}/{Macetas.Raza(S, 2)}, activas {g.field.cuevaActivas.Count}");
            var pv = Pie(g0 + haciaG0 * 4.2f);
            Mirar(pv, Grupo(1) + Vector3.up * 0.9f);
            yield return new WaitForSeconds(1.2f);
            ScreenCapture.CaptureScreenshot(P("macetas_07_tres_luces.png"));
            var g2 = Grupo(2); var g1 = Grupo(1);
            var pg2 = Pie(g2 + AfueraC(g, 2) * 3.4f);
            Mirar(pg2, g2 + Vector3.up * 0.55f);
            yield return new WaitForSeconds(0.8f);
            ScreenCapture.CaptureScreenshot(P("macetas_08_sol.png"));
            yield return new WaitForSeconds(0.2f);
            // la galería entera desde la parada, con las tres luces
            Mirar(PieC(g, c0 + new Vector3(0.3f, 0, 9.6f)), SalonC(g) + Vector3.up * 2.2f);
            yield return new WaitForSeconds(0.8f);
            ScreenCapture.CaptureScreenshot(P("macetas_08b_galeria.png"));
            yield return new WaitForSeconds(0.2f);
            // el menú con las fotos de las razas
            Mirar(frenteTab, tab + Vector3.down * 0.1f);
            yield return new WaitForSeconds(0.4f);
            g.OpenTablero(true);
            yield return new WaitForSeconds(0.6f);
            ScreenCapture.CaptureScreenshot(P("macetas_09_menu_razas.png"));
            yield return new WaitForSeconds(0.2f);
            g.OpenTablero(false);
            // cosechar el grupo 1 con la aspiradora
            var pc = Pie(g0 + haciaG0 * 3.0f);
            Mirar(pc, g0 + Vector3.up * 0.55f);
            yield return new WaitForSeconds(0.4f);
            int antes = S.bag;
            g.forzarAspirar = true;
            float tA = Time.time;
            while (Time.time - tA < 2.4f) { yield return null; }
            ScreenCapture.CaptureScreenshot(P("macetas_10_aspira.png"));
            yield return new WaitForSeconds(0.1f);
            yield return new WaitForSeconds(1.2f);
            g.forzarAspirar = false;
            Debug.Log($"[Cosecha] AutoShot macetas: aspiró {S.bag - antes} cogollos (tanque {S.bag})");
            // a la jaula
            var pj = c0 + new Vector3(0, 0, Cueva.Plat / 2 + 2.2f); pj.y = cv.PisoEn(pj.x, pj.z) + 0.05f;
            Mirar(pj, g.JaulaBoca);
            yield return new WaitForSeconds(0.5f);
            if (S.bag < 30) g.TankAdd(5, 30);
            float plata0 = S.money; int bag0 = S.bag;
            g.forzarTiro = true;
            float tT = Time.time;
            while (S.bag > 0 && Time.time - tT < 6f) yield return null;
            yield return new WaitForSeconds(0.3f);
            ScreenCapture.CaptureScreenshot(P("macetas_11_jaula.png"));
            yield return new WaitForSeconds(0.1f);
            g.forzarTiro = false;
            yield return new WaitForSeconds(1.5f);
            Debug.Log($"[Cosecha] AutoShot macetas: tiró {bag0 - S.bag}, en la jaula {g.Carga.N} (${g.Carga.Valor:0}), sueltos quietos {g.SueltosQuietos}");
            ScreenCapture.CaptureScreenshot(P("macetas_12_jaula_cargada.png"));
            var pm = c0 + new Vector3(0.6f, 0, Cueva.Plat / 2 + 0.9f); pm.y = cv.PisoEn(pm.x, pm.z) + 0.05f;
            Mirar(pm, g.JaulaBoca);
            yield return new WaitForSeconds(0.3f);
            Debug.Log($"[Cosecha] AutoShot macetas: junto a la jaula {g.NearMontacargas}");
            g.MandarCarga();
            yield return new WaitForSeconds(1.6f);
            ScreenCapture.CaptureScreenshot(P("macetas_13_sube.png"));
            float tS = Time.time;
            while (!g.Mc.Arriba && Time.time - tS < 12f) yield return null;
            yield return new WaitForSeconds(0.2f);
            Debug.Log($"[Cosecha] AutoShot macetas: arriba a los {Time.time - tS + 1.6f:0.0} s, cobró {S.money - plata0:0}, jaula {g.Carga.N}, enviada {g.Carga.Enviada}");
            ScreenCapture.CaptureScreenshot(P("macetas_14_vendio.png"));
            while (!g.Mc.Abajo && Time.time - tS < 24f) yield return null;
            Debug.Log($"[Cosecha] AutoShot macetas: volvió a los {Time.time - tS + 1.6f:0.0} s, toma {g.JaulaToma}");
            yield return new WaitForSeconds(0.5f);
            ScreenCapture.CaptureScreenshot(P("macetas_15_volvio.png"));
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        // La casa del Gordo y la mesa del brujo (ROADMAP §8.10).
        IEnumerator RecorrerBrujo(Game g)
        {
            string P(string n) => System.IO.Path.Combine(dir, n);
            var casa = g.casa;
            if (!casa || !casa.puertaClub) { Debug.LogWarning("[Cosecha] autoshot-brujo: no hay casa"); Application.Quit(); yield break; }
            g.SetPaused(false);
            var pc = casa.puertaClub;
            void FrenteALaPuerta(float dist, float lado) { var p = pc.position + pc.forward * dist + pc.right * lado; var d = pc.position - p; g.player.Teleport(p, Mathf.Atan2(d.x, d.z), 0.02f); }
            FrenteALaPuerta(1.3f, 0.4f);
            yield return new WaitForSeconds(1.2f);
            ScreenCapture.CaptureScreenshot(P("brujo_0_cerrada.png"));
            yield return new WaitForSeconds(0.4f);
            g.S.earned = Timba.AbreCon + 100; g.S.money = 1500;
            yield return new WaitForSeconds(0.4f);
            ScreenCapture.CaptureScreenshot(P("brujo_1_puerta.png"));
            yield return new WaitForSeconds(0.3f);
            g.EntrarCasa();
            yield return new WaitForSeconds(Casa.Fundido * 0.6f);
            ScreenCapture.CaptureScreenshot(P("brujo_2_fundido.png"));
            yield return new WaitForSeconds(Casa.Fundido * 1.4f + 1.4f);
            ScreenCapture.CaptureScreenshot(P("brujo_3_adentro.png"));
            yield return new WaitForSeconds(2.5f);
            // una vista de costado de la sala, desde el rincón de la bola
            var s = casa.silla; var esq = s.position + s.right * 1.9f - s.forward * 0.6f + Vector3.up * 0.1f;
            var mira = casa.bandeja.position - esq;
            g.player.Teleport(esq, Mathf.Atan2(mira.x, mira.z), -0.12f);
            yield return new WaitForSeconds(0.8f);
            ScreenCapture.CaptureScreenshot(P("brujo_4_sala.png"));
            yield return new WaitForSeconds(0.3f);
            var cerca = s.position - s.forward * 0.6f; var ms = s.position - cerca;
            g.player.Teleport(cerca, Mathf.Atan2(ms.x, ms.z), -0.35f);
            yield return new WaitForSeconds(0.8f);
            ScreenCapture.CaptureScreenshot(P("brujo_5_banqueta.png"));
            yield return null;
            g.Sentarse();
            yield return new WaitForSeconds(1.6f);
            ScreenCapture.CaptureScreenshot(P("brujo_6_sentado.png"));
            yield return new WaitForSeconds(0.3f);
            g.ElegirModo(Modo.Ventaja);
            // dados de verdad (§8.24): la cámara sube sola, los dados ruedan con física y sale lo que queda arriba
            float rodo = Time.time;
            g.BrujoTirar(50);
            yield return new WaitForSeconds(0.2f);
            ScreenCapture.CaptureScreenshot(P("brujo_7_camara_sube.png"));
            yield return new WaitForSeconds(0.3f);
            ScreenCapture.CaptureScreenshot(P("brujo_7b_rodando_arriba.png"));
            while (g.BrujoRueda > 0) yield return null;
            var ult = g.BrujoUltima;
            Debug.Log($"[Cosecha] autoshot-brujo: tirada física en {Time.time - rodo:0.00} s → vos {ult?.A} y {ult?.B}, brujo {ult?.Gordo}, ganó={ult?.Gano}");
            yield return new WaitForSeconds(0.9f);
            ScreenCapture.CaptureScreenshot(P("brujo_8_resultado_arriba.png"));
            yield return new WaitForSeconds(Casa.MiraResultado + 0.6f);
            ScreenCapture.CaptureScreenshot(P("brujo_8b_resultado_sentado.png"));
            yield return new WaitForSeconds(0.3f);
            // otra tirada, con la vista de arriba fija (Tab), a cámara lenta para ver los dados en el aire
            g.BrujoVistaArriba(true);
            yield return new WaitForSeconds(0.8f);
            g.BrujoTirar(50);
            Time.timeScale = 0.3f;
            yield return new WaitForSecondsRealtime(1.3f);
            ScreenCapture.CaptureScreenshot(P("brujo_8c_arriba_en_el_aire.png"));
            yield return new WaitForSecondsRealtime(0.9f);
            ScreenCapture.CaptureScreenshot(P("brujo_8d_arriba_rodando.png"));
            Time.timeScale = 1f;
            while (g.BrujoRueda > 0) yield return null;
            yield return new WaitForSeconds(0.8f);
            ScreenCapture.CaptureScreenshot(P("brujo_8e_arriba_fija.png"));
            yield return new WaitForSeconds(0.3f);
            g.BrujoYa(Modo.Desventaja, 17, 4, 11, 50);
            yield return new WaitForSeconds(0.6f);
            ScreenCapture.CaptureScreenshot(P("brujo_8f_arriba_numeros.png"));
            g.BrujoVistaArriba(false);
            yield return new WaitForSeconds(0.9f);
            g.BrujoYa(Modo.TodoONada, 20, 0, 13, 50);
            casa.Quien(false)?.Decir(Brujo.Frase(true, g.S.brujo));
            yield return new WaitForSeconds(1.4f);
            ScreenCapture.CaptureScreenshot(P("brujo_9_veinte.png"));
            yield return new WaitForSeconds(0.3f);
            g.ElegirModo(Modo.Normal);
            g.BrujoYa(Modo.Normal, 9, 0, 9, 10);
            yield return new WaitForSeconds(1f);
            ScreenCapture.CaptureScreenshot(P("brujo_10_empate.png"));
            yield return null;
            g.Levantarse();
            var sal = casa.salida; var desde = sal.position + sal.forward * 0.4f; var ds = sal.position - sal.forward * 2f - desde;
            g.player.Teleport(desde, Mathf.Atan2(ds.x, ds.z), 0.22f);
            yield return new WaitForSeconds(0.8f);
            ScreenCapture.CaptureScreenshot(P("brujo_11_salida.png"));
            yield return null;
            // la E de la puerta: adentro de la casa (-40 m) no tiene que contar como cueva
            Debug.Log($"[Cosecha] autoshot-brujo: en la puerta, NearSalida={g.NearSalida} EnCueva={g.EnCueva}");
            g.SalirCasa();
            yield return new WaitForSeconds(2 * Casa.Fundido + 0.8f);
            ScreenCapture.CaptureScreenshot(P("brujo_12_afuera.png"));
            yield return new WaitForSeconds(0.4f);
            Debug.Log($"[Cosecha] autoshot-brujo: tiradas={g.S.brujo} neto={g.S.brujoNeto} plata={g.S.money} adentro={g.EnCasa}");
            Application.Quit();
        }

        // Hallazgos: el copo de lejos y de cerca (con la indicación), comerlo, la barra, venderla y los dos power ups.
        IEnumerator RecorrerHallazgos(Game g)
        {
            g.SetPaused(false);
            var hop = g.HopperPos;
            void Mirar(float dist, float pitch)
            {
                var p = g.HallazgoPos; var d = new Vector3(hop.x - p.x, 0, hop.z - p.z).normalized;
                var desde = p + d * dist;
                g.player.Teleport(desde, Mathf.Atan2(p.x - desde.x, p.z - desde.z), pitch);
            }
            g.PonerHallazgo(Hallazgo.Copo);
            Mirar(4.5f, -0.3f);
            yield return new WaitForSeconds(0.8f); yield return Shot("ha_1_copo_lejos");
            Mirar(1.5f, -0.6f);
            yield return new WaitForSeconds(0.5f); yield return Shot("ha_2_copo_indicacion");
            g.ComerHallazgo();
            yield return new WaitForSeconds(0.15f); yield return Shot("ha_3_azucar");
            g.PonerHallazgo(Hallazgo.Barra);
            Mirar(1.5f, -0.6f);
            yield return new WaitForSeconds(0.6f); yield return Shot("ha_4_barra_indicacion");
            Mirar(0.9f, -0.9f);
            yield return new WaitForSeconds(0.2f); yield return Shot("ha_5_barra_cerca");
            g.VenderHallazgo();
            yield return new WaitForSeconds(0.2f); yield return Shot("ha_6_barra_vendida");
            g.PonerHallazgo(Hallazgo.Barra); g.ComerHallazgo();
            yield return new WaitForSeconds(0.4f); yield return Shot("ha_7_dos_power_ups");
            Debug.Log($"[Cosecha] AutoShot hallazgos: plata {g.S.money:0}, vel ×{g.RelojHallazgos.VelMult}, cosecha ×{g.RelojHallazgos.CosechaMult}");
            Application.Quit();
        }

        // El plantel entero (24/12): los siete en fila sobre el camino, de frente y de espaldas, y cada uno de cerca.
        IEnumerator RecorrerPlantel(Game g)
        {
            g.SetPaused(false);
            g.S.SetLv("emp", Peones.Plantel.Length);
            g.cuadrilla.Sync(g, false);
            var hop = g.HopperPos;
            Vector3 c0 = hop + new Vector3(-3.5f, 0, 3.5f), r = new Vector3(1, 0, 1).normalized, n = Vector3.Cross(Vector3.up, r);
            void Mirar(Vector3 desde, Vector3 a, float pitch) => g.player.Teleport(desde, Mathf.Atan2(a.x - desde.x, a.z - desde.z), pitch);
            Vector3 Lugar(int i) { var p = c0 + r * (i - (g.cuadrilla.Contratados - 1) * 0.5f) * 1.25f; p.y = GroundShape.Height(p.x, p.z); return p; }
            const float Ojos = 1.65f;                      // altura de la cámara del jugador
            void Formar(float lado) { for (int i = 0; i < g.cuadrilla.Contratados; i++) g.cuadrilla.De(i).Posar(Lugar(i), Lugar(i) - n * lado); }
            Formar(1);
            Mirar(c0 - n * 7.2f, c0, 0.02f);
            yield return new WaitForSeconds(0.8f); yield return Shot("pl_0_fila");
            for (int i = 0; i < g.cuadrilla.Contratados; i++)
            {
                var p = Lugar(i);
                float alto = 1.25f;
                foreach (var rr in g.cuadrilla.De(i).GetComponentsInChildren<Renderer>()) alto = Mathf.Max(alto, rr.bounds.max.y - p.y);
                Vector3 cam = p - n * 1.75f + r * 0.45f; cam.y = GroundShape.Height(cam.x, cam.z);
                Mirar(cam, p, Mathf.Atan2(alto - 0.5f - Ojos, 1.8f));
                yield return new WaitForSeconds(0.3f); yield return Shot($"pl_{i + 1}_{Peones.De(i).Modelo}");
            }
            Formar(-1);
            Mirar(c0 - n * 5.6f, c0, 0.02f);
            yield return new WaitForSeconds(0.8f); yield return Shot("pl_8_espaldas");
            Debug.Log($"[Cosecha] AutoShot plantel: {g.cuadrilla.Contratados} en fila");
            Application.Quit();
        }

        // El panel de admin (F1): en una partida nueva, con una compra suelta (la tarjeta de raza nueva le pasa por
        // arriba), después de desbloquear todo y saldar la deuda, y el mundo que queda al cerrarlo.
        IEnumerator RecorrerAdmin(Game g)
        {
            g.SetPaused(false);
            g.ToggleAdmin();
            yield return new WaitForSeconds(0.5f); yield return Shot("ad_1_partida_nueva");
            g.hud.AdminBajar(900);
            yield return new WaitForSeconds(0.3f); yield return Shot("ad_2_partida_nueva_abajo");
            g.hud.AdminBajar(0);
            g.AdminPlata(1000); g.AdminComprar("tijeras"); g.AdminComprar(Deuda.Key); g.AdminComprar(Economy.KeyCorral(1));
            yield return new WaitForSeconds(0.6f); yield return Shot("ad_3_raza_nueva_encima");
            g.CloseNuevaRaza();
            yield return new WaitForSeconds(0.4f); yield return Shot("ad_4_con_tijeras_y_un_corral");
            // el embudo de la tolva (Tiro.cs): de lejos, donde el tiro ya no apunta solo, pasando un metro por arriba de la
            // boca; y un tiro de control tres metros al costado, que tiene que seguir de largo
            g.AdminComprar("aspi"); g.OpenAdmin(false);
            {
                var hop = g.HopperPos; int entraron = 0, deControl = 0;
                Vector3 desde = new Vector3(hop.x + 1.5f, 0, hop.z + 9f); desde.y = GroundShape.Height(desde.x, desde.z);
                for (int k = 0; k < 6; k++)
                {
                    bool control = k == 5;
                    Vector3 a = control ? hop + Vector3.right * 3f : hop;
                    g.player.Teleport(desde, Mathf.Atan2(a.x - desde.x, a.z - desde.z), 0.25f);
                    g.VaciarTanque(); g.LimpiarSueltos(); g.TankAdd(0, 1);
                    yield return new WaitForSeconds(0.25f);
                    int antes = g.S.sold;
                    g.forzarTiro = true; yield return null; g.forzarTiro = false;
                    if (k == 0) { yield return new WaitForSeconds(0.45f); yield return Shot("ad_4b_tiro_de_lejos_por_arriba"); }
                    yield return new WaitForSeconds(1.8f);
                    if (g.S.sold > antes) { if (control) deControl++; else entraron++; }
                }
                Debug.Log($"[Cosecha] AutoShot admin: embudo, de 5 tiros de lejos por arriba de la boca entraron {entraron}; el de control al costado entró {deControl}");
                g.VaciarTanque(); g.LimpiarSueltos(); g.S.sold = 0;
            }
            // los errados contra el mostrador y el club (Bloqueos.cs): 60 tiros de frente, de costado y en globo;
            // ninguno tiene que quedar metido adentro
            {
                var hop = g.HopperPos;
                Vector3 desde = new Vector3(hop.x - 3.5f, 0, hop.z + 5f); desde.y = GroundShape.Height(desde.x, desde.z);
                g.player.Teleport(desde, Mathf.Atan2(-0.4f - desde.x, -8.45f - desde.z), -0.12f);
                var rnd = new System.Random(11);
                float R01() => (float)rnd.NextDouble();
                for (int k = 0; k < 60; k++)
                {
                    Vector3 p = new Vector3(Mathf.Lerp(-3.5f, 3.5f, R01()), 0.3f + 1.2f * R01(), -4.5f + 1.5f * R01());
                    Vector3 a = new Vector3(Mathf.Lerp(-3f, 3f, R01()), 0.1f + 0.9f * R01(), k % 3 == 0 ? -11f : -8.45f);   // uno de cada tres, contra el club
                    Vector3 v = (a - p).normalized * (6f + 10f * R01()) + Vector3.up * (k % 2 == 0 ? 0.5f : 5f * R01());
                    g.SoltarErrado(p, v);
                }
                yield return new WaitForSeconds(0.35f); yield return Shot("ad_4f_errados_en_el_aire");
                yield return new WaitForSeconds(3.2f); yield return Shot("ad_4g_errados_en_el_piso");
                Debug.Log($"[Cosecha] AutoShot admin: errados contra el mostrador y el club, quedan {g.Sueltos} sueltos, quietos {g.SueltosQuietos}, metidos adentro {g.SueltosAdentro}");
                g.LimpiarSueltos();
            }
            // el borde del mapa (Bloqueos.Cerco): 60 tiros desde la tolva del fondo hacia afuera, rasantes y en globo;
            // ninguno tiene que quedar más allá de donde llega el jugador
            {
                var f = g.HopFondo; g.rebotesBorde = 0;
                Vector3 desde = new Vector3(f.x + 0.8f, 0, f.z - 7f); desde.y = GroundShape.Height(desde.x, desde.z);
                g.player.Teleport(desde, 0, -0.05f);
                var rnd = new System.Random(7);
                float R01() => (float)rnd.NextDouble();
                for (int k = 0; k < 60; k++)
                {
                    float a = Mathf.Lerp(20f, 160f, R01()) * Mathf.Deg2Rad;   // un abanico hacia el fondo
                    Vector3 p = new Vector3(f.x + Mathf.Lerp(-1.5f, 1.5f, R01()), 0.5f + 1.2f * R01(), f.z - 1f);
                    Vector3 v = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (6f + 12f * R01()) + Vector3.up * (k % 2 == 0 ? 1f : 2f + 5f * R01());
                    g.SoltarErrado(p, v);
                }
                yield return new WaitForSeconds(0.45f); yield return Shot("ad_4h_borde_en_el_aire");
                yield return new WaitForSeconds(3.5f); yield return Shot("ad_4i_borde_en_el_piso");
                Debug.Log($"[Cosecha] AutoShot admin: borde del mapa, de 60 tiros desde la tolva del fondo rebotaron {g.rebotesBorde} veces, quedan {g.Sueltos} sueltos, quietos {g.SueltosQuietos}, del otro lado del borde {g.SueltosAfuera}");
                g.LimpiarSueltos();
                // pegado al borde, de un lado y del otro (parado contra el tope la boquilla asoma): tiros derecho hacia
                // afuera a la velocidad de la aspiradora. Rebotan donde están y ninguno queda del otro lado.
                g.rebotesBorde = 0;
                Vector2 c = GroundShape.Norte;
                for (int k = 0; k < 40; k++)
                {
                    float r = Mathf.Lerp(GroundShape.BudLim - 2.5f, GroundShape.PlayLim + 0.6f, k / 39f), a = Mathf.Lerp(70f, 110f, R01()) * Mathf.Deg2Rad;
                    Vector3 n = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    g.SoltarErrado(new Vector3(c.x, 1.4f, c.y) + n * r, n * (k % 2 == 0 ? 15f : 8f) + Vector3.up * 1.6f);
                }
                yield return new WaitForSeconds(4f);
                Debug.Log($"[Cosecha] AutoShot admin: pegado al borde, de 40 tiros hacia afuera rebotaron {g.rebotesBorde} veces, quedan {g.Sueltos} sueltos, del otro lado del borde {g.SueltosAfuera}");
                g.LimpiarSueltos();
            }
            // la torreta de la gomera automática (AutoGomera.fbx), con el campo todavía despejado: de frente desde el
            // camino (el cartel mira para acá), de costado y de atrás (el torno, la lata y la cola). Todavía no está
            // comprada: se prende a mano para las capturas y se vuelve a apagar.
            if (g.autoGomera)
            {
                g.autoGomera.gameObject.SetActive(true);
                var gp = g.autoGomera.transform.position;
                IEnumerator Mirar(Vector3 d, float pitch, string nombre)
                {
                    Vector3 desde = gp + d; desde.y = GroundShape.Height(desde.x, desde.z);
                    g.player.Teleport(desde, Mathf.Atan2(gp.x - desde.x, gp.z - desde.z), pitch);
                    yield return new WaitForSeconds(0.5f); yield return Shot(nombre);
                }
                yield return Mirar(new Vector3(-4.2f, 0, -0.6f), 0.08f, "ad_4j_torreta_de_frente");
                yield return Mirar(new Vector3(-2.2f, 0, -2.6f), 0.3f, "ad_4k_torreta_de_costado");
                yield return Mirar(new Vector3(2.4f, 0, 1.3f), 0.32f, "ad_4l_torreta_de_atras");
                Debug.Log($"[Cosecha] AutoShot admin: torreta a la vista, boca {g.autoGomera.Boca}");
                g.autoGomera.Sync(g.S);
            }
            // el reloj de la cuota (Deuda.Plazo): con tiempo, en el último minuto y vencida
            {
                var hop = g.HopperPos;
                Vector3 desde = new Vector3(hop.x - 2.5f, 0, hop.z + 4.5f); desde.y = GroundShape.Height(desde.x, desde.z);
                g.player.Teleport(desde, Mathf.Atan2(hop.x - 1.5f - desde.x, hop.z - desde.z), 0.02f);
                yield return new WaitForSeconds(0.4f); yield return Shot("ad_4c_reloj_de_la_cuota");
                g.AdminPlazo(65);
                yield return new WaitForSeconds(6.5f); yield return Shot("ad_4d_ultimo_minuto");
                float antes = Deuda.Proxima(g.S);
                g.AdminPlazo(0);
                yield return new WaitForSeconds(1.2f); yield return Shot("ad_4e_cuota_vencida");
                Debug.Log($"[Cosecha] AutoShot admin: cuota vencida {Deuda.Vencida(g.S)}, recargos {g.S.recargos}, la cuota pasó de {antes} a {Deuda.Proxima(g.S)}");
            }
            g.ToggleAdmin();
            yield return new WaitForSeconds(0.4f); yield return Shot("ad_4m_boton_de_todo");
            // con la deuda en pie: el papel, el ritmo y el encargo del Gordo pedido desde el panel
            g.AdminEncargo();
            Debug.Log($"[Cosecha] AutoShot admin: encargo pedido {Encargos.Hay(g.S)} ({Encargos.Frase(g.S)})");
            g.hud.AdminBajar(430);
            yield return new WaitForSeconds(0.3f); yield return Shot("ad_4n_avance_con_deuda");
            g.hud.AdminBajar(1000);
            yield return new WaitForSeconds(0.3f); yield return Shot("ad_4o_en_el_momento_con_deuda");
            g.hud.AdminBajar(1380);
            yield return new WaitForSeconds(0.3f); yield return Shot("ad_4o2_encargo_en_curso");
            g.AdminTodoElJuego();
            g.AdminPedido(); g.AdminHumedad();
            Debug.Log($"[Cosecha] AutoShot admin: papel {g.S.papel}, ritmo por subir {Admin.RitmoFalta(g.S)}, pedido del pizarrón {Rancho.Hay(g.S)} ({Rancho.Frase(g.S)}), humedad {Humedad.Nivel(g.S, 0):0.00} {Humedad.Nivel(g.S, 1):0.00} {Humedad.Nivel(g.S, 2):0.00}");
            g.hud.AdminBajar(430);
            yield return new WaitForSeconds(0.3f); yield return Shot("ad_4p_avance_con_todo");
            g.hud.AdminBajar(1000);
            yield return new WaitForSeconds(0.3f); yield return Shot("ad_4q_en_el_momento_con_todo");
            g.hud.AdminBajar(1380);
            yield return new WaitForSeconds(0.3f); yield return Shot("ad_4q2_pedido_y_humedad");
            Debug.Log($"[Cosecha] AutoShot admin: todo de un toque, deuda saldada {Deuda.Saldada(g.S)}, cueva abierta {Cueva.Abierta(g.S)}, casa abierta {Casa.Abierta(g.S)}, herramientas {g.S.tools.Count} de {Economy.Tools.Length}");
            g.hud.AdminBajar(0);
            yield return new WaitForSeconds(0.5f); yield return Shot("ad_5_todo");
            g.hud.AdminBajar(1500);
            yield return new WaitForSeconds(0.3f); yield return Shot("ad_6_todo_abajo");
            g.hud.AdminBajar(99999);
            yield return new WaitForSeconds(0.3f); yield return Shot("ad_7_todo_la_cueva");
            g.AdminMadurar(); g.AdminTanque();
            g.ToggleAdmin();
            yield return new WaitForSeconds(1.5f); yield return Shot("ad_8_el_mundo_desbloqueado");
            // los especiales: todas las plantas con el cogollo de arriba multicolor, y la mitad doradas
            g.AdminEspecial(true);
            for (int i = 0; i < g.field.plants.Count; i += 2) g.field.plants[i].arco = false;
            {
                var q = Corrales.Planta(0, 5); var c0 = new Vector3(q.x, 0, q.y);
                g.player.Teleport(c0 + new Vector3(1.6f, 0.05f, -2.2f), Mathf.Atan2(-1.6f, 2.2f), -0.3f);
            }
            yield return new WaitForSeconds(0.7f); yield return Shot("ad_9_dorados_y_multicolores");
            yield return new WaitForSeconds(0.9f); yield return Shot("ad_9b_el_multicolor_cambia_de_color");
            // la gomera automática: bajan las cotorras y les tira sola
            if (g.autoGomera)
            {
                var gp = g.autoGomera.transform.position;
                Vector3 desde = new Vector3(gp.x - 2.4f, 0, gp.z - 3.6f); desde.y = GroundShape.Height(desde.x, desde.z);
                g.player.Teleport(desde, Mathf.Atan2(gp.x - desde.x, gp.z - desde.z), 0.24f);
                g.AdminMadurar();
                yield return new WaitForSeconds(0.5f); yield return Shot("ad_10_gomera_automatica");
                int esp0 = g.S.espantadas, ped0 = g.S.pedradas, com0 = g.S.comidas;
                g.AdminCotorras();
                float t0 = Time.time;
                while (g.cotorras.Posadas == 0 && Time.time - t0 < 10) { g.AdminMadurar(); yield return null; }
                bool bajaron = g.cotorras.Posadas > 0;
                t0 = Time.time;
                while (g.autoGomera.Carga < 0.7f && g.autoGomera.Tiros == 0 && Time.time - t0 < 8) yield return null;
                yield return Shot("ad_10b_estira");
                t0 = Time.time;
                while (g.autoGomera.Tiros == 0 && Time.time - t0 < 4) yield return null;
                yield return new WaitForSeconds(0.12f); yield return Shot("ad_10c_tira");
                yield return new WaitForSeconds(2.5f); yield return Shot("ad_10d_se_van");
                // la piedra que erra por lo más que puede también espanta al pasar (AutoGomera.Roza): tres veces, tirada
                // a mano apenas se posan, antes de que tire la torreta
                {
                    int sustos = 0, tirados = 0, pegaron = 0;
                    for (int k = 0; k < 3; k++)
                    {
                        t0 = Time.time;
                        while (g.cotorras.Posadas == 0 && Time.time - t0 < 25) { g.AdminCotorras(); g.AdminMadurar(); yield return null; }
                        int e0 = g.S.espantadas, p0 = g.S.pedradas;
                        Vector3 bo = g.autoGomera.Boca;
                        if (g.cotorras.Blanco(out var bl) && AutoGomera.Apuntar(bo, AutoGomera.ConError(bl, 0.3f + 0.3f * k, 1f), AutoGomera.Vel, out var vv))
                        { g.cotorras.Tirar(bo, vv, true); tirados++; }
                        yield return new WaitForSeconds(1.4f);
                        sustos += g.S.espantadas - e0; pegaron += g.S.pedradas - p0;
                    }
                    Debug.Log($"[Cosecha] AutoShot admin: torreta errando por lo máximo, {tirados} tiros, bandadas espantadas {sustos}, de esos le pegaron a alguna {pegaron}");
                }
                // y apuntada justo le pega: el susto del roce espera a que la piedra pase (AutoGomera.Roce), así que la
                // pedrada llega antes y cae la pluma
                {
                    int sustos = 0, tirados = 0, pegaron = 0, plumas0 = g.cotorras.PlumasEnElPiso;
                    for (int k = 0; k < 3; k++)
                    {
                        t0 = Time.time;
                        while (g.cotorras.Posadas == 0 && Time.time - t0 < 25) { g.AdminCotorras(); g.AdminMadurar(); yield return null; }
                        int e0 = g.S.espantadas, p0 = g.S.pedradas;
                        Vector3 bo = g.autoGomera.Boca;
                        if (g.cotorras.Blanco(out var bl) && AutoGomera.Apuntar(bo, bl, AutoGomera.Vel, out var vv))
                        { g.cotorras.Tirar(bo, vv, true); tirados++; }
                        yield return new WaitForSeconds(1.4f);
                        sustos += g.S.espantadas - e0; pegaron += g.S.pedradas - p0;
                    }
                    Debug.Log($"[Cosecha] AutoShot admin: torreta apuntada justo, {tirados} tiros, pedradas {pegaron}, bandadas espantadas {sustos}, plumas nuevas {g.cotorras.PlumasEnElPiso - plumas0}; la última piedra que no pegó dio contra {g.cotorras.UltimoChoque}");
                }
                // la torreta de frente, desde el camino (el cartel mira para acá), y de atrás, con el torno y la cola
                Vector3 camino = new Vector3(gp.x - 3.3f, 0, gp.z - 0.9f); camino.y = GroundShape.Height(camino.x, camino.z);
                g.player.Teleport(camino, Mathf.Atan2(gp.x - camino.x, gp.z - camino.z), 0.2f);
                yield return new WaitForSeconds(0.5f); yield return Shot("ad_10e_gomera_de_frente");
                Vector3 atras = new Vector3(gp.x + 2.2f, 0, gp.z + 1.6f); atras.y = GroundShape.Height(atras.x, atras.z);
                g.player.Teleport(atras, Mathf.Atan2(gp.x - atras.x, gp.z - atras.z), 0.42f);
                yield return new WaitForSeconds(0.5f); yield return Shot("ad_10f_gomera_de_atras");
                Debug.Log($"[Cosecha] AutoShot admin: gomera automática activa {g.autoGomera.gameObject.activeSelf}, bajaron {bajaron}, tiros {g.autoGomera.Tiros}, bandadas espantadas {g.S.espantadas - esp0}, pedradas {g.S.pedradas - ped0}, plantas comidas {g.S.comidas - com0}, plumas en el piso {g.cotorras.PlumasEnElPiso}; la última piedra que no pegó dio contra {g.cotorras.UltimoChoque}; boca {g.autoGomera.Boca}");
            }
            // el barrido de la torreta: un tiro simulado (sin error) a cada planta de arriba, con todo lo desbloqueado
            // puesto en el campo. Cuenta las que quedan tapadas: la piedra frena a más de un susto del blanco.
            if (g.autoGomera && g.autoGomera.cabeza)
            {
                Transform cab = g.autoGomera.cabeza;
                Vector3 piv = cab.position, bocaLocal = cab.InverseTransformPoint(g.autoGomera.Boca);
                int tapadas = 0, sinAngulo = 0, total = 0;
                var por = new System.Collections.Generic.Dictionary<string, int>();
                foreach (var pl in g.field.plants)
                {
                    total++;
                    Vector3 blanco = pl.Top + Vector3.up * (0.04f + 0.15f * g.cotorras.escala);
                    Vector3 hz = blanco - piv; hz.y = 0;
                    Vector3 boca = piv + Quaternion.LookRotation(hz.normalized, Vector3.up) * bocaLocal, v = default;
                    bool hay = true;
                    for (int k = 0; k < 2 && hay; k++)
                    {
                        hay = AutoGomera.Apuntar(boca, blanco, AutoGomera.Vel, out v);
                        if (hay) boca = piv + Quaternion.LookRotation(v.normalized, Vector3.up) * bocaLocal;
                    }
                    if (!hay) { sinAngulo++; continue; }
                    Vector3 p = boca; string contra = null;
                    for (float t = 0; t < Gomera.VidaPiedra && contra == null; t += 1 / 60f)
                    {
                        var antes = Gomera.Paso(ref p, ref v, 1 / 60f);
                        if (Gomera.Pega(antes, p, blanco, 0.3f)) break;
                        if (Physics.Linecast(antes, p, out var hit, ~0, QueryTriggerInteraction.Ignore) && !hit.collider.GetComponentInParent<PlayerController>())
                        { contra = hit.collider.name + " de " + hit.collider.transform.root.name; p = hit.point; }
                        else if (p.y < GroundShape.Height(p.x, p.z)) contra = "el piso";
                    }
                    if (contra == null || Vector3.Distance(p, blanco) <= Cotorras.SustoPiedra) continue;
                    tapadas++; por.TryGetValue(contra, out int n); por[contra] = n + 1;
                }
                Debug.Log($"[Cosecha] AutoShot admin: barrido de la torreta, de {total} plantas quedan tapadas {tapadas} y sin ángulo {sinAngulo}; contra qué: {string.Join(", ", System.Linq.Enumerable.Select(por, kv => kv.Key + " ×" + kv.Value))}");
            }
            var s = g.S;
            Debug.Log($"[Cosecha] AutoShot admin: herramientas {s.tools.Count}, empleados {g.cuadrilla.Contratados}, cuotas {s.cuotas}, plantas {string.Join("/", s.plantas)}, venta {Economy.Escalon(s).Nombre}, tanque {s.bag}/{Economy.Capacity(s)}, plata {s.money}, panel abierto {g.AdminOpen}");
            Application.Quit();
        }

        // La cuadrilla: el Chef Churri y tres peones trabajando el corral 1 y el 2, desde lejos y de cerca;
        // al final, la cuadrilla en el HUD (Tab) con la ficha abierta, un corral fijo y una mejora de ritmo.
        IEnumerator RecorrerPeones(Game g)
        {
            g.SetPaused(false);
            g.S.Give("tijeras"); g.S.Give("aspi"); g.viewModel?.SwitchTool(g.Tool);
            g.S.plantas[1] = 16; g.field.Sync(g.S, false); g.corrales?.Sync(g.S, false);
            foreach (var p in g.field.plants) p.g = 1;
            g.S.SetLv("emp", 4);
            g.cuadrilla.Sync(g, true);
            var q0 = Corrales.Planta(0, 0);
            var mira = new Vector3(q0.x, 0, q0.y);
            var hop = g.HopperPos;
            Vector3 lejos = mira - new Vector3(hop.x, 0, hop.z); lejos.y = 0; lejos.Normalize();
            var vista = mira + lejos * 5f + Vector3.Cross(Vector3.up, lejos) * 3f;
            mira = Vector3.Lerp(mira, new Vector3(hop.x, 0, hop.z), 0.35f);
            void Mirar(Vector3 desde, Vector3 a, float pitch) => g.player.Teleport(desde, Mathf.Atan2(a.x - desde.x, a.z - desde.z), pitch);
            Mirar(vista, mira, -0.08f);
            yield return new WaitForSeconds(0.6f); yield return Shot("pe_1_salen");
            yield return new WaitForSeconds(3.5f); yield return Shot("pe_2_van");
            yield return new WaitForSeconds(4f); yield return Shot("pe_3_cosechan");
            // de cerca: el primer peón que esté cosechando
            Peon uno = null;
            for (float t = 0; t < 12 && !uno; t += 0.1f) { foreach (var p in g.cuadrilla.Lista) if (p.Cosechando) { uno = p; break; } if (!uno) yield return new WaitForSeconds(0.1f); }
            if (uno)
            {
                var pp = uno.transform.position;
                Mirar(pp + uno.transform.forward * 2.6f + uno.transform.right * 1.2f, pp + Vector3.up * 0.4f, -0.12f);
                yield return new WaitForSeconds(0.3f); yield return Shot("pe_4_peon_de_cerca");
            }
            // Curri: esperar a que tire y mirarlo desde el costado
            var c = g.cuadrilla.Curri;
            // el tiro que se captura es uno entero: si lo agarra a mitad de otro, espera a que termine
            if (c) c.FestejoFijo = Peones.NocheNoche;
            for (float t = 0; t < 6 && c && (c.Tirando || c.Festejando); t += 0.05f) yield return new WaitForSeconds(0.05f);
            for (float t = 0; t < 20 && c && !c.Tirando; t += 0.05f) yield return new WaitForSeconds(0.05f);
            if (c)
            {
                var cp = c.transform.position;
                Vector3 lado = Vector3.Cross(Vector3.up, (hop - cp).normalized);
                Vector3 deCostado = cp + lado * 3.4f - (hop - cp).normalized * 1.2f, aLaTolva = Vector3.Lerp(cp, hop, 0.3f) + Vector3.up * 1.2f;
                Mirar(deCostado, aLaTolva, 0.05f);
                yield return new WaitForSeconds(0.25f); yield return Shot("pe_5_curri_tira");
                yield return new WaitForSeconds(0.35f); yield return Shot("pe_6_curri_suelta");
                yield return new WaitForSeconds(0.45f); yield return Shot("pe_7_curri_noche_noche");
                // de frente y de cerca: ya le dio la espalda a la tolva
                Mirar(cp + c.transform.forward * 1.9f + c.transform.right * 0.45f, cp, 0.04f);
                yield return new WaitForSeconds(0.3f); yield return Shot("pe_7b_curri_noche_noche_de_cerca");
                Debug.Log($"[Cosecha] AutoShot peones: Curri durmiendo {c.Durmiendo}");
                Mirar(deCostado, aLaTolva, 0.05f);
                yield return new WaitForSeconds(0.3f); yield return Shot("pe_8_curri_entra");
                c.FestejoFijo = null;
            }
            Mirar(vista + new Vector3(-2, 0, -3), mira, -0.05f);
            yield return new WaitForSeconds(14f); yield return Shot("pe_9_un_rato_despues");
            // la cuadrilla en el HUD
            g.S.money = 600;
            Peones.MejorarRitmo(g.S, 0);
            g.AsignarEmpleado(2, 1);
            g.ToggleCuadrilla();
            yield return new WaitForSeconds(0.5f); yield return Shot("pe_10_cuadrilla_curri");
            g.hud.ElegirEmpleado(2);
            yield return new WaitForSeconds(0.5f); yield return Shot("pe_11_cuadrilla_fijo");
            // la zona con varios corrales (§8.23): el tercero en dos y el segundo en tres
            g.S.plantas[2] = 8; g.field.Sync(g.S, false); g.corrales?.Sync(g.S, false);
            g.AlternarZona(2, 0);
            g.AlternarZona(1, 0); g.AlternarZona(1, 1); g.AlternarZona(1, 2);
            yield return new WaitForSeconds(0.5f); yield return Shot("pe_11b_zona_dos_corrales");
            g.hud.ElegirEmpleado(1);
            yield return new WaitForSeconds(0.5f); yield return Shot("pe_11c_zona_tres_corrales");
            g.hud.ElegirEmpleado(2);
            g.S.money = 5;
            g.hud.ElegirEmpleado(1);
            yield return new WaitForSeconds(0.5f); yield return Shot("pe_12_cuadrilla_falta");
            g.ToggleCuadrilla();
            yield return new WaitForSeconds(0.4f); yield return Shot("pe_13_hud_cerrada");
            int tiros = c ? c.Tiros : 0, viajes = 0; foreach (var p in g.cuadrilla.Lista) viajes += p.Viajes;
            Debug.Log($"[Cosecha] AutoShot peones: contratados {g.cuadrilla.Contratados}, curri {g.cuadrilla.HayCurri}, plantas {g.S.peon}, viajes {viajes}, tiros {tiros}, entraron {g.S.triples}, hecho {string.Join(" / ", System.Linq.Enumerable.Select(g.S.hecho, h => h.ToString("0")))}");
            Application.Quit();
        }

        // La tolva del fondo (12/12, ROADMAP §8.5): de lejos y de cerca rota, sin plata y con plata, el arreglo,
        // un fardo que entra, la indicación de tirar ahí y la cuadrilla de los corrales del fondo descargando ahí.
        IEnumerator RecorrerTolva(Game g)
        {
            g.SetPaused(false);
            g.S.Give("tijeras"); g.S.Give("aspi"); g.viewModel?.SwitchTool(g.Tool);
            for (int c = 1; c < Razas.Count; c++) g.S.plantas[c] = 12;
            g.field.Sync(g.S, false); g.corrales?.Sync(g.S, false);
            var f = g.HopFondo; var suelo = new Vector3(f.x, GroundShape.Height(f.x, f.z), f.z);
            void Mirar(Vector3 desde, Vector3 a, float pitch) => g.player.Teleport(desde, Mathf.Atan2(a.x - desde.x, a.z - desde.z), pitch);
            Mirar(suelo + new Vector3(-1.0f, 0, -9f), suelo + Vector3.up * 0.6f, -0.04f);
            yield return new WaitForSeconds(0.8f); yield return Shot("tv_1_de_lejos");
            g.S.money = 1200;
            Mirar(suelo + new Vector3(0.5f, 0, -2.2f), suelo + Vector3.up * 0.6f, -0.28f);
            yield return new WaitForSeconds(0.6f); yield return Shot("tv_2_rota_te_faltan");
            g.S.money = Tolvas.Costo + 400;
            yield return new WaitForSeconds(0.4f); yield return Shot("tv_3_rota_alcanza");
            bool ok = g.Buy(Tolvas.Item);
            yield return new WaitForSeconds(0.1f); yield return Shot("tv_4_arreglando");
            yield return new WaitForSeconds(1.2f); yield return Shot("tv_5_arreglada");
            // un fardo que entra, visto de costado
            g.S.mayor = Economy.Mayor.Length - 1;
            Mirar(suelo + new Vector3(-3.4f, 0, -2.2f), suelo + new Vector3(0, 1.1f, -0.6f), 0f);
            Vector3 desde = suelo + new Vector3(-1.2f, 1.5f, -3.2f);
            g.SoltarBulto(desde, Peones.Tiro(desde, f + Vector3.down * 0.05f, 0.75f), 500);
            yield return new WaitForSeconds(0.35f); yield return Shot("tv_6_fardo_volando");
            yield return new WaitForSeconds(0.7f); yield return Shot("tv_7_fardo_entra");
            int fardos = g.ventasFondo;
            // con el tanque cargado, al lado: la indicación de tirar ahí
            g.TankAdd(0, 20);
            Mirar(suelo + new Vector3(0.3f, 0, -2.9f), suelo + Vector3.up * 0.9f, -0.2f);
            yield return new WaitForSeconds(0.4f); yield return Shot("tv_8_tira_aca");
            // la cuadrilla en los corrales del fondo: descargan en la del fondo
            g.S.SetLv("emp", 3); g.cuadrilla.Sync(g, false);
            g.AsignarEmpleado(0, 4); g.AsignarEmpleado(1, 5); g.AsignarEmpleado(2, 4);
            // de costado y desde atrás: la tolva a la izquierda (a la derecha está la aspiradora), los corrales del fondo atrás
            Mirar(suelo + new Vector3(-3.0f, 0, 1.6f), suelo + new Vector3(1.4f, 0.5f, -3.6f), -0.1f);
            float madurar = 0;
            for (int k = 0; k < 3; k++)
            {
                int antes = g.ventasFondo; Time.timeScale = 3;
                for (float t = 0; t < 40 && g.ventasFondo == antes; t += Time.unscaledDeltaTime)
                {
                    if ((madurar -= Time.unscaledDeltaTime) <= 0) { madurar = 0.5f; foreach (var p in g.field.plants) p.g = 1; }
                    yield return null;
                }
                Time.timeScale = 1;
                yield return new WaitForSeconds(0.15f); yield return Shot($"tv_9_cuadrilla_cobra_{k + 1}");
            }
            Debug.Log($"[Cosecha] AutoShot tolva: arreglada {ok} ({Tolvas.Arreglada(g.S)}), plata {g.S.money:0}, fardo {(fardos > 0 ? "entró" : "no entró")}, ventas en la del fondo {g.ventasFondo}, boca {f}");
            Application.Quit();
        }

        // El banco de la aspiradora rota (12/12, ROADMAP §8.6): de lejos, de cerca sin tijeras, sin plata y con plata,
        // el arreglo (la aspiradora vuela a la mano) y el banco vacío.
        // La manguera y los aspersores (PROGRESION.md, tanda 1): la canilla sin tijeras, sin plata y con plata, la compra, la
        // manguera en la mano, el chorro sobre el corral recién cosechado, los charcos y los anillos celestes, el cartel con el
        // aspersor (sin plata y con plata), el aspersor que aparece y la vista del corral regándose solo.
        IEnumerator RecorrerRiego(Game g)
        {
            g.SetPaused(false);
            void Mirar(Vector3 desde, Vector3 a, float pitch) => g.player.Teleport(desde, Mathf.Atan2(a.x - desde.x, a.z - desde.z), pitch);
            var can = g.CanillaPos;
            Vector3 frente = new Vector3(Corrales.Tolva.x - can.x, 0, Corrales.Tolva.y * 0.5f - can.z).normalized;
            Vector3 cerca = can + frente * 1.6f; cerca.y = 0;
            Mirar(can + frente * 5f + Vector3.Cross(Vector3.up, frente) * 2f, can, -0.05f);
            yield return new WaitForSeconds(0.8f); yield return Shot("rg_1_de_lejos");
            Mirar(cerca, can, -0.3f);
            yield return new WaitForSeconds(0.6f); yield return Shot("rg_2_sin_tijeras");
            g.S.Give("tijeras"); g.S.money = 90;
            yield return new WaitForSeconds(0.5f); yield return Shot("rg_3_te_faltan");
            Tienda.Proximo(g.S, out string prox, out float pc, out string clave);
            g.S.money = 400;
            yield return new WaitForSeconds(0.4f); yield return Shot("rg_4_alcanza");
            bool cercaOk = g.NearCanilla;
            bool ok = g.Buy(Riego.Item);
            yield return new WaitForSeconds(0.9f); yield return Shot("rg_5_en_la_mano");
            // el corral 1 recién cosechado, y a regarlo
            foreach (var p in g.field.plants) if (p.raza == 0) p.g = 0.15f + 0.1f * (p.k % 3);
            var c0 = Corrales.CentroDe(0);
            Vector3 desde = new Vector3(c0.x + 4.2f, 0, c0.y - 3.4f), centro = new Vector3(c0.x, 0.4f, c0.y);
            Mirar(desde, centro, -0.22f);
            yield return new WaitForSeconds(0.6f); yield return Shot("rg_6_apuntando");
            g.forzarRiego = true;
            yield return new WaitForSeconds(0.5f); yield return Shot("rg_7_regando");
            for (int i = 0; i < 40; i++) { g.player.yaw += Mathf.Sin(i * 0.25f) * 0.012f; yield return new WaitForSeconds(0.05f); }
            yield return Shot("rg_8_barriendo");
            g.forzarRiego = false;
            yield return new WaitForSeconds(1.2f); yield return Shot("rg_9_charcos");
            int mojadas = 0; Plant moj = null; foreach (var p in g.field.plants) if (p.moja > 0) { mojadas++; if (moj == null) moj = p; }
            if (moj != null)
            {
                var mp = moj.root.position; Vector3 d0 = (new Vector3(mp.x, 0, mp.z) - new Vector3(c0.x, 0, c0.y)); d0 = d0.sqrMagnitude > 0.01f ? d0.normalized : Vector3.right;
                Mirar(new Vector3(mp.x, 0, mp.z) + d0 * 2.2f + Vector3.Cross(Vector3.up, d0) * 0.4f, mp, -0.55f);
                yield return new WaitForSeconds(0.4f); yield return Shot("rg_9b_charco_cerca");
            }
            g.viewModel?.SwitchTool(ToolKind.Tijeras); g.SacarManguera(false);
            // el cartel del corral 1: el aspersor con R
            var ct = Corrales.Cartel(0); var cf = Corrales.CartelFrente(0);
            Vector3 ante = new Vector3(ct.x + cf.x * 1.5f, 0, ct.y + cf.y * 1.5f);
            g.S.money = 100;
            Mirar(ante, new Vector3(ct.x, 1.1f, ct.y), -0.12f);
            yield return new WaitForSeconds(0.6f); yield return Shot("rg_10_cartel_sin_plata");
            g.S.money = 800;
            yield return new WaitForSeconds(0.4f); yield return Shot("rg_11_cartel_alcanza");
            int cartel = g.NearCartel; string oferta = cartel >= 0 ? Riego.OfertaCartel(g.S, cartel) : null;
            bool asp = oferta != null && g.Buy(oferta);
            // de costado, por el pasillo entre las filas: así ninguna planta lo tapa
            Vector3 lado = new Vector3(c0.x + 4.4f, 0, c0.y);
            Mirar(lado, centro + Vector3.up * 0.5f, -0.08f);
            yield return new WaitForSeconds(0.25f); yield return Shot("rg_12_aspersor_aparece");
            yield return new WaitForSeconds(1.6f); yield return Shot("rg_13_aspersor_regando");
            Mirar(new Vector3(c0.x + 2.2f, 0, c0.y + 0.15f), new Vector3(c0.x, 1.3f, c0.y), 0.12f);
            yield return new WaitForSeconds(0.8f); yield return Shot("rg_14_aspersor_cerca");
            Mirar(ante, new Vector3(ct.x, 1.1f, ct.y), -0.12f);
            yield return new WaitForSeconds(0.5f); yield return Shot("rg_15_cartel_con_aspersor");
            Debug.Log($"[Cosecha] AutoShot riego: canilla {can}, cerca {cercaOk}, manguera {ok} ({Riego.Tiene(g.S)}), mojadas {mojadas}, cartel {cartel} oferta {oferta} comprado {asp} ({Riego.ConAspersor(g.S, 0)}), plata {g.S.money:0}, próximo antes «{prox}» ${pc:0} clave {clave}, con manguera {g.ConManguera}");
            Application.Quit();
        }

        // Las cotorras y la gomera (PROGRESION.md, tanda 3).
        IEnumerator RecorrerCotorras(Game g)
        {
            g.SetPaused(false);
            void Mirar(Vector3 desde, Vector3 a) { var d = a - (desde + Vector3.up * 1.65f); g.player.Teleport(desde, Mathf.Atan2(d.x, d.z), Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude)); }
            g.S.Give("tijeras"); g.S.Give("aspi"); g.viewModel?.SwitchTool(ToolKind.Aspiradora);
            g.S.plantas[1] = 8; g.S.plantas[2] = 12;
            g.field.Sync(g.S, false); g.corrales?.Sync(g.S, false);
            // solo Mandarina madura: que bajen ahí
            foreach (var p in g.field.plants) p.g = p.raza == 2 ? 1 : 0.1f;
            g.S.money = 800;
            var c2 = Corrales.CentroDe(2); var centro = new Vector3(c2.x, 0.9f, c2.y);
            Mirar(new Vector3(0.8f, 0, c2.y - 8.5f), centro + Vector3.up * 2.5f);
            g.Bandada.Llamar();
            yield return new WaitForSeconds(1.1f); yield return Shot("ct_1_llegan");
            yield return new WaitForSeconds(2.6f);
            Mirar(new Vector3(0.8f, 0, c2.y - 8.5f), centro);
            yield return new WaitForSeconds(0.2f); yield return Shot("ct_2_posadas");
            int corral = g.Bandada.Corral, posadas = g.cotorras ? g.cotorras.Posadas : 0;
            // de cerca, del lado del camino (a más de 3 m, para no espantarlas)
            var b0 = g.cotorras.PosDe(0);
            Vector3 lado = new Vector3(b0.x + (b0.x < 0 ? 3.6f : -3.6f), 0, b0.z - 0.6f);
            Mirar(lado, b0 + Vector3.up * 0.15f);
            yield return new WaitForSeconds(0.8f); yield return Shot("ct_3_picoteando");
            yield return new WaitForSeconds(4.5f); yield return Shot("ct_4_se_comio");
            int comidas = g.S.comidas;
            // pasás cerca: la de más cerca se corre
            var b1 = g.cotorras.PosDe(0);
            Mirar(new Vector3(b1.x + (b1.x < 0 ? 1.4f : -1.4f), 0, b1.z - 1.2f), b1);
            yield return new WaitForSeconds(0.35f); yield return Shot("ct_5_se_corre");
            bool corrida = Vector3.Distance(g.cotorras.PosDe(0), b1) > 0.5f;
            // el mostrador con la gomera
            PararseEn(g, Local.Ferreteria);
            g.AbrirLocal(Local.Ferreteria);
            yield return new WaitForSeconds(0.7f); yield return Shot("ct_6_ferreteria");
            g.OpenShop(false);
            g.S.money = 2200;
            bool compro = g.Buy(Cotorras.Gomera);
            // si se fueron llenas, que vuelvan
            if (!g.Bandada.EnElCorral) { foreach (var p in g.field.plants) if (p.raza == 2) p.g = 1; g.Bandada.Llamar(); yield return new WaitForSeconds(3.2f); }
            var b2 = g.cotorras.PosDe(1);
            Vector3 dir = new Vector3(b2.x < 0 ? 1 : -1, 0, -0.45f).normalized;
            Vector3 tirador = b2 + dir * 6.5f; tirador.y = 0;
            float d = Vector3.Distance(new Vector3(tirador.x, 0, tirador.z), new Vector3(b2.x, 0, b2.z));
            float caida = 0.5f * Gomera.Gravedad * Mathf.Pow(d / Gomera.VelMax, 2);
            Mirar(tirador, b2 + Vector3.up * (0.22f + caida));
            yield return new WaitForSeconds(0.7f); yield return Shot("ct_7_gomera_en_mano");
            g.forzarGomera = true;
            yield return new WaitForSeconds(0.22f); yield return Shot("ct_8_estirando");
            yield return new WaitForSeconds(0.5f); yield return Shot("ct_9_estirada");
            int antes = g.S.pedradas, espantadasAntes = g.S.espantadas;
            g.forzarGomera = false;
            yield return new WaitForSeconds(0.06f); yield return Shot("ct_10_sale");
            yield return new WaitForSeconds(0.2f); yield return Shot("ct_11_pedrada");
            bool pego = g.S.pedradas > antes, espanto = g.S.espantadas > espantadasAntes;
            if (!pego) { g.Pedrada(b2 + Vector3.up * 0.2f, true); Debug.Log("[Cosecha] AutoShot cotorras: la piedra no pegó, pedrada forzada para las capturas"); }
            yield return new WaitForSeconds(0.9f); yield return Shot("ct_12_se_van");
            for (float t = 0; t < 5 && !g.cotorras.PlumaEnPiso; t += 0.1f) yield return new WaitForSeconds(0.1f);
            var pp = g.cotorras.PlumaPos;
            Mirar(new Vector3(pp.x, 0, pp.z) + dir * 2.4f, pp);
            yield return new WaitForSeconds(0.3f); yield return Shot("ct_13_pluma_en_el_piso");
            float plata = g.S.money;
            g.player.Teleport(new Vector3(pp.x, 0, pp.z) + dir * 0.6f, Mathf.Atan2(-dir.x, -dir.z), -0.4f);
            yield return new WaitForSeconds(0.25f); yield return Shot("ct_14_pluma_levantada");
            Debug.Log($"[Cosecha] AutoShot cotorras: corral {corral}, posadas {posadas}, comidas {comidas}, se corrió {corrida}, gomera {compro}, pegó {pego}, espantó {espanto}, plumas {g.S.plumas} (+{g.S.money - plata:0}), visitas {g.Bandada.Visitas}, espera {g.Bandada.Espera:0}, en la mano {g.EnMano}");
            Application.Quit();
        }

        // El caño de vacío y el dron (PROGRESION.md, tanda 4).
        IEnumerator RecorrerCano(Game g)
        {
            g.SetPaused(false);
            void Mirar(Vector3 desde, Vector3 a) { var d = a - (desde + Vector3.up * 1.65f); g.player.Teleport(desde, Mathf.Atan2(d.x, d.z), Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude)); }
            g.S.Give("tijeras"); g.S.Give("aspi"); g.viewModel?.SwitchTool(ToolKind.Aspiradora);
            g.S.plantas[1] = 8; g.S.plantas[2] = 8; g.S.plantas[3] = 4;
            g.field.Sync(g.S, false); g.corrales?.Sync(g.S, false);
            g.S.money = 30000;
            PararseEn(g, Local.Riego);
            g.AbrirLocal(Local.Riego);
            yield return new WaitForSeconds(0.7f); yield return Shot("cn_1_local_de_riego");
            bool enTienda = Tienda.Claves(g.S, Pestana.Riego).Contains(Cano.Item);
            g.OpenShop(false);
            bool compro = g.Buy(Cano.Item);
            var bocas = g.cano ? g.cano.Bocas : null;
            Mirar(new Vector3(0.4f, 0, -4.6f), new Vector3(0, 2.6f, 8f));
            yield return new WaitForSeconds(0.6f); yield return Shot("cn_2_camino");
            var hc = g.HopperPos;
            Mirar(new Vector3(hc.x * 0.15f, 0, hc.z + 6.5f), new Vector3(hc.x * 0.75f, 2.4f, hc.z + 1.2f));
            yield return new WaitForSeconds(0.2f); yield return Shot("cn_3_bajada_tolva");
            var b2 = bocas != null ? bocas[2] : new Vector3(-1.1f, 1.36f, 13f);
            Mirar(new Vector3(b2.x + 2.4f, 0, b2.z - 2.2f), b2 + Vector3.up * 0.2f);
            yield return new WaitForSeconds(0.4f); yield return Shot("cn_4_boca");
            // con el tanque cargado, al lado de la boca: se le tira
            g.TankAdd(2, 60);
            Vector3 tirador = new Vector3(b2.x + 2.2f, 0, b2.z - 1.4f);
            Mirar(tirador, b2 + Vector3.up * 0.3f);
            yield return new WaitForSeconds(0.4f); yield return Shot("cn_5_tira_al_cano");
            bool esCano = g.HopEsCano; float dist = g.DistTolva; float plata0 = g.S.money; int canos0 = g.S.canos;
            g.forzarTiro = true;
            yield return new WaitForSeconds(0.25f); yield return Shot("cn_6_entra");
            g.forzarTiro = false;
            yield return Hasta(() => g.cano && g.cano.Viajando > 0, 2f);
            yield return new WaitForSeconds(0.25f);
            Vector3 bp = g.cano ? g.cano.BultoPos : Vector3.zero;
            // el bulto a la izquierda de la mira (la aspiradora tapa la derecha)
            Mirar(new Vector3(1.2f, 0, bp.z - 5f), bp + new Vector3(1.4f, -0.3f, 0));
            yield return new WaitForSeconds(0.02f); yield return Shot("cn_7_bulto");
            Debug.Log($"[Cosecha] AutoShot cano: bulto en {bp} · viajando {g.cano?.Viajando}");
            int canos = g.S.canos; float cobrado = g.S.money - plata0;
            // de lejos, desde el fondo del camino
            Mirar(new Vector3(-0.3f, 0, 19.5f), new Vector3(0, 2.4f, 4f));
            yield return new WaitForSeconds(0.4f); yield return Shot("cn_8_desde_el_fondo");

            // ---------- dron ----------
            g.S.SetLv("emp", 1); g.cuadrilla?.Sync(g, false);
            g.S.money += 9000;
            bool dron = g.Buy(Dron.Item);
            yield return new WaitForSeconds(0.25f);
            Mirar(new Vector3(1.8f, 0, -3.5f), g.dron ? g.dron.Pos : new Vector3(0, 4.6f, -11f));
            yield return new WaitForSeconds(0.2f); yield return Shot("dr_1_sale");
            // tres cogollos tirados en el camino, lejos del jugador
            var tirados = new[] { new Vector3(0.2f, 0.4f, 8.6f), new Vector3(-0.3f, 0.4f, 9.4f), new Vector3(0.5f, 0.4f, 9.9f) };
            foreach (var p in tirados) g.SoltarSuelto(p, 1);
            g.SoltarSuelto(new Vector3(0.9f, 0.5f, 6.8f), 25);   // un paquete, como un remate errado
            Vector3 mira = new Vector3(0.7f, 0, 2.4f);
            g.player.Teleport(mira, 0, 0);
            yield return Hasta(() => g.dron && g.dron.Fase == FaseDron.Baja, 14f);
            yield return new WaitForSeconds(0.45f);
            var dp = g.dron.Pos;
            Vector3 cerca = new Vector3(dp.x - 0.4f, 0, dp.z - 3.6f);
            Mirar(cerca, dp + new Vector3(0.9f, -0.9f, 0)); yield return Shot("dr_2_baja_la_garra");
            yield return Hasta(() => g.dron.Fase == FaseDron.Sube, 6f);
            yield return new WaitForSeconds(0.3f);
            Mirar(cerca, g.dron.GanchoPos + new Vector3(0.8f, 0.2f, 0)); yield return Shot("dr_3_engancho");
            yield return Hasta(() => g.dron.Fase == FaseDron.Lleva, 6f);
            yield return new WaitForSeconds(0.4f);
            Mirar(cerca, g.dron.Pos + new Vector3(1.2f, 0, 0)); yield return Shot("dr_4_lleva");
            yield return Hasta(() => g.dron.Fase == FaseDron.Suelta, 10f);
            var dpos = g.dron.Pos;
            Mirar(new Vector3(dpos.x + 2.2f, 0, dpos.z - 3.4f), dpos + new Vector3(0.9f, -0.9f, 0));
            int canosAntes = g.S.canos; float plataAntes = g.S.money;
            yield return new WaitForSeconds(0.2f); yield return Shot("dr_5_suelta");
            g.player.Teleport(new Vector3(1.2f, 0, -2.2f), 0, 0);     // lejos de lo tirado: si no, el dron te lo deja a vos
            yield return Hasta(() => g.S.dronados >= 3, 40f);
            Debug.Log($"[Cosecha] AutoShot cano: el dron metió {g.S.canos - canosAntes} por el caño (+{g.S.money - plataAntes:0} en total)");
            Mirar(new Vector3(1.2f, 0, -2.2f), g.dron.Pos);
            yield return new WaitForSeconds(0.3f); yield return Shot("dr_6_ronda");
            string bs = ""; if (bocas != null) for (int c = 0; c < bocas.Count; c++) bs += $"{c}:{bocas[c]} ";
            Debug.Log($"[Cosecha] AutoShot cano: en tienda {enTienda}, compró {compro} ({Cano.Tiene(g.S)}), boca cerca {esCano} a {dist:0.0} m, por el caño {canos - canos0} tiros (+{cobrado:0}), bocas {bs}; dron {dron}, juntó {g.S.dronados}, fase {g.dron?.Fase}, en el piso quedan {g.SueltosQuietos}");
            Application.Quit();
        }

        IEnumerator RecorrerAspi(Game g)
        {
            g.SetPaused(false);
            var b = g.Banco; var shop = g.shopSpot ? g.shopSpot.position : b;
            void Mirar(Vector3 desde, Vector3 a, float pitch) => g.player.Teleport(desde, Mathf.Atan2(a.x - desde.x, a.z - desde.z), pitch);
            // de lejos, desde el camino: el club con el banco al costado
            Mirar(new Vector3(b.x * 0.35f, 0, b.z + 8.5f), new Vector3(b.x * 0.6f, 0, b.z), -0.02f);
            yield return new WaitForSeconds(0.8f); yield return Shot("as_1_de_lejos");
            // de cerca, sin tijeras: el banco pide las tijeras primero
            Vector3 cerca = b + new Vector3(-Mathf.Sign(b.x) * 0.5f, 0, 1.5f); cerca.y = 0;
            Mirar(cerca, b, -0.38f);
            yield return new WaitForSeconds(0.6f); yield return Shot("as_2_sin_tijeras");
            g.S.Give("tijeras"); g.viewModel?.SwitchTool(g.Tool); g.S.money = 120;
            yield return new WaitForSeconds(0.6f); yield return Shot("as_3_te_faltan");
            Tienda.Proximo(g.S, out string prox, out float pc, out bool afuera);
            g.S.money = 420;
            yield return new WaitForSeconds(0.4f); yield return Shot("as_4_alcanza");
            bool cercaOk = g.NearAspiRota;
            bool ok = g.Buy(AspiRota.Item);
            yield return new WaitForSeconds(0.12f); yield return Shot("as_5_volando");
            yield return new WaitForSeconds(1.2f); yield return Shot("as_6_en_la_mano");
            Mirar(cerca + new Vector3(0, 0, 0.6f), b, -0.3f);
            yield return new WaitForSeconds(0.5f); yield return Shot("as_7_banco_vacio");
            // al mostrador: ahí no está el arreglo
            Mirar(shop + new Vector3(0.2f, 0, 0.4f), shop + new Vector3(0, 0, -2f), 0f);
            Debug.Log($"[Cosecha] AutoShot aspi: banco {b}, cerca {cercaOk}, arreglada {ok} ({!AspiRota.Rota(g.S)}), herramienta {g.Tool}, plata {g.S.money:0}, próximo antes «{prox}» ${pc:0} afuera {afuera}, en la ferretería {string.Join(",", Tienda.Claves(g.S, Pestana.Herramientas))}");
            Application.Quit();
        }

        // El tiro a la tolva (13/12, ROADMAP §8.7), en cámara lenta: un cogollo cuadro a cuadro (salida con rebote,
        // vuelo con estela, trago y golpe), después un fardo (golpe fuerte) y una ráfaga (la tolva queda hundida).
        // Blackjack en el mostrador: la mesa vacía, una mano en juego, el Gordo jugando, ganar, pasarse y blackjack.
        // La mesa de blackjack de la casa (ROADMAP §8.11), con cartas cargadas: los dos de la casa (§8.22), el ala, sentarse,
        // armar la apuesta con fichas, el reparto en el aire, pedir y plantarse, el Gordo que se pasa y el cobro, separar con
        // doble después, el seguro contra el blackjack del Gordo, un blackjack tuyo y la vuelta a la mesa del brujo.
        IEnumerator RecorrerBlackjack(Game g)
        {
            var casa = g.casa;
            if (!casa || !casa.bj || !casa.sillaBJ) { Debug.LogWarning("[Cosecha] autoshot-bj: no hay mesa de blackjack"); Application.Quit(); yield break; }
            g.SetPaused(false);
            g.S.earned = Timba.AbreCon + 100; g.S.money = 60000;
            g.EntrarCasa();
            yield return new WaitForSeconds(2 * Casa.Fundido + 1.2f);
            var bj = casa.bj; var sb = casa.sillaBJ;
            // los dos de la casa a la vez (§8.22): el primo en los dados y el Gordo detrás del blackjack, y cada uno de cerca
            if (casa.brujo && casa.gordo)
            {
                Vector3 pb = casa.brujo.transform.position, pg = casa.gordo.transform.position, medio = (pb + pg) * 0.5f;
                var atras = casa.silla.position - casa.silla.forward * 1.9f + (medio - casa.silla.position).normalized * 0.9f;
                void Ver(Vector3 desde, Vector3 a) { var d = a - (desde + Vector3.up * 1.65f); g.player.Teleport(desde, Mathf.Atan2(d.x, d.z), Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude)); }
                Ver(atras, medio + Vector3.up * 1.25f);
                yield return new WaitForSeconds(1f);
                yield return Shot("dos_0_los_dos");
                Ver(casa.silla.position - casa.silla.forward * 0.25f, pb + Vector3.up * 1.75f);
                yield return new WaitForSeconds(3.2f);
                yield return Shot("dos_1_primo");
                Ver(sb.position - sb.forward * 0.2f, pg + Vector3.up * 1.75f);
                yield return new WaitForSeconds(1.2f);
                yield return Shot("dos_2_gordo_recibe");
                Debug.Log($"[Cosecha] autoshot-bj: primo en {pb}, Gordo en {pg}, lado bj {g.LadoBJ}");
            }
            void Mirar(Vector3 desde, Vector3 a) { var d = a - (desde + Vector3.up * 1.65f); g.player.Teleport(desde, Mathf.Atan2(d.x, d.z), Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude)); }
            Vector3 centro = bj.Mundo(new Vector2(0, -0.45f));
            // el ala, desde el lado del brujo pasando el arco
            Mirar(sb.position - sb.forward * 1.1f - sb.right * 2.6f, centro + Vector3.up * 0.25f);
            yield return new WaitForSeconds(1f);
            yield return Shot("bj_0_ala");
            Mirar(sb.position - sb.forward * 0.5f, centro);
            yield return new WaitForSeconds(0.8f);
            yield return Shot("bj_1_banqueta");
            g.SentarseBJ();
            yield return new WaitForSeconds(Casa.Fundido * 0.9f);
            yield return Shot("bj_1b_fundido");
            yield return new WaitForSeconds(Casa.Fundido * 1.2f + 1.6f);
            yield return Shot("bj_2_sentado");
            g.BjFicha(2); yield return new WaitForSeconds(0.25f);
            g.BjFicha(2); yield return new WaitForSeconds(0.25f);
            g.BjFicha(1); yield return new WaitForSeconds(0.9f);
            yield return Shot("bj_3_armada");

            Carta C(int v, int p) => new Carta(v, p);
            // 1) vos 16 contra un 9: pedís un 3 (19), te plantás; el Gordo destapa un 4 (13), pide un 10 y se pasa
            g.BjCargar(new[] { C(10, 0), C(9, 1), C(6, 2), C(4, 3), C(3, 1), C(10, 2) });
            g.BjRepartir();
            Time.timeScale = 0.4f;
            yield return new WaitForSecondsRealtime(0.55f);
            yield return Shot("bj_4_repartiendo");
            Time.timeScale = 1f;
            yield return Quieta(g);
            yield return Shot("bj_5_tu_mano");
            g.BjVistaArriba(true); yield return new WaitForSeconds(0.7f);
            yield return Shot("bj_5b_arriba");
            g.BjVistaArriba(false); yield return new WaitForSeconds(0.7f);
            g.BjPedir(); yield return Quieta(g);
            g.BjPlantarse();
            yield return Resultado(g);
            yield return new WaitForSeconds(0.9f);
            yield return Shot("bj_6_gordo_se_pasa");
            yield return Listo(g);
            yield return new WaitForSeconds(0.6f);
            yield return Shot("bj_7_cobrado");

            // 2) dos 8 contra un 6: separás, la primera hace 11 y doblás (21), la segunda hace 18; el Gordo 16 y se pasa
            g.BjCargar(new[] { C(8, 0), C(6, 1), C(8, 2), C(10, 3), C(3, 1), C(10, 0), C(10, 2), C(9, 3) });
            g.BjRepartir(); yield return Quieta(g);
            yield return Shot("bj_8_par_de_ochos");
            g.BjSeparar(); yield return Quieta(g);
            g.BjDoblar(); yield return Quieta(g);
            yield return new WaitForSeconds(0.3f);
            yield return Shot("bj_9_separadas");
            g.BjVistaArriba(true); yield return new WaitForSeconds(0.7f);
            yield return Shot("bj_9b_separadas_arriba");
            g.BjVistaArriba(false); yield return new WaitForSeconds(0.7f);
            g.BjPlantarse();
            yield return Resultado(g);
            yield return new WaitForSeconds(0.9f);
            yield return Shot("bj_10_separadas_ganan");
            yield return Listo(g);

            // 3) el Gordo muestra un As: seguro, y tiene blackjack
            g.BjFicha(3); yield return new WaitForSeconds(0.5f);
            g.BjCargar(new[] { C(10, 0), C(1, 1), C(13, 2), C(13, 3) });
            g.BjRepartir(); yield return Quieta(g);
            yield return new WaitForSeconds(0.3f);
            yield return Shot("bj_11_seguro");
            g.BjSeguro(true);
            yield return Resultado(g);
            yield return new WaitForSeconds(0.9f);
            yield return Shot("bj_12_seguro_paga");
            yield return Listo(g);

            // 4) blackjack tuyo: 3 a 2
            g.BjCargar(new[] { C(1, 0), C(9, 1), C(13, 1), C(7, 3) });
            g.BjRepartir();
            yield return Resultado(g);
            yield return new WaitForSeconds(0.9f);
            yield return Shot("bj_13_blackjack");
            yield return Listo(g);

            // de costado, parado: la mesa con tus fichas
            g.LevantarseBJ();
            Mirar(sb.position - sb.right * 1.1f + sb.forward * 0.1f, centro);
            yield return new WaitForSeconds(0.8f);
            yield return Shot("bj_14_de_costado");
            // a la mesa del brujo: ahí atiende el primo, y el Gordo se queda detrás del blackjack
            g.Sentarse();
            yield return new WaitForSeconds(2 * Casa.Fundido + 1.4f);
            yield return Shot("bj_15_vuelve_al_brujo");
            Debug.Log($"[Cosecha] autoshot-bj: manos {g.S.bj}, neto {g.S.bjNeto:0}, plata {g.S.money:0}, último {g.Bj.Resultado}, lado bj {g.LadoBJ}, crupier {(casa.gordo ? casa.gordo.name : "falta")}");
            Application.Quit();
        }

        // Hasta que las cartas dejan de volar (o que el Gordo termina de jugar), con un tope.
        IEnumerator Quieta(Game g)
        {
            float t = 0;
            yield return null;
            while ((g.casa.bj.Ocupada || g.Bj.Fase == FaseBJ.Gordo) && t < 8f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSeconds(0.25f);
        }
        IEnumerator Resultado(Game g) { float t = 0; while (!g.BjResultadoALaVista && t < 10f) { t += Time.unscaledDeltaTime; yield return null; } }
        IEnumerator Listo(Game g) { float t = 0; while (!g.BjListo && t < 10f) { t += Time.unscaledDeltaTime; yield return null; } yield return new WaitForSeconds(0.4f); }

        IEnumerator RecorrerTiro(Game g)
        {
            g.SetPaused(false);
            g.S.Give("tijeras"); g.S.Give("aspi"); g.viewModel?.SwitchTool(g.Tool);
            var hop = g.HopperPos;
            Vector3 desde = new Vector3(hop.x - 2.3f, 0, hop.z + 1.9f);
            Vector3 mira = new Vector3(hop.x - 1.1f, 0, hop.z + 0.3f);
            g.player.Teleport(desde, Mathf.Atan2(mira.x - desde.x, mira.z - desde.z), -0.05f);
            g.TankAdd(1, 40);
            yield return new WaitForSeconds(0.8f);
            bool cerca = g.DistTolva < 3.6f;
            yield return Shot("ti_0_listo");
            // un cogollo, a un quinto de velocidad
            float vendido = g.S.sold;
            Time.timeScale = 0.2f;
            g.forzarTiro = true; yield return null; g.forzarTiro = false;
            float t0 = Time.time;
            float[] cuando = { 0.02f, 0.08f, 0.2f, 0.32f };
            string[] nombre = { "ti_1_asoma", "ti_2_rebote", "ti_3_vuela", "ti_4_llega" };
            for (int k = 0; k < cuando.Length; k++)
            {
                while (Time.time - t0 < cuando[k]) yield return null;
                yield return Shot(nombre[k]);
            }
            while (g.S.sold == vendido && Time.time - t0 < 1.5f) yield return null;
            float entra = Time.time - t0;
            yield return Shot("ti_5_trago");
            float te = Time.time; while (Time.time - te < 0.07f) yield return null;
            yield return Shot("ti_6_golpe");
            te = Time.time; while (Time.time - te < 0.15f) yield return null;
            yield return Shot("ti_7_rebote_tolva");
            Time.timeScale = 1;
            yield return new WaitForSeconds(1.5f);
            // un fardo
            g.S.mayor = Economy.Mayor.Length - 1; g.TankAdd(1, 600);
            Time.timeScale = 0.25f;
            vendido = g.S.sold;
            g.forzarTiro = true; yield return null; g.forzarTiro = false;
            t0 = Time.time;
            while (Time.time - t0 < 0.05f) yield return null;
            yield return Shot("ti_8_fardo_sale");
            while (g.S.sold == vendido && Time.time - t0 < 1.5f) yield return null;
            te = Time.time; while (Time.time - te < 0.06f) yield return null;
            yield return Shot("ti_9_fardo_golpe");
            Time.timeScale = 1;
            yield return new WaitForSeconds(1.5f);
            // una ráfaga de cogollos sueltos: la tolva queda hundida mientras le tirás
            g.S.mayor = 0; g.TankAdd(1, 60);
            g.forzarTiro = true;
            yield return new WaitForSeconds(1.2f);
            yield return Shot("ti_10_rafaga");
            g.forzarTiro = false;
            Debug.Log($"[Cosecha] AutoShot tiro: cerca {cerca}, entró a los {entra:0.00} s de juego, vendidos {g.S.sold}, tanque {g.S.bag}");
            Application.Quit();
        }

        // El remate de cada empleado, de costado: preparando, en el golpe y el festejo (12/12).
        IEnumerator RecorrerRemates(Game g)
        {
            g.SetPaused(false);
            g.S.Give("tijeras"); g.S.Give("aspi"); g.viewModel?.SwitchTool(g.Tool);
            g.S.plantas[1] = 16; g.S.plantas[2] = 16; g.field.Sync(g.S, false); g.corrales?.Sync(g.S, false);
            var hop = g.HopperPos;
            void Mirar(Vector3 desde, Vector3 a, float pitch) => g.player.Teleport(desde, Mathf.Atan2(a.x - desde.x, a.z - desde.z), pitch);
            // los bultos de la venta por mayor, en fila sobre el camino, y uno volando
            {
                Vector3 c0 = hop + new Vector3(-3.5f, 0, 3.5f); c0.y = GroundShape.Height(c0.x, c0.z);
                Vector3 r = new Vector3(1, 0, 1).normalized;
                int[] ns = { 1, 5, 25, 100, 500 };
                for (int k = 0; k < ns.Length; k++) g.SoltarBulto(c0 + r * (k - 2) * 0.75f + Vector3.up * 0.6f, Vector3.zero, ns[k]);
                Vector3 desde = c0 - Vector3.Cross(Vector3.up, r) * 2.6f + Vector3.up * 0.2f;
                Mirar(desde, c0, -0.32f);
                yield return new WaitForSeconds(1.5f); yield return Shot("re_0_bultos");
                g.SoltarBulto(desde + r * 0.8f + Vector3.up * 1.2f, (hop - desde).normalized * 6f + Vector3.up * 5f, 500);
                yield return new WaitForSeconds(0.35f); yield return Shot("re_0_fardo_volando");
            }
            g.S.SetLv("emp", Peones.Plantel.Length);
            g.cuadrilla.Sync(g, false);
            float madurar = 0;
            IEnumerator Esperar(System.Func<bool> listo, float max)
            {
                for (float t = 0; t < max && !listo(); t += Time.unscaledDeltaTime)
                {
                    if ((madurar -= Time.unscaledDeltaTime) <= 0) { madurar = 0.5f; foreach (var p in g.field.plants) p.g = 1; }
                    yield return null;
                }
            }
            for (int i = 1; i < g.cuadrilla.Contratados; i++)
            {
                var p = g.cuadrilla.De(i); if (!p) continue;
                string n = $"re_{i}_{p.Golpe}";
                Time.timeScale = 4;
                Mirar(hop + new Vector3(-12, 0, 10), hop, -0.1f);
                yield return Esperar(() => p.Rematando, 120f);
                Time.timeScale = 1;
                if (!p.Rematando) { Debug.Log($"[Cosecha] AutoShot remates: {p.Nombre} no remató"); continue; }
                Vector3 cp = p.transform.position, dir = hop - cp; dir.y = 0; dir.Normalize();
                Vector3 lado = Vector3.Cross(Vector3.up, dir);
                Mirar(cp + lado * 3.8f - dir * 0.6f, cp + dir * 1.4f + Vector3.up * 0.9f, 0.02f);
                float[] marcas = p.Golpe == Golpe.Volcada ? new[] { 0.45f, 0.75f, 1.45f }
                               : p.Golpe == Golpe.Pique ? new[] { 0.6f, 1.9f, 2.6f }
                               : new[] { p.Golpea - 0.12f, p.Golpea + 0.04f, p.Golpea + 0.75f };
                for (int k = 0; k < marcas.Length; k++)
                {
                    float m = marcas[k];
                    yield return Esperar(() => p.Tiempo >= m, 4f);
                    yield return Shot($"{n}_{k + 1}");
                }
            }
            Time.timeScale = 1;
            g.ToggleCuadrilla(); g.hud.ElegirEmpleado(Peones.Plantel.Length - 1);
            yield return new WaitForSeconds(0.5f); yield return Shot("re_9_cuadrilla_siete");
            string rem = string.Join(" / ", System.Linq.Enumerable.Select(g.cuadrilla.Lista, q => $"{q.Nombre} {q.Remates}"));
            Debug.Log($"[Cosecha] AutoShot remates: {rem}; entraron {g.S.triples}; hecho {string.Join(" / ", System.Linq.Enumerable.Select(g.S.hecho, h => h.ToString("0")))}");
            Application.Quit();
        }

        IEnumerator RecorrerSalto(Game g)
        {
            g.SetPaused(false);
            var q0 = Corrales.Planta(0, 0);
            var desde = new Vector3(q0.x + 3.5f, 0, q0.y - 3.5f);
            g.player.Teleport(desde, Mathf.Atan2(q0.x - desde.x, q0.y - desde.z), -0.25f);
            yield return new WaitForSeconds(1.2f);
            yield return Shot("sa_1_mano");
            g.S.Give("guantes");
            yield return new WaitForSeconds(0.6f);
            yield return Shot("sa_2_guante");
            g.player.Teleport(desde, Mathf.Atan2(q0.x - desde.x, q0.y - desde.z), -0.85f);
            yield return new WaitForSeconds(0.6f);
            yield return Shot("sa_3_guante_abajo");
            g.S.Give("tijeras");
            yield return new WaitForSeconds(0.8f);
            yield return Shot("sa_4_guante_tijeras");

            // salto: la valla más cercana al corral 1, mirándola de frente desde afuera
            g.S.SetLv("zap", 1); g.S.Give(Salto.Item);
            BoxCollider valla = null; float mejor = float.MaxValue;
            foreach (var c in FindObjectsByType<BoxCollider>(FindObjectsSortMode.None))
            {
                if (c.name != "Choque" || !c.GetComponentInParent<CorralesVista>()) continue;
                float d = (new Vector2(c.transform.position.x, c.transform.position.z) - q0).sqrMagnitude;
                if (d < mejor) { mejor = d; valla = c; }
            }
            if (!valla) { Debug.LogWarning("[Cosecha] AutoShot: no encontré vallas"); Application.Quit(); yield break; }
            Vector3 normal = valla.transform.right; normal.y = 0; normal.Normalize();
            Vector3 centro = valla.transform.position;
            Vector2 haciaPlanta = q0 - new Vector2(centro.x, centro.z);
            if (Vector2.Dot(new Vector2(normal.x, normal.z), haciaPlanta) > 0) normal = -normal;   // normal apunta afuera del corral
            var pie = centro + normal * 1.0f; pie.y = 0;
            g.player.Teleport(pie, Mathf.Atan2(-normal.x, -normal.z), -0.12f);
            yield return new WaitForSeconds(1.0f);
            yield return Shot("sa_5_frente_a_la_valla");
            bool salto = g.player.ProbarSalto();
            Debug.Log("[Cosecha] AutoShot salto: " + salto);
            yield return new WaitForSeconds(Salto.Duracion * 0.3f); yield return Shot("sa_6_despega");
            yield return new WaitForSeconds(Salto.Duracion * 0.25f); yield return Shot("sa_7_arriba");
            yield return new WaitForSeconds(Salto.Duracion * 0.6f); yield return Shot("sa_8_cae");
            yield return new WaitForSeconds(0.6f); yield return Shot("sa_9_adentro");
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

        // La deuda en cuotas y los encargos del Gordo (PROGRESION.md, tanda 5).
        IEnumerator RecorrerDeuda(Game g)
        {
            g.SetPaused(false);
            void Mirar(Vector3 desde, Vector3 a) { var d = a - (desde + Vector3.up * 1.65f); g.player.Teleport(desde, Mathf.Atan2(d.x, d.z), Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude)); }
            g.S.Give("tijeras"); g.S.Give("aspi"); g.viewModel?.SwitchTool(ToolKind.Aspiradora);
            g.S.plantas[1] = 8; g.field.Sync(g.S, false); g.corrales?.Sync(g.S, false);
            g.S.money = 60;
            // 1) en el campo: la cuota 1 en el HUD, con la barra a medias
            Mirar(new Vector3(0.6f, 0, -3.2f), new Vector3(2.2f, 0.6f, 6f));
            yield return new WaitForSeconds(1.0f); yield return Shot("dd_1_hud");
            // 2) el mostrador, con la cuota arriba de todo
            g.S.money = 140;
            g.player.Teleport(g.shopSpot.position + g.shopSpot.forward * 0.2f, Mathf.Atan2(-g.shopSpot.forward.x, -g.shopSpot.forward.z), 0);
            g.OpenShop(true);
            yield return new WaitForSeconds(0.7f); yield return Shot("dd_2_mostrador");
            bool pago1 = g.Buy(Deuda.Key);
            yield return new WaitForSeconds(0.3f); yield return Shot("dd_3_mostrador_pagada");
            g.OpenShop(false);
            // 3) el pizarrón: el recibo recién clavado
            var dv = g.deuda;
            Vector3 pc = dv ? dv.transform.position : new Vector3(6.4f, 0, -8.6f);
            Vector3 fr = dv && dv.frente ? dv.frente.forward : new Vector3(-0.55f, 0, 0.83f).normalized;
            Vector3 der = Vector3.Cross(Vector3.up, -fr).normalized;   // la derecha de quien mira el pizarrón
            Vector3 ante = pc + fr * 3.0f; ante.y = 0;
            Mirar(ante, pc + Vector3.up * 1.25f + der * 0.75f);
            yield return new WaitForSeconds(0.25f); yield return Shot("dd_4_recibo");
            // 4) cuatro cuotas más
            g.S.money = 20000;
            for (int i = 0; i < 4; i++) g.Buy(Deuda.Key);
            Mirar(pc + fr * 2.2f - der * 0.2f, pc + Vector3.up * 1.25f + der * 0.6f);
            yield return new WaitForSeconds(1.6f); yield return Shot("dd_5_cinco_cuotas");
            // de lejos, desde el camino: que se vea al lado del club
            Mirar(new Vector3(1.2f, 0, -1.5f), pc + Vector3.up * 1.0f + der * 0.8f);
            yield return new WaitForSeconds(0.3f); yield return Shot("dd_6_de_lejos");

            // 5) un encargo: el Gordo lo grita y queda en el HUD
            g.S.money = 300;
            g.S.encRitmo = 0.75f;                               // 30 cogollos en 40 s
            g.S.encEspera = Encargos.Primera - 0.05f;
            yield return Hasta(() => Encargos.Hay(g.S), 2f);
            int raza = Encargos.Raza(g.S), pide = g.S.encPide; float premio = g.S.encPremio;
            var hc = g.HopperPos;
            Vector3 tirador = new Vector3(hc.x + (hc.x < 0 ? 1.3f : -1.3f), 0, hc.z + 2.2f);
            Mirar(tirador, hc + Vector3.up * 0.2f);
            yield return new WaitForSeconds(1.2f); yield return Shot("dd_7_encargo");
            // 6) tirarle a la tolva la raza pedida (y otra mezclada, que no cuenta)
            g.TankAdd(raza == 0 ? 1 : 0, 6);
            g.TankAdd(raza, pide);
            float plata0 = g.S.money;
            g.forzarTiro = true;
            yield return Hasta(() => g.S.encLleva >= pide / 2, 6f);
            yield return Shot("dd_8_llevando");
            yield return Hasta(() => !Encargos.Hay(g.S), 8f);
            g.forzarTiro = false;
            yield return new WaitForSeconds(0.35f); yield return Shot("dd_9_cumplido");
            bool cumplido = g.S.encHechos == 1;
            float cobrado = g.S.money - plata0;
            // 7) otro encargo que se vence: el reloj en rojo y la multa en la cuota
            g.S.encEspera = Encargos.Entre - 0.05f;
            yield return Hasta(() => Encargos.Hay(g.S), 2f);
            g.S.encResta = 14.2f;
            Mirar(new Vector3(0.6f, 0, -3.2f), new Vector3(2.2f, 0.6f, 6f));
            yield return new WaitForSeconds(0.5f); yield return Shot("dd_10_apuro");
            float multaPremio = g.S.encPremio;
            g.S.encResta = 0.05f;
            yield return Hasta(() => !Encargos.Hay(g.S), 2f);
            yield return new WaitForSeconds(0.6f); yield return Shot("dd_11_multa");
            float multa = g.S.multa;
            // 8) la última cuota: la deuda saldada y el pizarrón lleno
            g.S.money = 1000000;
            while (!Deuda.Saldada(g.S) && g.Buy(Deuda.Key)) { }
            Mirar(pc + fr * 2.2f - der * 0.2f, pc + Vector3.up * 1.25f + der * 0.6f);
            yield return new WaitForSeconds(1.6f); yield return Shot("dd_12_saldada");
            Debug.Log($"[Cosecha] AutoShot deuda: pagó la 1 {pago1}; encargo de {Razas.Nombres[Mathf.Max(0, raza)]} pidió {pide} (premio {premio:0}), cumplido {cumplido} (+{cobrado:0} con la tolva); multa {multa:0} de un premio {multaPremio:0}; cuotas {g.S.cuotas}, saldada {Deuda.Saldada(g.S)}, ganó {g.S.won}, encargos activos {Encargos.Activos(g.S)}");
            Application.Quit();
        }

        // Los primeros pasos (Tutorial.cs): la tarjeta en cada paso, con y sin «te faltan», la despedida, el salteo con su
        // aviso y la fila de Opciones prendida, apagada y con todo hecho.
        IEnumerator RecorrerTutorial(Game g)
        {
            g.SetPaused(false);
            var S = g.S;
            IEnumerator Foto(string nombre) { yield return new WaitForSeconds(0.7f); yield return Shot(nombre); Debug.Log($"[Cosecha] AutoShot tutorial: {nombre}: visible {Tutorial.Visible(g.S)}, paso {Tutorial.Paso(g.S)}, «{Tutorial.Titulo(g.S)}», {Tutorial.FaltaTexto(g.S)}"); }
            yield return Foto("tu_1_arrancar");
            g.TankAdd(0, 3);
            yield return Foto("tu_2_tolva");
            S.sold = 3; S.earned = 2; S.money = 2;
            yield return Foto("tu_3_mostrador_faltan");
            S.Give("guantes"); S.money = 12;
            yield return Foto("tu_4_tijeras_faltan");
            S.money = 30;
            yield return Foto("tu_4b_tijeras_alcanza");
            S.Give("tijeras"); g.viewModel?.SwitchTool(g.Tool); S.money = 40;
            yield return Foto("tu_5_cuota");
            S.cuotas = 1; S.money = 120;
            yield return Foto("tu_6_aspiradora");
            S.Give("aspi"); g.viewModel?.SwitchTool(g.Tool);
            yield return Foto("tu_7_listo");
            g.SetPaused(true); g.OpenOpciones(true);
            yield return Foto("tu_8_opciones_todo_hecho");
            g.OpenOpciones(false); g.SetPaused(false);
            g.ResetGame(); S = g.S;
            yield return new WaitForSeconds(5.5f);   // que se vaya el aviso de la despedida
            g.TankAdd(0, 2);
            yield return Foto("tu_9_de_cero");
            g.SaltearTutorial();
            yield return Foto("tu_10_salteado");
            g.SetPaused(true); g.OpenOpciones(true);
            yield return Foto("tu_11_opciones_apagado");
            g.SetTutorial(true);
            yield return Foto("tu_12_opciones_prendido");
            g.OpenOpciones(false); g.SetPaused(false);
            yield return Foto("tu_13_vuelve");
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
            System.IO.Directory.CreateDirectory(dir);   // sin la carpeta la captura tira y el juego queda colgado sin salir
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
            g.AbrirLocal(Local.Ferreteria);
            yield return new WaitForSeconds(0.8f);
            yield return Shot("ui_3_ferreteria_mano");

            g.S.Give("guantes"); g.S.Give("bolso"); g.S.Give("tijeras"); g.S.SetLv("filo", 4); g.S.SetLv("zap", 1);
            g.S.money = 75;
            g.hud.RefreshShop();
            yield return new WaitForSeconds(0.8f);
            yield return Shot("ui_4_ferreteria_tijeras");

            // pestañas del mostrador y la pantalla de raza nueva
            g.hud.SetTab(Pestana.Razas);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("ui_4b_vivero");
            g.S.mayor = 1; g.hud.SetTab(Pestana.Venta); g.hud.RefreshShop();
            yield return new WaitForSeconds(0.5f);
            yield return Shot("ui_4c_mostrador_venta");
            g.S.money = 1200; g.Buy(Economy.KeyCorral(1));
            yield return new WaitForSeconds(0.6f);
            yield return Shot("ui_4d_raza_nueva");
            g.CloseNuevaRaza(); g.hud.SetTab(Pestana.Razas);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("ui_4e_vivero_raza_abierta");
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
            // opciones: apagar la timba con la pestaña abierta la saca y vuelve a Venta
            g.SetTimba(false);
            yield return new WaitForSeconds(0.4f);
            yield return Shot("ui_4j_timba_apagada");
            g.OpenShop(false); g.SetFumar(false); g.SetPaused(true); g.OpenOpciones(true);
            yield return new WaitForSeconds(0.6f);
            yield return Shot("ui_4k_opciones_apagadas");
            g.OpenOpciones(false); g.SetPaused(false); g.SetFumar(true); g.SetTimba(true); g.OpenShop(true);
            yield return new WaitForSeconds(0.3f);
            g.hud.SetTab(Pestana.Venta);

            g.Escape();        // Esc con el mostrador abierto: lo cierra
            yield return new WaitForSeconds(0.5f);
            yield return Shot("ui_5_esc_cierra");

            g.Escape();        // Esc sin paneles: abre la pausa (con X)
            yield return new WaitForSeconds(0.8f);
            yield return Shot("ui_6_pausa_con_x");
            g.OpenOpciones(true);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("ui_6b_opciones");
            g.Escape();        // Esc en opciones: vuelve a la pausa
            yield return new WaitForSeconds(0.4f);
            yield return Shot("ui_6c_pausa_de_vuelta");
            g.ToggleAdmin();   // el atajo de la pausa (o F1): el admin entra en lugar de la pausa
            yield return new WaitForSeconds(0.5f);
            yield return Shot("ui_6d_admin_desde_la_pausa");
            Debug.Log($"[Cosecha] autoshot-ui: admin desde la pausa → admin={g.AdminOpen} pausa={g.Paused}");
            g.Escape();        // Esc en el admin: derecho al juego
            Debug.Log($"[Cosecha] autoshot-ui: Esc en el admin → admin={g.AdminOpen} pausa={g.Paused}");
            yield return new WaitForSeconds(0.3f);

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

            // HUD crema: cartel del corral con plata y sin plata, con un aviso arriba
            var qc = Corrales.Cartel(0);
            g.player.Teleport(new Vector3(qc.x + 2.0f, 0, qc.y - 0.6f), -75f * Mathf.Deg2Rad, -0.1f);
            g.S.money = 20;
            yield return new WaitForSeconds(0.8f);
            yield return Shot("ui_9_cartel");
            g.S.money = 2; g.hud.Toast("Apareció un copo de crema entre las plantas de Zorrino Default.", 4f);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("ui_9b_cartel_falta");
            Debug.Log($"[Cosecha] autoshot-ui: pausa={g.Paused} mostrador={g.ShopOpen}");
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }
    }
}
