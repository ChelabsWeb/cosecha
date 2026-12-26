// Línea cueva (vuelta 2). Prueba automática del .exe: Cosecha.exe -autoshot-recorrido C:/carpeta
// El paseo por las dos galerías con todo comprado, siempre desde los mismos lugares, para comparar cómo se ven antes
// y después de vestirlas y para medir los cuadros por segundo en cada parada. En primera y en tercera persona.
// Se corre a 1920×1080 y a 1366×768 (-screen-width / -screen-height). Juega con una partida en blanco y no guarda nada.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public sealed partial class AutoShot
    {
        readonly List<(string que, float fps, float peor)> medidas = new List<(string, float, float)>();

        // Foto y medición desde un lugar: los cuadros por segundo de dos segundos, y el peor cuadro.
        IEnumerator Parada(Game g, string nombre, Vector3 desde, Vector3 hacia, float antes = 1.0f)
        {
            if (g.Paused) g.SetPaused(false);
            MirarC(g, desde, hacia);
            yield return Foto(nombre + ".png", antes);
            int n = 0; float t = 0, peor = 0;
            while (t < 2f) { yield return null; n++; t += Time.unscaledDeltaTime; peor = Mathf.Max(peor, Time.unscaledDeltaTime); }
            medidas.Add((nombre, n / t, peor));
            Debug.Log($"[Cosecha] AutoShot recorrido: {nombre}: {n / t:0} cuadros por segundo (el peor cuadro, {peor * 1000:0} ms)");
        }

        void Resumen(string que, int desde, int hasta = -1)
        {
            float min = float.MaxValue, suma = 0; int n = 0; string donde = "";
            if (hasta < 0) hasta = medidas.Count;
            for (int i = desde; i < hasta; i++) { var m = medidas[i]; suma += m.fps; n++; if (m.fps < min) { min = m.fps; donde = m.que; } }
            if (n > 0) Debug.Log($"[Cosecha] AutoShot recorrido: {que}: promedio {suma / n:0} cuadros por segundo en {n} paradas, la peor {min:0} ({donde})");
        }

        IEnumerator RecorrerRecorrido(Game g)
        {
            var cv = g.cueva; var hv = g.hongos; var S = g.S;
            PartidaDeCueva(g, 2e9f);
            S.tutoFuera = true;
            yield return BajarALaCueva(g);
            var c0 = cv.Centro; var salon = SalonC(g);
            var boca = PieC(g, c0 + new Vector3(0.3f, 0, 9.6f));
            // todo comprado: las mismas lámparas y ventilación que -autoshot-galeria, el nivel de los hongos y todo lo de abajo
            for (int gr = 0; gr < Macetas.Grupos; gr++)
            {
                int hasta = 1 + gr % 3;
                while (Macetas.Luz(S, gr) < hasta) if (!g.Buy(Macetas.KeyLuz(gr))) break;
                for (int v = 0; v < gr % 3; v++) g.Buy(Humedad.KeyVent(gr));
            }
            g.Buy(Macetas.KeyCarga); g.Buy(Macetas.KeyNivel);
            for (int v = 0; v < 6; v++) foreach (var k in Hongos.Compras) while (g.Buy(k)) { }
            g.Cultivo.Madurar();
            for (int gr = 0; gr < Macetas.Grupos; gr++) S.humedad[gr] = 0.2f + 0.14f * gr;
            foreach (var p in g.field.cuevaActivas) p.g = 0.999f;
            yield return new WaitForSeconds(0.8f);
            int luces = 0, dibujos = 0;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.enabled && l.gameObject.activeInHierarchy && l.transform.position.y < -20) luces++;
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.enabled && r.gameObject.activeInHierarchy && r.transform.position.y < -20) dibujos++;
            Debug.Log($"[Cosecha] AutoShot recorrido: {Screen.width}×{Screen.height}, vsync {QualitySettings.vSyncCount}, tope {Application.targetFrameRate}; abajo hay {luces} luces prendidas y {dibujos} cosas que se dibujan");

            // ---------- la galería de las macetas ----------
            var alFondo = new Vector3(salon.x - boca.x, 0, salon.z - boca.z).normalized; var lado = Vector3.Cross(Vector3.up, alFondo);
            yield return Parada(g, "m01_parada", PieC(g, c0 + new Vector3(0, 0, 2.4f)), boca + Vector3.up * 1.5f);
            yield return Parada(g, "m02_desde_la_boca", boca, salon + Vector3.up * 2.2f);
            yield return Parada(g, "m03_desde_el_fondo", PieC(g, salon + alFondo * 12.5f), salon + Vector3.up * 2.6f);
            yield return Parada(g, "m04_desde_el_este", PieC(g, salon + lado * 11.5f), salon + Vector3.up * 3.0f);
            yield return Parada(g, "m05_desde_el_oeste", PieC(g, salon - lado * 11.5f), salon + Vector3.up * 3.0f);
            yield return Parada(g, "m06_centro_al_pozo", PieC(g, salon), salon - alFondo * 9f + Vector3.up * 2.4f);
            yield return Parada(g, "m07_centro_al_fondo", PieC(g, salon), salon + alFondo * 9f + Vector3.up * 2.4f);
            yield return Parada(g, "m08_pared_del_fondo", PieC(g, salon + alFondo * 7f + lado * 5f), salon + alFondo * 15f + lado * 9f + Vector3.up * 2.0f);
            yield return Parada(g, "m09_pared_del_oeste", PieC(g, salon - lado * 6f - alFondo * 3f), salon - lado * 15f - alFondo * 6f + Vector3.up * 2.0f);
            yield return Parada(g, "m10_techo", PieC(g, salon - alFondo * 4f), salon + alFondo * 2f + Vector3.up * 9f);
            // arriba de la vagoneta, andando
            if (g.vagoneta && g.vagoneta.Lista)
            {
                var vp = g.vagoneta.transform.position;
                MirarC(g, PieC(g, vp + (salon - vp).normalized * 1.6f), vp + Vector3.up * 0.5f);
                yield return new WaitForSeconds(0.3f);
                g.SubirALaVagoneta();
                yield return new WaitForSeconds(0.4f);
                g.forzarVagoneta = 1;
                for (int k = 0; k < 3; k++)
                {
                    yield return new WaitForSeconds(1.6f);
                    var d = salon - g.player.transform.position; d.y = 0;
                    g.player.yaw = Mathf.Atan2(d.x, d.z) + (k - 1) * 0.5f; g.player.pitch = -0.08f;
                    yield return Foto($"m11_vagoneta_{k + 1}.png", 0.5f);
                    int n = 0; float t = 0, peor = 0;
                    while (t < 1.5f) { yield return null; n++; t += Time.unscaledDeltaTime; peor = Mathf.Max(peor, Time.unscaledDeltaTime); }
                    medidas.Add(($"m11_vagoneta_{k + 1}", n / t, peor));
                    Debug.Log($"[Cosecha] AutoShot recorrido: m11_vagoneta_{k + 1}: {n / t:0} cuadros por segundo (el peor cuadro, {peor * 1000:0} ms)");
                }
                g.forzarVagoneta = 0;
                yield return new WaitForSeconds(0.3f);
                g.BajarDeLaVagoneta();
                yield return new WaitForSeconds(0.3f);
            }
            // en tercera persona (V)
            g.SetTercera(true);
            yield return new WaitForSeconds(0.9f);
            yield return Parada(g, "m12_tercera_boca", boca, salon + Vector3.up * 1.6f);
            yield return Parada(g, "m13_tercera_salon", PieC(g, salon - alFondo * 2f), salon + alFondo * 9f + lado * 3f + Vector3.up * 1.6f);
            g.SetTercera(false);
            yield return new WaitForSeconds(0.6f);
            Resumen("las macetas", 0);
            // los lugares nuevos del vestido (vuelta 2): aparte, para que el promedio de arriba se pueda comparar con el de antes
            int nuevasM = medidas.Count;
            Vector3 M(float x, float z, float alto = 0) => PieC(g, c0 + new Vector3(x, 0, z)) + Vector3.up * alto;
            yield return Parada(g, "m14_paso_apuntalado", M(0.3f, 1.6f), M(0.3f, 9.6f, 1.7f));
            yield return Parada(g, "m15_rincon_de_cristales", M(13.6f, 13.0f), M(18.4f, 8.6f, 1.5f));
            yield return Parada(g, "m16_desvio_viejo", M(-1.2f, 23.0f), M(-8.6f, 24.2f, 1.1f));
            yield return Parada(g, "m17_gotera_grande", M(9.6f, 30.6f), M(9.2f, 36.0f, 1.3f));
            yield return Parada(g, "m18_via_apuntalada", M(2.0f, 11.5f), M(9.0f, 10.4f, 1.8f));
            yield return Parada(g, "m19_rincon_del_sudeste", M(1.0f, 29.5f), M(-3.2f, 34.0f, 1.6f));
            yield return Parada(g, "m20_piso", M(7.5f, 15.4f, 0.6f), M(4.2f, 11.2f, 0f));
            if (g.murcielagos) g.murcielagos.Espantar();
            yield return Parada(g, "m21_murcielagos", M(7.5f, 17.0f), M(7.5f, 12.6f, 4.3f), 1.9f);
            Resumen("los lugares nuevos de las macetas", nuevasM);
            Debug.Log($"[Cosecha] AutoShot recorrido: adorno: {(g.goteras ? g.goteras.Cantidad : 0)} goteras (cayeron {(g.goteras ? g.goteras.Cayeron : 0)} gotas), {(g.murcielagos ? g.murcielagos.Cantidad : 0)} murciélagos ({(g.murcielagos ? g.murcielagos.Volando : 0)} volando)");
            int corte = medidas.Count;

            // ---------- la galería de los hongos ----------
            if (hv && Hongos.Abierto(S))
            {
                Vector3 H(float x, float z, float alto = 0.05f) => new Vector3(c0.x + x, hv.PisoY + alto, c0.z + z);
                g.player.Teleport(H(0, 3.4f), 0, 0);
                yield return new WaitForSeconds(1.6f);   // que la luz y la niebla de abajo terminen de entrar
                yield return Parada(g, "h01_parada", H(0, 3.4f), H(8, 18, 1.2f));
                yield return Parada(g, "h02_entrando", H(4, 8), H(10, 22, 1.5f));
                yield return Parada(g, "h03_centro_al_este", H(8, 18), H(22, 22, 2.5f));
                yield return Parada(g, "h04_centro_al_fondo", H(8, 18), H(8, 34, 3f));
                yield return Parada(g, "h05_centro_al_oeste", H(8, 18), H(-10, 20, 2.5f));
                yield return Parada(g, "h06_fondo_al_pozo", H(8, 30), H(2, 2, 2f));
                yield return Parada(g, "h07_este_al_oeste", H(22, 18), H(0, 18, 2f));
                yield return Parada(g, "h08_oeste_al_este", H(-8, 20), H(14, 18, 2f));
                yield return Parada(g, "h09_pared_del_fondo", H(10, 26), H(16, 36, 2f));
                yield return Parada(g, "h10_techo", H(8, 18), H(8, 20, 9f));
                g.SetTercera(true);
                yield return new WaitForSeconds(0.9f);
                yield return Parada(g, "h11_tercera_parada", H(0, 3.4f), H(8, 18, 1.2f));
                yield return Parada(g, "h12_tercera_canteros", H(8, 11), H(8, 20, 0.6f));
                g.SetTercera(false);
                yield return new WaitForSeconds(0.4f);
                Resumen("los hongos", corte);
                int nuevasH = medidas.Count;
                yield return Parada(g, "h13_raices_del_pozo", H(1.5f, 9.5f), H(0, 4.5f, 4.6f));
                yield return Parada(g, "h14_cristales_celestes", H(18.6f, 9.4f), H(23f, 10.8f, 1.6f));
                yield return Parada(g, "h15_columnas", H(-3.6f, 9.4f), H(-8.6f, 12.2f, 1.8f));
                yield return Parada(g, "h16_piso", H(3.25f, 9.0f, 0.6f), H(6f, 18f, 0f));
                if (g.murcielagos) g.murcielagos.Espantar();
                yield return Parada(g, "h17_murcielagos", H(3.6f, 12.0f), H(3.6f, 8.4f, 5.6f), 1.9f);
                Resumen("los lugares nuevos de los hongos", nuevasH);
                Debug.Log($"[Cosecha] AutoShot recorrido: adorno abajo del todo: cayeron {(g.goteras ? g.goteras.Cayeron : 0)} gotas, {(g.murcielagos ? g.murcielagos.Volando : 0)} murciélagos volando");
            }
        }
    }
}
