// La pinza del porro con el brazo de verdad (ArmR.fbx): las yemas del pulgar y del índice enfrentadas,
// a un porro de distancia, y el porro sale de la mano sin atravesar ningún dedo.
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Cosecha.Tests
{
    public class PinzaTests
    {
        GameObject root;
        ViewModel vm;

        [SetUp]
        public void Armar()
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Cosecha/Art/Models/ArmR.fbx");
            Assert.IsNotNull(pf, "falta ArmR.fbx");
            root = new GameObject("PrimeraPersona");
            vm = root.AddComponent<ViewModel>();
            var arm = Object.Instantiate(pf, root.transform);
            vm.arm = arm.transform;
            vm.PreviewPose(ToolKind.Mano);
            vm.ApplyCurl(0.45f);
            vm.ApplyPinza(1);
        }

        [TearDown]
        public void Limpiar() => Object.DestroyImmediate(root);

        [Test]
        public void LasYemasQuedanAUnPorroDeDistancia()
        {
            Assert.IsTrue(vm.Yema(0, out var pT, out _));
            Assert.IsTrue(vm.Yema(1, out var pI, out _));
            float mm = Vector3.Distance(pT, pI) / vm.EscalaMano * 1000;
            Assert.That(mm, Is.InRange(7.5f, 12.5f), "separación entre yemas");
        }

        [Test]
        public void LasYemasSeMiranDeFrente()
        {
            vm.Yema(0, out var pT, out var nT); vm.Yema(1, out var pI, out var nI);
            var linea = (pI - pT).normalized;
            Assert.Greater(Vector3.Dot(nT, linea), 0.6f, "la yema del pulgar mira al índice");
            Assert.Greater(Vector3.Dot(nI, -linea), 0.6f, "la yema del índice mira al pulgar");
        }

        [Test]
        public void ElPorroSaleHaciaAfueraDeLaMano()
        {
            Assert.IsTrue(vm.PorroEn(out var filtro, out var rot));
            var hand = PlantField.FindDeep(vm.arm, "Hand");
            var palma = Vector3.Lerp(hand.position, vm.Dedo(2, 0).position, 0.6f);
            Assert.Greater(Vector3.Dot(rot * Vector3.up, (filtro - palma).normalized), 0.5f);
        }

        [Test]
        public void ElPorroNoAtraviesaNingunDedo()
        {
            vm.PorroEn(out var filtro, out var rot);
            Vector3 eje = rot * Vector3.up; float s = vm.EscalaMano;
            float[] r = { 0.0125f, 0.0105f, 0.0108f, 0.0103f, 0.0093f };
            float peor = 0; string donde = "";
            for (int f = 0; f < 5; f++)
                for (int j = 0; j < 3; j++)
                {
                    var a = vm.Dedo(f, j);
                    Vector3 b;
                    if (j < 2) b = vm.Dedo(f, j + 1).position;
                    else { vm.Yema(f, out var y, out var n); b = y - n * r[f] * s * 0.85f; }
                    // desde 1,5 cm pasado el filtro (la parte apretada por las yemas) hasta la punta
                    for (float t = 0.015f; t <= 0.096f; t += 0.003f)
                    {
                        float hundido = (r[f] + 0.005f) * s - DistSeg(filtro + eje * t * s, a.position, b);
                        if (hundido > peor) { peor = hundido; donde = a.name; }
                    }
                }
            Assert.Less(peor / s * 1000, 2.5f, "el porro se mete " + (peor / s * 1000).ToString("0.0") + " mm en " + donde);
        }

        [Test]
        public void SinPinzaLosDedosQuedanComoLosDejaElCierre()
        {
            vm.ApplyCurl(0.2f);
            var antes = vm.Dedo(1, 1).localRotation;
            vm.ApplyPinza(0);
            Assert.That(Quaternion.Angle(antes, vm.Dedo(1, 1).localRotation), Is.LessThan(0.01f));
        }

        static float DistSeg(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-9f, ab.sqrMagnitude));
            return Vector3.Distance(p, a + ab * t);
        }
    }
}
