// La prueba automática del pueblo (Pueblo.cs, ROADMAP §9 tanda G2). Con -autoshot-pueblo C:/carpeta: la plaza desde el club,
// desde el camino y de arriba, cada local de frente, su panel, una caminata del club a cada mostrador con el reloj, que no se
// atraviesen, y la cuadrilla rodeándolos. Lo que no da bien sale en el log como RECORRIDO ROTO.
using System.Collections;
using UnityEngine;

namespace Cosecha
{
    public sealed partial class AutoShot
    {
        // Parado frente al mostrador de un local, mirándolo.
        static void PararseEn(Game g, Local l)
        {
            var p = Pueblo.Mostrador(l); var f = Pueblo.Frente(l);
            g.player.Teleport(new Vector3(p.x, GroundShape.Height(p.x, p.y) + 0.05f, p.y), Mathf.Atan2(-f.x, -f.y), 0.05f);
        }

        // Camina derecho hasta el punto (o hasta que se acaba el tiempo). Devuelve los segundos por 'listo'; -1 si no llegó.
        IEnumerator CaminarA(Game g, Vector2 a, float tope, System.Action<float> listo)
        {
            float t = 0;
            while (t < tope)
            {
                if (g.Paused) g.SetPaused(false);
                var p = g.player.transform.position; var d = a - new Vector2(p.x, p.z);
                if (d.magnitude < 0.6f) { g.player.forzarPaso = Vector2.zero; listo(t); yield break; }
                g.player.yaw = Mathf.Atan2(d.x, d.y); g.player.pitch = 0;
                g.player.forzarPaso = new Vector2(0, 1);
                yield return null; t += Time.deltaTime;
            }
            g.player.forzarPaso = Vector2.zero; listo(-1);
        }

        IEnumerator RecorrerPueblo(Game g)
        {
            g.SetPaused(false);
            var S = g.S; S.tutoFuera = true;
            void Roto(string que) => Debug.LogError("[Cosecha] RECORRIDO ROTO autoshot-pueblo: " + que);
            IEnumerator FotoP(string nombre, Vector2 desde, Vector2 hacia, float alto, float espera = 0.7f)
            {
                ChacraMirar(g, desde, hacia, alto);
                yield return new WaitForSeconds(espera); yield return Shot(nombre);
            }
            yield return new WaitForSeconds(1.5f);

            // 1) partida nueva: lo que se ve al salir del club, sin plata y con plata
            yield return FotoP("pb_01_desde_el_club", new Vector2(0, -5.6f), new Vector2(11f, 7f), 2.2f, 1.2f);
            S.money = 60;
            yield return FotoP("pb_02_con_plata", new Vector2(0, -5.6f), new Vector2(11f, 7f), 2.2f, 1.2f);
            yield return FotoP("pb_03_desde_el_corral_1", Corrales.Tranquera(0) + new Vector2(0.9f, 0), new Vector2(14f, 10f), 2f);
            yield return FotoP("pb_04_volviendo_del_norte", new Vector2(0, 44f), new Vector2(7f, 18f), 2f);
            yield return FotoP("pb_05_plaza", new Vector2(3.5f, 2f), new Vector2(11f, 20f), 1.8f);

            // 2) la caminata del club a cada uno, con el reloj
            foreach (var l in Pueblo.Nuevos)
            {
                g.player.Teleport(new Vector3(0, GroundShape.Height(0, -6.2f) + 0.05f, -6.2f), 0, 0);
                float seg = -1; yield return CaminarA(g, Pueblo.Mostrador(l), 20f, t => seg = t);
                if (seg < 0) Roto($"no llegó caminando a {Pueblo.Nombre(l)}, quedó en {g.player.transform.position:F1}");
                if (g.NearLocal != l) Roto($"frente a {Pueblo.Nombre(l)} el local al alcance es {g.NearLocal}");
                Debug.Log($"[Cosecha] Pueblo: del club a {Pueblo.Nombre(l)}, {seg:0.0} s a pie · {Tienda.Alcanzan(S, l)} cosas te alcanzan");
                // contra el mostrador: no se atraviesa
                var f = Pueblo.Frente(l);
                float nada = 0; yield return CaminarA(g, Pueblo.OrigenDe(l) - f * 2f, 1.6f, t => nada = t);
                var p = g.player.transform.position;
                if (Pueblo.Ocupa(new Vector2(p.x, p.z), -0.1f) && Vector2.Dot(new Vector2(p.x, p.z) - Pueblo.OrigenDe(l), f) < Pueblo.MostradorHasta - 0.1f) Roto($"atravesó el mostrador de {Pueblo.Nombre(l)}: {p:F1}");
            }

            // 3) cada local de frente y su panel, con la partida avanzada
            foreach (var k in new[] { "guantes", "bolso", "tijeras", "podar", "justo", "aspi" }) S.Give(k);
            for (int c = 1; c < 4; c++) S.plantas[c] = Economy.PlantasNuevo;
            S.money = 9000; g.field.Sync(S, false); g.corrales?.Sync(S, false); g.viewModel?.SwitchTool(g.Tool);
            foreach (var l in Pueblo.Nuevos)
            {
                string n = l.ToString().ToLowerInvariant();
                if (g.viewModel) g.viewModel.gameObject.SetActive(false);   // sin la herramienta adelante: es la foto del local
                yield return FotoP("pb_10_" + n, Pueblo.Punto(l, -1.6f, 7f), Pueblo.OrigenDe(l), 2.1f, 0.9f);
                yield return FotoP("pb_10_" + n + "_cerca", Pueblo.Punto(l, 0.5f, 3.1f), Pueblo.OrigenDe(l), 1.5f, 0.5f);
                yield return FotoP("pb_10_" + n + "_costado", Pueblo.Punto(l, -6f, 5f), Pueblo.OrigenDe(l), 2.4f, 0.5f);
                if (g.viewModel) g.viewModel.gameObject.SetActive(true);
                PararseEn(g, l);
                yield return new WaitForSeconds(0.6f); yield return Shot("pb_11_" + n + "_indicacion");
                g.AbrirLocal(g.NearLocal);
                yield return new WaitForSeconds(0.6f); yield return Shot("pb_12_" + n + "_panel");
                if (g.LocalAbierto != l) Roto($"abrió {g.LocalAbierto} en vez de {l}");
                g.OpenShop(false);
            }
            // el club: de frente, del lado de la puerta, del lado de la boca que come, desde el camino, de cerca y de atrás
            if (g.viewModel) g.viewModel.gameObject.SetActive(false);
            yield return FotoP("pb_15_club", new Vector2(0.4f, 3.2f), new Vector2(0, -9.3f), 3.0f, 0.9f);
            yield return FotoP("pb_15_club_puerta", new Vector2(8.6f, -1.0f), new Vector2(0.6f, -9.6f), 2.9f, 0.5f);
            yield return FotoP("pb_15_club_boca", new Vector2(-7.4f, -1.4f), new Vector2(-0.8f, -9.6f), 2.9f, 0.5f);
            yield return FotoP("pb_15_club_camino", new Vector2(0.6f, 30f), new Vector2(1f, -9.3f), 3.2f, 0.5f);
            yield return FotoP("pb_15_club_cerca", new Vector2(0.2f, -6.5f), new Vector2(0, -9.3f), 1.55f, 0.8f);
            yield return FotoP("pb_15_club_vidriera", new Vector2(-1.6f, -5.9f), new Vector2(-2.3f, -9.3f), 1.45f, 0.5f);
            yield return FotoP("pb_15_club_fondo", new Vector2(9.0f, -22f), new Vector2(0, -12f), 3.0f, 0.5f);
            if (g.viewModel) g.viewModel.gameObject.SetActive(true);
            // y con lo que le quedó en el panel
            g.player.Teleport(new Vector3(0.3f, GroundShape.Height(0.3f, -6.4f) + 0.05f, -6.4f), Mathf.PI, 0.05f);
            g.OpenShop(true);
            yield return new WaitForSeconds(0.7f); yield return Shot("pb_13_club_panel");
            g.OpenShop(false);
            // surcos desde el vivero
            int antes = S.Plantas(1);
            if (!g.Buy(Economy.KeyPlanta(1)) || S.Plantas(1) != antes + Economy.Compra) Roto("no pudo comprar surcos en el vivero");

            // 4) los empleados del corral 2 van y vuelven del club sin atravesar los locales
            for (int c = 0; c < Razas.Count; c++) S.plantas[c] = c == 1 ? Economy.PlantasMax : 0;
            S.SetLv("emp", 3); g.field.Sync(S, false); g.corrales?.Sync(S, false); g.cuadrilla?.Sync(g, false);
            foreach (var p in g.field.plants) { p.g = 1; p.res = null; }
            ChacraMirar(g, new Vector2(1f, 12f), new Vector2(6f, 32f), 1.4f);
            int adentro = 0, cuadros = 0; float hasta = Time.time + 50f, foto = Time.time + 22f;
            while (Time.time < hasta)
            {
                if (g.Paused) g.SetPaused(false);
                if (g.cuadrilla)
                    foreach (Transform w in g.cuadrilla.transform)
                        if (w.gameObject.activeInHierarchy && Pueblo.Ocupa(new Vector2(w.position.x, w.position.z), 0.1f)) adentro++;
                cuadros++;
                if (Time.time > foto) { foto = float.MaxValue; yield return Shot("pb_14_cuadrilla"); }
                yield return null;
            }
            Debug.Log($"[Cosecha] Pueblo: en {cuadros} cuadros, {adentro} veces un empleado adentro de un local · vendieron {S.peon} plantas cosechadas");
            if (adentro > 0) Roto("un empleado atravesó un local");
            if (S.peon == 0) Roto("los empleados no cosecharon nada");

            // 5) de arriba: la plaza entera
            {
                var c = g.player.cam; var cam = c.transform; var padre = cam.parent;
                cam.SetParent(null, true);
                if (g.viewModel) g.viewModel.gameObject.SetActive(false);
                bool niebla = RenderSettings.fog; RenderSettings.fog = false;
                cam.position = new Vector3(-9f, 15f, -9f); cam.rotation = Quaternion.LookRotation(new Vector3(9f, 0, 13f) - cam.position);
                yield return new WaitForSeconds(0.5f); yield return Shot("pb_20_vuelo");
                c.orthographic = true; c.orthographicSize = 26f;
                cam.position = new Vector3(4f, 90f, 10f); cam.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
                yield return new WaitForSeconds(0.5f); yield return Shot("pb_21_plano");
                c.orthographic = false; RenderSettings.fog = niebla;
                cam.SetParent(padre, false); cam.localPosition = Vector3.zero; cam.localRotation = Quaternion.identity;
            }
            Application.Quit();
        }
    }
}
