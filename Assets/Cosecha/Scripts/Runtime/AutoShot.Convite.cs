// Darles de fumar a los empleados (Convite.cs): con -autoshot-convite C:/carpeta recorre el pase entero en primera persona,
// de costado y en tercera; el pase con los siete; cada pegue; el doble, el pálido y la última pitada; y la cuadrilla en el HUD.
// De paso prueba lo que se puede probar solo: que la E ofrezca al de adelante, que el porro vuelva y que el trabajo cambie.
using System.Collections;
using UnityEngine;

namespace Cosecha
{
    public sealed partial class AutoShot
    {
        bool convite;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstalarConvite()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (args[i] == "-autoshot-convite")
                {
                    GameState.NoSave = true; Opciones.Actual = new Opciones(); Application.runInBackground = true;
                    var a = new GameObject("AutoShot").AddComponent<AutoShot>();
                    a.dir = i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
                    a.convite = true;
                }
        }

        IEnumerator RecorrerConvite(Game g)
        {
            System.IO.Directory.CreateDirectory(dir);
            var S = g.S; int n = 0;
            void Mal(string que) => Debug.LogError("[Cosecha] RECORRIDO ROTO autoshot-convite: " + que);
            IEnumerator Foto(string nombre) { yield return Shot($"co_{++n:00}_{nombre}"); }
            g.SetPaused(false); g.SaltearTutorial();
            S.papel = 1; S.smoked = 1; S.catas = 63; S.SetLv("emp", Peones.Plantel.Length);
            g.cuadrilla.Sync(g, false);
            var c0 = g.HopperPos + new Vector3(-3.5f, 0, 6.5f); c0.y = 0;
            Vector3 Suelo(Vector3 p) { p.y = GroundShape.Height(p.x, p.z); return p; }
            void Mirar(Vector3 desde, Vector3 a, float pitch) => g.player.Teleport(Suelo(desde), Mathf.Atan2(a.x - desde.x, a.z - desde.z), pitch);
            // todos lejos, salvo el que toca
            void Solo(int i, Vector3 donde, Vector3 a) { for (int k = 0; k < g.cuadrilla.Contratados; k++) g.cuadrilla.De(k).Posar(Suelo(k == i ? donde : c0 + new Vector3(-14f - 1.5f * k, 0, 8f)), a); }
            Vector3 yo = c0 - Vector3.forward * 2.4f;

            IEnumerator Prender(int raza)
            {
                g.FumarYa(raza, false);
                yield return Hasta(() => g.FumadaActual != null && g.FumadaActual.EnLaMano, 5f);
            }

            // 1) el pase entero, en primera persona, con uno de los que caminan (está a 2,4 m: tiene que acercarse)
            Solo(1, c0, yo); Mirar(yo, c0, -0.06f);
            yield return new WaitForSeconds(0.6f);
            yield return Prender(0);
            yield return new WaitForSeconds(0.4f); yield return Foto("indicacion");
            if (g.ParaConvidar != g.cuadrilla.De(1)) Mal("no ofrece al que tenés adelante");
            if (!g.ConvidarE()) Mal("la E no convidó");
            var f = g.FumadaActual; var pe = g.cuadrilla.De(1);
            float[] pasos = { 0.3f, 0.62f, 0.75f, 0.95f, 1.4f, 1.78f, 2.0f, 2.35f, 2.75f, 3.05f, 3.25f, 3.45f };
            foreach (float t in pasos) { yield return Hasta(() => f.estado != Fumada.Estado.Convidando || f.t >= t, 7f); yield return Foto($"pase_{t:0.00}"); }
            yield return Hasta(() => f.EnLaMano, 3f);
            if (!f.EnLaMano || f.Quedan != 2) Mal($"no volvió: {f.estado}, quedan {f.Quedan}");
            if (pe.Colocon.nivel != 1) Mal("no le pegó");

            // 2) la segunda, y la última: se sienta
            yield return new WaitForSeconds(0.9f); yield return Foto("despues");
            g.ConvidarE(); yield return Hasta(() => f.EnLaMano, 9f); if (pe.Colocon.nivel != 2) Mal("la segunda no pegó doble");
            yield return new WaitForSeconds(0.9f); yield return Foto("indicacion_ultima");
            g.ConvidarE(); yield return Hasta(() => f.t >= 2f && f.estado == Fumada.Estado.Convidando, 9f); yield return Foto("ultima_larga");
            yield return Hasta(() => g.FumadaActual == null, 4f); yield return new WaitForSeconds(0.35f); yield return Foto("tira_la_colilla");
            yield return new WaitForSeconds(2.6f); yield return Foto("palido"); if (!pe.Sentado) Mal("no se sentó");
            Mirar(pe.transform.position + pe.transform.forward * 1.7f + pe.transform.right * 0.7f, pe.transform.position, -0.42f);
            yield return new WaitForSeconds(0.4f); yield return Foto("palido_de_cerca");

            // 3) los siete, en tercera persona: el pase entero de costado y la cara de cerca, en tiras
            if (!g.EnTercera) g.CambiarVista();
            for (int i = 0; i < g.cuadrilla.Contratados; i++)
            {
                var p = g.cuadrilla.De(i); p.Colocon.Cortar(); string m = Peones.De(i).Modelo;
                Solo(i, c0, yo); Mirar(c0 - Vector3.forward * 1.05f, c0, -0.05f);
                yield return Prender(i % Razas.Count); yield return new WaitForSeconds(0.2f);
                if (!g.ConvidarE()) { Mal("no convidó a " + p.Nombre); continue; }
                f = g.FumadaActual;
                yield return Tira($"tira_{i}_{m}_pase", g, 12, 0.32f, new Vector3(2.5f, 0.25f, 0.75f), 1.15f, 36f, 6, false, p.transform);
                yield return Hasta(() => f.EnLaMano, 4f);
                g.ConvidarE(); yield return Hasta(() => f.t >= Fumada.Toma, 5f);
                yield return Tira($"tira_{i}_{m}_cara", g, 12, 0.15f, new Vector3(0.75f, 0.1f, 1.15f), 1.6f, 34f, 6, false, p.transform);
                yield return Hasta(() => f.EnLaMano, 4f); g.TirarPorro();
                yield return Hasta(() => g.FumadaActual == null, 3f);
            }
            if (g.EnTercera) g.CambiarVista();
            g.PegueYa(-1, 0);

            // 4) cada pegue, los siete en fila: se les nota
            var r = Vector3.right;
            for (int e = 0; e < Razas.Count; e++)
            {
                for (int i = 0; i < g.cuadrilla.Contratados; i++)
                {
                    var p = g.cuadrilla.De(i); p.Posar(Suelo(c0 + r * (i - 3) * 1.25f), c0 + r * (i - 3) * 1.25f - Vector3.forward * 6);
                    p.Colocon.Cortar(); p.Colocon.Pitar(e); p.Colocon.Pitar(e);
                }
                Mirar(c0 - Vector3.forward * 6.2f, c0, -0.03f);
                yield return new WaitForSeconds(2.2f); yield return Foto($"pegue_{e}_{Razas.Keys[e]}");
            }
            foreach (var p in g.cuadrilla.Lista) p.Colocon.Cortar();

            // 5) la cuadrilla en el HUD
            for (int c = 0; c < 2; c++) S.plantas[c] = Economy.PlantasMax;
            g.field.Sync(S, false); g.corrales?.Sync(S, false);
            var q = Corrales.CentroDe(0); Mirar(new Vector3(q.x, 0, q.y - 12f), new Vector3(q.x, 0, q.y), -0.12f);
            foreach (var p in g.cuadrilla.Lista) p.Colocon.Cortar();
            g.cuadrilla.De(0).Colocon.Pitar(0); g.cuadrilla.De(2).Colocon.Pitar(1); g.cuadrilla.De(4).Colocon.Pitar(4); for (int k = 0; k < 3; k++) g.cuadrilla.De(5).Colocon.Pitar(5);
            g.hud.ElegirEmpleado(2); g.ToggleCuadrilla();
            yield return new WaitForSeconds(0.6f); yield return Foto("hud_cuadrilla");
            g.hud.ElegirEmpleado(1); yield return new WaitForSeconds(0.5f); yield return Foto("hud_sin_fumar");
            // 6) trabajando: cuánto cortan en 25 segundos sin nada y con cada pegue
            g.ToggleCuadrilla();
            Time.timeScale = 4;
            for (int e = -1; e < Razas.Count; e++)
            {
                foreach (var p in g.field.plants) { p.g = 1; p.res = null; }
                float plata = 0; int plantas = 0;
                for (int i = 0; i < g.cuadrilla.Contratados; i++)
                {
                    var p = g.cuadrilla.De(i); p.Posar(Suelo(new Vector3(q.x + (i - 3) * 1.5f, 0, q.y - 6f)), new Vector3(q.x, 0, q.y)); p.Colocon.Cortar(); if (e >= 0) p.Colocon.Pitar(e); p.Seguir();
                    plata -= Peones.Hecho(S, i); plantas -= p.Cortadas;
                }
                float t0 = S.time; int cuadros = 0;          // con el reloj del juego: si va lento, los cuadros largos se recortan
                for (; S.time - t0 < 25; cuadros++) { foreach (var p in g.field.plants) if (p.g < 1) p.g = 1; yield return null; }
                for (int i = 0; i < g.cuadrilla.Contratados; i++) { plata += Peones.Hecho(S, i); plantas += g.cuadrilla.De(i).Cortadas; }
                Debug.Log($"[Cosecha] autoshot-convite: {(e < 0 ? "sin nada" : Fumar.Pegues[e].Nombre)} · {plantas} plantas · {plata:0} de plata en 25 s · {cuadros} cuadros");
            }
            Time.timeScale = 1;
            yield return Foto("trabajando_con_pegue");

            Debug.Log($"[Cosecha] autoshot-convite listo: {S.convidadas} pitadas convidadas");
            yield return new WaitForSeconds(0.3f);
            Application.Quit();
        }
    }
}
