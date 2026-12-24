using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // Salto de valla con las Zapatillas con resorte.
    public sealed class SaltoTests
    {
        static readonly Vector3 Norte = Vector3.forward;

        [Test]
        public void Sin_resorte_no_salta()
        {
            Assert.IsFalse(Salto.Puede(false, true, 0.8f, 1.4f, Norte, Norte));
        }

        [Test]
        public void Con_resorte_salta_la_valla_de_enfrente()
        {
            Assert.IsTrue(Salto.Puede(true, true, 0.8f, 1.4f, Norte, Norte));
        }

        [Test]
        public void En_el_aire_lejos_o_de_costado_no_salta()
        {
            Assert.IsFalse(Salto.Puede(true, false, 0.8f, 1.4f, Norte, Norte), "en el aire");
            Assert.IsFalse(Salto.Puede(true, true, Salto.Alcance + 0.1f, 1.4f, Norte, Norte), "lejos");
            Assert.IsFalse(Salto.Puede(true, true, 0.8f, 1.4f, Norte, Vector3.right), "de costado");
            Assert.IsFalse(Salto.Puede(true, true, 0.8f, Salto.AlturaMax + 0.1f, Norte, Norte), "muy alta");
        }

        [Test]
        public void Un_poco_en_diagonal_salta_igual()
        {
            var diag = Quaternion.Euler(0, 40, 0) * Norte;
            Assert.IsTrue(Salto.Puede(true, true, 0.8f, 1.4f, diag, Norte));
        }

        [Test]
        public void Cae_del_otro_lado_cruzando_en_perpendicular()
        {
            var d = Salto.Destino(new Vector3(0, 0, 5), Norte, 0.2f);
            Assert.AreEqual(5 + 0.2f + Salto.Pasada, d.z, 1e-4f);
            Assert.AreEqual(0, d.x, 1e-4f);
        }

        [Test]
        public void El_arco_empieza_y_termina_en_los_pies_y_pasa_por_encima()
        {
            Vector3 a = new Vector3(0, 0, 0), b = new Vector3(0, 0, 3);
            float cima = 1.4f + Salto.Margen;
            Assert.AreEqual(a, Salto.Arco(a, b, cima, 0));
            Assert.AreEqual(b, Salto.Arco(a, b, cima, 1));
            Assert.AreEqual(cima, Salto.Arco(a, b, cima, 0.5f).y, 1e-4f);
        }

        [Test]
        public void El_arco_no_salta_de_golpe_entre_cuadros()
        {
            Vector3 a = Vector3.zero, b = new Vector3(0, 0.3f, 2.4f);
            var antes = Salto.Arco(a, b, 1.9f, 0);
            for (int i = 1; i <= 60; i++)
            {
                var p = Salto.Arco(a, b, 1.9f, i / 60f);
                Assert.Less(Vector3.Distance(antes, p), 0.2f);
                antes = p;
            }
        }

        [Test]
        public void El_envion_arranca_fuerte_y_se_apaga()
        {
            Assert.AreEqual(Salto.EnvionMult, Salto.Envion(0), 1e-4f);
            Assert.Less(Salto.Envion(Salto.EnvionDura * 0.5f), Salto.EnvionMult);
            Assert.Greater(Salto.Envion(Salto.EnvionDura * 0.5f), 1f);
            Assert.AreEqual(1f, Salto.Envion(Salto.EnvionDura), 1e-4f);
            Assert.AreEqual(1f, Salto.Envion(-1), 1e-4f);
        }

        [Test]
        public void Las_zapatillas_con_resorte_se_venden_despues_de_las_zapatillas()
        {
            var t = Economy.Tool(Salto.Item);
            Assert.IsNotNull(t);
            Assert.IsFalse(t.Req(new GameState()));
            var s = new GameState(); s.SetLv("zap", 1);
            Assert.IsTrue(t.Req(s));
            CollectionAssert.Contains(Economy.ChacOrder, Salto.Item);
        }
    }
}
