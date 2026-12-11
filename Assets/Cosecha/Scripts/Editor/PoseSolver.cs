// Poses del porro resueltas por geometría, no a ojo. Tres pasos, en orden:
//  1) Pinza: giros del pulgar y del índice hasta que las yemas queden enfrentadas, a un porro de distancia,
//     y el porro (que sale de la pinza hacia afuera de la mano) no toque ningún dedo ni la palma.
//  2) Mano: el giro mínimo de la mano en reposo para que el porro apunte adelante, a la izquierda y un poco arriba.
//  3) Boca: la pose de pitar, con el filtro en los labios y la brasa hacia adelante, apenas a la vista abajo.
// Guarda todo en la escena y lo deja en el log listo para copiar a los valores por defecto de ViewModel.
// Batch: -executeMethod Cosecha.EditorTools.PoseSolver.Todo -quit
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Cosecha.EditorTools
{
    public static class PoseSolver
    {
        // Espacio de la cámara. El cuadro de la cámara de la mano (58°, 16:9) a z metros va de ±0,55 z en y y ±0,98 z en x.
        static readonly Vector3 EjeMano = new Vector3(-0.55f, 0.30f, 0.78f).normalized;    // en reposo: se lee entero
        static readonly Vector3 PinzaVista = new Vector3(0.17f, -0.11f, 0.33f);              // dónde se ve la pinza en reposo
        static readonly Vector3 Filtro = new Vector3(0.0f, -0.11f, 0.15f);                // los labios (un poco adelante, para que se vea)
        static readonly Vector3 EjeBoca = new Vector3(-0.62f, 0.22f, 0.75f).normalized;     // brasa adelante, apenas a la izquierda

        const float RadioPorro = 0.005f, Diametro = 0.0098f;   // con pinzaAtras = 0,003 el filtro no asoma del otro lado del índice

        public static void Todo()
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            var vm = Object.FindAnyObjectByType<ViewModel>();
            if (!vm) { Debug.LogError("[Cosecha] PoseSolver: no hay ViewModel"); return; }
            vm.PreviewPose(ToolKind.Mano);
            Pinza(vm);
            Mano(vm);
            Boca(vm);
            vm.PreviewPose(ToolKind.Mano);
            EditorUtility.SetDirty(vm);
            EditorSceneManager.SaveScene(vm.gameObject.scene);
            var sb = new System.Text.StringBuilder("[Cosecha] PoseSolver valores para ViewModel:\n");
            sb.Append("pinzaEuler = { ");
            foreach (var e in vm.pinzaEuler) sb.Append(V(e)).Append(", ");
            sb.Append("}\nmanoPorroEuler = ").Append(V(vm.manoPorroEuler)).Append("\nmanoPorroOffset = ").Append(V3(vm.manoPorroOffset));
            sb.Append("\nbocaPunto = ").Append(V3(vm.bocaPunto)).Append("\nbocaEuler = ").Append(V(vm.bocaEuler));
            Debug.Log(sb.ToString());
        }

        static string V3(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "new Vector3({0:0.####}f, {1:0.####}f, {2:0.####}f)", v.x, v.y, v.z);
        static string V(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "new Vector3({0:0.##}f, {1:0.##}f, {2:0.##}f)", v.x, v.y, v.z);

        // ───────── 1) pinza ─────────
        // v: Thumb1 (x,y,z), Thumb2 flexión, Thumb3 flexión, Index1 (flexión, y, z), Index2, Index3.
        static void Pinza(ViewModel vm)
        {
            vm.ApplyCurl(0.45f);
            float s = vm.EscalaMano;
            var hand = PlantField.FindDeep(vm.arm, "Hand");
            float[] lo = { -70, -70, -70, -5, -5, -5, -25, -25, -5, -5 };
            float[] hi = { 70, 70, 70, 80, 80, 95, 25, 25, 100, 90 };

            float Costo(float[] v, bool log = false)
            {
                Aplicar(vm, v);
                if (!vm.Yema(0, out var pT, out var nT) || !vm.Yema(1, out var pI, out var nI) || !vm.PorroEn(out var pf, out var rot)) return 1e9f;
                float d = Vector3.Distance(pT, pI);
                Vector3 linea = (pI - pT) / Mathf.Max(1e-6f, d);
                float cDist = Sq((d - Diametro * s) / (0.0015f * s));
                float cFrente = Sq(Mathf.Max(0, 0.75f - Vector3.Dot(nT, linea))) + Sq(Mathf.Max(0, 0.75f - Vector3.Dot(nI, -linea)));
                // el porro, desde 1,2 cm pasada la pinza hasta la punta, lejos de todos los dedos y de la palma
                Vector3 eje = rot * Vector3.up, pin = (pT + pI) * 0.5f;
                float cToca = 0;
                foreach (var (a, b, r) in Segmentos(vm, hand, s))
                    for (float t = 0.012f; t <= 0.09f; t += 0.006f)
                    {
                        float dd = DistSeg(pin + eje * t * s, a, b);
                        cToca += Sq(Mathf.Max(0, (r + RadioPorro) * s - dd) / (0.002f * s));
                    }
                // y los otros dedos tampoco se meten en la pinza
                for (int f = 2; f < 5; f++)
                    if (vm.Yema(f, out var py, out _)) cToca += Sq(Mathf.Max(0, 0.018f * s - Vector3.Distance(py, pin)) / (0.003f * s));
                // pinza en la punta de los dedos, lejos de la palma: la mano hace una «O», no un puño
                var m1 = vm.Dedo(2, 0);
                float cO = hand && m1 ? Sq(Mathf.Max(0, 0.060f * s - Vector3.Distance(pin, Vector3.Lerp(hand.position, m1.position, 0.6f))) / (0.004f * s)) : 0;
                cO += Mathf.Max(0, v[5] + v[8] + v[9] - 130) * 0.05f;
                float cNatural = 0;
                for (int i = 0; i < v.Length; i++) cNatural += Mathf.Abs(v[i]) * (i < 3 ? 0.004f : 0.002f);
                float c = cDist * 4 + cFrente * 30 + cToca * 2 + cO * 2 + cNatural;
                if (log) Debug.Log($"[Cosecha] Pinza: separación {d / s * 1000:0.0} mm, pulgar·línea {Vector3.Dot(nT, linea):0.00}, índice·línea {Vector3.Dot(nI, -linea):0.00}, choque {cToca:0.000}, O {cO:0.000}, costo {c:0.000}");
                return c;
            }

            var rnd = new System.Random(7);
            float[] best = new float[10]; float bc = Costo(best);
            var cand = new float[10];
            for (int it = 0; it < 6000; it++)
            {
                for (int i = 0; i < 10; i++) cand[i] = Mathf.Lerp(lo[i], hi[i], (float)rnd.NextDouble());
                float c = Costo(cand);
                if (c < bc) { bc = c; System.Array.Copy(cand, best, 10); }
            }
            for (float paso = 8; paso >= 0.5f; paso *= 0.5f)
            {
                bool mejoro = true;
                while (mejoro)
                {
                    mejoro = false;
                    for (int i = 0; i < 10; i++)
                        foreach (float sg in new[] { -1f, 1f })
                        {
                            System.Array.Copy(best, cand, 10);
                            cand[i] = Mathf.Clamp(cand[i] + sg * paso, lo[i], hi[i]);
                            float c = Costo(cand);
                            if (c < bc - 1e-6f) { bc = c; System.Array.Copy(cand, best, 10); mejoro = true; }
                        }
                }
            }
            Costo(best, true);
            Aplicar(vm, best);
        }

        static void Aplicar(ViewModel vm, float[] v)
        {
            Vector3 F(float a) => Quaternion.AngleAxis(a, vm.fingerAxis).eulerAngles;
            vm.pinzaEuler = new[]
            {
                new Vector3(v[0], v[1], v[2]), F(v[3]), F(v[4]),
                (Quaternion.AngleAxis(v[5], vm.fingerAxis) * Quaternion.Euler(0, v[6], v[7])).eulerAngles, F(v[8]), F(v[9]),
            };
            vm.ApplyPinza(1);
        }

        // Huesos como cápsulas: cada falange hasta la siguiente (la distal hasta la yema) y la palma.
        static IEnumerable<(Vector3, Vector3, float)> Segmentos(ViewModel vm, Transform hand, float s)
        {
            float[] r = { 0.0125f, 0.0105f, 0.0108f, 0.0103f, 0.0093f };
            for (int f = 0; f < 5; f++)
            {
                for (int j = 0; j < 2; j++)
                {
                    var a = vm.Dedo(f, j); var b = vm.Dedo(f, j + 1);
                    if (a && b) yield return (a.position, b.position, r[f]);
                }
                var d = vm.Dedo(f, 2);
                if (d && vm.Yema(f, out var y, out var n)) yield return (d.position, y - n * r[f] * s * 0.85f, r[f]);
            }
            var i1 = vm.Dedo(1, 0); var m1 = vm.Dedo(2, 0); var p1 = vm.Dedo(4, 0);
            if (hand && m1) yield return (hand.position, m1.position, 0.022f);
            if (i1 && p1) yield return (i1.position, p1.position, 0.013f);
        }

        // ───────── 2) mano en reposo ─────────
        static void Mano(ViewModel vm)
        {
            var cam = vm.transform.parent;
            var baseEul = vm.handPose.euler;
            float Costo(Vector3 e)
            {
                vm.transform.localRotation = Quaternion.Euler(baseEul + e);
                if (!vm.PorroEn(out var pf, out var rot)) return 1e9f;
                var eje = cam.InverseTransformDirection(rot * Vector3.up);
                float err = Vector3.Angle(eje, EjeMano);
                float giro = Quaternion.Angle(Quaternion.Euler(baseEul), Quaternion.Euler(baseEul + e));
                // la mano se corre para que la pinza quede en PinzaVista; filtro y brasa adentro del cuadro
                Vector3 corr = PinzaVista - cam.InverseTransformPoint(PuntoPinza(vm));
                Vector3 a = cam.InverseTransformPoint(pf) + corr, b = cam.InverseTransformPoint(pf + rot * Vector3.up * 0.096f * vm.EscalaMano) + corr;
                float fuera = FueraDeCuadro(a, 0.92f) + FueraDeCuadro(b, 0.85f);
                return err + giro * 0.25f + fuera * 300;
            }
            vm.manoPorroEuler = Buscar(Costo, 60);
            vm.transform.localRotation = Quaternion.Euler(baseEul + vm.manoPorroEuler);
            // la raíz cuelga de la cámara: correrla en espacio cámara corre todo igual
            vm.manoPorroOffset = PinzaVista - cam.InverseTransformPoint(PuntoPinza(vm));
            vm.PorroEn(out _, out var r);
            Debug.Log($"[Cosecha] PoseSolver mano: offset={vm.manoPorroOffset.ToString("F3")} euler={vm.manoPorroEuler} error={Vector3.Angle(cam.InverseTransformDirection(r * Vector3.up), EjeMano):0.0}°");
            vm.transform.localRotation = Quaternion.Euler(baseEul);
        }

        static Vector3 PuntoPinza(ViewModel vm) => vm.Yema(0, out var a, out _) && vm.Yema(1, out var b, out _) ? (a + b) * 0.5f : vm.transform.position;

        static float FueraDeCuadro(Vector3 p, float margen)
        {
            if (p.z < 0.02f) return 1;
            float x = Mathf.Abs(p.x) / (0.98f * p.z), y = Mathf.Abs(p.y) / (0.55f * p.z);
            return Mathf.Max(0, x - margen) + Mathf.Max(0, y - margen);
        }

        // ───────── 3) boca ─────────
        static void Boca(ViewModel vm)
        {
            var cam = vm.transform.parent;
            var baseEul = vm.handPose.euler;
            var mano = PlantField.FindDeep(vm.arm, "Hand");
            float Costo(Vector3 e)
            {
                vm.transform.localRotation = Quaternion.Euler(baseEul + e);
                if (!vm.PorroEn(out var pos, out var rot)) return 1e9f;
                var eje = cam.InverseTransformDirection(rot * Vector3.up);
                var filtroCam = cam.InverseTransformPoint(pos);
                float err = Vector3.Angle(eje, EjeBoca);
                float giro = Quaternion.Angle(Quaternion.Euler(baseEul), Quaternion.Euler(baseEul + e));
                float mal = 0;
                if (mano)
                {
                    // la muñeca, ya corrida a la boca, abajo y a la derecha; el antebrazo baja hacia el borde de abajo
                    var w = cam.InverseTransformPoint(mano.position) + (Filtro - filtroCam);
                    mal = Mathf.Max(0, w.y + 0.11f) + Mathf.Max(0, 0.025f - w.x) + Mathf.Max(0, 0.03f - w.z);
                    if (mano.parent)
                    {
                        var codo = (cam.InverseTransformPoint(mano.parent.position) - cam.InverseTransformPoint(mano.position)).normalized;
                        mal += Mathf.Max(0, codo.y + 0.55f) * 0.3f + Mathf.Max(0, -codo.x) * 0.1f;
                    }
                }
                // con el filtro en los labios, los dedos van abajo (no tapan) y la brasa queda en cuadro
                Vector3 corr = Filtro - filtroCam;
                float tapa = 0;
                for (int f = 0; f < 5; f++)
                    for (int j = 0; j < 3; j++)
                    {
                        var d = vm.Dedo(f, j); if (!d) continue;
                        var p = cam.InverseTransformPoint(d.position) + corr + Vector3.up * 0.013f * vm.EscalaMano;   // + el grosor del dedo
                        if (p.z > 0.02f) tapa += Mathf.Max(0, p.y / (0.55f * p.z) + 0.82f);
                    }
                var tip = cam.InverseTransformPoint(pos + rot * Vector3.up * 0.096f * vm.EscalaMano) + corr;
                float fuera = FueraDeCuadro(tip, 0.85f);
                return err + giro * 0.1f + mal * 400 + tapa * 60 + fuera * 200;
            }
            vm.bocaEuler = Buscar(Costo, 180); vm.bocaPunto = Filtro;
            vm.transform.localRotation = Quaternion.Euler(baseEul + vm.bocaEuler);
            vm.PorroEn(out _, out var r);
            Debug.Log($"[Cosecha] PoseSolver boca: euler={vm.bocaEuler} error={Vector3.Angle(cam.InverseTransformDirection(r * Vector3.up), EjeBoca):0.0}°");
            vm.transform.localRotation = Quaternion.Euler(baseEul);
        }

        // Grilla gruesa y después refinamiento local.
        static Vector3 Buscar(System.Func<Vector3, float> costo, int rango)
        {
            Vector3 mejor = Vector3.zero; float best = costo(mejor);
            int py = rango >= 180 ? 10 : 6, pz = rango >= 180 ? 15 : 6;
            for (int y = -rango; y <= rango; y += py)
                for (int x = -90; x <= 90; x += 10)
                    for (int z = -rango; z <= rango; z += pz)
                    {
                        var e = new Vector3(x, y, z); float p = costo(e);
                        if (p < best) { best = p; mejor = e; }
                    }
            for (int paso = 4; paso >= 1; paso /= 2)
            {
                var c = mejor;
                for (int dx = -3; dx <= 3; dx++) for (int dy = -3; dy <= 3; dy++) for (int dz = -3; dz <= 3; dz++)
                        {
                            var e = c + new Vector3(dx, dy, dz) * paso; float p = costo(e);
                            if (p < best) { best = p; mejor = e; }
                        }
            }
            return mejor;
        }

        static float Sq(float x) => x * x;
        static float DistSeg(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-9f, ab.sqrMagnitude));
            return Vector3.Distance(p, a + ab * t);
        }
    }
}
