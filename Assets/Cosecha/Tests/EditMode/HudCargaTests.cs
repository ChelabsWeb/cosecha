using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // La carga del HUD (tanque o canasta): avisa en naranja desde el 85 % y en rojo cuando ya no entra nada.
    public sealed class HudCargaTests
    {
        // ───────── las marcas sobre el mundo ─────────
        [Test]
        public void Dos_marcas_en_el_mismo_lugar_quedan_una_arriba_de_la_otra()
        {
            var pos = new[] { new Vector2(900, 450), new Vector2(910, 455) }; var ve = new[] { true, true };
            HudLogic.Desencimar(pos, ve, 250, 50);
            Assert.AreEqual(new Vector2(900, 450), pos[0], "la primera no se mueve");
            Assert.AreEqual(910f, pos[1].x); Assert.AreEqual(400f, pos[1].y, 0.001f);
        }

        [Test]
        public void Tres_marcas_encimadas_hacen_una_pila()
        {
            var pos = new[] { new Vector2(900, 450), new Vector2(905, 452), new Vector2(895, 448) }; var ve = new[] { true, true, true };
            HudLogic.Desencimar(pos, ve, 250, 50);
            Assert.AreEqual(450f, pos[0].y, 0.001f); Assert.AreEqual(400f, pos[1].y, 0.001f); Assert.AreEqual(350f, pos[2].y, 0.001f);
        }

        [Test]
        public void Las_marcas_separadas_no_se_tocan()
        {
            var pos = new[] { new Vector2(300, 450), new Vector2(900, 455), new Vector2(310, 300) }; var ve = new[] { true, true, true };
            HudLogic.Desencimar(pos, ve, 250, 50);
            Assert.AreEqual(new Vector2(300, 450), pos[0]); Assert.AreEqual(new Vector2(900, 455), pos[1]); Assert.AreEqual(new Vector2(310, 300), pos[2]);
        }

        [Test]
        public void Una_marca_que_no_se_ve_no_empuja_a_nadie()
        {
            var pos = new[] { new Vector2(900, 450), new Vector2(905, 452) }; var ve = new[] { false, true };
            HudLogic.Desencimar(pos, ve, 250, 50);
            Assert.AreEqual(new Vector2(905, 452), pos[1]);
            HudLogic.Desencimar(null, ve, 250, 50); HudLogic.Desencimar(pos, null, 250, 50);   // sin datos no rompe
        }

        [TestCase(0, 40, HudLogic.Carga.Normal)]
        [TestCase(33, 40, HudLogic.Carga.Normal)]
        [TestCase(34, 40, HudLogic.Carga.Casi)]
        [TestCase(39, 40, HudLogic.Carga.Casi)]
        [TestCase(40, 40, HudLogic.Carga.Llena)]
        [TestCase(55, 40, HudLogic.Carga.Llena)]
        [TestCase(8, 10, HudLogic.Carga.Normal)]
        [TestCase(9, 10, HudLogic.Carga.Casi)]
        [TestCase(306, 360, HudLogic.Carga.Casi)]
        [TestCase(305, 360, HudLogic.Carga.Normal)]
        [TestCase(0, 0, HudLogic.Carga.Normal)]
        [TestCase(3, -1, HudLogic.Carga.Normal)]
        public void Estado(int llevo, int cap, HudLogic.Carga espera) => Assert.AreEqual(espera, HudLogic.EstadoCarga(llevo, cap));

        [TestCase(40, 0.85f, 34)]
        [TestCase(360, 0.85f, 306)]
        [TestCase(10, 0.85f, 9)]
        [TestCase(10, 1f, 10)]
        [TestCase(10, 2f, 10)]
        [TestCase(10, 0f, 0)]
        [TestCase(10, -1f, 0)]
        [TestCase(0, 0.85f, 0)]
        [TestCase(20, 0.5f, 10)]
        public void Cuantos_hacen_esa_parte(int cap, float parte, int espera) => Assert.AreEqual(espera, HudLogic.Cuantos(cap, parte));

        [Test]
        public void Lo_que_pone_el_admin_al_85_ya_avisa()
        {
            foreach (int cap in new[] { 10, 16, 25, 40, 90, 360, 1000 })
            {
                Assert.AreEqual(HudLogic.Carga.Casi, HudLogic.EstadoCarga(HudLogic.Cuantos(cap, HudLogic.CasiLleno), cap), "tope " + cap);
                Assert.AreEqual(HudLogic.Carga.Llena, HudLogic.EstadoCarga(HudLogic.Cuantos(cap, 1f), cap), "tope " + cap);
            }
        }

        [Test]
        public void Al_lado_de_la_canasta()
        {
            Assert.AreEqual(Teclas.Cosechar + " apretado: juntá", HudLogic.LadoCanasta(true, false, 0, false, 0, 0));
            Assert.AreEqual("$5,97 M", HudLogic.LadoCanasta(true, false, 283, false, 5970000, 0));
            Assert.AreEqual("$5,97 M · 1 raro", HudLogic.LadoCanasta(true, false, 283, false, 5970000, 1));
            Assert.AreEqual("$5,97 M · 2 raros", HudLogic.LadoCanasta(true, false, 283, false, 5970000, 2));
            Assert.AreEqual("$55 M · a la jaula", HudLogic.LadoCanasta(true, false, 1000, true, 55000000, 3));
            Assert.AreEqual("$840", HudLogic.LadoCanasta(true, false, 12, false, 840, 0));
        }

        [Test]
        public void Fuera_de_la_galeria_la_canasta_va_resumida_o_no_va()
        {
            Assert.AreEqual("", HudLogic.LadoCanasta(false, false, 0, false, 0, 0));
            Assert.AreEqual("", HudLogic.LadoCanasta(false, false, 283, false, 5970000, 2), "en el campo no se ve");
            Assert.AreEqual("", HudLogic.LadoCanasta(false, true, 0, false, 0, 0));
            Assert.AreEqual("Canasta 1.000 · $55 M", HudLogic.LadoCanasta(false, true, 1000, true, 55000000, 3));
        }

        [TestCase(0, 0, 0)]
        [TestCase(1, 1, 0)]
        [TestCase(4, 4, 0)]
        [TestCase(5, 4, 1)]
        [TestCase(7, 4, 3)]
        [TestCase(-2, 0, 0)]
        public void Caras_de_la_cuadrilla_plegada(int empleados, int caras, int deMas)
        {
            Assert.AreEqual(caras, HudLogic.Caras(empleados));
            Assert.AreEqual(deMas, HudLogic.CarasDeMas(empleados));
        }

        [TestCase(0.85f, 85)]
        [TestCase(1f, 100)]
        [TestCase(0f, 0)]
        [TestCase(1.7f, 100)]
        [TestCase(-3f, 0)]
        public void Porcentaje(float parte, int espera) => Assert.AreEqual(espera, HudLogic.Pct(parte));
    }
}
