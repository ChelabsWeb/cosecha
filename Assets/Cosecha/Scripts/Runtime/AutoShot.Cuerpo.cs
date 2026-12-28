// El cuerpo con esqueleto, de cerca. Con -autoshot-cuerpo C:/carpeta una cámara aparte lo sigue y arma tiras: cada archivo es
// un movimiento (parado, caminando, corriendo, saltando, con la herramienta, fumando, subiéndose, manejando), con los cuadros
// en orden de izquierda a derecha y de arriba a abajo. Así se juzga el movimiento y no una pose suelta. Al final, lo que se
// ve en primera persona arriba de los vehículos. Con -autoshot-gordo, lo mismo con el Gordo en el mostrador: callado,
// tomando mate y con cada gesto; y el primo y el crupier en la casa. Con -autoshot-equipo, los siete empleados: quietos,
// caminando, cosechando, y el remate y el festejo de cada uno.
using System.Collections;
using UnityEngine;

namespace Cosecha
{
    public sealed partial class AutoShot
    {
        bool cuerpo, elGordo, equipo;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstallCuerpo()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++) if (args[i] == "-autoshot-cuerpo" || args[i] == "-autoshot-gordo" || args[i] == "-autoshot-equipo")
            {
                GameState.NoSave = true; Opciones.Actual = new Opciones(); Application.runInBackground = true;
                var a = new GameObject("AutoShot").AddComponent<AutoShot>(); a.cuerpo = args[i] == "-autoshot-cuerpo"; a.elGordo = args[i] == "-autoshot-gordo"; a.equipo = args[i] == "-autoshot-equipo";
                a.dir = i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
            }
        }

        Camera camTira; RenderTexture rtTira;
        const int Lado = 480;

        // Una tira de n cuadros, uno cada «cada» segundos. desde: respecto del cuerpo (x a su derecha, z adelante); mira: la altura
        // del punto que mira. fija = la cámara no gira con el cuerpo.
        IEnumerator Tira(string nombre, Game g, int n, float cada, Vector3 desde, float mira = 1.05f, float fov = 34f, int columnas = 6, bool fija = false, Transform quien = null)
        {
            if (!camTira)
            {
                camTira = new GameObject("CamaraDeTiras").AddComponent<Camera>(); camTira.CopyFrom(Camera.main); camTira.enabled = false;
                rtTira = new RenderTexture(Lado, Lado, 24) { antiAliasing = 4 }; camTira.targetTexture = rtTira; camTira.nearClipPlane = 0.05f;
            }
            camTira.fieldOfView = fov;
            int filas = (n + columnas - 1) / columnas;
            var tira = new Texture2D(Lado * columnas, Lado * filas, TextureFormat.RGB24, false);
            if (!quien) quien = g.cuerpo.transform;
            float t0 = Time.time; Quaternion giro = Quaternion.Euler(0, quien.eulerAngles.y, 0);
            for (int i = 0; i < n; i++)
            {
                while (Time.time - t0 < i * cada) yield return null;
                yield return new WaitForEndOfFrame();
                if (!fija) giro = Quaternion.Euler(0, quien.eulerAngles.y, 0);
                Vector3 centro = quien.position + Vector3.up * mira;
                camTira.transform.position = centro + giro * desde; camTira.transform.LookAt(centro);
                camTira.Render();
                var antes = RenderTexture.active; RenderTexture.active = rtTira;
                tira.ReadPixels(new Rect(0, 0, Lado, Lado), i % columnas * Lado, (filas - 1 - i / columnas) * Lado);
                RenderTexture.active = antes;
            }
            tira.Apply();
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, nombre + ".png"), tira.EncodeToPNG());
            Destroy(tira);
        }

        IEnumerator RecorrerCuerpo(Game g)
        {
            var pl = g.player; var vv = g.vehiculos;
            g.SetPaused(false);
            Vector3 Piso(Vector3 p) { p.y = GroundShape.Height(p.x, p.z) + 0.05f; return p; }
            Vector3 lugar = Piso(new Vector3(2.2f, 0, 6f)), tres = new Vector3(-1.9f, 0.5f, 2.6f), perfil = new Vector3(-3.3f, 0.2f, 0), dorso = new Vector3(1.2f, 0.7f, -3f);
            void Parar() { pl.forzarPaso = Vector2.zero; pl.Teleport(lugar, 0, -0.05f); }
            var espera = new WaitForSeconds(0.7f);

            // 1) sin nada en las manos
            Parar(); g.SetTercera(true);
            yield return espera;
            yield return Tira("cu_01_quieto", g, 6, 0.4f, tres);
            pl.forzarPaso = new Vector2(0, 1);
            yield return espera; yield return Tira("cu_02_camina_perfil", g, 12, 0.07f, perfil);
            Parar(); pl.forzarPaso = new Vector2(0, 1); yield return espera; yield return Tira("cu_02b_camina_dorso", g, 6, 0.12f, dorso);
            g.AdminTodo(); g.S.money = 5000;
            Parar(); yield return espera; pl.forzarPaso = new Vector2(0, 1); yield return espera;
            Debug.Log($"[Cosecha] autoshot-cuerpo: con todo comprado va a {pl.HorizontalSpeed:0.0} m/s");
            yield return Tira("cu_03_corre_con_aspiradora", g, 12, 0.06f, perfil);
            Parar(); yield return espera;
            pl.forzarSalto = true; yield return Tira("cu_04_salta", g, 18, 0.06f, perfil, 1.3f, 42f, 6, true);
            yield return espera;

            // 2) las herramientas
            g.AdminMadurar(); g.forzarAspirar = true; yield return espera;
            yield return Tira("cu_05_aspira", g, 3, 0.2f, new Vector3(-1.4f, 0.5f, 2.2f)); yield return Tira("cu_05b_aspira_derecha", g, 3, 0.2f, new Vector3(2.2f, 0.4f, 1.6f));
            g.forzarAspirar = false;
            g.Sacar(Extra.Gomera); yield return espera; g.forzarGomera = true; yield return espera;
            yield return Tira("cu_06_gomera", g, 3, 0.2f, new Vector3(-1.6f, 0.4f, 2.2f)); g.forzarGomera = false;
            g.Sacar(Extra.Manguera); yield return espera; g.forzarRiego = true; yield return espera;
            yield return Tira("cu_07_riega", g, 3, 0.2f, new Vector3(-1.6f, 0.4f, 2.2f)); g.forzarRiego = false; g.Sacar(Extra.Nada);

            // 3) la fumada entera
            Parar(); yield return espera;
            Vector3 cara = new Vector3(0.75f, 0.12f, 1.75f);
            g.FumarYa(1, false);
            yield return Tira("cu_08_arma", g, 18, 0.12f, cara, 1.42f, 34f);
            var f = g.FumadaActual;
            yield return Tira("cu_09_espera", g, 3, 0.2f, tres);
            f.Pitar(); yield return Tira("cu_10_pitada", g, 18, 0.11f, cara, 1.42f, 34f);
            pl.forzarPaso = new Vector2(0, 1); yield return espera; f.Pitar(); yield return Tira("cu_11_pitada_caminando", g, 12, 0.17f, new Vector3(1.7f, 0.3f, 2.4f), 1.2f);
            Parar(); yield return espera; yield return Shot("cu_12_juego_fumando");
            f.Pitar(); yield return Hasta(() => f.estado == Fumada.Estado.Pitando && f.t > Fumada.Chupa + 0.2f); yield return Shot("cu_12b_juego_larga_el_humo");
            yield return Hasta(() => f.estado == Fumada.Estado.Tirando); yield return Tira("cu_13_tira", g, 6, 0.08f, tres);
            g.FumarYa(3, true); yield return Hasta(() => g.FumadaActual.EnLaMano); g.FumadaActual.Pitar(); yield return Hasta(() => g.FumadaActual.t > Fumada.Chupa);
            yield return Tira("cu_14_tos", g, 6, 0.1f, tres); yield return Hasta(() => g.FumadaActual.EnLaMano); g.TirarPorro(); yield return new WaitForSeconds(1.2f); g.PegueYa(0, 0);

            // 4) los vehículos: subirse, andar, doblar, frenar y bajarse
            foreach (var v in new[] { Vehiculo.Bici, Vehiculo.Cuatri })
            {
                var x = vv.De(v); string n = v == Vehiculo.Bici ? "cu_2_bici" : "cu_3_cuatri";
                Vector3 donde = Piso(new Vector3(3.4f, 0, 3f));
                vv.Estacionar(v, new Vector2(donde.x, donde.z), 0, false);
                pl.Teleport(Piso(donde + new Vector3(-1.1f, 0, -0.2f)), Mathf.PI / 2, -0.1f); g.SetTercera(true);
                yield return espera;
                g.Subirse(v); yield return Tira(n + "1_sube", g, 12, 0.06f, new Vector3(-2.6f, 0.7f, 2.6f), 1f, 40f, 6, true);
                pl.yaw = 0; yield return espera;
                yield return Tira(n + "2_quieto", g, 3, 0.2f, new Vector3(-2.4f, 0.4f, 2.6f), 0.95f, 38f, 3); yield return Tira(n + "2b_quieto_perfil", g, 1, 0.2f, new Vector3(-3.6f, 0.2f, 0), 0.95f, 34f, 1);
                pl.forzarPaso = new Vector2(0, 1); yield return Tira(n + "3_arranca", g, 12, 0.12f, perfil, 0.95f, 40f);
                yield return Tira(n + "4_dorso", g, 3, 0.15f, new Vector3(0.6f, 1.1f, -3.4f), 0.95f, 40f, 3);
                pl.yaw += 1.2f; yield return Tira(n + "5_dobla", g, 6, 0.12f, new Vector3(0.3f, 0.7f, 3.4f), 0.95f, 40f);
                pl.forzarPaso = Vector2.zero; yield return Tira(n + "6_frena", g, 6, 0.12f, perfil, 0.95f, 40f);
                yield return Shot(n + "7_juego");
                g.SetTercera(false); yield return espera; pl.pitch = -0.25f; pl.yaw = pl.marcha.rumbo; yield return espera; yield return Shot(n + "8_primera_quieto");
                pl.Teleport(donde, 0, -0.12f); pl.marcha.rumbo = 0; pl.forzarPaso = new Vector2(0, 1); yield return new WaitForSeconds(0.9f); yield return Shot(n + "8b_primera_andando");
                pl.yaw += 0.9f; yield return new WaitForSeconds(0.2f); yield return Shot(n + "8c_primera_dobla");
                pl.forzarPaso = Vector2.zero; g.SetTercera(true); yield return new WaitForSeconds(1.4f);
                g.Bajarse(); yield return Tira(n + "9_baja", g, 12, 0.05f, new Vector3(-2.6f, 0.7f, 2.6f), 1f, 40f, 6, true);
                yield return espera;
            }
            Application.Quit();
        }

        IEnumerator RecorrerGordo(Game g, Gordo gordo)
        {
            var pl = g.player;
            g.SetPaused(false);
            Transform Ejes(Gordo x)
            {
                var t = new GameObject("EjesDe" + x.name).transform; Vector3 f = x.frente.position - x.transform.position; f.y = 0;
                t.SetPositionAndRotation(x.transform.position, Quaternion.LookRotation(f)); return t;
            }
            var e = Ejes(gordo); Vector3 frente = new Vector3(0.5f, 0.15f, 2.1f), costado = new Vector3(1.7f, 0.25f, 1.3f);
            Vector3 p = g.shopSpot.position; pl.Teleport(p, g.shopSpot.eulerAngles.y * Mathf.Deg2Rad, 0.02f);
            yield return new WaitForSeconds(0.8f); yield return Shot("go_00_mostrador");
            yield return Tira("go_00_retrato", g, 1, 0, new Vector3(0, 0.02f, 2.1f), 1.63f, 27f, 1, true, e);   // de acá sale UI/Gordo.png
            yield return Tira("go_01_callado", g, 6, 0.5f, frente, 1.5f, 40f, 6, true, e);
            gordo.Callar(); gordo.MateYa(); yield return Tira("go_02_mate", g, 12, 0.27f, frente, 1.5f, 40f, 6, true, e);
            gordo.Callar(); gordo.MateYa(); yield return new WaitForSeconds(GestosGordo.Lleva + 0.4f); yield return Tira("go_02b_mate_costado", g, 3, 0.2f, costado, 1.55f, 36f, 3, true, e);
            yield return new WaitForSeconds(2.2f);
            foreach (GestoGordo x in System.Enum.GetValues(typeof(GestoGordo)))
            {
                gordo.Decir("¡Trabajá más rápido, nene! Dale, que la deuda no se paga sola."); yield return null; yield return null;
                gordo.GestoYa(x);
                yield return Tira("go_1" + (int)x + "_" + x, g, 12, 0.11f, frente, 1.5f, 40f, 6, true, e);
                gordo.Callar(); yield return new WaitForSeconds(0.6f);
            }
            gordo.SayNow("lento"); yield return new WaitForSeconds(1f); yield return Shot("go_20_mostrador_habla");
            g.AdminCasa(); yield return new WaitForSeconds(0.3f); g.EntrarCasa(); yield return new WaitForSeconds(Casa.Fundido * 2f + 1.6f);
            foreach (var x in new[] { g.casa.brujo, g.casa.gordo })
            {
                var ee = Ejes(x); x.Decir("Elegí cómo tirás y cuánto ponés. El empate es mío, como siempre."); yield return null; yield return null; x.GestoYa(GestoGordo.Revolea);
                yield return Tira("go_3_" + x.name, g, 6, 0.2f, frente, 1.55f, 42f, 6, true, ee);
                x.Callar(); x.MateYa(); yield return new WaitForSeconds(0.6f); yield return Tira("go_3b_mate_" + x.name, g, 3, 0.3f, frente, 1.55f, 42f, 3, true, ee);
            }
            Application.Quit();
        }

        IEnumerator RecorrerEquipo(Game g)
        {
            g.SetPaused(false); g.S.Give("tijeras"); g.S.Give("aspi");
            g.S.SetLv("emp", Peones.Plantel.Length); g.cuadrilla.Sync(g, false);
            Vector3 Piso(Vector3 p) { p.y = GroundShape.Height(p.x, p.z); return p; }
            Vector3 hop = Piso(g.HopperPos), lado = new Vector3(-0.77f, 0, 0.64f), tres = new Vector3(-1.9f, 0.5f, 2.6f), perfil = new Vector3(-3.7f, 0.25f, 0.5f), deFrente = new Vector3(-0.9f, 0.25f, 3.1f);
            g.player.Teleport(hop + new Vector3(-12, 0, 10), 2.3f, -0.05f);
            int n = g.cuadrilla.Contratados;
            var solo = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-quien"); string quien = solo >= 0 ? System.Environment.GetCommandLineArgs()[solo + 1] : "";
            void Guardar() { for (int i = 0; i < n; i++) g.cuadrilla.De(i).Posar(Piso(new Vector3(30 + i * 2, 0, 30)), Piso(new Vector3(30 + i * 2, 0, 40))); }
            for (int i = 0; i < n; i++)
            {
                var p = g.cuadrilla.De(i); string nm = $"eq_{i}_{Peones.De(i).Modelo}"; var t = p.transform;
                if (quien != "" && !quien.Contains(Peones.De(i).Modelo)) continue;
                Guardar(); foreach (var pl in g.field.plants) pl.g = 1;
                Vector3 libre = Piso(hop + lado * 9f);
                p.Posar(libre, libre + new Vector3(-0.5f, 0, 1)); yield return new WaitForSeconds(0.6f);
                yield return Tira(nm + "_0_quieto", g, 6, 0.7f, deFrente, 1.05f, 36f, 6, false, t);
                p.Seguir(); yield return Hasta(() => p.Caminando, 6f); yield return new WaitForSeconds(0.5f);
                yield return Tira(nm + "_1_camina", g, 12, 0.07f, perfil, 1f, 36f, 6, false, t);
                yield return Hasta(() => p.Cosechando, 25f); yield return new WaitForSeconds(0.25f);
                yield return Tira(nm + "_2_cosecha", g, 12, 0.09f, new Vector3(-2.4f, 0.7f, 1.6f), 1.05f, 38f, 6, false, t);
                float lejos = p.Golpe == Golpe.Volcada || p.Golpe == Golpe.Pique ? 3.6f : p.Golpe == Golpe.Volea ? 7.5f : p.Golpe == Golpe.Triple ? 14f : 9.5f;
                Vector3 desde = Piso(hop + lado * lejos);
                p.Posar(desde, hop); yield return new WaitForSeconds(0.7f);
                p.FestejoFijo = Peones.NocheNoche;
                p.Cargar();
                if (lejos < 4f) { yield return Tira(nm + "_3_lleva", g, 6, 0.08f, tres, 1.05f, 38f, 6, false, t); yield return Hasta(() => !p.Caminando, 6f); }
                yield return Tira(nm + "_4_remata", g, 18, p.Golpe == Golpe.Pique ? 0.14f : 0.075f, p.Golpe == Golpe.Pique ? new Vector3(-3.1f, 0.5f, 1.7f) : perfil + Vector3.up * 0.3f, 1.35f, 46f, 6, true, t);
                yield return Tira(nm + "_5_festeja", g, 12, p.Golpe == Golpe.Pique ? 0.24f : 0.13f, new Vector3(-1.3f, 0.4f, 3.3f), 1.2f, 42f, 6, false, t);
                if (p.EsCurri) { p.Posar(desde, hop); yield return new WaitForSeconds(0.5f); p.FestejoFijo = "Splash"; p.Cargar(); yield return new WaitForSeconds(0.7f); yield return Tira(nm + "_6_festeja", g, 6, 0.13f, new Vector3(-1.3f, 0.4f, 3.3f), 1.2f, 42f, 6, false, t); p.FestejoFijo = null; }
            }
            Debug.Log($"[Cosecha] AutoShot equipo: {n} empleados");
            Application.Quit();
        }
    }
}
