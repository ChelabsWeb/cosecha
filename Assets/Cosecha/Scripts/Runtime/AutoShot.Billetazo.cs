// La cuota en la cara del Gordo (Billetazo.cs, Corrida.cs): con -autoshot-billetazo C:/carpeta recorre todo en orden. La libreta con el
// botón, el fajo en la mano, el tiro y el golpe, el enojo, el panzazo por arriba del mostrador, la corrida de costado y de frente,
// el bufido, la búsqueda, el agarrón (con cogollos y sin nada), la vuelta, y el que le erra. Mira que cada paso haya pasado.
using System.Collections;
using UnityEngine;

namespace Cosecha
{
    public sealed partial class AutoShot
    {
        bool billetazo;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstalarBilletazo()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (args[i] == "-autoshot-billetazo")
                {
                    GameState.NoSave = true; Opciones.Actual = new Opciones(); Application.runInBackground = true;
                    var a = new GameObject("AutoShot").AddComponent<AutoShot>();
                    a.dir = i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
                    a.billetazo = true;
                }
        }

        IEnumerator RecorrerBilletazo(Game g)
        {
            System.IO.Directory.CreateDirectory(dir);
            var S = g.S; var pl = g.player; int n = 0; var c = g.Corrida; Gordo gd = null;
            foreach (var x in FindObjectsByType<Gordo>(FindObjectsSortMode.None)) if (x.puesto == Puesto.Mostrador) gd = x;
            void Mal(string que) => Debug.LogError("[Cosecha] RECORRIDO ROTO autoshot-billetazo: " + que);
            IEnumerator Foto(string nombre) { yield return Shot($"bi_{++n:00}_{nombre}"); }
            g.SetPaused(false); g.SaltearTutorial(); S.money = 2600; S.cuotas = 2; g.TankAdd(0, 9);
            Vector3 Piso(Vector2 q) => new Vector3(q.x, GroundShape.Height(q.x, q.y) + 0.05f, q.y);
            void Apuntar(Vector3 a) { var d = a - pl.cam.transform.position; pl.yaw = Mathf.Atan2(d.x, d.z); pl.pitch = Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude); }
            void En(Vector2 q, Vector3 a) { pl.Teleport(Piso(q), 0, 0); var d = a - (Piso(q) + Vector3.up * 1.65f); pl.yaw = Mathf.Atan2(d.x, d.z); pl.pitch = Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude); }
            Vector2 mostrador = Pueblo.Punto(Local.Club, 0.15f, 2.5f);
            bool Va(Corrida.Fase f) => c.fase == f;
            if (c == null || !gd) { Mal("no hay corrida"); Application.Quit(); yield break; }

            // 1) la libreta y el fajo en la mano
            En(mostrador, gd.CaraPos); yield return new WaitForSeconds(0.6f);
            g.OpenShop(true); g.hud.VerLibreta(true); yield return new WaitForSeconds(0.7f); yield return Foto("libreta");
            g.SacarFajo(); if (!g.ConFajo) Mal("no sacó el fajo"); if (g.ShopOpen) Mal("no cerró el mostrador");
            yield return new WaitForSeconds(0.9f); Apuntar(gd.CaraPos); yield return new WaitForSeconds(0.2f); yield return Foto("fajo_en_la_mano");

            // 2) el tiro y el golpe
            float plata = S.money, cuota = Deuda.Proxima(S); int pagas = S.cuotas;
            g.forzarFajo = true; yield return null; yield return new WaitForSeconds(0.1f); yield return Foto("carga"); yield return Hasta(() => g.billetes.Volando, 1f); yield return Foto("vuela");
            yield return Hasta(() => Va(Corrida.Fase.Golpe), 2f); if (!c.Activa) Mal("no le dio en la cara");
            if (S.cuotas != pagas + 1 || Mathf.Abs(plata - cuota - S.money) > 0.5f) Mal($"la cuota no quedó paga: {S.cuotas} cuotas, {S.money} de plata");
            yield return Foto("golpe"); yield return new WaitForSeconds(0.2f); yield return Foto("golpe_despues");
            yield return Hasta(() => Va(Corrida.Fase.Enojo) && c.t > 0.75f, 3f); yield return Foto("enojo");

            // 3) el panzazo, desde el costado y desde donde estás
            var ejes = new GameObject("EjesPanzazo").transform; ejes.position = Piso(Pueblo.Punto(Local.Club, 0, 1f));
            pl.forzarPaso = new Vector2(0, -1);
            yield return Hasta(() => Va(Corrida.Fase.Salto), 3f);
            yield return Tira("tira_1_panzazo", g, 12, Corrida.SaltoDura / 11f, new Vector3(3.9f, 0.55f, 2.5f), 1.05f, 48f, 6, true, ejes);
            yield return Foto("ya_salio");
            pl.forzarPaso = Vector2.zero;

            // 4) corriendo: vos adelante, por el camino
            void Largar(Vector2 yo) { c.Reset(); g.BilletazoYa(); pl.Teleport(Piso(yo), 0, -0.05f); }
            S.SetLv("zap", 2);
            c.Reset(); yield return null; yield return null; Largar(new Vector2(0, 0)); pl.yaw = 0; pl.forzarPaso = new Vector2(0, 1);      // salís corriendo enseguida: el primer tirón no te alcanza
            yield return Hasta(() => Va(Corrida.Fase.Corre) && c.t > 1.4f, 6f);
            yield return Tira("tira_2_corre_perfil", g, 12, 0.06f, new Vector3(-3.6f, 0.2f, 0.3f), 1.05f, 40f, 6, false, Seguidor(gd));
            yield return Tira("tira_3_corre_frente", g, 6, 0.09f, new Vector3(-1.5f, 0.35f, 3.6f), 1.05f, 40f, 6, false, Seguidor(gd));
            yield return Tira("tira_4_corre_dorso", g, 6, 0.09f, new Vector3(1.6f, 0.6f, -3.6f), 1.05f, 40f, 6, false, Seguidor(gd));
            yield return Foto("medalla_atras");                                 // está atrás: la medalla, abajo
            pl.yaw = Mathf.PI; pl.forzarPaso = new Vector2(0, -1); yield return new WaitForSeconds(0.25f); yield return Foto("te_corre");
            float Lejos() => Vector2.Distance(c.p, new Vector2(pl.transform.position.x, pl.transform.position.z));
            yield return Hasta(() => Lejos() < 5f || !Va(Corrida.Fase.Corre), 9f); yield return Foto("te_corre_cerca");
            yield return Hasta(() => Va(Corrida.Fase.Bufa) && c.t > 0.7f || Va(Corrida.Fase.Agarra), 12f);
            pl.forzarPaso = Vector2.zero; Debug.Log($"[Cosecha] autoshot-billetazo: corriendo derecho para atrás terminó en {c.fase}, a {Lejos():0.0} m");
            if (Va(Corrida.Fase.Bufa)) { yield return Foto("bufa"); yield return Tira("tira_5_bufa", g, 6, 0.15f, new Vector3(-2.2f, 0.3f, 2.4f), 0.95f, 40f, 6, false, Seguidor(gd)); }
            else { Mal("no llegó a bufar"); }

            // 5) te agarra con el bolso lleno
            yield return Hasta(() => Va(Corrida.Fase.Agarra), 9f); if (!g.Agarrado) Mal("parado y no te agarra");
            yield return new WaitForSeconds(0.45f); yield return Foto("te_agarra"); yield return Hasta(() => c.t > Corrida.SacaEn + 0.12f, 2f); yield return Foto("te_saca");
            if (S.bag != 0 || g.ultimoBotin.cogollos != 9) Mal($"no te sacó el bolso: quedan {S.bag}");
            yield return Hasta(() => Va(Corrida.Fase.Vuelve), 3f); yield return new WaitForSeconds(1.3f); if (pl.inputBlocked) Mal("quedaste trabado después del agarrón"); yield return Foto("se_va");
            // vuelve a su lugar
            pl.Teleport(Piso(Pueblo.Punto(Local.Club, 3.2f, 5.5f)), Mathf.PI + 0.5f, -0.05f); c.p = Pueblo.Punto(Local.Club, 0.4f, 7f);
            yield return Foto("no_atiende"); yield return Hasta(() => Va(Corrida.Fase.Entra), 12f);
            yield return Tira("tira_6_entra", g, 12, Corrida.EntraDura / 11f, new Vector3(3.9f, 0.55f, 2.5f), 1.05f, 48f, 6, true, ejes);
            yield return Hasta(() => g.GordoAtiende, 4f); if (!g.GordoAtiende) Mal("no volvió"); yield return new WaitForSeconds(0.7f);
            En(mostrador, gd.CaraPos); yield return new WaitForSeconds(0.5f); yield return Foto("volvio");

            // 6) en tercera persona, el tiro; y sin nada encima te saca plata
            S.money = 5000; g.SetTercera(true); yield return new WaitForSeconds(0.6f); g.SacarFajo(); yield return new WaitForSeconds(0.9f); yield return Foto("tercera_fajo");
            Apuntar(gd.CaraPos); g.forzarFajo = true; yield return Tira("tira_7_tira_el_fajo", g, 12, 0.05f, new Vector3(1.9f, 0.4f, 2.4f), 1.25f, 40f, 6, true);
            yield return Hasta(() => c.Activa, 1.5f); if (!c.Activa) Mal("en tercera no le dio en la cara");
            yield return Hasta(() => Va(Corrida.Fase.Salto) && c.t > 0.4f, 4f); yield return Foto("tercera_panzazo");
            float antes = S.money; yield return Hasta(() => Va(Corrida.Fase.Agarra) && c.t > 0.5f, 12f); yield return Foto("tercera_te_agarra"); yield return Hasta(() => Va(Corrida.Fase.Vuelve), 4f);
            if (S.money >= antes) Mal("sin cogollos no te sacó plata");
            g.SetTercera(false);

            // 7) escondido entre las plantas: te pierde y te busca
            c.Reset(); yield return null; yield return null; S.plantas[0] = Economy.PlantasMax; g.field.Sync(S, false); g.AdminMadurar();
            var q0 = Corrales.CentroDe(0); Largar(new Vector2(0.2f, 3)); yield return Hasta(() => Va(Corrida.Fase.Corre) && c.t > 0.8f, 6f);
            // entrás a las plantas a la vista y seguís de largo por adentro: va hasta donde te vio y ya no estás
            pl.Teleport(Piso(q0 + new Vector2(-1.9f, -4.7f)), 0, 0); yield return new WaitForSeconds(Corrida.Memoria + 0.3f); pl.Teleport(Piso(q0 + new Vector2(-1.9f, 4.7f)), Mathf.PI, 0); yield return Hasta(() => Va(Corrida.Fase.Busca), 12f); if (!Va(Corrida.Fase.Busca)) Mal("entre las plantas no te pierde: " + c.fase);
            yield return Hasta(() => c.v.magnitude < 0.3f && c.t > 0.6f, 4f); Apuntar(gd.CaraPos); yield return new WaitForSeconds(0.25f); yield return Foto("te_busca"); yield return Tira("tira_8_busca", g, 6, 0.35f, new Vector3(-1.7f, 0.5f, 2.7f), 1.15f, 40f, 6, false, Seguidor(gd));

            // 8) le errás: la cuota queda paga y no pasa nada
            c.Reset(); yield return null; yield return null; S.money = 60000; g.billetes.Vaciar(); En(mostrador, gd.CaraPos + new Vector3(1.5f, 0.2f, 0)); yield return new WaitForSeconds(0.5f);
            pagas = S.cuotas; g.SacarFajo(); yield return new WaitForSeconds(0.8f); g.forzarFajo = true; yield return Hasta(() => S.cuotas > pagas, 3f); yield return new WaitForSeconds(0.5f); yield return Foto("le_erraste");
            if (S.cuotas != pagas + 1 || c.Activa) Mal("errarle tenía que pagar la cuota y nada más");

            // 9) juntar los billetes
            yield return new WaitForSeconds(1f); g.billetes.Vaciar(); g.BilletazoYa(); yield return new WaitForSeconds(1.4f); antes = S.money; int quedan = g.billetes.Quedan;
            En(Pueblo.Punto(Local.Club, -2.5f, 8.5f), Piso(Pueblo.Punto(Local.Club, 0.5f, 4.5f))); yield return new WaitForSeconds(0.15f); yield return Foto("billetes_en_el_piso");
            for (int i = 0; i < Billetazo.Sueltos; i++) { var k = Billetazo.Cae(i, 0.5f); pl.Teleport(Piso(Pueblo.Punto(Local.Club, k.x, k.y)), 0, -0.4f); yield return null; yield return null; if (i == 2) yield return Foto("juntando"); }
            if (g.billetes.Quedan > quedan - 5 || S.money <= antes) Mal($"no junta: quedan {g.billetes.Quedan} de {quedan}");
            Debug.Log($"[Cosecha] autoshot-billetazo listo: {S.billetazos} billetazos, {g.agarradas} agarradas, {g.zafadas} zafadas");
            yield return new WaitForSeconds(0.3f);
            Application.Quit();
        }

        // Un punto que va con él pero no se inclina (acostado, la cámara de las tiras giraría con el cuerpo).
        Transform seguidor;
        Transform Seguidor(Gordo gd)
        {
            if (!seguidor) { seguidor = new GameObject("SeguidorDelGordo").transform; seguidor.gameObject.AddComponent<Sigue>().gd = gd; }
            seguidor.GetComponent<Sigue>().LateUpdate(); return seguidor;
        }
        [DefaultExecutionOrder(200)] sealed class Sigue : MonoBehaviour
        {
            public Gordo gd;
            public void LateUpdate() { if (gd) transform.SetPositionAndRotation(gd.transform.position, Quaternion.LookRotation(gd.Frente)); }
        }
    }
}
