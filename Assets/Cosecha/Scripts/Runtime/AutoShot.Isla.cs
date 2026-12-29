// La isla (Isla.cs): con -autoshot-isla C:/carpeta saca las vistas (desde el camino, la caleta, el mar y el aire) y mira que
// cada cosa esté donde tiene que estar.
using System.Collections;
using UnityEngine;

namespace Cosecha
{
    public sealed partial class AutoShot
    {
        bool isla;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstalarIsla()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (args[i] == "-autoshot-isla")
                {
                    GameState.NoSave = true; Opciones.Actual = new Opciones(); Application.runInBackground = true;
                    var a = new GameObject("AutoShot").AddComponent<AutoShot>();
                    a.dir = i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
                    a.isla = true;
                }
        }

        IEnumerator RecorrerIsla(Game g)
        {
            System.IO.Directory.CreateDirectory(dir);
            var S = g.S; var pl = g.player; int n = 0;
            IEnumerator Foto(string nombre) { yield return Shot($"is_{++n:00}_{nombre}"); }
            // 0) la llegada: el inicio con la isla atrás, el viaje en las dos vistas, el salto y el muelle
            void Mal(string que) => Debug.LogError("[Cosecha] RECORRIDO ROTO autoshot-isla: " + que);
            S.llego = false; S.tutoFuera = false; g.SetPaused(false); g.hud.InicioDeNuevo(); g.Embarcar(); g.SetPaused(true);
            if (!g.EnBote) { Mal("no embarcó"); Application.Quit(); yield break; }
            yield return new WaitForSeconds(1.2f); yield return Foto("inicio");
            float cuota = S.cuotaT;
            g.SetPaused(false); yield return new WaitForSeconds(2.5f); yield return Foto("bote_primera");
            g.SetTercera(true); yield return new WaitForSeconds(1.6f); yield return Foto("bote_tercera");
            g.forzarBote = new Vector2(1, 1); yield return new WaitForSeconds(2.2f); yield return Foto("bote_doblando");
            g.SetTercera(false); yield return new WaitForSeconds(0.5f); pl.pitch = -0.35f; yield return new WaitForSeconds(0.2f); yield return Foto("manos_al_manubrio"); pl.pitch = -0.05f; g.SetTercera(true); yield return new WaitForSeconds(0.5f);
            pl.yaw += 2.3f; pl.pitch = -0.12f; yield return new WaitForSeconds(0.7f); yield return Foto("bote_estela"); pl.yaw -= 2.3f;
            g.forzarBote = new Vector2(-1, 1); yield return new WaitForSeconds(1.3f); g.forzarBote = Vector2.zero;
            yield return Hasta(() => !g.EnBote || g.ViajeAhora.s > Bote.Recorrido - 26f, 30f); g.SetTercera(false); yield return new WaitForSeconds(0.6f); yield return Foto("llegando_primera");
            yield return Hasta(() => !g.EnBote || g.ViajeAhora.fase != FaseBote.Navega, 30f); if (!g.EnBote) Mal("no llegó navegando");
            g.SetTercera(true); yield return new WaitForSeconds(0.45f); yield return Foto("atraca");
            yield return Hasta(() => !g.EnBote || (g.ViajeAhora.fase == FaseBote.Salta && g.ViajeAhora.t > 0.3f), 4f); yield return Foto("salta");
            yield return Hasta(() => !g.EnBote, 5f); if (g.EnBote) Mal("no desembarcó");
            if (!S.llego) Mal("no quedó anotado que llegó"); if (S.cuotaT > cuota + 0.5f) Mal("la cuota corrió en el viaje");
            yield return new WaitForSeconds(0.8f); yield return Foto("en_el_muelle");
            if (!Isla.EnMuelle(Pies(g))) Mal($"no quedó arriba del muelle: {pl.transform.position}"); if (Mathf.Abs(pl.transform.position.y - Isla.MuelleAlto) > 0.15f) Mal($"no pisa las tablas: y={pl.transform.position.y}");
            // caminar del muelle al club, sin trabarse
            {
                float seg = -1; var ruta = new System.Collections.Generic.List<Vector2> { new Vector2(-42f, -6f), Isla.Sendero[2], Isla.Sendero[1], new Vector2(-6f, -5.5f) };
                StartCoroutine(Andar(g, ruta.ToArray(), 1.2f, 1.5f, 40, x => seg = x));
                yield return new WaitForSeconds(2.2f); yield return Foto("caminando_el_muelle");
                yield return Hasta(() => seg != -1 || Pies(g).x > -34f, 20f); yield return Foto("el_arco");
                yield return Hasta(() => seg != -1, 40f); Debug.Log($"[Cosecha] Isla: del muelle al club, {seg:0.0} s a pie"); if (seg < 0) Mal($"no llegó al club: quedó en {pl.transform.position}");
                yield return Foto("llega_al_club");
            }
            g.SetTercera(false);
            // saltear también deja en el muelle
            S.llego = false; g.Embarcar(); yield return new WaitForSeconds(0.5f); g.SaltearViaje(); yield return new WaitForSeconds(1.6f); if (g.EnBote || !Isla.EnMuelle(Pies(g))) Mal("saltear no dejó en el muelle");
            S.tutoFuera = true; S.money = 60;
            for (int c = 0; c < Razas.Count; c++) S.plantas[c] = Economy.PlantasMax;
            g.AdminMadurar(); g.field.Sync(S, false); g.corrales?.Sync(S, false);
            yield return new WaitForSeconds(0.8f);
            // 1) parado, como lo ve el jugador
            IEnumerator Parado(string nombre, Vector2 en, Vector2 mira, float pitch = 0)
            {
                var d = mira - en;
                pl.Teleport(new Vector3(en.x, GroundShape.Height(en.x, en.y) + 0.05f, en.y), Mathf.Atan2(d.x, d.y), pitch);
                yield return new WaitForSeconds(0.5f); yield return Foto(nombre);
            }
            yield return Parado("club_al_norte", new Vector2(0, -5.5f), new Vector2(0, 60), 0.02f);
            yield return Parado("club_a_la_caleta", new Vector2(-5f, -6.4f), Isla.Caleta, -0.02f);
            yield return Parado("camino_al_este", new Vector2(4f, 66f), new Vector2(40, 74), 0.02f);
            yield return Parado("camino_al_volcan", new Vector2(0, 150f), Paisaje.Cerro, 0.12f);
            yield return Parado("borde_este", new Vector2(31f, 60f), new Vector2(60, 84), -0.03f);
            yield return Parado("camino_al_oeste", new Vector2(-3f, 62f), new Vector2(-40, 70), 0.06f);
            yield return Parado("desde_el_fondo", new Vector2(0, 226f), new Vector2(6, 0), 0.02f);
            // 2) desde el aire y desde el mar
            var cam = pl.cam.transform; var padre = cam.parent; cam.SetParent(null, true);
            if (g.viewModel) g.viewModel.gameObject.SetActive(false);
            IEnumerator Desde(string nombre, Vector3 en, Vector3 mira) { cam.position = en; cam.rotation = Quaternion.LookRotation(mira - en); yield return new WaitForSeconds(0.5f); yield return Foto(nombre); }
            yield return Desde("aire_sur", new Vector3(-70, 62, -120), new Vector3(0, 0, 60));
            yield return Desde("aire_este", new Vector3(150, 70, 60), new Vector3(0, 0, 130));
            { var vf = FindAnyObjectByType<VolcanFuma>(); if (!vf) Mal("el volcán no fuma"); else for (int i = 0; i < 3; i++) { vf.Anillo(); yield return new WaitForSeconds(VolcanFuma.Entre); } }
            yield return Desde("camino_fumando", new Vector3(0, 1.8f, 120), new Vector3(-8, 26, 300));
            yield return Desde("aire_volcan", new Vector3(80, 60, 190), new Vector3(-20, 18, 300));
            yield return Desde("aire_caleta", new Vector3(-72, 20, -34), new Vector3(-34, -1, -5));
            yield return Desde("mar_llegando", new Vector3(-118, -0.2f, -44), new Vector3(-20, 5, 12));
            yield return Desde("mar_cerca", new Vector3(-74, 0.1f, -10), new Vector3(-20, 3, -4));
            yield return Desde("orilla", new Vector3(-43, 0.4f, -14), new Vector3(-60, -1.5f, -2));
            {
                var c = pl.cam; bool niebla = RenderSettings.fog; RenderSettings.fog = false; c.orthographic = true; c.orthographicSize = 135f; float lejos = c.farClipPlane; c.farClipPlane = 600f;
                cam.position = new Vector3(-20, 300f, 160f); cam.rotation = Quaternion.LookRotation(Vector3.down, Vector3.left);
                yield return new WaitForSeconds(0.5f); yield return Foto("plano");
                c.orthographic = false; c.farClipPlane = lejos; RenderSettings.fog = niebla;
            }
            Application.Quit();
        }
    }
}
