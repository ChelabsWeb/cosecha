using NUnit.Framework;

namespace Cosecha.Tests
{
    // La carga del HUD (tanque o canasta): avisa en naranja desde el 85 % y en rojo cuando ya no entra nada.
    public sealed class HudCargaTests
    {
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

        [TestCase(0.85f, 85)]
        [TestCase(1f, 100)]
        [TestCase(0f, 0)]
        [TestCase(1.7f, 100)]
        [TestCase(-3f, 0)]
        public void Porcentaje(float parte, int espera) => Assert.AreEqual(espera, HudLogic.Pct(parte));
    }
}
