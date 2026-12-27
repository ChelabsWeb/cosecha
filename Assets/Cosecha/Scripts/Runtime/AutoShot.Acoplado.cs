// La prueba automática del acoplado (Acoplado.cs, ROADMAP §9 tanda G4). Con -autoshot-acoplado C:/carpeta: la compra en el
// taller, andando y doblando, el estacionamiento de una parcela, los empleados cargándolo, un tiro tuyo, el trasvase con el
// tanque lleno, el volcado en los dos pistaccios (con la plata contada) y traerlo. Lo que no da bien sale como RECORRIDO ROTO.
using System.Collections;
using UnityEngine;

namespace Cosecha
{
    public sealed partial class AutoShot
    {
        IEnumerator RecorrerAcoplado(Game g)
        {
            var S = g.S; var pl = g.player; var vv = g.vehiculos;
            void Roto(string que) => Debug.LogError("[Cosecha] RECORRIDO ROTO autoshot-acoplado: " + que);
            if (!vv || !vv.acoplado || !vv.acoplado.caja || !vv.acoplado.carga) { Roto("falta el acoplado en la escena"); Application.Quit(); yield break; }
            var ac = vv.acoplado;
            g.SetPaused(false);
            Camera mano = null; foreach (var c in pl.cam.GetComponentsInChildren<Camera>(true)) if (c != pl.cam) mano = c;
            void Afuera(Vector3 local, Vector3 mira)
            {
                pl.cam.transform.localPosition = local; pl.cam.transform.localRotation = Quaternion.LookRotation(mira - local);
                if (mano) mano.enabled = false;
            }
            void Adentro() { pl.cam.transform.localPosition = Vector3.zero; pl.cam.transform.localRotation = Quaternion.identity; if (mano) mano.enabled = true; }
            void Manejar(Vector2 p, float rumbo)
            {
                if (g.EnVehiculo != Vehiculo.Cuatri) { vv.Estacionar(Vehiculo.Cuatri, p, rumbo, false); g.Subirse(Vehiculo.Cuatri); }
                pl.Teleport(new Vector3(p.x, GroundShape.Height(p.x, p.y) + 0.05f, p.y), rumbo, -0.25f); pl.marcha.rumbo = rumbo; pl.marcha.rapidez = 0;
                var x = vv.cuatri; x.Estacionar(pl.transform.position, rumbo, false); x.Montar(true); ac.Enderezar(x);
            }
            void Dejar(Vector2 p, float rumbo) { if (g.Rodando) g.Bajarse(); vv.Estacionar(Vehiculo.Cuatri, p, rumbo, false); }
            float Brecha() => Vector3.Distance(ac.transform.TransformPoint(new Vector3(0, 0.42f, Acoplado.Lanza)), vv.cuatri.transform.TransformPoint(new Vector3(0, 0.42f, -Acoplado.Enganche)));

            // una partida por el minuto 16: cuatro corrales, tres empleados, sin caño
            foreach (var k in new[] { "guantes", "bolso", "tijeras", "podar", "justo", "carret", "aspi", "boq", "carre", Vehiculos.Bici }) S.Give(k);
            S.tutoFuera = true; S.sold = 9000; S.earned = 90000; S.cuotas = 4; S.metas = Metas.Pasadas(S.sold); S.mayor = 2; S.SetLv("rinde", 1);
            for (int c = 0; c < 4; c++) S.plantas[c] = 128;
            S.money = Vehiculos.CostoCuatri + Acoplado.Costo + 500;
            g.AdminMadurar(); g.AdminPlata(0);
            yield return new WaitForSeconds(1.5f);

            // 1) el taller: pide el cuatri; los dos se compran ahí
            PararseEn(g, Local.Taller); g.AbrirLocal(Local.Taller);
            yield return new WaitForSeconds(0.7f); yield return Shot("ac_01_taller"); g.OpenShop(false);
            if (g.CanBuy(Acoplado.Item, out _, out string traba) || traba == null) Roto("se vende sin el cuatri");
            if (!g.Buy(Vehiculos.Cuatri)) Roto("no pudo comprar el cuatri");
            var lc = vv.lugarCuatri.position;
            ChacraMirar(g, new Vector2(lc.x - 4.2f, lc.z - 5.5f), new Vector2(lc.x, lc.z - 1.4f), 0.7f);
            yield return new WaitForSeconds(1f);
            if (!g.Buy(Acoplado.Item) || !g.HayAcoplado) Roto("no pudo comprar el acoplado");
            yield return new WaitForSeconds(0.3f); yield return Shot("ac_02_comprado");

            // 2) andando y doblando: va enganchado y las ruedas pisan
            g.LimpiarSueltos();
            Manejar(new Vector2(0, 60), 0);
            pl.forzarPaso = new Vector2(0, 1);
            yield return new WaitForSeconds(1.4f);
            float peor = 0;
            Afuera(new Vector3(-4.6f, 0.7f, 1.2f), new Vector3(0, -0.9f, -1.6f));
            yield return Shot("ac_03_andando");
            pl.yaw += 80f * Mathf.Deg2Rad;
            for (float t = 0; t < 0.35f; t += Time.deltaTime) { yield return null; peor = Mathf.Max(peor, Brecha()); }
            Afuera(new Vector3(-3.4f, 2.6f, -4.4f), new Vector3(0, -1f, -0.6f)); yield return Shot("ac_04_doblando");
            pl.yaw += 120f * Mathf.Deg2Rad;
            for (float t = 0; t < 1.2f; t += Time.deltaTime) { yield return null; peor = Mathf.Max(peor, Brecha()); }
            Adentro(); pl.forzarPaso = Vector2.zero;
            if (peor > 0.12f) Roto($"se desenganchó: {peor:0.00} m");
            Debug.Log($"[Cosecha] Acoplado: la bocha se separó hasta {peor:0.000} m andando y doblando");
            yield return new WaitForSeconds(1f);

            // 3) el lugar de la parcela: los empleados lo cargan
            S.SetLv("emp", 4); S.SetLv("tost", 1); g.cuadrilla.Sync(g, false);
            for (int i = 0; i < 4; i++) { Peones.Asignar(S, i, 2); var pe = g.cuadrilla.De(i); if (pe) { var q = Corrales.CentroDe(2) + new Vector2(i * 2 - 3, 2); pe.transform.position = new Vector3(q.x, GroundShape.Height(q.x, q.y), q.y); } }
            Dejar(Bahias.Lugar(2, Vehiculo.Cuatri), Bahias.Rumbo(2));
            var bah = Bahias.Centro(2); float lado = Bahias.Lado(2);
            ChacraMirar(g, bah + new Vector2(-lado * 6f, -6.5f), bah, 0.9f);
            yield return new WaitForSeconds(1.2f); yield return Shot("ac_05_en_su_lugar");
            int ventas = S.sold; float plata = S.money; g.AdminMadurar();
            ChacraMirar(g, bah + new Vector2(lado * 3.4f, -4.4f), new Vector2(ac.transform.position.x, ac.transform.position.z) + new Vector2(-lado * 2f, 1f), 1f);
            bool foto = false;
            for (float t = 0; t < 40f && g.acoCargasPeon < 9; t += Time.deltaTime)
            {
                if (!foto && g.acoCargasPeon >= 3) { foto = true; yield return Shot("ac_06_lo_cargan"); }
                yield return null;
            }
            if (g.acoCargasPeon < 3) Roto($"los empleados lo cargaron {g.acoCargasPeon} veces");
            if (S.sold != ventas || S.money > plata + 1) Roto($"se cobró antes de volcarlo: {S.sold - ventas} vendidos, ${S.money - plata}");
            if (Acoplado.Tuyos(S) != 0) Roto("lo de los empleados quedó como tuyo");
            Debug.Log($"[Cosecha] Acoplado: los empleados lo cargaron {g.acoCargasPeon} veces, lleva {S.acoN}");
            yield return Shot("ac_07_cargado_por_empleados");

            // 4) cargado no se trae: hay que ir a buscarlo
            ChacraMirar(g, new Vector2(lc.x - 1f, lc.z + 0.8f), new Vector2(lc.x, lc.z), 0.4f);
            yield return new WaitForSeconds(0.3f); g.MovilE(); yield return new WaitForSeconds(0.3f); yield return Shot("ac_08_cargado_no_se_trae");
            if (Vector3.Distance(vv.cuatri.Pos, lc) < 20f) Roto("trajo el cuatri cargado");

            // 5) un tiro tuyo, de a pie
            for (int i = 0; i < 4; i++) { var pe = g.cuadrilla.De(i); if (pe) pe.Posar(new Vector3(-4 - i, 0, 20), Vector3.zero); }
            yield return new WaitForSeconds(3f);
            g.VaciarTanque(); g.TankAdd(2, 100);
            var b = new Vector2(g.AcoBoca.x, g.AcoBoca.z); int antes = S.acoN;
            ChacraMirar(g, b + new Vector2(-lado * 2.9f, 0.4f), b, 1.1f);
            yield return new WaitForSeconds(0.5f); yield return Shot("ac_09_tirale");
            if (!g.HopEsAcoplado) Roto("de a pie al lado, el acoplado no es la boca");
            g.forzarTiro = true; yield return new WaitForSeconds(0.9f); g.forzarTiro = false; yield return new WaitForSeconds(1.2f);
            if (S.acoN != antes + 100 || Acoplado.Tuyos(S) != 100) Roto($"le tiró 100 y entraron {S.acoN - antes} (tuyos {Acoplado.Tuyos(S)})");

            // 6) arriba, adentro del corral, el tanque lleno pasa solo
            var cor = Corrales.CentroDe(2);
            Manejar(cor + new Vector2(6f, 0), -Mathf.PI / 2);
            int tope = Economy.Capacity(S); antes = S.acoN; int tr = g.trasvases;
            g.VaciarTanque(); g.TankAdd(2, tope - 10); g.AdminMadurar();
            yield return new WaitForSeconds(0.5f);
            g.forzarAspirar = true; pl.forzarPaso = new Vector2(0, 0.35f);
            for (float t = 0; t < 8f && g.trasvases == tr; t += Time.deltaTime) yield return null;
            pl.forzarPaso = Vector2.zero; g.forzarAspirar = false;
            yield return Shot("ac_10_trasvase");
            if (g.trasvases == tr) Roto("con el tanque lleno no pasó al acoplado");
            Debug.Log($"[Cosecha] Acoplado: con el tanque de {tope} lleno pasaron {S.acoN - antes}; quedan {S.bag}");
            Afuera(new Vector3(3.4f, 1.6f, -5.6f), new Vector3(0, -0.8f, -1.6f)); yield return Shot("ac_11_en_el_corral"); Adentro();

            // 7) los dos pistaccios: entra todo lo que llevaba y paga el premio
            S.Give(Tolvas.Item); g.AdminPlata(0);
            foreach (int cual in new[] { 0, 1 })
            {
                Acoplado.Vaciar(S); g.VaciarTanque(); g.LimpiarSueltos();
                S.metas = Metas.Cuantas; S.encRaza = 0;   // que un premio no ensucie la cuenta
                var boca = cual == 0 ? g.HopperPos : g.HopFondo;
                Vector2 bo = new Vector2(boca.x, boca.z), lugar = cual == 0 ? bo + new Vector2(-1.2f, 3.4f) : bo + new Vector2(-2.4f, -1.5f);
                Manejar(lugar, cual == 0 ? -Mathf.PI / 2 : Mathf.PI);
                yield return new WaitForSeconds(0.3f);
                g.AcopladoPoner(3, 3000); Acoplado.Cargar(S, 1000, 1000 * Economy.ValorCogollo(S, 1), 1, false);
                float vale = S.acoValor; ventas = S.sold; plata = S.money;
                yield return new WaitForSeconds(1.4f);
                yield return Shot($"ac_1{2 + cual * 4}_volcar_{cual}");
                if (!g.PuedeVolcar) Roto($"al lado del pistaccio {cual} no se puede volcar (a {Vector3.Distance(g.AcoBoca, boca):0.0} m)");
                g.forzarTiro = true; yield return null; yield return null; g.forzarTiro = false;
                Afuera(new Vector3(cual == 0 ? 3.2f : -4.2f, 1.5f, cual == 0 ? 4.4f : -5f), new Vector3(0, -0.6f, -1.6f));
                yield return new WaitForSeconds(0.9f); yield return Shot($"ac_1{3 + cual * 4}_volcando_{cual}");
                yield return new WaitForSeconds(0.8f); yield return Shot($"ac_1{4 + cual * 4}_volcando_b_{cual}");
                Adentro();
                for (float t = 0; t < 8f && (g.VolcadoAhora.Activo || g.SueltosVolando > 0); t += Time.deltaTime) yield return null;
                yield return new WaitForSeconds(0.6f); yield return Shot($"ac_1{5 + cual * 4}_volcado_{cual}");
                int entraron = S.sold - ventas; float cobro = S.money - plata, espera = vale * Acoplado.Premio;
                if (entraron != 4000 || S.acoN != 0) Roto($"volcó 4000 en el pistaccio {cual} y entraron {entraron}; quedan {S.acoN}, sueltos {g.Sueltos}");
                if (Mathf.Abs(cobro - espera) > espera * 0.002f) Roto($"tenía que cobrar {espera:0} y cobró {cobro:0}");
                Debug.Log($"[Cosecha] Acoplado: pistaccio {cual}: entraron {entraron} y pagó {cobro:0} (sin el premio, {vale:0})");
                yield return new WaitForSeconds(5.2f);
            }

            // 8) vacío sí se trae, desde el lugar de cualquier corral abierto
            Dejar(new Vector2(0, 5), 0);
            ChacraMirar(g, Bahias.Lugar(3, Vehiculo.Cuatri) + new Vector2(-Bahias.Lado(3) * 1.6f, 0.8f), Bahias.Centro(3), 0.6f);
            yield return new WaitForSeconds(0.5f); yield return Shot("ac_20_traer");
            g.MovilE(); yield return new WaitForSeconds(0.5f); yield return Shot("ac_21_traido");
            if (Vector2.Distance(new Vector2(vv.cuatri.Pos.x, vv.cuatri.Pos.z), Bahias.Lugar(3, Vehiculo.Cuatri)) > 0.1f) Roto("no lo trajo al lugar del corral 4");
            if (vv.bahias[4].activeSelf) Roto("se ve el lugar de un corral cerrado");

            // 9) lleno: la ficha del HUD, y uno al lado del otro en el camino
            Acoplado.Cargar(S, Acoplado.Cap, Acoplado.Cap * Economy.ValorCogollo(S, 3), 3, true);
            ChacraMirar(g, new Vector2(ac.transform.position.x, ac.transform.position.z) + new Vector2(-Bahias.Lado(3) * 2.7f, -2.2f), new Vector2(ac.transform.position.x, ac.transform.position.z), 0.8f);
            yield return new WaitForSeconds(6f); yield return Shot("ac_22_lleno");
            Manejar(new Vector2(0, 100), 0); pl.pitch = -0.2f; yield return new WaitForSeconds(1.2f); yield return Shot("ac_23_primera_persona");
            g.SetTercera(true); yield return new WaitForSeconds(1.2f); yield return Shot("ac_24_tercera"); g.SetTercera(false);
            g.ToggleAdmin(); yield return new WaitForSecondsRealtime(0.4f); g.hud.AdminVerMovil(); yield return new WaitForSecondsRealtime(0.4f); yield return Shot("ac_25_admin"); g.OpenAdmin(false);

            // 10) partida nueva: no está
            g.ResetGame(); g.SetPaused(false); yield return new WaitForSeconds(0.4f);
            if (g.HayAcoplado || g.S.acoN != 0) Roto("en la partida nueva sigue el acoplado");
            Application.Quit();
        }
    }
}
