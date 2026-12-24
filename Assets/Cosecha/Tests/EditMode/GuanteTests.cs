using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // El guante que se ve en la mano: funda inflada sobre la piel, cortada arriba de la muñeca.
    public sealed class GuanteTests
    {
        [Test]
        public void Cubre_mano_y_dedos_y_un_poco_de_antebrazo()
        {
            Assert.IsTrue(GuanteMalla.Cubre(ZonaGuante.Dedo, 0.08f));
            Assert.IsTrue(GuanteMalla.Cubre(ZonaGuante.Mano, 0.02f));
            Assert.IsTrue(GuanteMalla.Cubre(ZonaGuante.Antebrazo, -GuanteMalla.Puño * 0.5f));
            Assert.IsFalse(GuanteMalla.Cubre(ZonaGuante.Antebrazo, -GuanteMalla.Puño - 0.01f));
        }

        [Test]
        public void El_puno_queda_mas_holgado_que_la_mano()
        {
            float mano = GuanteMalla.Inflado(ZonaGuante.Mano, 0.02f);
            float boca = GuanteMalla.Inflado(ZonaGuante.Antebrazo, -GuanteMalla.Puño);
            Assert.AreEqual(GuanteMalla.Grosor, mano, 1e-6f);
            Assert.Greater(boca, mano);
            Assert.Less(boca, 0.01f, "no puede parecer un manguito");
        }

        [Test]
        public void Dedos_y_palma_de_goma_dorso_de_tela_y_banda_en_el_puno()
        {
            Assert.AreEqual(GuanteMalla.Goma, GuanteMalla.ColorDe(ZonaGuante.Dedo, 0.06f, -1f));
            Assert.AreEqual(GuanteMalla.Goma, GuanteMalla.ColorDe(ZonaGuante.Mano, 0.02f, 0.9f));
            Assert.AreEqual(GuanteMalla.Tela, GuanteMalla.ColorDe(ZonaGuante.Mano, 0.02f, -0.9f));
            Assert.AreEqual(GuanteMalla.Banda, GuanteMalla.ColorDe(ZonaGuante.Antebrazo, -GuanteMalla.Puño + 0.002f, 0f));
            Assert.AreEqual(GuanteMalla.Banda, GuanteMalla.ColorDe(ZonaGuante.Mano, -GuanteMalla.BandaDesde - 0.001f, 0f), "el corte es un plano");
            Assert.AreEqual(GuanteMalla.Tela, GuanteMalla.ColorDe(ZonaGuante.Antebrazo, -GuanteMalla.BandaDesde + 0.004f, -0.5f));
        }

        [Test]
        public void Los_huesos_se_reparten_en_dedos_mano_y_antebrazo()
        {
            Assert.AreEqual(ZonaGuante.Dedo, GuanteMalla.ZonaDeHueso("Index2"));
            Assert.AreEqual(ZonaGuante.Dedo, GuanteMalla.ZonaDeHueso("Thumb1"));
            Assert.AreEqual(ZonaGuante.Mano, GuanteMalla.ZonaDeHueso("Hand"));
            Assert.AreEqual(ZonaGuante.Antebrazo, GuanteMalla.ZonaDeHueso("Forearm"));
            Assert.AreEqual(ZonaGuante.Antebrazo, GuanteMalla.ZonaDeHueso(null));
        }

        [Test]
        public void La_funda_se_infla_sobre_la_piel_y_descarta_lo_que_queda_afuera()
        {
            // tira de 4 vértices: dos en la mano, dos lejos en el antebrazo; dos triángulos, uno de cada lado
            var v = new[] { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 1, 0), new Vector3(1, 1, 0) };
            var n = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            var z = new[] { ZonaGuante.Mano, ZonaGuante.Mano, ZonaGuante.Mano, ZonaGuante.Antebrazo };
            var m = new[] { 0.02f, 0.02f, 0.01f, -0.2f };
            var p = new[] { 0f, 0f, 0f, 0f };
            var tris = new[] { 0, 1, 2, 1, 3, 2 };
            var oV = new List<Vector3>(); var oN = new List<Vector3>(); var oC = new List<Color>(); var oT = new List<int>();
            var mapa = GuanteMalla.Armar(v, n, z, m, p, tris, oV, oN, oC, oT);
            Assert.AreEqual(3, oV.Count);
            Assert.AreEqual(-1, mapa[3]);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, oT);
            Assert.AreEqual(-GuanteMalla.Grosor, oV[0].z, 1e-6f, "se corre por la normal");
            Assert.AreEqual(oV.Count, oC.Count);
        }
    }
}
