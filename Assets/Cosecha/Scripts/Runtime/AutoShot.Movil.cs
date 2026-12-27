// Línea movil: las capturas de la bici y el cuatriciclo.
// Con -autoshot-movil C:/carpeta muestra el bicicletero vacío, el mostrador con los dos, la bici comprada, la indicación
// de la E, la vista arriba de la bici, la bici doblando (de afuera), la tranquera que no la deja pasar, el aviso de que
// pedaleando no se cosecha, la bici dejada, traerla desde su lugar, el cuatri comprado, arriba del cuatri, doblando,
// adentro del corral aspirando, el tiro a la tolva sin bajarse, la indicación frente a la trampilla y la fila del admin.
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Cosecha
{
    public sealed partial class AutoShot
    {
        string movil;   // "movil", "tercera" o "acoplado": qué recorrido de esta línea se pidió

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstalarMovil()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (args[i] == "-autoshot-movil" || args[i] == "-autoshot-tercera" || args[i] == "-autoshot-acoplado")
                {
                    GameState.NoSave = true; Opciones.Actual = new Opciones(); Application.runInBackground = true;
                    var a = new GameObject("AutoShot").AddComponent<AutoShot>();
                    a.dir = i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
                    a.movil = args[i].Substring("-autoshot-".Length);
                }
        }

        IEnumerator RecorrerMovil(Game g)
        {
            System.IO.Directory.CreateDirectory(dir);
            if (movil == "tercera") { yield return RecorrerTercera(g); yield break; }
            if (movil == "acoplado") { yield return RecorrerAcoplado(g); yield break; }   // AutoShot.Acoplado.cs
            var pl = g.player; var vv = g.vehiculos;
            if (!vv || !vv.bici || !vv.cuatri) { Debug.LogWarning("[Cosecha] autoshot-movil: no hay vehículos en la escena"); Application.Quit(); yield break; }
            g.SetPaused(false);
            Camera mano = null; foreach (var c in pl.cam.GetComponentsInChildren<Camera>(true)) if (c != pl.cam) mano = c;
            Vector3 Piso(Vector3 p) { p.y = GroundShape.Height(p.x, p.z) + 0.05f; return p; }
            // pies en «desde», los ojos mirando «hacia»
            void Mirar(Vector3 desde, Vector3 hacia)
            {
                desde = Piso(desde);
                var d = hacia - (desde + Vector3.up * pl.eyeHeight);
                pl.Teleport(desde, Mathf.Atan2(d.x, d.z), Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude));
            }
            // la cámara sale de los ojos para ver el vehículo de afuera (solo para la foto); Adentro la devuelve
            void Afuera(Vector3 local)
            {
                pl.cam.transform.localPosition = local;
                pl.cam.transform.localRotation = Quaternion.LookRotation(new Vector3(0, -0.75f, 0.4f) - local);
                if (mano) mano.enabled = false;
            }
            void Adentro() { pl.cam.transform.localPosition = Vector3.zero; pl.cam.transform.localRotation = Quaternion.identity; if (mano) mano.enabled = true; }
            // arriba de un vehículo: lo pone en un lugar mirando a un rumbo, quieto
            void Poner(Vector3 donde, float rumbo, float pitch = -0.3f) { pl.Teleport(Piso(donde), rumbo, pitch); pl.marcha.rumbo = rumbo; pl.marcha.rapidez = 0; }
            Vector3 P3(Vector2 p) => new Vector3(p.x, 0, p.y);

            var lb = vv.lugarBici.position; var lc = vv.lugarCuatri.position;
            float lado = Mathf.Sign(lb.x);   // de qué lado del club quedó el estacionamiento
            Vector3 frente = new Vector3(lb.x - lado * 3.2f, 0, lb.z + 3.6f);

            // 1) partida nueva: el bicicletero vacío
            Mirar(frente, lb + Vector3.up * 0.5f);
            yield return new WaitForSeconds(1.2f); yield return Shot("mv_01_bicicletero_vacio");

            // 2) el taller con los dos (aparecen con la aspiradora)
            g.S.Give("guantes"); g.S.Give("bolso"); g.S.Give("podar"); g.S.Give("justo"); g.S.Give("carret");
            g.AdminComprar("tijeras"); g.AdminComprar("aspi");
            g.S.money = Vehiculos.CostoBici * 1.2f;   // sale del precio real: con un número fijo, al subir los precios el recorrido seguía a pie
            yield return new WaitForSeconds(5.5f);
            PararseEn(g, Local.Taller);
            g.AbrirLocal(Local.Taller);
            yield return new WaitForSeconds(0.7f); yield return Shot("mv_02_taller");
            var claves = Tienda.Claves(g.S, Pestana.Taller);
            foreach (var doc in FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
                if (doc.rootVisualElement != null) doc.rootVisualElement.Query<ScrollView>().ForEach(sv => { sv.scrollOffset = new Vector2(0, 9999); });
            yield return new WaitForSeconds(0.4f); yield return Shot("mv_02b_taller_abajo");
            g.OpenShop(false);
            bool cuatriYa = g.CanBuy(Vehiculos.Cuatri, out _, out string trabado);
            Debug.Log($"[Cosecha] autoshot-movil: en el taller bici={claves.Contains(Vehiculos.Bici)} cuatri={claves.Contains(Vehiculos.Cuatri)}; el cuatri sin bici se puede comprar={cuatriYa} ({trabado})");

            // 3) la bici comprada
            Mirar(frente, lb + Vector3.up * 0.5f);
            bool comproBici = g.Buy(Vehiculos.Bici);
            if (!comproBici) Debug.LogError("[Cosecha] RECORRIDO ROTO autoshot-movil: no pudo comprar la bici");
            yield return new WaitForSeconds(0.35f); yield return Shot("mv_03_bici_comprada");
            yield return new WaitForSeconds(6f);

            // 4) la indicación de la E
            Mirar(lb + new Vector3(-lado * 1.5f, 0, 1.0f), lb + Vector3.up * 0.6f);
            yield return new WaitForSeconds(0.5f); yield return Shot("mv_04_bici_subirte");
            var cerca = g.VehiculoCerca;

            // 5) arriba de la bici
            g.MovilE();
            pl.yaw = 0; pl.pitch = -0.32f;
            yield return new WaitForSeconds(0.7f); yield return Shot("mv_05_bici_arriba");
            Debug.Log($"[Cosecha] autoshot-movil: compró la bici={comproBici} al alcance={cerca} arriba={g.EnVehiculo} plata={g.S.money}");

            // 6) andando y doblando, de afuera
            Poner(new Vector3(0, 0, -2.5f), 0);
            pl.forzarPaso = new Vector2(0, 1);
            yield return new WaitForSeconds(1.6f);
            float velBici = pl.marcha.rapidez;
            pl.pitch = -0.12f;
            Afuera(new Vector3(1.5f, 0.1f, 3.2f));   // de adelante y un poco al costado
            yield return Shot("mv_06_bici_andando");
            pl.yaw += 75f * Mathf.Deg2Rad;
            yield return new WaitForSeconds(0.3f);
            yield return Shot("mv_06b_bici_doblando");
            float inclinaBici = pl.marcha.inclina;
            Adentro();
            yield return new WaitForSeconds(0.2f);
            pl.yaw -= 150f * Mathf.Deg2Rad;
            yield return new WaitForSeconds(0.25f); yield return Shot("mv_06c_bici_doblando_desde_arriba");
            pl.forzarPaso = Vector2.zero;
            Debug.Log($"[Cosecha] autoshot-movil: bici a {velBici:0.00} m/s (a pie {Economy.Speed(g.S.Lv("zap")):0.00}); doblando se acuesta {inclinaBici:0.0}°");
            yield return new WaitForSeconds(3f);

            // 7) la tranquera no la deja pasar
            var tr = Corrales.Tranquera(0); float hc = Corrales.HaciaCamino(0);
            Poner(P3(tr) + new Vector3(hc * 1.5f, 0, 0), Mathf.Atan2(-hc, 0), -0.2f);
            pl.yaw = Mathf.Atan2(-hc, 0);
            pl.forzarPaso = new Vector2(0, 1);
            yield return new WaitForSeconds(1.5f);
            yield return Shot("mv_07_bici_tranquera");
            pl.forzarPaso = Vector2.zero;
            var pb = pl.transform.position;
            Debug.Log($"[Cosecha] autoshot-movil: la bici empujó contra la tranquera y quedó en ({pb.x:0.00}, {pb.z:0.00}); adentro del corral={Corrales.En(new Vector2(pb.x, pb.z))} (tiene que dar -1)");
            yield return new WaitForSeconds(3.8f);

            // 8) pedaleando no se cosecha
            g.AdminMadurar();
            g.forzarAspirar = true; yield return new WaitForSeconds(0.5f); g.forzarAspirar = false;
            yield return Shot("mv_08_bici_no_cosecha");
            Debug.Log($"[Cosecha] autoshot-movil: quiso aspirar arriba de la bici y juntó {g.S.bag} (tiene que dar 0)");
            yield return new WaitForSeconds(3.8f);

            // 9) te bajás: la bici queda ahí
            g.MovilE();
            var dejada = vv.bici.Pos; var yo = pl.transform.position;
            Debug.Log($"[Cosecha] autoshot-movil: bajó; arriba={g.EnVehiculo}, la bici quedó en ({dejada.x:0.00}, {dejada.z:0.00}) y vos a {Vector3.Distance(yo, dejada):0.00} m");
            Mirar(dejada + new Vector3(hc * 1.7f, 0, -1.3f), dejada + Vector3.up * 0.6f);
            yield return new WaitForSeconds(0.8f); yield return Shot("mv_09_bici_dejada");

            // 10) desde su lugar se trae
            Mirar(lb + new Vector3(-lado * 1.2f, 0, 1.0f), lb + Vector3.up * 0.4f);
            yield return new WaitForSeconds(0.5f); yield return Shot("mv_10_traer");
            var paraTraer = g.VehiculoParaTraer;
            g.MovilE();
            yield return new WaitForSeconds(0.25f); yield return Shot("mv_11_traida");
            Debug.Log($"[Cosecha] autoshot-movil: para traer={paraTraer}; después la bici está a {Vector3.Distance(vv.bici.Pos, lb):0.00} m de su lugar");
            yield return new WaitForSeconds(3.2f);

            // 11) el cuatri
            int capAntes = Economy.Capacity(g.S);
            g.S.money = Vehiculos.CostoCuatri * 1.2f;
            Mirar(new Vector3(lc.x - lado * 3.4f, 0, lc.z + 3.2f), Vector3.Lerp(lb, lc, 0.6f) + Vector3.up * 0.5f);
            bool comproCuatri = g.Buy(Vehiculos.Cuatri);
            if (!comproCuatri) Debug.LogError("[Cosecha] RECORRIDO ROTO autoshot-movil: no pudo comprar el cuatri");
            yield return new WaitForSeconds(0.35f); yield return Shot("mv_12_cuatri_comprado");
            Debug.Log($"[Cosecha] autoshot-movil: compró el cuatri={comproCuatri}; el tanque pasó de {capAntes} a {Economy.Capacity(g.S)}");
            yield return new WaitForSeconds(6f);
            yield return Shot("mv_12b_los_dos_estacionados");

            // 12) arriba del cuatri
            Mirar(lc + new Vector3(-lado * 1.6f, 0, 0.6f), lc + Vector3.up * 0.6f);
            yield return new WaitForSeconds(0.4f); yield return Shot("mv_13_cuatri_subirte");
            g.MovilE();
            pl.yaw = 0; pl.pitch = -0.32f;
            yield return new WaitForSeconds(0.7f); yield return Shot("mv_14_cuatri_arriba");
            Poner(new Vector3(0, 0, -2.5f), 0);
            pl.forzarPaso = new Vector2(0, 1);
            yield return new WaitForSeconds(1.8f);
            float velCuatri = pl.marcha.rapidez;
            pl.pitch = -0.12f;
            Afuera(new Vector3(1.9f, 0.3f, 3.6f));
            yield return Shot("mv_15_cuatri_andando");
            pl.yaw += 75f * Mathf.Deg2Rad;
            yield return new WaitForSeconds(0.3f);
            yield return Shot("mv_15b_cuatri_doblando");
            Adentro(); pl.forzarPaso = Vector2.zero;
            Debug.Log($"[Cosecha] autoshot-movil: arriba={g.EnVehiculo}; cuatri a {velCuatri:0.00} m/s");
            yield return new WaitForSeconds(4f);

            // 13) entra al corral por la tranquera y aspira sin bajarse
            Poner(P3(tr) + new Vector3(hc * 1.5f, 0, 0), Mathf.Atan2(-hc, 0), -0.2f);
            pl.forzarPaso = new Vector2(0, 1);
            yield return new WaitForSeconds(1.1f);
            pl.forzarPaso = Vector2.zero;
            yield return new WaitForSeconds(0.8f);
            var pc = pl.transform.position;
            g.AdminMadurar();
            // mira a la planta madura más cercana
            Plant mejor = null; float md = 99f;
            foreach (var p in g.field.plants) { float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(pc.x, pc.z)); if (d > 1.2f && d < md) { md = d; mejor = p; } }
            if (mejor != null)
            {
                var d = new Vector3(mejor.x, GroundShape.Height(mejor.x, mejor.z) + 0.9f, mejor.z) - (pc + Vector3.up * 1.45f);
                pl.yaw = Mathf.Atan2(d.x, d.z); pl.pitch = Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude);
            }
            g.forzarAspirar = true;
            yield return new WaitForSeconds(0.45f); yield return Shot("mv_16_cuatri_aspirando");
            yield return new WaitForSeconds(1.5f);
            g.forzarAspirar = false;
            Debug.Log($"[Cosecha] autoshot-movil: el cuatri entró al corral={Corrales.En(new Vector2(pc.x, pc.z))} (tiene que dar 0) y aspirando arriba juntó {g.S.bag}");
            Afuera(new Vector3(2.4f, 0.9f, 3.4f));
            yield return Shot("mv_16b_cuatri_en_el_corral");
            Adentro();

            // 14) tira a la tolva sin bajarse
            var hop = g.HopperPos;
            Vector3 desde = Piso(new Vector3(hop.x + 0.6f * -lado, 0, hop.z + 4.2f));
            {
                var d = hop - (desde + Vector3.up * 1.45f);
                Poner(desde, Mathf.Atan2(d.x, d.z), 0.12f);
            }
            if (g.S.bag == 0) g.TankAdd(0, 6);
            yield return new WaitForSeconds(0.5f);
            int vendidos = g.S.sold;
            g.forzarTiro = true; yield return null; g.forzarTiro = false;
            yield return new WaitForSeconds(0.3f); yield return Shot("mv_17_cuatri_tira_a_la_tolva");
            yield return new WaitForSeconds(1.6f);
            Debug.Log($"[Cosecha] autoshot-movil: tiró a la tolva arriba del cuatri y entraron {g.S.sold - vendidos}");

            // 15) frente a la trampilla abierta: la E te baja, y dice por qué
            g.AdminSaldar();
            yield return new WaitForSeconds(0.5f);
            var trampa = P3(Cueva.Trampilla);
            Poner(trampa + new Vector3(0.6f, 0, 1.75f), Mathf.Atan2(-0.6f, -1.75f), -0.35f);
            yield return new WaitForSeconds(4.5f); yield return Shot("mv_18_cuatri_trampilla");
            Debug.Log($"[Cosecha] autoshot-movil: frente a la trampilla={g.NearTrampilla} arriba={g.EnVehiculo}");

            // 16) el panel de admin
            g.ToggleAdmin();
            yield return new WaitForSeconds(0.5f);
            g.hud.AdminVerMovil();
            yield return new WaitForSeconds(0.3f); yield return Shot("mv_19_admin");
            g.OpenAdmin(false);

            // 17) partida nueva: vuelven a no estar
            g.ResetGame(); g.SetPaused(false);
            Mirar(frente, lb + Vector3.up * 0.5f);
            yield return new WaitForSeconds(0.6f);
            Debug.Log($"[Cosecha] autoshot-movil: partida nueva; arriba={g.EnVehiculo} bici a la vista={vv.Hay(Vehiculo.Bici)} cuatri a la vista={vv.Hay(Vehiculo.Cuatri)}");
            Application.Quit();
        }
    }
}
