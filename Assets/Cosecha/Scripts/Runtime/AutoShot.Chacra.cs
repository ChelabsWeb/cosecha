// Las pruebas automáticas de la línea «chacra» (25/12/26: corrales grandes y cosecha masiva).
// Con -autoshot-chacra-perf C:/carpeta mide los cuadros por segundo con los 6 corrales llenos desde cuatro lugares
// (y uno a 640×360, para saber si lo que frena es la placa o el procesador) y deja rendimiento.txt en la carpeta.
// Con -autoshot-chacra C:/carpeta recorre la chacra agrandada: vista general, cada par de corrales, el fondo, el borde.
// Con -autoshot-barrido C:/carpeta muestra la cosecha de a muchas (tanda 2).
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Cosecha
{
    public sealed partial class AutoShot
    {
        string chacra;   // null, "perf", "tour" o "barrido"

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstallChacra()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                string modo = args[i] == "-autoshot-chacra-perf" ? "perf" : args[i] == "-autoshot-chacra" ? "tour" : args[i] == "-autoshot-barrido" ? "barrido"
                    : args[i] == "-autoshot-paisaje" ? "paisaje" : args[i] == "-autoshot-chacra-arboles" ? "arboles" : args[i] == "-autoshot-herramientas" ? "herramientas"
                    : args[i] == "-autoshot-entradas" ? "entradas" : args[i] == "-autoshot-pueblo" ? "pueblo" : args[i] == "-autoshot-metas" ? "metas"
                    : args[i] == "-autoshot-mapa" ? "mapa" : args[i] == "-autoshot-mapa-peones" ? "mapa-peones" : args[i] == "-autoshot-mapa-fps" ? "mapa-fps" : null;
                if (modo == null) continue;
                GameState.NoSave = true; Opciones.Actual = new Opciones(); Application.runInBackground = true;
                var a = new GameObject("AutoShot").AddComponent<AutoShot>();
                a.dir = i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
                a.chacra = modo;
            }
        }

        // La planta de esa fila y esa columna del corral (0 a 15).
        static Vector2 En(int corral, int fila, int col) => Corrales.Planta(corral, fila * Corrales.PorFila + col);

        IEnumerator RecorrerChacraModo(Game g)
        {
            System.IO.Directory.CreateDirectory(dir);
            if (chacra == "tour") return ChacraTour(g);
            if (chacra == "barrido") return ChacraBarrido(g);
            if (chacra == "paisaje") return ChacraPaisaje(g);
            if (chacra == "arboles") return ChacraArboles(g);
            if (chacra == "herramientas") return ChacraHerramientas(g);
            if (chacra == "entradas") return ChacraEntradas(g);
            if (chacra == "pueblo") return RecorrerPueblo(g);
            if (chacra == "metas") return RecorrerMetas(g);   // AutoShot.Metas.cs
            if (chacra == "mapa") return MapaViajes(g);       // AutoShot.Mapa.cs
            if (chacra == "mapa-peones") return MapaPeones(g);
            if (chacra == "mapa-fps") return MapaFps(g);
            return ChacraPerf(g);
        }

        // La chacra entera: los seis corrales llenos y maduros, la herramienta de punta y plata de sobra.
        void ChacraLlena(Game g)
        {
            var S = g.S;
            for (int c = 0; c < Razas.Count; c++) S.plantas[c] = Economy.PlantasMax;
            foreach (var t in new[] { "tijeras", "aspi", "boq", "moto", "carre", Economy.Ciclon }) S.Give(t);
            S.SetLv("rinde", 3); S.SetLv("moch", 8); S.mayor = Economy.Mayor.Length - 1; S.tutoFuera = true;
            S.money = 5000000;
            g.field.Sync(S, false); g.corrales?.Sync(S, false); g.viewModel?.SwitchTool(g.Tool);
            foreach (var p in g.field.plants) { p.g = 1; p.res = null; }
        }

        void ChacraMirar(Game g, Vector2 desde, Vector2 hacia, float alto = 1.2f)
        {
            if (g.Paused) g.SetPaused(false);   // si la ventana perdió el foco, el juego se pausó solo
            var pie = new Vector3(desde.x, GroundShape.Height(desde.x, desde.y) + 0.05f, desde.y);
            var d = new Vector3(hacia.x, GroundShape.Height(hacia.x, hacia.y) + alto, hacia.y) - (pie + Vector3.up * g.player.eyeHeight);
            g.player.Teleport(pie, Mathf.Atan2(d.x, d.z), Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude));
        }

        // Promedio y peor cuadro en 'seg' segundos de reloj.
        IEnumerator Medir(float seg, System.Action<float, float, float> listo)
        {
            var tiempos = new List<float>(4096);
            float t0 = Time.realtimeSinceStartup, antes = t0;
            while (Time.realtimeSinceStartup - t0 < seg)
            {
                yield return null;
                float ahora = Time.realtimeSinceStartup; tiempos.Add(ahora - antes); antes = ahora;
            }
            float total = 0; foreach (var t in tiempos) total += t;
            tiempos.Sort();
            float peor1 = tiempos[Mathf.Clamp(Mathf.FloorToInt(tiempos.Count * 0.99f), 0, tiempos.Count - 1)];   // el 1 % más lento
            listo(tiempos.Count / Mathf.Max(total, 1e-4f), 1f / Mathf.Max(peor1, 1e-5f), 1000f * total / Mathf.Max(1, tiempos.Count));
        }

        static int Triangulos(Mesh m)
        {
            if (!m) return 0;
            long n = 0; for (int s = 0; s < m.subMeshCount; s++) n += m.GetIndexCount(s);
            return (int)(n / 3);
        }

        IEnumerator ChacraPerf(Game g)
        {
            string P(string n) => System.IO.Path.Combine(dir, n);
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            g.SetPaused(false);
            ChacraLlena(g);
            yield return new WaitForSeconds(1.5f);
            Application.targetFrameRate = -1;

            var sb = new StringBuilder();
            void L(string s) { sb.AppendLine(s); Debug.Log("[Cosecha] Perf: " + s); }
            int activos = 0, tris = 0, sombras = 0;
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                activos++; if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) sombras++;
                var mf = r.GetComponent<MeshFilter>(); if (mf) tris += Triangulos(mf.sharedMesh);
            }
            int trisPlanta = 0;
            if (g.field.plantPrefabs != null && g.field.plantPrefabs.Length > 0)
                foreach (var mf in g.field.plantPrefabs[0].GetComponentsInChildren<MeshFilter>()) trisPlanta += Triangulos(mf.sharedMesh);
            var todo = Corrales.Todo;
            L($"{System.DateTime.Now:dd/MM HH:mm} · {SystemInfo.graphicsDeviceName} · {SystemInfo.processorType} · {Screen.width}×{Screen.height}");
            L($"plantas {g.field.plants.Count} ({Economy.PlantasMax} por corral) · renderers activos {activos} (con sombra {sombras}) · triángulos en escena {tris / 1000} k · una planta {trisPlanta} tri");
            L($"campo x {todo.xMin:0.0}..{todo.xMax:0.0}, z {todo.yMin:0.0}..{todo.yMax:0.0} · zona de juego r {GroundShape.PlayR:0}");
            // de quién son los triángulos: por objeto raíz de la escena, los más pesados primero
            {
                var porRaiz = new Dictionary<string, (int tris, int n)>();
                foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    if (!r.gameObject.activeInHierarchy) continue;
                    var mf = r.GetComponent<MeshFilter>(); if (!mf) continue;
                    string raiz = r.transform.root.name;
                    porRaiz.TryGetValue(raiz, out var v); porRaiz[raiz] = (v.tris + Triangulos(mf.sharedMesh), v.n + 1);
                }
                var orden = new List<KeyValuePair<string, (int tris, int n)>>(porRaiz);
                orden.Sort((a, b) => b.Value.tris.CompareTo(a.Value.tris));
                var linea = new StringBuilder("triángulos por objeto: ");
                for (int i = 0; i < orden.Count && i < 12; i++) linea.Append($"{orden[i].Key} {orden[i].Value.tris / 1000} k ({orden[i].Value.n}) · ");
                L(linea.ToString());
            }

            var centro = todo.center;
            var lugares = new (string nombre, Vector2 desde, Vector2 hacia)[]
            {
                ("club", new Vector2(0, -5f), new Vector2(0, todo.yMax)),
                ("medio", new Vector2(0, centro.y), new Vector2(0, todo.yMax + 6)),
                ("fondo", new Vector2(0, todo.yMax + 1.5f), new Vector2(0, -9f)),
                ("corral", Corrales.CentroDe(2) + new Vector2(-1.5f, -1.5f), Corrales.CentroDe(5)),
            };
            float suma = 0, minimo = float.MaxValue;
            foreach (var (nombre, desde, hacia) in lugares)
            {
                ChacraMirar(g, desde, hacia);
                yield return new WaitForSeconds(CalidadAuto.I ? 14f : 1.2f);   // con la resolución automática, hasta que se acomoda
                if (g.Paused) g.SetPaused(false);
                float fps = 0, bajo = 0, ms = 0;
                yield return Medir(4f, (a, b, c) => { fps = a; bajo = b; ms = c; });
                L($"{nombre,-7} {fps,6:0.0} fps · 1 % más lento {bajo,6:0.0} fps · {ms:0.00} ms por cuadro" + (CalidadAuto.I ? $" · dibujando al {CalidadAuto.I.Escala * 100:0} %" : ""));
                suma += fps; minimo = Mathf.Min(minimo, fps);
                ScreenCapture.CaptureScreenshot(P($"perf_{nombre}.png"));
                yield return new WaitForSeconds(0.4f);
            }
            L($"promedio {suma / lugares.Length:0.0} fps · el peor lugar {minimo:0.0} fps" + (CalidadAuto.I ? " · con la resolución automática (-calidad-auto)" : ""));
            if (CalidadAuto.I)
            {
                System.IO.File.WriteAllText(P("rendimiento_auto.txt"), sb.ToString());
                Application.Quit(); yield break;
            }

            // el peor lugar a 640×360: si acá sube mucho, lo que frena es la placa (píxeles); si no, el procesador o la geometría
            int w = Screen.width, h = Screen.height;
            Screen.SetResolution(640, 360, false);
            yield return new WaitForSeconds(1.0f);
            ChacraMirar(g, lugares[2].desde, lugares[2].hacia);
            yield return new WaitForSeconds(1.0f);
            { float fps = 0, bajo = 0, ms = 0; yield return Medir(3f, (a, b, c) => { fps = a; bajo = b; ms = c; }); L($"fondo a 640×360 {fps:0.0} fps · 1 % más lento {bajo:0.0} · {ms:0.00} ms"); }
            Screen.SetResolution(w, h, false);
            yield return new WaitForSeconds(0.8f);

            // aspirando en el corral 3 con la turbina: cogollos sueltos volando
            ChacraMirar(g, Corrales.CentroDe(2) + new Vector2(-1.5f, -1.5f), Corrales.CentroDe(2) + new Vector2(2f, 2f), 0.6f);
            yield return new WaitForSeconds(0.5f);
            g.forzarAspirar = true;
            { float fps = 0, bajo = 0, ms = 0; yield return Medir(4f, (a, b, c) => { fps = a; bajo = b; ms = c; }); L($"aspirando {fps:0.0} fps · 1 % más lento {bajo:0.0} · sueltos al final {g.Sueltos} · tanque {g.S.bag}"); }
            g.forzarAspirar = false;
            ScreenCapture.CaptureScreenshot(P("perf_aspirando.png"));
            yield return new WaitForSeconds(0.5f);

            // qué cuesta cada cosa: desde el peor lugar se apaga de a una y se mide de nuevo (lo que sube es lo que costaba)
            ChacraMirar(g, lugares[0].desde, lugares[0].hacia);
            yield return new WaitForSeconds(1.0f);
            float baseMs = 0;
            IEnumerator Probar(string nombre, System.Action apagar, System.Action prender)
            {
                apagar?.Invoke();
                ChacraMirar(g, lugares[0].desde, lugares[0].hacia);   // siempre desde el mismo lugar
                yield return new WaitForSeconds(0.7f);
                if (g.Paused) g.SetPaused(false);
                float fps = 0, ms = 0;
                yield return Medir(2.5f, (a, b, c) => { fps = a; ms = c; });
                if (apagar == null) baseMs = ms;
                L($"  {nombre,-28} {fps,6:0.0} fps · {ms,6:0.00} ms" + (apagar == null ? "" : $" · ahorra {baseMs - ms,5:0.00} ms") + (g.field.Gpu != null ? $" · tandas {g.field.Gpu.Llamadas}, instancias {g.field.Gpu.Instancias}" : ""));
                prender?.Invoke();
            }
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            var camData = g.player.cam.GetUniversalAdditionalCameraData();
            var sol = RenderSettings.sun ? RenderSettings.sun : FindFirstObjectByType<Light>();
            var ssao = Oclusion(urp);
            IEnumerator ProbarObjeto(string n)
            {
                var o = GameObject.Find(n);
                if (!o) { L($"  sin {n}: no está en la escena"); yield break; }
                yield return Probar("sin " + n, () => o.SetActive(false), () => o.SetActive(true));
            }
            L("qué cuesta cada cosa (desde el club, mirando al fondo):");
            yield return Probar("todo prendido", null, null);
            if (ssao) yield return Probar("sin oclusión ambiental", () => ssao.SetActive(false), () => ssao.SetActive(true));
            yield return Probar("sin posprocesado ni suavizado", () => { camData.renderPostProcessing = false; camData.antialiasing = AntialiasingMode.None; },
                () => { camData.renderPostProcessing = true; camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; });
            yield return Probar("suavizado FXAA en vez de SMAA", () => camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing, () => camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing);
            if (sol) { var modo = sol.shadows; yield return Probar("sin sombras", () => sol.shadows = LightShadows.None, () => sol.shadows = modo); }
            if (urp != null)
            {
                int cascadas = urp.shadowCascadeCount; float dist = urp.shadowDistance, escala = urp.renderScale;
                yield return Probar("sombras en 2 cascadas", () => urp.shadowCascadeCount = 2, () => urp.shadowCascadeCount = cascadas);
                yield return Probar("sombras hasta 30 m", () => urp.shadowDistance = 30, () => urp.shadowDistance = dist);
                yield return Probar("dibujando al 80 %", () => urp.renderScale = 0.8f, () => urp.renderScale = escala);
            }
            yield return Probar("plantas sin instancing", () => CampoGpu.Activo = false, () => CampoGpu.Activo = true);
            foreach (var n in new[] { "Campo", "Pasto", "Vegetacion", "Corrales", "Club", "Cueva", "Casa", "Alambrado" }) yield return ProbarObjeto(n);

            // variantes más baratas de lo que más pesa
            var rdata = RendererPrincipal(urp);
            if (rdata)
            {
                // con la pasada de profundidad que ya hace la oclusión, cada píxel se pinta una sola vez (sin capas de hojas tapadas)
                var antesP = rdata.depthPrimingMode;
                yield return Probar("profundidad primero", () => rdata.depthPrimingMode = DepthPrimingMode.Auto, null);
                ScreenCapture.CaptureScreenshot(P("perf_profundidad_primero.png"));
                yield return new WaitForSeconds(0.5f);
                rdata.depthPrimingMode = antesP;
                yield return new WaitForSeconds(0.5f);
            }
            if (ssao)
            {
                object[] antes = OclusionLeer(ssao);
                yield return Probar("oclusión a media resolución", () => OclusionPoner(ssao, true, null, null), () => OclusionVolver(ssao, antes));
                yield return Probar("oclusión media, sin normales", () => OclusionPoner(ssao, true, null, 0), () => OclusionVolver(ssao, antes));
                yield return Probar("oclusión media, tras opacos", () => OclusionPoner(ssao, true, true, 0), () => OclusionVolver(ssao, antes));
            }
            var solData = sol ? sol.GetUniversalAdditionalLightData() : null;
            if (solData)
            {
                var q = solData.softShadowQuality;
                yield return Probar("sombras suaves medias", () => solData.softShadowQuality = SoftShadowQuality.Medium, () => solData.softShadowQuality = q);
                yield return Probar("sombras suaves bajas", () => solData.softShadowQuality = SoftShadowQuality.Low, () => solData.softShadowQuality = q);
                var modo = sol.shadows;
                yield return Probar("sombras duras", () => sol.shadows = LightShadows.Hard, () => sol.shadows = modo);
            }
            if (urp != null)
            {
                int cascadas = urp.shadowCascadeCount;
                yield return Probar("sombras en 3 cascadas", () => urp.shadowCascadeCount = 3, () => urp.shadowCascadeCount = cascadas);
                int res = urp.mainLightShadowmapResolution;
                yield return Probar("sombras de 1024", () => urp.mainLightShadowmapResolution = 1024, () => urp.mainLightShadowmapResolution = res);
            }
            var veg = GameObject.Find("Vegetacion");
            if (veg)
            {
                var todos = veg.GetComponentsInChildren<MeshRenderer>();
                var modos = new UnityEngine.Rendering.ShadowCastingMode[todos.Length];
                for (int i = 0; i < todos.Length; i++) modos[i] = todos[i].shadowCastingMode;
                yield return Probar("vegetación sin sombra", () => { foreach (var r in todos) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; },
                    () => { for (int i = 0; i < todos.Length; i++) todos[i].shadowCastingMode = modos[i]; });
                IEnumerator SinLos(string nombre, System.Func<Transform, bool> cuales)
                {
                    var lista = new List<GameObject>();
                    foreach (Transform h in veg.transform) if (h.gameObject.activeSelf && cuales(h)) lista.Add(h.gameObject);
                    yield return Probar($"sin {nombre} ({lista.Count})", () => { foreach (var o in lista) o.SetActive(false); }, () => { foreach (var o in lista) o.SetActive(true); });
                }
                float Lejos(Transform h) => GroundShape.Radio(h.position.x, h.position.z);
                bool Arbol(Transform h) => h.name.Contains("Tree") || h.name.Contains("Pine");
                yield return SinLos("árboles", Arbol);
                yield return SinLos("árboles de adentro", h => Arbol(h) && Lejos(h) < GroundShape.PlayR + 2);
                yield return SinLos("árboles de afuera", h => Arbol(h) && Lejos(h) >= GroundShape.PlayR + 2);
                yield return SinLos("lo que no es árbol", h => !Arbol(h));
                yield return SinLos("árboles de las sierras", h => Arbol(h) && Lejos(h) >= GroundShape.PlayR + 9);
                // vuelta 2: de qué está hecho el costo de los árboles (sombra, triángulos, viento)
                var arboles = new List<MeshRenderer>();
                foreach (Transform hijo in veg.transform) if (Arbol(hijo)) arboles.AddRange(hijo.GetComponentsInChildren<MeshRenderer>());
                var sombraDe = new UnityEngine.Rendering.ShadowCastingMode[arboles.Count];
                for (int i = 0; i < arboles.Count; i++) sombraDe[i] = arboles[i].shadowCastingMode;
                yield return Probar("árboles sin sombra", () => { foreach (var r in arboles) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; },
                    () => { for (int i = 0; i < arboles.Count; i++) arboles[i].shadowCastingMode = sombraDe[i]; });
                yield return Probar("árboles con la malla más simple", () => { foreach (var r in arboles) { var mf = r.GetComponent<MeshFilter>(); r.forceMeshLod = (short)Mathf.Max(0, (mf && mf.sharedMesh ? mf.sharedMesh.lodCount : 1) - 1); } },
                    () => { foreach (var r in arboles) r.forceMeshLod = -1; });
                yield return Probar("árboles un nivel más simple", () => { foreach (var r in arboles) r.meshLodSelectionBias = 1f; }, () => { foreach (var r in arboles) r.meshLodSelectionBias = 0f; });
                yield return Probar("árboles dos niveles más simple", () => { foreach (var r in arboles) r.meshLodSelectionBias = 2f; }, () => { foreach (var r in arboles) r.meshLodSelectionBias = 0f; });
                var conViento = new List<Material>();
                foreach (var r in arboles) foreach (var m in r.sharedMaterials) if (m && m.IsKeywordEnabled("_WIND") && !conViento.Contains(m)) conViento.Add(m);
                yield return Probar("árboles sin viento", () => { foreach (var m in conViento) m.DisableKeyword("_WIND"); }, () => { foreach (var m in conViento) m.EnableKeyword("_WIND"); });
                { int lods = 0, tris0 = 0; foreach (var r in arboles) { var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) { lods = Mathf.Max(lods, mf.sharedMesh.lodCount); tris0 += Triangulos(mf.sharedMesh); } } L($"  árboles: {arboles.Count} mallas, {tris0 / 1000} k triángulos en el nivel entero, hasta {lods} niveles"); }
            }
            var terreno = GameObject.Find("Terreno");
            if (terreno)
            {
                var tr = terreno.GetComponent<MeshRenderer>(); var modoT = tr.shadowCastingMode;
                yield return Probar("terreno sin sombra propia", () => tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off, () => tr.shadowCastingMode = modoT);
            }
            yield return Probar("todo prendido (otra vez)", () => { }, () => { });

            System.IO.File.WriteAllText(P("rendimiento.txt"), sb.ToString());
            Application.Quit();
        }

        // Cosechar de a muchas (tanda 2): cada escalón barre un corral lleno caminando por el medio, y queda anotado
        // cuántas plantas cortó, cuántos cogollos sueltos llegó a haber en el aire y cómo quedó el tanque.
        IEnumerator ChacraBarrido(Game g)
        {
            string P(string n) => System.IO.Path.Combine(dir, n);
            var sb = new StringBuilder();
            void L(string s) { sb.AppendLine(s); Debug.Log("[Cosecha] Barrido: " + s); }
            g.SetPaused(false);
            ChacraLlena(g);
            g.S.SetLv("tij", 4);
            yield return new WaitForSeconds(1.2f);
            L($"{System.DateTime.Now:dd/MM HH:mm} · corrales de {Economy.PlantasMax} plantas · rinde {Economy.YieldP(g.S.Lv("rinde"))} cogollos por planta");

            // un escalón: camina por el medio del corral, de la tranquera al fondo, con el botón apretado
            IEnumerator Pasada(string nombre, int corral, System.Action armar, float seg)
            {
                armar();
                g.S.bag = 0; g.S.gold = 0; g.S.arco = 0; g.viewModel?.SwitchTool(g.Tool);
                foreach (var p in g.field.plants) { p.g = 1; p.res = null; p.gold = false; }
                var r = Corrales.Valla(corral); var R = Economy.GetReach(g.S);
                Vector2 a = new Vector2(r.center.x, r.yMin + 0.4f), b = new Vector2(r.center.x, r.yMax - 1.5f);
                ChacraMirar(g, a, b + Vector2.up * 6f, 0.5f);
                yield return new WaitForSeconds(0.5f);
                yield return Shot($"barrido_{nombre}_0_antes");
                int cortes0 = g.S.cuts, maxSueltos = 0, fotos = 0; float t = 0, sigFoto = 0.25f;
                g.forzarAspirar = true;
                while (t < seg)
                {
                    if (g.Paused) g.SetPaused(false);
                    ChacraMirar(g, Vector2.Lerp(a, b, t / seg), b + Vector2.up * 6f, 0.5f);
                    maxSueltos = Mathf.Max(maxSueltos, g.Sueltos);
                    if (t >= sigFoto && fotos < 3) { fotos++; sigFoto += seg * 0.3f; yield return Shot($"barrido_{nombre}_{fotos}"); }
                    yield return null; t += Time.deltaTime;
                }
                g.forzarAspirar = false;
                yield return new WaitForSeconds(1.2f);
                int cortadas = g.S.cuts - cortes0, quedan = 0;
                foreach (var p in g.field.plants) if (p.raza == corral && p.g >= 1) quedan++;
                L($"{nombre,-10} corta {R.N,2} por vez a {R.R:0.0} m · en {seg:0.0} s cortó {cortadas,3} plantas ({cortadas / seg:0.0} por segundo), quedaron {quedan} maduras en el corral · sueltos en el aire, máximo {maxSueltos} · {Economy.BagName(g.Tool).ToLower()} {g.S.bag} de {Economy.Capacity(g.S)}");
                yield return Shot($"barrido_{nombre}_4_despues");
            }
            void Solo(params string[] cosas)
            {
                foreach (var k in new[] { "tijeras", "podar", Economy.Guadana, "carret", "aspi", "boq", "moto", Economy.Ciclon, "carre" }) g.S.tools.Remove(k);
                foreach (var k in cosas) g.S.Give(k);
            }
            yield return Pasada("ciclon", 2, () => Solo("tijeras", "aspi", "boq", "moto", Economy.Ciclon, "carre"), 4f);
            yield return Pasada("turbina", 3, () => Solo("tijeras", "aspi", "boq", "moto", "carre"), 5f);
            yield return Pasada("boquilla", 4, () => Solo("tijeras", "aspi", "boq", "carre"), 6f);
            yield return Pasada("aspiradora", 5, () => Solo("tijeras", "aspi"), 6f);
            yield return Pasada("guadana", 0, () => Solo("tijeras", "podar", Economy.Guadana, "carret"), 6f);
            yield return Pasada("podar", 1, () => Solo("tijeras", "podar", "carret"), 6f);

            // corral barrido: con el ciclón, parado en el medio del corral y girando hasta no dejar una planta madura
            Solo("tijeras", "aspi", "boq", "moto", Economy.Ciclon, "carre");
            g.S.bag = 0; g.viewModel?.SwitchTool(g.Tool);
            foreach (var p in g.field.plants) { p.g = 1; p.res = null; p.gold = false; p.premio = false; }
            {
                const int c = 3; var r = Corrales.Valla(c); int antes = g.Barridos; float t = 0;
                g.forzarAspirar = true;
                while (t < 6f && g.Barridos == antes)
                {
                    float a = t * 2.4f;
                    ChacraMirar(g, r.center, r.center + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 3f, 0.5f);
                    yield return null; t += Time.deltaTime;
                }
                g.forzarAspirar = false;
                yield return new WaitForSeconds(0.3f);
                yield return Shot("barrido_corral_barrido");
                int premiadas = 0; foreach (var p in g.field.plants) if (p.raza == c && p.premio) premiadas++;
                foreach (var p in g.field.plants) if (p.raza == c) p.g = 0.995f;
                yield return new WaitForSeconds(1.5f);
                int doradas = 0; foreach (var p in g.field.plants) if (p.raza == c && p.gold) doradas++;
                L($"corral barrido con el ciclón: {(g.Barridos > antes ? "sí" : "no")}, en {t:0.0} s · {premiadas} plantas premiadas · al rebrotar, {doradas} doradas a la vista");
                ChacraMirar(g, new Vector2(r.center.x, r.yMin - 1.5f), r.center, 0.6f);
                yield return new WaitForSeconds(0.5f);
                yield return Shot("barrido_doradas");
            }
            System.IO.File.WriteAllText(P("barrido.txt"), sb.ToString());
            Application.Quit();
        }

        // Los ajustes de la oclusión son internos de URP: para medir variantes se tocan por reflexión (solo acá, midiendo).
        const System.Reflection.BindingFlags Adentro = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
        static readonly string[] OclusionCampos = { "Downsample", "AfterOpaque", "Source" };
        static object OclusionAjustes(ScriptableRendererFeature f) => f.GetType().GetField("m_Settings", Adentro)?.GetValue(f);
        static object[] OclusionLeer(ScriptableRendererFeature f)
        {
            var a = OclusionAjustes(f); var v = new object[OclusionCampos.Length];
            if (a != null) for (int i = 0; i < v.Length; i++) v[i] = a.GetType().GetField(OclusionCampos[i], Adentro)?.GetValue(a);
            return v;
        }
        static void OclusionVolver(ScriptableRendererFeature f, object[] v)
        {
            var a = OclusionAjustes(f); if (a == null) return;
            for (int i = 0; i < v.Length; i++) if (v[i] != null) a.GetType().GetField(OclusionCampos[i], Adentro)?.SetValue(a, v[i]);
        }
        static void OclusionPoner(ScriptableRendererFeature f, bool? media, bool? trasOpacos, int? fuente)
        {
            var a = OclusionAjustes(f);
            if (a == null) { Debug.Log("[Cosecha] Perf: no se pudieron leer los ajustes de la oclusión"); return; }
            if (media.HasValue) a.GetType().GetField("Downsample", Adentro)?.SetValue(a, media.Value);
            if (trasOpacos.HasValue) a.GetType().GetField("AfterOpaque", Adentro)?.SetValue(a, trasOpacos.Value);
            var fu = a.GetType().GetField("Source", Adentro);
            if (fuente.HasValue && fu != null) fu.SetValue(a, System.Enum.ToObject(fu.FieldType, fuente.Value));
        }

        // La oclusión ambiental del renderer (ScreenSpaceAmbientOcclusion), para apagarla y prenderla.
        static UniversalRendererData RendererPrincipal(UniversalRenderPipelineAsset urp)
        {
            if (urp == null) return null;
            foreach (var rd in urp.rendererDataList) if (rd is UniversalRendererData u) return u;
            return null;
        }

        static ScriptableRendererFeature Oclusion(UniversalRenderPipelineAsset urp)
        {
            if (urp == null) return null;
            foreach (var rd in urp.rendererDataList)
                if (rd) foreach (var f in rd.rendererFeatures) if (f && f.name.Contains("Occlusion")) return f;
            return null;
        }

        // El recorrido de la chacra agrandada: la vista general, cada par de corrales, el fondo y el borde.
        // Vuelta 2: el paisaje de cerca y de lejos. Con -autoshot-paisaje C:/carpeta: el suelo del corral, el camino con sus
        // huellas, el pasto y sus manchas, los charcos después de regar, cada hito y las capas del fondo, en primera y en
        // tercera persona.
        IEnumerator ChacraPaisaje(Game g)
        {
            g.SetPaused(false);
            ChacraLlena(g);
            yield return new WaitForSeconds(1.5f);
            var todo = Corrales.Todo;
            IEnumerator Foto(string nombre, Vector2 desde, Vector2 hacia, float alto)
            {
                ChacraMirar(g, desde, hacia, alto);
                yield return new WaitForSeconds(0.7f); yield return Shot(nombre);
            }
            // el suelo del corral: surcos, pasillos y el pie de cada planta
            yield return Foto("paisaje_01_surcos", En(0, 2, 2) + new Vector2(0.65f, 0.65f), En(0, 4, 4), 0.1f);
            yield return Foto("paisaje_02_surcos_a_lo_largo", En(2, 0, 8) + new Vector2(0.65f, -1.4f), En(2, 15, 8) + new Vector2(0.65f, 0), 0.2f);
            // un corral a medio comprar: los surcos sin plantas
            g.S.plantas[5] = Economy.PlantasNuevo; g.field.Sync(g.S, false); g.corrales?.Sync(g.S, false);
            yield return Foto("paisaje_03_surcos_vacios", Corrales.Tranquera(5) + new Vector2(-1.5f, -1f), Corrales.CentroDe(5) + new Vector2(0, 2f), 0.2f);
            // el camino: huellas, lomo con pasto y borde comido
            yield return Foto("paisaje_04_camino", new Vector2(0.15f, 4f), new Vector2(0, 16f), 0f);
            yield return Foto("paisaje_05_camino_de_cerca", new Vector2(1.5f, 14f), new Vector2(-0.3f, 17f), 0f);
            yield return Foto("paisaje_06_camino_y_club", new Vector2(0.4f, -1.5f), new Vector2(0.8f, -6.5f), 0.4f);
            // charcos: recién regado
            var charcos = FindAnyObjectByType<Charcos>();
            foreach (var p in g.field.plants) if (p.raza < 2) p.moja = Riego.Mojada;
            if (charcos) charcos.Poner(1f);
            yield return new WaitForSeconds(1.2f);
            yield return Foto("paisaje_07_charcos", new Vector2(0.2f, 1.2f), new Vector2(-0.5f, 6.5f), 0f);
            yield return Foto("paisaje_08_charco_de_cerca", Paisaje.Charco(0, 1) + new Vector2(1.6f, -1.8f), Paisaje.Charco(0, 1), 0f);
            Debug.Log($"[Cosecha] Paisaje: charcos {(charcos ? charcos.Nivel(0) : -1):0.00} en el corral 1, {(charcos ? charcos.Nivel(4) : -1):0.00} en el 5");
            foreach (var p in g.field.plants) p.moja = 0;
            if (charcos) charcos.Poner(0f);
            // el pasto: de cerca, sus manchas y el borde de una valla
            yield return Foto("paisaje_09_pasto_de_cerca", new Vector2(-17f, 6f), new Vector2(-21f, 10f), 0.1f);
            yield return Foto("paisaje_10_pasto_manchas", new Vector2(15f, -3f), new Vector2(26f, 6f), 0.3f);
            yield return Foto("paisaje_11_pasto_y_valla", new Vector2(todo.xMin - 2.2f, 9f), new Vector2(todo.xMin - 0.2f, 15f), 0.3f);
            yield return Foto("paisaje_12_detras_de_la_tolva", Tolvas.Fondo + new Vector2(-1f, 0.4f), Tolvas.Fondo + new Vector2(1f, 4.5f), 0.2f);
            // los hitos
            yield return Foto("paisaje_13_molino", new Vector2(todo.xMax + 9f, 17f), Paisaje.Molino, 4.5f);
            yield return Foto("paisaje_14_molino_desde_el_camino", new Vector2(0, 19f), Paisaje.Molino, 4f);
            yield return Foto("paisaje_15_tajamar", new Vector2(todo.xMin - 12f, 17f), Paisaje.Tajamar, 0.6f);
            yield return Foto("paisaje_16_tajamar_desde_el_camino", new Vector2(0, 19f), Paisaje.Tajamar, 1.5f);
            yield return Foto("paisaje_17_cerro", new Vector2(0, todo.center.y), Paisaje.Cerro, 22f);
            yield return Foto("paisaje_18_cerro_desde_el_club", new Vector2(0, -5f), Paisaje.Cerro, 14f);
            yield return Foto("paisaje_19_monte", new Vector2(-8f, 28f), Paisaje.Monte, 8f);
            // las capas del fondo: las cuatro puntas
            yield return Foto("paisaje_20_fondo_sur", new Vector2(0, 8f), new Vector2(-30f, -60f), 10f);
            yield return Foto("paisaje_21_fondo_este", new Vector2(-6f, 24f), new Vector2(80f, 40f), 10f);
            yield return Foto("paisaje_22_fondo_oeste", new Vector2(6f, 8f), new Vector2(-80f, 20f), 10f);
            // en tercera persona: el camino, el pasto y un hito
            g.CambiarVista();
            yield return new WaitForSeconds(0.8f);
            yield return Foto("paisaje_23_tercera_camino", new Vector2(0.3f, 7f), new Vector2(0, 18f), 0.6f);
            yield return Foto("paisaje_24_tercera_pasto", new Vector2(-18f, 4f), new Vector2(-24f, 12f), 0.6f);
            yield return Foto("paisaje_25_tercera_molino", new Vector2(todo.xMax + 3f, 20f), Paisaje.Molino, 4f);
            yield return Foto("paisaje_26_tercera_corral", En(1, 4, 6) + new Vector2(0.65f, 0.65f), En(1, 8, 6), 0.6f);
            if (g.EnTercera) g.CambiarVista();
            yield return new WaitForSeconds(1.5f);   // que termine de volver a la primera persona antes de soltar la cámara
            // de arriba: se ven el tajamar, el molino y el monte alrededor de la chacra
            {
                var cam = g.player.cam.transform; var padre = cam.parent;
                cam.SetParent(null, true);
                if (g.viewModel) g.viewModel.gameObject.SetActive(false);
                cam.position = new Vector3(0, 74f, GroundShape.PlayC.y + 6f); cam.rotation = Quaternion.Euler(90, 0, 0);
                yield return new WaitForSeconds(0.5f); yield return Shot("paisaje_27_de_arriba");
                cam.position = new Vector3(34f, 30f, -30f); cam.rotation = Quaternion.LookRotation(new Vector3(-12f, 0, 34f) - cam.position);
                yield return new WaitForSeconds(0.5f); yield return Shot("paisaje_28_vuelo");
                cam.SetParent(padre, false); cam.localPosition = Vector3.zero; cam.localRotation = Quaternion.identity;
                if (g.viewModel) g.viewModel.gameObject.SetActive(true);
            }
            Application.Quit();
        }

        // Vuelta 2: los árboles con el nivel de detalle de siempre y con uno y dos niveles más simples, desde tres lugares,
        // para elegir cuánto se pueden alivianar sin que se note. Con -autoshot-chacra-arboles C:/carpeta.
        IEnumerator ChacraArboles(Game g)
        {
            g.SetPaused(false);
            ChacraLlena(g);
            yield return new WaitForSeconds(1.5f);
            var veg = GameObject.Find("Vegetacion");
            var arboles = new List<MeshRenderer>(); var guardado = new List<float>();
            Transform cerca = null; float mejor = float.MaxValue;
            if (veg)
                foreach (Transform h in veg.transform)
                {
                    if (!(h.name.Contains("Tree") || h.name.Contains("Pine"))) continue;
                    foreach (var r in h.GetComponentsInChildren<MeshRenderer>()) { arboles.Add(r); guardado.Add(r.meshLodSelectionBias); }
                    float d = Vector2.Distance(new Vector2(h.position.x, h.position.z), new Vector2(-18f, 10f));
                    if (d < mejor) { mejor = d; cerca = h; }
                }
            Vector2 arbol = cerca ? new Vector2(cerca.position.x, cerca.position.z) : new Vector2(-20, 10);
            var vistas = new (string, Vector2, Vector2, float)[]
            {
                ("club", new Vector2(0, -5f), new Vector2(0, Corrales.ZFondo), 2.5f),
                ("a_9_m", arbol + (GroundShape.PlayC - arbol).normalized * 9f, arbol, 3.5f),
                ("a_20_m", arbol + (GroundShape.PlayC - arbol).normalized * 20f, arbol, 3.5f),
                ("borde", new Vector2(Corrales.Todo.xMax + 2.5f, Corrales.Todo.center.y), new Vector2(Corrales.Todo.xMax + 30f, Corrales.Todo.center.y + 6f), 4f),
            };
            foreach (var (nombre, desde, hacia, alto) in vistas)
            {
                ChacraMirar(g, desde, hacia, alto);
                yield return new WaitForSeconds(0.5f);
                for (int nivel = -1; nivel <= 3; nivel++)
                {
                    // -1 = como quedó en la escena; 0..3 = ese nivel de más para todos
                    for (int i = 0; i < arboles.Count; i++) arboles[i].meshLodSelectionBias = nivel < 0 ? guardado[i] : nivel;
                    yield return new WaitForSeconds(0.3f);
                    yield return Shot($"arboles_{nombre}_{(nivel < 0 ? "escena" : "mas_" + nivel)}");
                }
            }
            Application.Quit();
        }

        // Las entradas de los corrales (Entradas.cs). Con -autoshot-entradas C:/carpeta: cada una abierta y con el corral lleno,
        // los pizarrones, el camino con las banderas, desde adentro, y el corral 2 cerrado, abriéndose y abierto.
        IEnumerator ChacraEntradas(Game g)
        {
            g.SetPaused(false); ChacraLlena(g);
            yield return new WaitForSeconds(1.5f);
            IEnumerator Foto(string nombre, Vector2 desde, Vector2 hacia, float alto, float espera = 0.7f)
            {
                ChacraMirar(g, desde, hacia, alto);
                yield return new WaitForSeconds(espera); yield return Shot(nombre);
            }
            if (g.viewModel) g.viewModel.gameObject.SetActive(false);
            for (int c = 0; c < Razas.Count; c++)
            {
                var t = Corrales.Tranquera(c); float d = Corrales.HaciaCamino(c);
                yield return Foto($"ent_{c + 1}a_{Razas.Keys[c]}", t + new Vector2(d * 6.2f, -2.4f), t + new Vector2(0, -0.5f), 1.9f);
            }
            yield return Foto("ent_7_camino", new Vector2(0.3f, -3f), new Vector2(0.4f, 30f), 1.6f);
            yield return Foto("ent_7b_camino_medio", new Vector2(-0.4f, 72f), new Vector2(-1.4f, 84f), 2.2f);
            for (int c = 0; c < Razas.Count; c += 3)
            {
                var t = Corrales.Tranquera(c); float d = Corrales.HaciaCamino(c);
                yield return Foto($"ent_8_adentro_{c + 1}", t + new Vector2(-d * 5.5f, 0.65f), t, 1.9f);
            }
            // el corral 2 de cerrado a abierto, y el 3 todavía sin poder comprarse
            for (int c = 1; c < Razas.Count; c++) g.S.plantas[c] = 0;
            g.field.Sync(g.S, false); g.corrales?.Sync(g.S, false);
            var t1 = Corrales.Tranquera(1); float d1 = Corrales.HaciaCamino(1);
            yield return Foto("ent_9a_cerrada", t1 + new Vector2(d1 * 5.2f, -2.2f), t1 + new Vector2(0, -0.5f), 1.5f);
            yield return Foto("ent_9b_candado", t1 + new Vector2(d1 * 1.9f, -0.5f), t1, 0.7f);
            yield return Foto("ent_9c_pizarron", Corrales.Cartel(1) + Corrales.CartelFrente(1) * 1.7f, Corrales.Cartel(1), 1.15f);
            yield return Foto("ent_9d_sin_vender", Corrales.Cartel(2) + Corrales.CartelFrente(2) * 1.7f, Corrales.Cartel(2), 1.15f);
            ChacraMirar(g, t1 + new Vector2(d1 * 5.2f, -2.2f), t1 + new Vector2(0, -0.5f), 1.5f);
            yield return new WaitForSeconds(0.5f);
            g.Buy(Economy.KeyCorral(1));
            yield return new WaitForSeconds(0.8f);   // con la tarjeta de raza nueva abierta, el portón espera
            g.CloseNuevaRaza();
            yield return new WaitForSeconds(0.3f); yield return Shot("ent_9e_abriendo");
            yield return new WaitForSeconds(2.5f); yield return Shot("ent_9f_abierta");
            yield return Foto("ent_9g_pizarron_abierto", Corrales.Cartel(1) + Corrales.CartelFrente(1) * 1.7f, Corrales.Cartel(1), 1.15f);
            // caminando derecho por la entrada: no se traba con las hojas ni con los pilares
            ChacraMirar(g, t1 + new Vector2(d1 * 1.5f, 0.65f), t1 + new Vector2(-d1 * 6f, 0.65f), 1.2f);
            g.player.forzarPaso = new Vector2(0, 1);
            yield return new WaitForSeconds(1.4f);
            g.player.forzarPaso = Vector2.zero;
            var pp = g.player.transform.position;
            Debug.Log($"[Cosecha] Entradas: caminando derecho quedó en el corral {Corrales.En(new Vector2(pp.x, pp.z)) + 1} (tiene que dar 2)");
            // con el caño, la boca del otro lado del pórtico
            ChacraLlena(g); g.S.Give(Cano.Item); g.cano?.Sync(g.S, false, g.HopperPos);
            yield return new WaitForSeconds(1.5f);
            var t3 = Corrales.Tranquera(3); float d3 = Corrales.HaciaCamino(3);
            yield return Foto("ent_10_con_cano", t3 + new Vector2(d3 * 6.2f, 2.5f), t3 + new Vector2(0, 0.6f), 1.8f, 1.5f);
            if (g.viewModel) g.viewModel.gameObject.SetActive(true);
            yield return Foto("ent_11_jugando", Corrales.Tranquera(0) + new Vector2(2.4f, -5.2f), Corrales.Tranquera(0) + new Vector2(0, 0.5f), 1.6f);
            Application.Quit();
        }

        IEnumerator ChacraTour(Game g)
        {
            g.SetPaused(false);
            ChacraLlena(g);
            yield return new WaitForSeconds(1.5f);
            var todo = Corrales.Todo;
            // 1) desde el club: el camino y los seis corrales
            ChacraMirar(g, new Vector2(0, -5f), new Vector2(0, todo.yMax), 0.4f);
            yield return new WaitForSeconds(0.8f); yield return Shot("chacra_01_desde_el_club");
            // 2) en la tranquera del primero: el cartel y el corral lleno
            ChacraMirar(g, Corrales.Tranquera(0) + new Vector2(1.6f, -1.2f), Corrales.CentroDe(0), 0.8f);
            yield return new WaitForSeconds(0.6f); yield return Shot("chacra_02_corral_1");
            // 3) adentro de un corral, a la altura de las plantas
            ChacraMirar(g, Corrales.Planta(1, 3) + new Vector2(0.65f, 0.65f), Corrales.Planta(1, Corrales.Plantas - 4), 1.0f);
            yield return new WaitForSeconds(0.6f); yield return Shot("chacra_03_adentro");
            // 4) cada paso entre pares, mirando a lo ancho
            for (int p = 0; p < Corrales.Huecos; p++)
            {
                ChacraMirar(g, new Vector2(0, Corrales.ZHueco(p)), new Vector2(-14f, Corrales.ZHueco(p) + 0.5f), 1.0f);
                yield return new WaitForSeconds(0.6f); yield return Shot($"chacra_04_paso_{p + 1}");
            }
            // 5) el medio del camino, mirando al fondo y al club
            ChacraMirar(g, new Vector2(0, todo.center.y), Tolvas.Fondo, 1.0f);
            yield return new WaitForSeconds(0.6f); yield return Shot("chacra_05_al_fondo");
            ChacraMirar(g, new Vector2(0, todo.center.y), new Vector2(0, -9f), 1.0f);
            yield return new WaitForSeconds(0.6f); yield return Shot("chacra_06_al_club");
            // 6) la tolva del fondo y el borde del mapa detrás
            ChacraMirar(g, Tolvas.Fondo + new Vector2(2.2f, -4f), Tolvas.Fondo + new Vector2(0, 2f), 1.2f);
            yield return new WaitForSeconds(0.6f); yield return Shot("chacra_07_tolva_fondo");
            // 7) desde el fondo, toda la chacra hasta el club
            ChacraMirar(g, new Vector2(0, todo.yMax + 1.5f), new Vector2(0, -9f), 0.6f);
            yield return new WaitForSeconds(0.6f); yield return Shot("chacra_08_desde_el_fondo");
            // 8) los costados: del corral de afuera al borde
            ChacraMirar(g, new Vector2(todo.xMax + 2.5f, todo.center.y), new Vector2(todo.xMax + 30f, todo.center.y + 6f), 3f);
            yield return new WaitForSeconds(0.6f); yield return Shot("chacra_09_borde_este");
            ChacraMirar(g, new Vector2(todo.xMin - 2.5f, todo.yMin + 4f), new Vector2(todo.xMin - 30f, todo.yMin - 4f), 3f);
            yield return new WaitForSeconds(0.6f); yield return Shot("chacra_10_borde_oeste");
            // 9) el club y la trampilla: lo que no se movió
            ChacraMirar(g, new Vector2(1.5f, 0.2f), new Vector2(1.5f, -9f), 1.6f);
            yield return new WaitForSeconds(0.6f); yield return Shot("chacra_11_club");
            // 10) de arriba: la planta de la chacra entera
            {
                var cam = g.player.cam.transform; var padre = cam.parent;
                cam.SetParent(null, true);
                if (g.viewModel) g.viewModel.gameObject.SetActive(false);
                // el mapa entero de costado (el norte a la derecha), sin niebla y con todo el pasto, para mirar tamaños
                {
                    var c = g.player.cam; bool niebla = RenderSettings.fog; RenderSettings.fog = false; c.orthographic = true; c.orthographicSize = 72f; float lejos = c.farClipPlane; c.farClipPlane = 400f;
                    var capas = c.layerCullDistances; c.layerCullDistances = new float[32];
                    cam.position = new Vector3(0, 180f, (GroundShape.PlayC.y + GroundShape.Norte.y) / 2); cam.rotation = Quaternion.LookRotation(Vector3.down, Vector3.left);
                    yield return new WaitForSeconds(0.5f); yield return Shot("chacra_12_plano");
                    c.orthographic = false; c.farClipPlane = lejos; c.layerCullDistances = capas; RenderSettings.fog = niebla;
                }
                cam.position = new Vector3(-26f, 20f, -16f); cam.rotation = Quaternion.LookRotation(new Vector3(0, 0, todo.center.y) - cam.position);
                yield return new WaitForSeconds(0.5f); yield return Shot("chacra_13_vuelo");
                cam.SetParent(padre, false); cam.localPosition = Vector3.zero; cam.localRotation = Quaternion.identity;
                if (g.viewModel) g.viewModel.gameObject.SetActive(true);
            }
            // 11) el cartel de un corral a medio llenar: se compra de a dos surcos
            g.S.plantas[1] = Economy.PlantasNuevo; g.S.money = 500; g.field.Sync(g.S, false); g.corrales?.Sync(g.S, false);
            ChacraMirar(g, Corrales.Cartel(1) + Corrales.CartelFrente(1) * 1.5f, Corrales.Cartel(1), 1.1f);
            yield return new WaitForSeconds(0.8f); yield return Shot("chacra_14_cartel_surco");
            // 12) partida nueva: medio corral 1
            g.ResetGame(); g.S.tutoFuera = true; g.SetPaused(false);
            yield return new WaitForSeconds(0.5f);
            ChacraMirar(g, new Vector2(0.5f, -2.5f), Corrales.CentroDe(0), 0.5f);
            yield return new WaitForSeconds(0.8f); yield return Shot("chacra_15_partida_nueva");
            // 13) el panel de admin sobre la partida nueva: «Todo el juego» abre y llena los seis corrales del tamaño nuevo
            g.AdminTodoElJuego();
            yield return new WaitForSeconds(0.6f);
            int llenos = 0; foreach (var p in g.field.plants) if (p.root.gameObject.activeSelf) llenos++;
            Debug.Log($"[Cosecha] Chacra: admin «Todo el juego» → {llenos} plantas a la vista de {Razas.Count * Economy.PlantasMax} · guadaña {g.S.Has(Economy.Guadana)} · ciclón {g.S.Has(Economy.Ciclon)} · {Economy.BagName(g.Tool)} {Economy.Capacity(g.S)}");
            foreach (var p in g.field.plants) { p.g = 1; p.res = null; }
            ChacraMirar(g, new Vector2(0, Corrales.Arranque - 3f), new Vector2(0, Corrales.ZFondo), 0.6f);
            yield return new WaitForSeconds(0.8f); yield return Shot("chacra_16_admin_todo");
            Application.Quit();
        }

        // Vuelta 2: la guadaña y el ciclón con modelo propio (Herramientas.cs). Con -autoshot-herramientas C:/carpeta: las
        // dos en exhibición en el mostrador, cada una en la mano en primera persona (la guadaña en reposo y cortando, el
        // ciclón quieto y aspirando), las dos en tercera persona y el mostrador ya sin exhibición.
        IEnumerator ChacraHerramientas(Game g)
        {
            g.SetPaused(false);
            ChacraLlena(g);
            g.S.SetLv("tij", 0);
            void Solo(params string[] cosas)
            {
                foreach (var k in new[] { "tijeras", "podar", Economy.Guadana, "carret", "aspi", "boq", "moto", Economy.Ciclon, "carre" }) g.S.tools.Remove(k);
                foreach (var k in cosas) g.S.Give(k);
                g.viewModel?.SwitchTool(g.Tool);
                foreach (var p in g.field.plants) { p.g = 1; p.res = null; }
            }
            IEnumerator Foto(string nombre, Vector2 desde, Vector2 hacia, float alto, float espera = 0.7f)
            {
                ChacraMirar(g, desde, hacia, alto);
                yield return new WaitForSeconds(espera); yield return Shot(nombre);
            }
            yield return new WaitForSeconds(1.2f);
            var r = Corrales.Valla(0);
            Vector2 a = new Vector2(r.center.x, r.yMin + 1.6f), b = new Vector2(r.center.x, r.yMax);
            Vector2 muestra = Pueblo.Punto(Local.Ferreteria, -1.35f, 1.5f), deLejos = Pueblo.Punto(Local.Ferreteria, -0.8f, 4.8f), deCerca = Pueblo.Punto(Local.Ferreteria, -2.2f, 3.3f);

            // 1) sin comprar: las dos en exhibición en el mostrador
            Solo("tijeras", "podar", "carret");
            yield return Foto("herr_01_ferreteria", deLejos, muestra, 0.9f);
            yield return Foto("herr_02_ferreteria_cerca", deCerca, muestra, 0.8f);
            yield return Foto("herr_03_tijeras", a, b, 0.5f);

            // 2) la guadaña en la mano: quieta y a lo largo de un corte
            Solo("tijeras", "podar", Economy.Guadana, "carret");
            yield return Foto("herr_04_guadana", a, b, 0.5f);
            yield return Foto("herr_05_guadana_mirando_arriba", a, b, 2.2f);
            var hh = FindAnyObjectByType<Herramientas>();
            if (hh)
            {
                float era = hh.mezcla;
                foreach (var m in new[] { 0f, 0.5f, 0.75f, 1f }) { hh.mezcla = m; yield return Foto($"herr_05_pose_{m * 100:000}", a, b, 0.5f, 0.4f); }
                hh.mezcla = era;
            }
            ChacraMirar(g, a, b, 0.5f);
            g.forzarAspirar = true;
            for (int i = 1; i <= 6; i++)
            {
                float t = 0; while (t < 0.07f) { if (g.Paused) g.SetPaused(false); yield return null; t += Time.deltaTime; }
                yield return Shot($"herr_06_guadana_corte_{i}");
            }
            g.forzarAspirar = false;
            yield return new WaitForSeconds(1f);

            // 3) la aspiradora común y el ciclón
            Solo("tijeras", "aspi", "boq", "moto", "carre");
            yield return Foto("herr_07_aspiradora", a, b, 0.5f);
            Solo("tijeras", "aspi", "boq", "moto", Economy.Ciclon, "carre");
            yield return Foto("herr_08_ciclon", a, b, 0.5f);
            yield return Foto("herr_09_ciclon_mirando_arriba", a, b, 2.2f);
            ChacraMirar(g, a, b, 0.5f);
            g.forzarAspirar = true; yield return new WaitForSeconds(0.35f); yield return Shot("herr_10_ciclon_aspirando"); g.forzarAspirar = false;
            yield return new WaitForSeconds(0.8f);

            // 4) en tercera persona
            g.CambiarVista();
            yield return new WaitForSeconds(0.8f);
            yield return Foto("herr_11_tercera_ciclon", new Vector2(0.3f, 6f), new Vector2(0, 16f), 0.6f);
            yield return Foto("herr_12_tercera_ciclon_de_costado", new Vector2(0.3f, 6f), new Vector2(8f, 6.5f), 0.6f);
            Solo("tijeras", "podar", Economy.Guadana, "carret");
            yield return Foto("herr_13_tercera_guadana", new Vector2(0.3f, 6f), new Vector2(0, 16f), 0.6f);
            yield return Foto("herr_14_tercera_guadana_de_costado", new Vector2(0.3f, 6f), new Vector2(8f, 6.5f), 0.6f);
            if (g.EnTercera) g.CambiarVista();

            // 5) el mostrador con las dos compradas: ya no están en exhibición
            Solo("tijeras", "podar", Economy.Guadana, "carret", "aspi", "boq", "moto", Economy.Ciclon, "carre");
            yield return Foto("herr_15_ferreteria_comprado", deLejos, muestra, 0.9f);
            // 6) tierra curtida y el llamado a la cuadrilla (tanda 3)
            g.AdminTodoElJuego();
            g.AdminCurtir(false);
            float antes = Economy.ValorCogollo(g.S, 0);
            g.AdminCurtir(true); g.AdminCurtir(true);
            Debug.Log($"[Cosecha] Curtido: raza 0 de ${antes:0.##} a ${Economy.ValorCogollo(g.S, 0):0.##} con nivel {Barrido.CurtidoNivel(g.S, 0)} · {Barrido.CurtidoTexto(g.S, 0)} · {Admin.CurtidoResumen(g.S)}");
            g.ToggleAdmin();
            yield return new WaitForSeconds(0.8f); yield return Shot("herr_16_admin");
            g.hud.AdminBajar(520); yield return new WaitForSeconds(0.4f); yield return Shot("herr_16_admin_b");
            g.hud.AdminBajar(1040); yield return new WaitForSeconds(0.4f); yield return Shot("herr_16_admin_c");
            g.hud.AdminBajar(1560); yield return new WaitForSeconds(0.4f); yield return Shot("herr_16_admin_d");
            g.ToggleAdmin();
            yield return new WaitForSeconds(0.4f);
            var r1 = Corrales.Valla(1);
            ChacraMirar(g, new Vector2(r1.center.x, r1.yMin + 1.2f), new Vector2(r1.center.x, r1.yMax), 0.6f);
            yield return new WaitForSeconds(0.3f);
            string zonasAntes = ""; for (int i = 0; i < Peones.Cuantos(g.S); i++) zonasAntes += g.ZonaPeon(i) + " ";
            g.LlamarCuadrilla();
            yield return new WaitForSeconds(0.7f); yield return Shot("herr_17_llamado");
            string zonas = ""; for (int i = 0; i < Peones.Cuantos(g.S); i++) zonas += g.ZonaPeon(i) + " ";
            Debug.Log($"[Cosecha] Llamado: corral {g.LlamadoCorral} · quedan {g.LlamadoQueda:0} s · espera {g.LlamadoEspera:0} s · zonas antes [{zonasAntes.Trim()}] ahora [{zonas.Trim()}]");
            g.LlamarCuadrilla();   // de nuevo: tiene que decir que ya están
            yield return new WaitForSeconds(9f);
            yield return Shot("herr_18_llamado_llegan");
            ChacraMirar(g, new Vector2(r1.xMin + 0.6f, r1.yMin + 0.6f), r1.center, 0.8f);
            yield return new WaitForSeconds(5f); yield return Shot("herr_19_llamado_trabajan");

            var h = FindAnyObjectByType<Herramientas>();
            Debug.Log($"[Cosecha] Herramientas: componente {(h ? "sí" : "no")} · guadaña {(h && h.guadana ? h.guadana.gameObject.activeInHierarchy.ToString() : "-")} · kit {(h && h.kit != null && h.kit.Length > 0 && h.kit[0] ? h.kit[0].activeInHierarchy.ToString() : "-")}");
            Application.Quit();
        }
    }
}
