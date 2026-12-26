// Línea cueva (enjambre, 25/12): las capturas de la galería grande, las razas de cueva y los juegos de abajo.
//   Cosecha.exe -autoshot-galeria C:/carpeta   el salón apagado y prendido desde varios lugares, un grupo de cerca con
//                                              su ventilación, el tablero con los seis grupos, la humedad, el rancho.
//   Cosecha.exe -autoshot-razascueva C:/carpeta  las seis razas de cueva: abrirlas en el tablero, una en cada grupo,
//                                              cada cogollo de cerca, el tanque, la jaula, el pizarrón y el pegue.
// Tiene su propio instalador para no tocar la línea de banderas de AutoShot.cs.
using System.Collections;
using UnityEngine;

namespace Cosecha
{
    public sealed partial class AutoShot
    {
        string modoCueva;   // null: no es una prueba de esta línea

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstallCueva()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (args[i] == "-autoshot-galeria" || args[i] == "-autoshot-razascueva")
                {
                    GameState.NoSave = true; Opciones.Actual = new Opciones(); Application.runInBackground = true;
                    var a = new GameObject("AutoShot").AddComponent<AutoShot>();
                    a.dir = i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
                    a.modoCueva = args[i].Substring("-autoshot-".Length);
                }
        }

        IEnumerator RecorrerLineaCueva(Game g)
        {
            if (!g.cueva) { Debug.LogWarning("[Cosecha] autoshot-" + modoCueva + ": no hay cueva"); Application.Quit(); yield break; }
            System.IO.Directory.CreateDirectory(dir);
            if (modoCueva == "razascueva") yield return RecorrerRazasCueva(g);
            else yield return RecorrerGaleria(g);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        // ---------- lo común a las pruebas de abajo ----------
        string Pc(string n) => System.IO.Path.Combine(dir, n);

        IEnumerator Foto(string nombre, float antes = 0.8f)
        {
            yield return new WaitForSeconds(antes);
            ScreenCapture.CaptureScreenshot(Pc(nombre));
            yield return new WaitForSeconds(0.25f);
        }

        // La chacra terminada y plata de sobra: lo que hace falta para probar abajo.
        static void PartidaDeCueva(Game g, float plata)
        {
            g.SetPaused(false);
            var S = g.S;
            S.cuotas = Deuda.Cuotas; S.won = true;
            for (int c = 0; c < Razas.Count; c++) S.plantas[c] = Economy.PlantasMax;
            foreach (var t in new[] { "tijeras", "aspi", "boq", "moto", "carre" }) S.Give(t);
            S.SetLv("rinde", 3); S.SetLv("fert", 6); S.SetLv("tost", 5); S.SetLv("moch", 8); S.mayor = Economy.Mayor.Length - 1;
            S.money = plata;
            g.field.Sync(S, false); g.viewModel?.SwitchTool(g.Tool);
        }

        IEnumerator BajarALaCueva(Game g)
        {
            var c0 = g.cueva.Centro;
            MirarC(g, c0 + new Vector3(0.3f, 0.05f, 2.0f), c0 + new Vector3(0, 0.6f, 0));
            yield return new WaitForSeconds(0.4f);
            g.Trampilla();
            float t0 = Time.time;
            while ((!g.EnCueva || g.Montado) && Time.time - t0 < 14f) yield return null;
            yield return new WaitForSeconds(0.6f);
        }

        static void MirarC(Game g, Vector3 desde, Vector3 hacia)
        {
            var d = hacia - (desde + Vector3.up * g.player.eyeHeight);
            g.player.Teleport(desde, Mathf.Atan2(d.x, d.z), Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude));
        }

        static Vector3 PieC(Game g, Vector3 p) { p.y = g.cueva.PisoEn(p.x, p.z) + 0.05f; return p; }

        // El centro de las macetas de un grupo y el del salón (el promedio de los seis).
        static Vector3 GrupoC(Game g, int gr)
        {
            var m = Vector3.zero; int n = 0;
            foreach (var p in g.field.cueva) if (Macetas.Grupo(p.maceta) == gr) { m += p.root.position; n++; }
            return n > 0 ? m / n : g.cueva.Centro;
        }
        static Vector3 SalonC(Game g) { var m = Vector3.zero; for (int gr = 0; gr < Macetas.Grupos; gr++) m += GrupoC(g, gr); return m / Macetas.Grupos; }

        // Cuadros por segundo, promediando un rato: para vigilar que la galería grande no pese.
        IEnumerator Medir(string que, float segundos = 2f)
        {
            int n = 0; float t = 0, peor = 0;
            while (t < segundos) { yield return null; n++; t += Time.unscaledDeltaTime; peor = Mathf.Max(peor, Time.unscaledDeltaTime); }
            Debug.Log($"[Cosecha] AutoShot {modoCueva}: {que}: {n / t:0} cuadros por segundo (el peor cuadro, {peor * 1000:0} ms)");
        }

        // ---------- tanda 1: la galería grande ----------
        IEnumerator RecorrerGaleria(Game g)
        {
            var cv = g.cueva; var S = g.S;
            PartidaDeCueva(g, 2e9f);
            yield return BajarALaCueva(g);
            var c0 = cv.Centro; var salon = SalonC(g);
            // la boca del paso: de la parada al salón (cueva.py, BOCA)
            var boca = PieC(g, c0 + new Vector3(0.3f, 0, 9.6f));
            int nm = 0; foreach (var m in cv.macetas) if (m) nm++;
            Debug.Log($"[Cosecha] AutoShot galeria: {nm} macetas de {Macetas.Total} en {Macetas.Grupos} grupos, {cv.luces.Length} luces, salón en {salon - c0} desde el pozo");

            // 1. recién llegado: todo apagado, solo los faroles y los hongos
            MirarC(g, PieC(g, c0 + new Vector3(0, 0, 2.4f)), boca + Vector3.up * 1.5f);
            yield return Foto("galeria_01_parada.png");
            MirarC(g, boca, salon + Vector3.up * 2.2f);
            yield return Foto("galeria_02_apagada.png");

            // 2. el tablero, con una sola lámpara comprada
            g.Buy(Macetas.KeyLuz(0));
            var tab = cv.tableroSpot.position;
            var frenteTab = PieC(g, tab + new Vector3(c0.x - tab.x, 0, c0.z - tab.z).normalized * 1.6f);
            MirarC(g, frenteTab, tab + Vector3.down * 0.1f);
            yield return Foto("galeria_03_llaves.png", 1.2f);
            g.OpenTablero(true);
            yield return Foto("galeria_04_tablero_inicio.png", 0.7f);

            // 3. todo comprado: lámparas de los tres tipos, ventilación y la jaula más grande
            for (int gr = 0; gr < Macetas.Grupos; gr++)
            {
                int hasta = 1 + gr % 3;
                while (Macetas.Luz(S, gr) < hasta) if (!g.Buy(Macetas.KeyLuz(gr))) break;
                for (int v = 0; v < gr % 3; v++) g.Buy(Humedad.KeyVent(gr));
            }
            g.Buy(Macetas.KeyCarga);
            yield return Foto("galeria_05_tablero_lamparas.png", 0.6f);
            g.hud?.ShopAlFinal();
            yield return Foto("galeria_06_tablero_final.png", 0.6f);
            g.OpenTablero(false);
            string luces = ""; for (int gr = 0; gr < Macetas.Grupos; gr++) luces += $" {Macetas.Luz(S, gr)}/{Humedad.Vent(S, gr)}/{Macetas.Raza(S, gr)}";
            Debug.Log($"[Cosecha] AutoShot galeria: lámpara/ventilación/raza por grupo:{luces}; plata {S.money:0}");

            // 4. el salón prendido y maduro, desde la boca, desde el fondo y desde un costado
            for (int gr = 0; gr < Macetas.Grupos; gr++) S.humedad[gr] = 0.2f + 0.14f * gr;
            foreach (var p in g.field.cuevaActivas) p.g = 0.999f;
            yield return new WaitForSeconds(0.6f);
            MirarC(g, boca, salon + Vector3.up * 2.2f);
            yield return Foto("galeria_07_prendida.png", 1.0f);
            yield return Medir("el salón prendido desde la boca");
            var fondo = PieC(g, salon + (salon - boca).normalized * 12.5f);
            MirarC(g, fondo, salon + Vector3.up * 2.6f);
            yield return Foto("galeria_08_desde_el_fondo.png");
            var lado = Vector3.Cross(Vector3.up, (salon - boca).normalized);
            MirarC(g, PieC(g, salon + lado * 11.5f), salon + Vector3.up * 3.0f);
            yield return Foto("galeria_09_desde_el_este.png");
            MirarC(g, PieC(g, salon - lado * 11.5f), salon + Vector3.up * 3.0f);
            yield return Foto("galeria_10_desde_el_oeste.png");
            yield return Medir("el salón prendido desde el oeste");

            // 5. un grupo de cerca, con su ventilación, y la píldora de la humedad con los seis
            for (int gr = 1; gr < Macetas.Grupos; gr += 2)
            {
                var c = GrupoC(g, gr); var afuera = new Vector3(c.x - salon.x, 0, c.z - salon.z).normalized;
                var vp = cv.VentPos != null && gr < cv.VentPos.Length ? cv.VentPos[gr] : c;
                MirarC(g, PieC(g, c + afuera * 3.6f + Vector3.Cross(Vector3.up, afuera) * 1.6f), c + Vector3.up * 0.5f);
                yield return Foto($"galeria_11_grupo{gr + 1}.png");
                Debug.Log($"[Cosecha] AutoShot galeria: grupo {gr + 1} en {c - c0}, ventilación a {new Vector2(vp.x - c.x, vp.z - c.z).magnitude:0.00} m, activa {cv.ventilacion[gr] && cv.ventilacion[gr].gameObject.activeSelf}");
            }

            // 6. cosechar un grupo con la aspiradora y tirarlo a la jaula
            {
                var c = GrupoC(g, 0); var afuera = new Vector3(c.x - salon.x, 0, c.z - salon.z).normalized;
                MirarC(g, PieC(g, c + afuera * 3.0f), c + Vector3.up * 0.45f);
                yield return new WaitForSeconds(0.4f);
                int antes = S.bag;
                g.forzarAspirar = true;
                float tA = Time.time;
                while (Time.time - tA < 1.2f) yield return null;
                ScreenCapture.CaptureScreenshot(Pc("galeria_12_aspira.png"));
                while (Time.time - tA < 5f) yield return null;
                g.forzarAspirar = false;
                int maduras = 0; foreach (var p in g.field.cuevaActivas) if (Macetas.Grupo(p.maceta) == 0 && p.g >= 1) maduras++;
                Debug.Log($"[Cosecha] AutoShot galeria: aspiró {S.bag - antes} cogollos del grupo 1 (quedan {maduras} plantas maduras de {Macetas.PorGrupo}), tanque {S.bag}");
                var pj = PieC(g, c0 + new Vector3(0, 0, Cueva.Plat / 2 + 2.2f));
                MirarC(g, pj, g.JaulaBoca);
                yield return new WaitForSeconds(0.5f);
                int nTk = S.bag;
                g.forzarTiro = true;
                float tT = Time.time;
                while (S.bag > 0 && Time.time - tT < 8f) yield return null;
                g.forzarTiro = false;
                yield return Foto("galeria_13_jaula.png", 1.5f);
                Debug.Log($"[Cosecha] AutoShot galeria: tiró {nTk - S.bag}, en la jaula {g.Carga.N} de {Macetas.Cap(S)} (${g.Carga.Valor:0})");
            }

            // 7. el rancho en su nicho
            if (g.rancho)
            {
                var r = g.rancho.transform.position; var haciaSalon = new Vector3(salon.x - r.x, 0, salon.z - r.z).normalized;
                MirarC(g, PieC(g, r + haciaSalon * 6.5f), r + Vector3.up * 1.3f);
                yield return Foto("galeria_14_rancho.png");
                MirarC(g, PieC(g, r + haciaSalon * 2.6f), salon + Vector3.up * 2.4f);
                yield return Foto("galeria_15_desde_el_rancho.png");
                Debug.Log($"[Cosecha] AutoShot galeria: rancho en {r - c0}, a {new Vector2(r.x - GroundShape.PlayC.x, r.z - GroundShape.PlayC.y).magnitude:0.0} m del centro del mapa (el jugador llega hasta {GroundShape.PlayR - 1.5f:0.0})");
            }
        }

        // ---------- tanda 2: las seis razas de cueva ----------
        IEnumerator RecorrerRazasCueva(Game g)
        {
            var cv = g.cueva; var S = g.S;
            PartidaDeCueva(g, 2e9f);
            yield return BajarALaCueva(g);
            var c0 = cv.Centro; var salon = SalonC(g);
            int conModelo = 0;
            for (int r = Razas.PrimeraCueva; r < Razas.Total; r++)
                if (g.field.budPrefabsRaza != null && r < g.field.budPrefabsRaza.Length && g.field.budPrefabsRaza[r] && g.field.budPrefabsRaza[r] != g.field.budPrefab) conModelo++;
            Debug.Log($"[Cosecha] AutoShot razascueva: {conModelo} de {Razas.Cueva} razas de cueva con modelo propio; listas de {g.field.budPrefabsRaza?.Length} cogollos y {g.looseBudPrefabsRaza?.Length} sueltos");

            // 1. el tablero recién llegado: la primera raza viene con la cueva, las demás se abren en orden
            g.Buy(Macetas.KeyLuz(0));
            var tab = cv.tableroSpot.position;
            MirarC(g, PieC(g, tab + new Vector3(c0.x - tab.x, 0, c0.z - tab.z).normalized * 1.6f), tab + Vector3.down * 0.1f);
            yield return new WaitForSeconds(0.6f);
            g.OpenTablero(true);
            yield return Foto("razas_01_tablero_grupo1.png", 0.7f);
            g.hud?.ShopA("Razas de cueva");
            yield return Foto("razas_02_tablero_cerradas.png", 0.5f);
            Debug.Log($"[Cosecha] AutoShot razascueva: grupo 1 arranca con {Razas.Nombres[Macetas.Raza(S, 0)]}; abiertas {Macetas.Abiertas(S)}");

            // 2. abrir las seis, prender todo y poner una en cada grupo
            float antes = S.money;
            for (int i = 1; i < Razas.Cueva; i++) g.Buy(Macetas.KeySemilla(i));
            Debug.Log($"[Cosecha] AutoShot razascueva: abrir las cinco costó {antes - S.money:0}; abiertas {Macetas.Abiertas(S)}");
            for (int gr = 0; gr < Macetas.Grupos; gr++)
            {
                while (Macetas.Luz(S, gr) < 2) if (!g.Buy(Macetas.KeyLuz(gr))) break;
                for (int v = 0; v < 2; v++) g.Buy(Humedad.KeyVent(gr));
            }
            g.AdminRazasCueva();
            yield return null;
            g.hud?.ShopA("Razas de cueva");
            yield return Foto("razas_03_tablero_abiertas.png", 0.6f);
            g.hud?.ShopA("Lámparas");
            yield return Foto("razas_04_tablero_una_por_grupo.png", 0.5f);
            g.OpenTablero(false);
            string reparto = ""; for (int gr = 0; gr < Macetas.Grupos; gr++) reparto += $" {gr + 1}:{Razas.Keys[Macetas.Raza(S, gr)]}";
            Debug.Log($"[Cosecha] AutoShot razascueva: raza por grupo:{reparto}");

            // 3. cada raza madura, de cerca
            for (int gr = 0; gr < Macetas.Grupos; gr++) S.humedad[gr] = 0.1f;
            foreach (var p in g.field.cuevaActivas) p.g = 0.999f;
            yield return new WaitForSeconds(0.8f);
            var boca = PieC(g, c0 + new Vector3(0.3f, 0, 9.6f));
            MirarC(g, boca, salon + Vector3.up * 2.2f);
            yield return Foto("razas_05_salon.png", 1.0f);
            for (int gr = 0; gr < Macetas.Grupos; gr++)
            {
                var c = GrupoC(g, gr); var afuera = new Vector3(c.x - salon.x, 0, c.z - salon.z).normalized;
                // la maceta del grupo más cercana al borde de afuera, y la cámara a un paso
                Plant cerca = null; float mejor = float.NegativeInfinity;
                foreach (var p in g.field.cuevaActivas)
                    if (Macetas.Grupo(p.maceta) == gr) { float d = Vector3.Dot(p.root.position - c, afuera); if (d > mejor) { mejor = d; cerca = p; } }
                var pp = cerca != null ? cerca.root.position : c;
                MirarC(g, PieC(g, pp + afuera * 1.25f + Vector3.Cross(Vector3.up, afuera) * 0.35f), pp + Vector3.up * 1.05f);
                int raza = Macetas.Raza(S, gr);
                yield return Foto($"razas_06_grupo{gr + 1}_{Razas.Keys[raza]}.png", 0.7f);
                Debug.Log($"[Cosecha] AutoShot razascueva: grupo {gr + 1} = {Razas.Nombres[raza]}: {Economy.ValorCogollo(S, raza):0} el cogollo, rebrota en {Macetas.Rebrote(S, gr):0.0} s, lámpara {Macetas.Luces[Macetas.Luz(S, gr)]}");
            }

            // 4. cosechar el grupo de la más cara, ver el tanque y mandarlo por la jaula
            {
                int gr = Macetas.Grupos - 1; var c = GrupoC(g, gr); var afuera = new Vector3(c.x - salon.x, 0, c.z - salon.z).normalized;
                MirarC(g, PieC(g, c + afuera * 3.0f), c + Vector3.up * 0.45f);
                yield return new WaitForSeconds(0.4f);
                g.forzarAspirar = true;
                float tA = Time.time;
                while (Time.time - tA < 1.4f) yield return null;
                ScreenCapture.CaptureScreenshot(Pc("razas_07_aspira.png"));
                while (Time.time - tA < 5f) yield return null;
                g.forzarAspirar = false;
                yield return Foto("razas_08_tanque.png", 0.6f);
                Debug.Log($"[Cosecha] AutoShot razascueva: en el tanque {S.bag} cogollos, arriba de todo {(g.TankTop >= 0 ? Razas.Nombres[g.TankTop] : "nada")}");
                var pj = PieC(g, c0 + new Vector3(0, 0, Cueva.Plat / 2 + 2.2f));
                MirarC(g, pj, g.JaulaBoca);
                yield return new WaitForSeconds(0.5f);
                int nTk = S.bag;
                g.forzarTiro = true;
                float tT = Time.time;
                while (S.bag > 0 && Time.time - tT < 8f) yield return null;
                g.forzarTiro = false;
                yield return Foto("razas_09_jaula.png", 1.5f);
                Debug.Log($"[Cosecha] AutoShot razascueva: tiró {nTk - S.bag}, en la jaula {g.Carga.N} de {Macetas.Cap(S)} (${g.Carga.Valor:0})");
            }

            // 5. el pizarrón pide una raza de cueva
            g.AdminPedido();
            if (g.rancho)
            {
                var r = g.rancho.transform.position; var haciaSalon = new Vector3(salon.x - r.x, 0, salon.z - r.z).normalized;
                MirarC(g, PieC(g, r + haciaSalon * 4.2f), r + Vector3.up * 1.4f);
                yield return Foto("razas_10_pizarron.png", 1.0f);
            }
            Debug.Log($"[Cosecha] AutoShot razascueva: pedido del pizarrón: {(Rancho.Hay(S) ? Rancho.Frase(S) : "ninguno")} (premio {S.ranPremio:0})");

            // 6. el pegue de dos razas de cueva: nombre propio, efecto de la de arriba que le toca
            MirarC(g, boca, salon + Vector3.up * 2.2f);
            foreach (int i in new[] { 2, 5 })
            {
                int raza = Razas.PrimeraCueva + i;
                g.PegueYa(raza, Fumar.Duracion / 2);
                yield return Foto($"razas_11_pegue_{Razas.Keys[raza]}.png", 2.2f);
                Debug.Log($"[Cosecha] AutoShot razascueva: pegue de {Razas.Nombres[raza]} = «{Fumar.Pegues[raza].Nombre}», con el efecto de {Razas.Nombres[Razas.Efecto(raza)]}");
            }
            g.PegueYa(-1, 0);
        }
    }
}
