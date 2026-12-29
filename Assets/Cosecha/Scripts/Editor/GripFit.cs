// Agarre en primera persona resuelto por geometría, no a ojo.
// 1) Cada herramienta se ubica en la pantalla (posición del mango y orientación) en el espacio de la cámara.
// 2) Del brazo se mide el marco de la palma (huesos Hand, Middle1, Index1, Pinky1 y hacia dónde cierran los dedos).
// 3) Se calcula la pose del brazo que pone el centro de la empuñadura de la palma sobre el mango,
//    con la misma fórmula que usó manos.py (grip_axis): 7 cm desde la muñeca, 3,4 cm hacia la palma, eje a 22°.
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha.EditorTools
{
    public static class GripFit
    {
        // Dónde queda el centro del mango en pantalla (metros, espacio de la cámara) y hacia dónde apunta la herramienta.
        // El cuadro de la cámara de la mano (58° vertical, 16:9) a z metros va de ±0,55 z en y y de ±0,98 z en x:
        // el mango tiene que caer adentro para que se vea la mano.
        public static Vector3 VacuumGrip = new Vector3(0.23f, -0.215f, 0.47f);
        public static Vector3 VacuumEuler = new Vector3(1f, -5f, 0f);
        public static Vector3 ScissorsGrip = new Vector3(0.21f, -0.155f, 0.37f);
        // Tijeras en un puño tipo pistola (dedos adelante, palma a la izquierda) con las hojas para arriba,
        // y después todo inclinado: las hojas hacia adelante y a la izquierda, el codo abajo a la derecha.
        public static Vector3 ScissorsFingers = new Vector3(-0.25f, -0.1f, 1f);
        public static Vector3 ScissorsPalm = new Vector3(-1f, 0f, -0.25f);
        public static Vector3 ScissorsTilt = new Vector3(-22f, -8f, 18f);
        // La gomera: el puño abajo a la derecha, la horqueta parada y las puntas cerca de la mira.
        public static Vector3 GomeraGrip = new Vector3(0.17f, -0.27f, 0.5f);
        public static Vector3 GomeraEuler = new Vector3(-4f, -8f, 0f);
        public static Vector3 HandGrip = new Vector3(0.2f, -0.17f, 0.38f);
        public static Vector3 HandEuler = new Vector3(-6f, -4f, -10f);
        public static Vector3 FajoGrip = new Vector3(0.2f, -0.17f, 0.42f), FajoEje = new Vector3(-0.22f, 1f, 0.1f), FajoCara = new Vector3(0.12f, 0.1f, -1f);
        // El fajo se agarra de canto: el lomo contra la palma, los dedos por atrás y el pulgar cruzado por adelante.
        public static Vector3 FajoPalma = new Vector3(-1f, 0f, -0.15f), FajoCorrido = new Vector3(0.03f, 0.045f, -0.01f);   // corrido: hacia donde mira la palma, a lo largo y hacia vos
        public static float FajoCierre = 0.65f;
        public static float HandCurl = 0f;   // la pose de reposo del FBX ya trae los dedos apenas flexionados

        const float GripAlong = 0.070f, GripOut = 0.0175f + 0.0165f, GripTilt = 22f;

        public static void Fit(ViewModel vm)
        {
            if (!vm || !vm.arm || !PlantField.FindDeep(vm.arm, "Hand")) { Debug.LogWarning("[Cosecha] GripFit: falta el brazo con huesos"); return; }
            var root = vm.transform;
            var palm = MeasurePalm(vm);

            if (vm.vacuum) vm.vacuumPose = Pistola(vm, vm.vacuum, vm.nozzleTip, palm, vm.vacuumPose, "aspiradora");
            // la pistola de riego se armó con la misma empuñadura (herramientas.py, build_manguera): la mano la agarra igual
            if (vm.manguera) vm.mangueraPose = Pistola(vm, vm.manguera, vm.mangueraTip, palm, vm.mangueraPose, "manguera");
            // la gomera se agarra igual: el mango ("Grip", suelto) en el puño y la horqueta ("Body") para arriba
            if (vm.gomera) vm.gomeraPose = Pistola(vm, vm.gomera, vm.gomeraTip, palm, vm.gomeraPose, "gomera", GomeraGrip, GomeraEuler);

            if (vm.scissors)
            {
                var t = vm.scissors;
                // Los mangos quedaron unidos a las hojas en el FBX. Según herramientas.py la raíz es el centro
                // de los mangos, las hojas van hacia el Pivot y se abren en el plano vertical (giran sobre X).
                var piv = PlantField.FindDeep(t, "Pivot");
                Vector3 gc = Vector3.zero;
                Vector3 fwd = piv ? t.InverseTransformPoint(piv.position) : Vector3.forward;
                fwd.y = 0; fwd = fwd.sqrMagnitude > 1e-6f ? fwd.normalized : Vector3.forward;
                Vector3 up = Vector3.ProjectOnPlane(Vector3.up, fwd).normalized;
                var q = Quaternion.Euler(ScissorsTilt);
                Vector3 Y = ScissorsFingers.normalized, Z = Vector3.ProjectOnPlane(ScissorsPalm, Y).normalized;
                Vector3 X = Vector3.Cross(Z, Y);                                               // hacia el índice (mano derecha)
                Vector3 A = q * (X * Mathf.Cos(GripTilt * Mathf.Deg2Rad) + Y * Mathf.Sin(GripTilt * Mathf.Deg2Rad)).normalized;
                Vector3 Zw = q * Z;
                // Los mangos corren a lo largo del puño (hojas del lado del índice) y se separan en la dirección de la palma.
                Place(t, root, gc, fwd, up, ScissorsGrip, Quaternion.LookRotation(A, -Zw).eulerAngles);
                vm.scissorsPose = Solve(vm.scissorsPose, palm, ScissorsGrip, A, Zw);
                Debug.Log($"[Cosecha] GripFit tijeras: mango {Fmt(gc)} frente {Fmt(fwd)} arriba {Fmt(up)}");
            }

            if (vm.fajo)
            {
                Vector3 eje = FajoEje.normalized, cara = Vector3.ProjectOnPlane(FajoCara, eje).normalized, palma = Vector3.ProjectOnPlane(FajoPalma, eje).normalized;
                vm.fajo.SetParent(root, false); vm.fajo.localScale = Vector3.one * 1.12f;
                vm.fajo.localRotation = Quaternion.LookRotation(Vector3.Cross(eje, cara), cara); vm.fajo.localPosition = FajoGrip + palma * FajoCorrido.x + eje * FajoCorrido.y + cara * FajoCorrido.z;
                vm.fajoPose = Solve(vm.fajoPose, palm, FajoGrip, eje, palma); vm.fajoPose.grip = FajoCierre;
            }

            {   // mano libre: como si sostuviera algo chico, palma hacia abajo y adentro
                var q = Quaternion.Euler(HandEuler);
                // mano derecha relajada, dedos hacia adelante, palma hacia abajo y un poco adentro:
                // el eje de agarre va del meñique al índice (hacia la izquierda), inclinado 22° hacia los dedos
                Vector3 axisW = q * new Vector3(-Mathf.Cos(GripTilt * Mathf.Deg2Rad), 0.1f, Mathf.Sin(GripTilt * Mathf.Deg2Rad)).normalized;
                Vector3 palmW = q * new Vector3(-0.55f, -0.83f, 0f).normalized;
                vm.handPose = Solve(vm.handPose, palm, HandGrip, axisW, palmW);
                vm.handPose.grip = HandCurl;
            }
            vm.PreviewPose(ToolKind.Mano);
        }

        struct Palm { public Vector3 ctr, axis, normal; }

        // Marco de la palma en el espacio local del brazo (raíz del FBX).

        // Herramienta de pistola (aspiradora, manguera): mango abajo, caño horizontal hacia la boca.
        static ToolPose Pistola(ViewModel vm, Transform t, Transform tip, Palm palm, ToolPose pose, string nombre) =>
            Pistola(vm, t, tip, palm, pose, nombre, VacuumGrip, VacuumEuler);

        static ToolPose Pistola(ViewModel vm, Transform t, Transform tip, Palm palm, ToolPose pose, string nombre, Vector3 gripPos, Vector3 euler)
        {
            var root = vm.transform;
            var grip = MeshPoints(t, "Grip");
            // En el FBX la goma del mango quedó unida al cuerpo: si no está suelta, se usa su eje tal como lo
            // traza herramientas.py (Blender (0, y, z) -> Unity (0, z, -y)): de (0,0.071,-0.074) abajo a (0,0.030,0.080) arriba.
            Vector3 gBot = new Vector3(0, -0.074f, -0.071f), gTop = new Vector3(0, 0.080f, -0.030f);
            bool suelta = grip.Count > 0;
            if (!suelta) for (int k = 0; k <= 8; k++) grip.Add(Vector3.Lerp(gBot, gTop, k / 8f));
            Vector3 gc = suelta ? Mean(grip) : Vector3.Lerp(gBot, gTop, 0.48f);
            Vector3 nose = tip ? t.InverseTransformPoint(tip.position) : gc + Vector3.forward;
            Vector3 body = BoundsCenter(t, "Body");
            Vector3 fwd = (nose - gc); fwd.y = 0; fwd.Normalize();     // el caño corre horizontal en el modelo
            Vector3 up = Vector3.ProjectOnPlane(body - gc, fwd).normalized;
            Vector3 axis = PrincipalAxis(grip, gc); if (Vector3.Dot(axis, up) < 0) axis = -axis;  // del culo del mango hacia el cuerpo
            Place(t, root, gc, fwd, up, gripPos, euler);
            Vector3 rightW = root.InverseTransformDirection(t.TransformDirection(Vector3.Cross(up, fwd)));
            Vector3 axisW = root.InverseTransformDirection(t.TransformDirection(axis));
            Debug.Log($"[Cosecha] GripFit {nombre}: boca {Fmt(nose)} cuerpo {Fmt(body)} mango {Fmt(gc)} eje {Fmt(axis)} frente {Fmt(fwd)} arriba {Fmt(up)}");
            return Solve(pose, palm, gripPos, axisW, -rightW);
        }
        static Palm MeasurePalm(ViewModel vm)
        {
            var arm = vm.arm;
            Vector3 P(string n) { var b = PlantField.FindDeep(arm, n); return b ? arm.InverseTransformPoint(b.position) : Vector3.zero; }
            vm.PreviewPose(ToolKind.Mano);
            vm.ApplyCurl(0f);
            Vector3 h = P("Hand"), m = P("Middle1"), i = P("Index1"), k = P("Pinky1");
            Vector3 Y = (m - h).normalized;
            Vector3 X = Vector3.ProjectOnPlane(i - k, Y).normalized;                       // hacia el índice
            // Es la mano derecha: en el sistema de Unity (de mano izquierda) la palma es -X×Y.
            Vector3 Z = -Vector3.Cross(X, Y).normalized;
            var p = new Palm
            {
                ctr = h + Y * GripAlong + Z * GripOut,
                axis = (X * Mathf.Cos(GripTilt * Mathf.Deg2Rad) + Y * Mathf.Sin(GripTilt * Mathf.Deg2Rad)).normalized,
                normal = Z,
            };
            Debug.Log($"[Cosecha] GripFit palma: centro {Fmt(p.ctr)} eje {Fmt(p.axis)} normal {Fmt(p.normal)} (dedos {Fmt(Y)})");
            return p;
        }

        // Pose del brazo (relativa a la raíz de la primera persona) que lleva la palma al mango.
        static ToolPose Solve(ToolPose pose, Palm palm, Vector3 gripPos, Vector3 gripAxis, Vector3 palmToward)
        {
            Vector3 a1 = palm.axis, a2 = Vector3.ProjectOnPlane(palm.normal, a1).normalized;
            Vector3 b1 = gripAxis.normalized, b2 = Vector3.ProjectOnPlane(palmToward, b1).normalized;
            Quaternion r = Quaternion.LookRotation(b2, b1) * Quaternion.Inverse(Quaternion.LookRotation(a2, a1));
            pose.armEuler = r.eulerAngles;
            pose.armPosition = gripPos - r * palm.ctr;
            return pose;
        }

        // Ubica la herramienta para que su mango quede en gripPos y su frente apunte según euler.
        static void Place(Transform t, Transform root, Vector3 gcLocal, Vector3 fwd, Vector3 up, Vector3 gripPos, Vector3 euler)
        {
            Quaternion r = Quaternion.Euler(euler) * Quaternion.Inverse(Quaternion.LookRotation(fwd, up));
            t.SetParent(root, false);
            t.localScale = Vector3.one;
            t.localRotation = r;
            t.localPosition = gripPos - r * gcLocal;
        }

        // Vértices de las mallas con ese nombre (o todas), en el espacio local de la herramienta.
        static List<Vector3> MeshPoints(Transform tool, string name)
        {
            var pts = new List<Vector3>();
            foreach (var mf in tool.GetComponentsInChildren<MeshFilter>(true))
            {
                if (name != null && mf.name != name) continue;
                var mesh = mf.sharedMesh; if (!mesh) continue;
                var v = new List<Vector3>();
                using (var data = Mesh.AcquireReadOnlyMeshData(mesh))
                {
                    var arr = new Unity.Collections.NativeArray<Vector3>(data[0].vertexCount, Unity.Collections.Allocator.Temp);
                    data[0].GetVertices(arr);
                    foreach (var x in arr) pts.Add(tool.InverseTransformPoint(mf.transform.TransformPoint(x)));
                    arr.Dispose();
                }
            }
            return pts;
        }

        static Vector3 Mean(List<Vector3> pts)
        {
            if (pts.Count == 0) return Vector3.zero;
            Vector3 s = Vector3.zero; foreach (var p in pts) s += p; return s / pts.Count;
        }

        static Vector3 BoundsCenter(Transform tool, string name)
        {
            var pts = MeshPoints(tool, name);
            if (pts.Count == 0) return Vector3.zero;
            var b = new Bounds(pts[0], Vector3.zero); foreach (var p in pts) b.Encapsulate(p); return b.center;
        }

        // Eje principal de una nube de puntos (iteración de potencia sobre la covarianza).
        static Vector3 PrincipalAxis(List<Vector3> pts, Vector3 c)
        {
            float xx = 0, xy = 0, xz = 0, yy = 0, yz = 0, zz = 0;
            foreach (var p in pts) { var d = p - c; xx += d.x * d.x; xy += d.x * d.y; xz += d.x * d.z; yy += d.y * d.y; yz += d.y * d.z; zz += d.z * d.z; }
            Vector3 v = new Vector3(0.3f, 1f, 0.2f).normalized;
            for (int it = 0; it < 64; it++)
            {
                v = new Vector3(xx * v.x + xy * v.y + xz * v.z, xy * v.x + yy * v.y + yz * v.z, xz * v.x + yz * v.y + zz * v.z);
                if (v.sqrMagnitude < 1e-20f) return Vector3.up;
                v.Normalize();
            }
            return v;
        }

        static string Fmt(Vector3 v) => $"({v.x:0.000}, {v.y:0.000}, {v.z:0.000})";
    }
}
