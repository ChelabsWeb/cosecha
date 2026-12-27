// La prueba automática de las metas (Metas.cs, ROADMAP §9 tanda G3). Con -autoshot-metas C:/carpeta: el cartel de la plaza de
// los dos lados y de lejos, la ficha del HUD, una meta cumplida vendiendo de verdad en el pistaccio, cómo crece el cogollo y
// los números grandes. Lo que no da bien sale en el log como RECORRIDO ROTO.
using System.Collections;
using UnityEngine;

namespace Cosecha
{
    public sealed partial class AutoShot
    {
        IEnumerator RecorrerMetas(Game g)
        {
            g.SetPaused(false);
            var S = g.S; var isla = Pueblo.Isla; var f = Pueblo.MetasFrente;
            void Roto(string que) => Debug.LogError("[Cosecha] RECORRIDO ROTO autoshot-metas: " + que);
            IEnumerator FotoM(string nombre, Vector2 desde, Vector2 hacia, float alto, float espera = 0.8f)
            {
                if (g.Paused) g.SetPaused(false);
                ChacraMirar(g, desde, hacia, alto);
                yield return new WaitForSeconds(espera); yield return Shot(nombre);
            }
            if (!g.metas || !g.metas.cogollo) { Roto("falta el cartel en la escena"); Application.Quit(); yield break; }
            yield return new WaitForSeconds(1.5f);

            // 1) partida nueva: el cartel desde el club y de cerca, con los primeros pasos en pantalla
            yield return FotoM("mt_01_desde_el_club", new Vector2(0, -5.6f), isla, 2.6f, 1.2f);
            yield return FotoM("mt_02_de_frente", isla + f * 6f, isla, 3f);
            S.sold = 60; S.earned = 80; S.money = 40;
            yield return FotoM("mt_03_con_los_primeros_pasos", isla + f * 9f, isla, 2.6f);
            S.tutoFuera = true;

            // 2) la primera meta, vendiendo de verdad: el tanque al pistaccio
            S.sold = 95; float antes = S.money; int metas = S.metas;
            g.player.Teleport(new Vector3(-4.4f, GroundShape.Height(-4.4f, -4.2f) + 0.05f, -4.2f), Mathf.PI, -0.1f);
            for (int i = 0; i < 8; i++) g.VentaPeon(0, 1f, 1, g.HopperPos);
            yield return null; yield return null;
            if (S.metas != metas + 1) Roto($"vendió {S.sold} y lleva {S.metas} metas");
            if (S.money <= antes + 8) Roto("no cobró el premio");
            yield return new WaitForSeconds(0.25f); yield return Shot("mt_04_aviso");

            // 3) el festejo en la plaza
            ChacraMirar(g, isla + f * 6.5f, isla, 3.6f);
            yield return new WaitForSeconds(0.6f);
            float alto = g.metas.AltoCogollo;
            S.sold = 250; S.earned = 700;
            yield return new WaitForSeconds(0.45f); yield return Shot("mt_05_festejo");
            yield return new WaitForSeconds(1.2f);
            if (S.metas != 2) Roto($"con 250 vendidos lleva {S.metas} metas");
            if (g.metas.AltoCogollo <= alto) Roto("el cogollo no creció");
            yield return new WaitForSeconds(6f); yield return Shot("mt_06_despues");

            // 4) una partida avanzada: de atrás, desde el norte y la columna completa con encargo
            foreach (var k in new[] { "guantes", "bolso", "tijeras", "podar", "justo", "aspi" }) S.Give(k);
            S.earned = 90000; S.sold = 21487; S.cuotas = 4; S.money = 3400;
            g.viewModel?.SwitchTool(g.Tool); g.AdminEncargo();
            yield return new WaitForSeconds(7f);
            yield return FotoM("mt_07_de_atras", isla - f * 6.5f, isla, 3.2f);
            yield return FotoM("mt_08_desde_el_norte", new Vector2(0, 40f), isla, 2.6f);
            yield return FotoM("mt_09_desde_el_corral_1", Corrales.Tranquera(0) + new Vector2(0.9f, 0), isla, 2.8f);
            yield return FotoM("mt_10_desde_el_vivero", Pueblo.Mostrador(Local.Vivero), isla, 2.6f);

            // 5) los números grandes
            S.sold = 1204000; S.earned = 5e8f;
            yield return new WaitForSeconds(7f);
            yield return FotoM("mt_11_millon", isla + f * 7f, isla, 3.4f);
            g.OpenAdmin(true); yield return new WaitForSecondsRealtime(0.4f); g.hud?.AdminBajar(300); yield return new WaitForSecondsRealtime(0.4f); yield return Shot("mt_12_admin"); g.OpenAdmin(false);
            S.sold = 1000000000;
            yield return new WaitForSeconds(7.5f);
            yield return FotoM("mt_13_todas", isla + f * 8f, isla, 3.8f);
            if (!Metas.Todas(S)) Roto("con mil millones faltan metas");

            // 6) se pasa caminando por al lado, sin atravesar el zócalo
            g.player.Teleport(new Vector3(isla.x, GroundShape.Height(isla.x, isla.y - 4f) + 0.05f, isla.y - 4f), 0, 0);
            float nada = 0; yield return CaminarA(g, isla, 2.5f, t => nada = t);
            var p = g.player.transform.position;
            if (Vector2.Distance(new Vector2(p.x, p.z), isla) < 0.5f) Roto($"atravesó el zócalo: {p:F1}");
            Debug.Log($"[Cosecha] Metas: {S.metas} cumplidas · contra el zócalo quedó a {Vector2.Distance(new Vector2(p.x, p.z), isla):0.00} m");
            Application.Quit();
        }
    }
}
