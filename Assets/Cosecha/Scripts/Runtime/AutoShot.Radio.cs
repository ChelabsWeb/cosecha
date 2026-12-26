// Prueba automática de la radio del mostrador: Cosecha.exe -autoshot-radio C:/carpeta
// Frente al Gordo (la E es del mostrador y la radio se ve al costado), frente a la radio (la indicación), de cerca,
// otro tema con E, las notas, apagada con R y prendida de nuevo, y de lejos desde el camino.
using System.Collections;
using UnityEngine;

namespace Cosecha
{
    public sealed partial class AutoShot
    {
        bool radio;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstallRadio()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] != "-autoshot-radio") continue;
                GameState.NoSave = true; Opciones.Actual = new Opciones(); Application.runInBackground = true;
                var a = new GameObject("AutoShot").AddComponent<AutoShot>();
                a.dir = i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
                a.radio = true;
            }
        }

        IEnumerator RecorrerRadio(Game g)
        {
            g.SetPaused(false);
            g.S.tutoFuera = true;
            yield return new WaitForSeconds(3.2f);   // la música entra de a poco
            if (!g.radioSpot || !g.musica) { Debug.LogWarning("[Cosecha] autoshot-radio: no hay radio o no hay música"); Application.Quit(); yield break; }
            Vector3 r = g.radioSpot.position;
            var enRadio = new Vector2(r.x, r.z);
            var frenteGordo = new Vector2(g.shopSpot.position.x, g.shopSpot.position.z);
            float alto = r.y + 0.14f - GroundShape.Height(r.x, r.z);
            void Log(string que) => Debug.Log($"[Cosecha] autoshot-radio: {que} · junto a la radio {g.NearRadio} · prendida {g.RadioPrendida} · tema {g.musica.Actual + 1} de {g.musica.Total} ({g.musica.Rotulo}) · pulso {g.musica.Pulso:0.00}");

            // 1) frente al Gordo: la E sigue siendo del mostrador
            ChacraMirar(g, frenteGordo, new Vector2(frenteGordo.x, r.z), 1.3f);
            yield return new WaitForSeconds(0.6f); Log("frente al Gordo"); yield return Shot("radio_01_frente_al_gordo");
            // 2) frente a la radio, a un paso del mostrador
            ChacraMirar(g, enRadio + new Vector2(0, 1.55f), enRadio, alto);
            yield return new WaitForSeconds(0.8f); Log("frente a la radio"); yield return Shot("radio_02_indicacion");
            // 3) de cerca y un poco de costado
            ChacraMirar(g, enRadio + new Vector2(0.35f, 1.0f), enRadio, alto);
            yield return new WaitForSeconds(0.7f); yield return Shot("radio_03_cerca");
            // 4) otro tema con E
            g.RadioE();
            yield return new WaitForSeconds(0.5f); Log("otro tema"); yield return Shot("radio_04_otro_tema");
            // 5) las notas, con el tema ya sonando
            yield return new WaitForSeconds(3.2f); Log("sonando"); yield return Shot("radio_05_notas");
            yield return new WaitForSeconds(0.45f); yield return Shot("radio_05b_notas");
            // 6) apagada con R
            g.RadioR();
            yield return new WaitForSeconds(1.2f); Log("apagada"); yield return Shot("radio_06_apagada");
            // 7) prendida de nuevo con E: sigue el mismo tema
            g.RadioE();
            yield return new WaitForSeconds(3.0f); Log("prendida de nuevo"); yield return Shot("radio_07_prendida");
            // 8) desde el camino, para ver cómo queda en el mostrador
            ChacraMirar(g, new Vector2(r.x * 0.4f, r.z + 4.2f), new Vector2(r.x * 0.6f, r.z), 1.25f);
            yield return new WaitForSeconds(0.8f); yield return Shot("radio_08_desde_el_camino");
            // 9) en tercera persona, frente a la radio
            g.SetTercera(true);
            ChacraMirar(g, enRadio + new Vector2(0, 1.7f), enRadio, alto);
            yield return new WaitForSeconds(1.0f); Log("en tercera"); yield return Shot("radio_09_tercera");
            g.SetTercera(false);
            Application.Quit();
        }
    }
}
