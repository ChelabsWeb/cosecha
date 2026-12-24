// Capturas de la escena desde poses fijas (batch): -executeMethod Cosecha.EditorTools.CaptureTool.CaptureBatch
// Argumentos opcionales: -shots inicio,campo  -out C:/ruta  -w 1600 -h 900
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Cosecha.EditorTools
{
    public static class CaptureTool
    {
        public struct Shot { public string name; public Vector3 pos; public float yaw, pitch; public bool hand; public float fov; public ToolKind tool; public bool dbg; public Vector3 dbgEuler, dbgFocus; public float porro; }

        public static readonly Shot[] Shots =
        {
            new Shot { name = "inicio", pos = new Vector3(4.2f, 1.65f, -3.2f), yaw = -20.6f, pitch = 10f, hand = true, fov = 70 },
            new Shot { name = "surco", pos = new Vector3(-7.8f, 1.65f, 6.85f), yaw = 88f, pitch = 12f, hand = true, fov = 70 },
            new Shot { name = "club", pos = new Vector3(1.5f, 1.65f, 0.5f), yaw = 188f, pitch = 2f, hand = false, fov = 70 },
            new Shot { name = "raza_zorrino", pos = new Vector3(-5.85f, 1.85f, 0.0f), yaw = 0f, pitch = 12f, hand = false, fov = 26 },
            new Shot { name = "raza_gasolina", pos = new Vector3(-3.25f, 1.85f, 0.0f), yaw = 0f, pitch = 12f, hand = false, fov = 26 },
            new Shot { name = "raza_mandarina", pos = new Vector3(-0.65f, 1.85f, 0.0f), yaw = 0f, pitch = 12f, hand = false, fov = 26 },
            new Shot { name = "raza_frutilla", pos = new Vector3(1.95f, 1.85f, 0.0f), yaw = 0f, pitch = 12f, hand = false, fov = 26 },
            new Shot { name = "raza_abuelo", pos = new Vector3(4.55f, 1.85f, 0.0f), yaw = 0f, pitch = 12f, hand = false, fov = 26 },
            new Shot { name = "raza_mono", pos = new Vector3(7.15f, 1.85f, 0.0f), yaw = 0f, pitch = 12f, hand = false, fov = 26 },
            new Shot { name = "razas", pos = new Vector3(0f, 3.4f, -1.6f), yaw = 0f, pitch = 24f, hand = false, fov = 70 },
            new Shot { name = "razas_sol", pos = new Vector3(0f, 3.4f, 15.6f), yaw = 180f, pitch = 24f, hand = false, fov = 70 },
            new Shot { name = "cerca", pos = new Vector3(0.6f, 1.65f, 3.4f), yaw = 8f, pitch = 32f, hand = true, fov = 70 },
            new Shot { name = "gordo", pos = new Vector3(0.6f, 1.65f, -5.6f), yaw = 184f, pitch = 3f, hand = false, fov = 70 },
            new Shot { name = "gordo_cerca", pos = new Vector3(0.3f, 1.65f, -7.4f), yaw = 182f, pitch = 6f, hand = false, fov = 60 },
            new Shot { name = "vallas", pos = new Vector3(0f, 7.5f, -4.5f), yaw = 0f, pitch = 30f, hand = false, fov = 70 },
            new Shot { name = "vallas_par1", pos = new Vector3(0f, 1.7f, -1.2f), yaw = 0f, pitch = 6f, hand = false, fov = 70 },
            new Shot { name = "vallas_par2", pos = new Vector3(0f, 1.7f, 6.6f), yaw = 0f, pitch = 6f, hand = false, fov = 70 },
            new Shot { name = "vallas_par3", pos = new Vector3(0f, 1.7f, 14.5f), yaw = 0f, pitch = 6f, hand = false, fov = 70 },
            new Shot { name = "panorama", pos = new Vector3(38f, 34f, 52f), yaw = 216f, pitch = 34f, hand = false, fov = 60 },
            // el banco de la aspiradora rota (AspiRota.cs): de frente bajo y de costado
            new Shot { name = "aspi_banco", pos = new Vector3(4.45f, 1.05f, -5.9f), yaw = 189f, pitch = 16f, hand = false, fov = 50 },
            new Shot { name = "aspi_lado", pos = new Vector3(3.0f, 1.15f, -6.6f), yaw = 118f, pitch = 20f, hand = false, fov = 50 },
            new Shot { name = "contraluz", pos = new Vector3(-3f, 1.65f, -4f), yaw = 32f, pitch = 6f, hand = false, fov = 70 },
            new Shot { name = "fpv_mano", pos = new Vector3(-7.8f, 1.65f, 6.85f), yaw = 88f, pitch = 14f, hand = true, fov = 70, tool = ToolKind.Mano },
            new Shot { name = "fpv_tijeras", pos = new Vector3(-7.8f, 1.65f, 6.85f), yaw = 88f, pitch = 14f, hand = true, fov = 70, tool = ToolKind.Tijeras },
            // control del agarre: la primera persona girada delante de la cámara (sin escena de fondo útil)
            new Shot { name = "dbg_asp_lado", pos = new Vector3(0, 60, 0), yaw = 0, pitch = 0, hand = true, fov = 70, tool = ToolKind.Aspiradora, dbg = true, dbgEuler = new Vector3(0, -90, 0), dbgFocus = new Vector3(0.23f, -0.215f, 0.47f) },
            new Shot { name = "dbg_asp_arriba", pos = new Vector3(0, 60, 0), yaw = 0, pitch = 0, hand = true, fov = 70, tool = ToolKind.Aspiradora, dbg = true, dbgEuler = new Vector3(-90, 0, 0), dbgFocus = new Vector3(0.23f, -0.215f, 0.47f) },
            new Shot { name = "dbg_tij_lado", pos = new Vector3(0, 60, 0), yaw = 0, pitch = 0, hand = true, fov = 70, tool = ToolKind.Tijeras, dbg = true, dbgEuler = new Vector3(0, -90, 0), dbgFocus = new Vector3(0.19f, -0.17f, 0.37f) },
            new Shot { name = "dbg_mano_lado", pos = new Vector3(0, 60, 0), yaw = 0, pitch = 0, hand = true, fov = 70, tool = ToolKind.Mano, dbg = true, dbgEuler = new Vector3(0, -90, 0), dbgFocus = new Vector3(0.2f, -0.17f, 0.38f) },
            // el porro: en la mano (porro = 0,01), a medio camino y en la boca (porro = boca + 0,01)
            new Shot { name = "porro_mano", pos = new Vector3(-7.8f, 1.65f, 6.85f), yaw = 88f, pitch = 14f, hand = true, fov = 58, porro = 0.01f },
            new Shot { name = "porro_sube", pos = new Vector3(-7.8f, 1.65f, 6.85f), yaw = 88f, pitch = 14f, hand = true, fov = 58, porro = 0.51f },
            new Shot { name = "porro_boca", pos = new Vector3(-7.8f, 1.65f, 6.85f), yaw = 88f, pitch = 14f, hand = true, fov = 58, porro = 1.01f },
            new Shot { name = "dbg_pinza_lado", pos = new Vector3(0, 60, 0), yaw = 0, pitch = 0, hand = true, fov = 30, dbg = true, dbgEuler = new Vector3(0, -90, 0), porro = 0.01f },
            new Shot { name = "dbg_pinza_frente", pos = new Vector3(0, 60, 0), yaw = 0, pitch = 0, hand = true, fov = 30, dbg = true, dbgEuler = new Vector3(0, 180, 0), porro = 0.01f },
            new Shot { name = "dbg_pinza_arriba", pos = new Vector3(0, 60, 0), yaw = 0, pitch = 0, hand = true, fov = 30, dbg = true, dbgEuler = new Vector3(-90, 0, 0), porro = 0.01f },
            new Shot { name = "fpv_aspiradora", pos = new Vector3(-7.8f, 1.65f, 6.85f), yaw = 88f, pitch = 14f, hand = true, fov = 70, tool = ToolKind.Aspiradora },
        };

        [MenuItem("Cosecha/Capturas")]
        public static void CaptureMenu() => Capture(null, Path.GetFullPath("Capturas"), 1600, 900);

        public static void CaptureBatch()
        {
            try
            {
                var args = Environment.GetCommandLineArgs();
                string Arg(string k, string d) { int i = Array.IndexOf(args, k); return i >= 0 && i + 1 < args.Length ? args[i + 1] : d; }
                var only = Arg("-shots", null);
                Capture(only?.Split(','), Arg("-out", Path.GetFullPath("Capturas")), int.Parse(Arg("-w", "1600")), int.Parse(Arg("-h", "900")));
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        public static void Capture(string[] only, string outDir, int w, int h)
        {
            Directory.CreateDirectory(outDir);
            var scene = EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            var mainCam = GameObject.Find("Jugador/Cabeza/Camara")?.GetComponent<Camera>();
            var head = GameObject.Find("Jugador/Cabeza")?.transform;
            var amb = UnityEngine.Object.FindFirstObjectByType<Cosecha.AmbientSetup>(); amb?.Apply();
            var wind = UnityEngine.Object.FindFirstObjectByType<Cosecha.CosechaWind>();
            Shader.SetGlobalVector("_CosechaWind", new Vector4(0.8f, 0.6f, 1f, 3.7f));
            Shader.SetGlobalVector("_CosechaPlayer", new Vector4(0, -100, 0, 0.9f));

            foreach (var s in Shots)
            {
                if (only != null && Array.IndexOf(only, s.name) < 0) continue;
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
                head.position = s.pos;
                head.rotation = Quaternion.Euler(s.pitch, s.yaw, 0);
                int mask = mainCam.cullingMask;
                var vm = head.GetComponentInChildren<Cosecha.ViewModel>(true);
                if (vm && vm.porro) vm.porro.gameObject.SetActive(false);
                if (vm) { vm.gameObject.SetActive(s.hand); if (s.hand) vm.PreviewPose(s.tool); }
                if (vm && s.hand && s.porro > 0) vm.PreviewPorro(s.porro - 0.01f);
                if (vm && s.dbg)
                {
                    var foco = s.dbgFocus;
                    if (s.porro > 0 && vm.Yema(0, out var pT, out _) && vm.Yema(1, out var pI, out _))
                        foco = vm.transform.localPosition + vm.transform.localRotation * Vector3.Scale(vm.transform.localScale, vm.transform.InverseTransformPoint((pT + pI) * 0.5f));
                    var q0 = Quaternion.Inverse(vm.transform.localRotation);
                    var q = Quaternion.Euler(s.dbgEuler);
                    // gira la mano entera alrededor de la pinza (la pose relativa no cambia)
                    var local = q0 * (foco - vm.transform.localPosition);
                    vm.transform.localRotation = q * vm.transform.localRotation;
                    vm.transform.localPosition = new Vector3(0, 0, 0.2f) - vm.transform.localRotation * local;
                    if (s.porro > 0) vm.PreviewPorro(-1);
                }
                float fov = mainCam.fieldOfView; mainCam.fieldOfView = s.fov;
                mainCam.targetTexture = rt;
                var req = new RenderPipeline.StandardRequest { destination = rt };
                if (RenderPipeline.SupportsRenderRequest(mainCam, req)) RenderPipeline.SubmitRenderRequest(mainCam, req);
                else mainCam.Render();
                mainCam.targetTexture = null; mainCam.cullingMask = mask; mainCam.fieldOfView = fov;
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
                RenderTexture.active = prev;
                string file = Path.Combine(outDir, s.name + ".png");
                File.WriteAllBytes(file, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex); rt.Release();
                Debug.Log("[Cosecha] Captura " + file);
            }
        }
    }
}
