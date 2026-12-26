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
                string modo = args[i] == "-autoshot-chacra-perf" ? "perf" : args[i] == "-autoshot-chacra" ? "tour" : args[i] == "-autoshot-barrido" ? "barrido" : null;
                if (modo == null) continue;
                GameState.NoSave = true; Opciones.Actual = new Opciones(); Application.runInBackground = true;
                var a = new GameObject("AutoShot").AddComponent<AutoShot>();
                a.dir = i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
                a.chacra = modo;
            }
        }

        IEnumerator RecorrerChacraModo(Game g)
        {
            System.IO.Directory.CreateDirectory(dir);
            if (chacra == "tour") return ChacraTour(g);
            if (chacra == "barrido") return ChacraBarrido(g);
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
                float Lejos(Transform h) => Vector2.Distance(new Vector2(h.position.x, h.position.z), GroundShape.PlayC);
                bool Arbol(Transform h) => h.name.Contains("Tree") || h.name.Contains("Pine");
                yield return SinLos("árboles", Arbol);
                yield return SinLos("árboles de adentro", h => Arbol(h) && Lejos(h) < GroundShape.PlayR + 2);
                yield return SinLos("árboles de afuera", h => Arbol(h) && Lejos(h) >= GroundShape.PlayR + 2);
                yield return SinLos("lo que no es árbol", h => !Arbol(h));
            }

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
            for (int p = 0; p < Corrales.Pares - 1; p++)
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
                cam.position = new Vector3(0, 62f, todo.center.y - 4f); cam.rotation = Quaternion.Euler(90, 0, 0);
                if (g.viewModel) g.viewModel.gameObject.SetActive(false);
                yield return new WaitForSeconds(0.5f); yield return Shot("chacra_12_de_arriba");
                cam.position = new Vector3(-26f, 20f, -16f); cam.rotation = Quaternion.LookRotation(new Vector3(0, 0, todo.center.y) - cam.position);
                yield return new WaitForSeconds(0.5f); yield return Shot("chacra_13_vuelo");
                cam.SetParent(padre, false); cam.localPosition = Vector3.zero; cam.localRotation = Quaternion.identity;
                if (g.viewModel) g.viewModel.gameObject.SetActive(true);
            }
            // 11) el cartel de un corral a medio llenar: se compra de a un surco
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
    }
}
