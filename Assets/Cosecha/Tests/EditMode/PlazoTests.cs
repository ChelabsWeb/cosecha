using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // El plazo de las cuotas (24/12): reloj por cuota y recargo del 10 % cuando se vence.
    public sealed class PlazoTests
    {
        [Test]
        public void Cada_cuota_tiene_su_plazo()
        {
            Assert.AreEqual(Deuda.Cuotas, Deuda.Plazo.Length);
            foreach (float p in Deuda.Plazo) Assert.GreaterOrEqual(p, 300f, "ningún plazo de menos de cinco minutos");
        }

        [Test]
        public void El_reloj_corre_y_no_cobra_nada_mientras_no_se_vence()
        {
            var s = new GameState();
            Assert.AreEqual(Deuda.Plazo[0], Deuda.Vence(s), 1e-3f);
            Assert.AreEqual(0, Deuda.Tick(s, 100));
            Assert.AreEqual(Deuda.Plazo[0] - 100, Deuda.Vence(s), 1e-3f);
            Assert.IsFalse(Deuda.Vencida(s)); Assert.IsFalse(Deuda.ConApuro(s));
            Assert.AreEqual(0, s.multa); Assert.AreEqual("7:20", Deuda.Reloj(s));
        }

        [Test]
        public void En_el_ultimo_minuto_hay_apuro()
        {
            var s = new GameState();
            Deuda.Tick(s, Deuda.Plazo[0] - 59);
            Assert.IsTrue(Deuda.ConApuro(s)); Assert.IsFalse(Deuda.Vencida(s));
            Assert.AreEqual("0:59", Deuda.Reloj(s));
        }

        [Test]
        public void Al_vencer_suma_el_diez_por_ciento_y_otro_cada_dos_minutos()
        {
            var s = new GameState { cuotas = 3 };   // la cuarta
            float diez = Mathf.Round(Deuda.Monto[3] * Deuda.Recargo);
            Assert.AreEqual(Deuda.Monto[3] / 10f, diez, 0.5f);
            Assert.AreEqual(0, Deuda.Tick(s, Deuda.Plazo[3] - 1));
            Assert.AreEqual(diez, Deuda.Tick(s, 1), 1e-3f, "justo al vencer");
            Assert.IsTrue(Deuda.Vencida(s)); Assert.AreEqual("Vencida", Deuda.Reloj(s));
            Assert.AreEqual(Deuda.Monto[3] + diez, Deuda.Proxima(s), 1e-3f);
            Assert.AreEqual(Deuda.CadaRecargo, Deuda.ProximoRecargo(s), 1e-3f);
            Assert.AreEqual(0, Deuda.Tick(s, Deuda.CadaRecargo - 1));
            Assert.AreEqual(diez, Deuda.Tick(s, 1), 1e-3f, "a los dos minutos, otro");
            Assert.AreEqual(2, s.recargos);
        }

        [Test]
        public void Los_recargos_tienen_tope()
        {
            var s = new GameState { cuotas = 3 };
            float total = Deuda.Tick(s, Deuda.Plazo[3] + 3600);
            Assert.AreEqual(Deuda.MaxRecargos, s.recargos);
            Assert.AreEqual(Deuda.MaxRecargos * Mathf.Round(Deuda.Monto[3] * Deuda.Recargo), total, 1e-3f, "un paso largo los cobra todos juntos, hasta el tope");
            Assert.AreEqual(0, Deuda.Tick(s, 3600));
            Assert.AreEqual(0, Deuda.ProximoRecargo(s));
            Assert.AreEqual(Deuda.Monto[3] * 1.5f, Deuda.Proxima(s), 1e-3f);
        }

        [Test]
        public void Pagar_la_cuota_reinicia_el_reloj_y_los_recargos()
        {
            var s = new GameState { cuotas = 3 };
            Deuda.Tick(s, Deuda.Plazo[3] + 130);
            Assert.AreEqual(2, s.recargos);
            s.money = Deuda.Proxima(s);
            Assert.AreEqual(3, Deuda.Pagar(s));
            Assert.AreEqual(0, s.money, 1e-3f); Assert.AreEqual(0, s.recargos); Assert.AreEqual(0, s.cuotaT); Assert.AreEqual(0, s.multa);
            Assert.AreEqual(Deuda.Plazo[4], Deuda.Vence(s), 1e-3f);
        }

        [Test]
        public void Con_la_deuda_saldada_no_hay_reloj()
        {
            var s = new GameState { cuotas = Deuda.Cuotas };
            Assert.AreEqual(0, Deuda.Tick(s, 5000));
            Assert.IsFalse(Deuda.Vencida(s)); Assert.IsFalse(Deuda.ConApuro(s));
            Assert.AreEqual("", Deuda.Reloj(s)); Assert.AreEqual(0, s.multa);
        }

        [Test]
        public void La_tienda_avisa_que_esta_vencida()
        {
            var s = new GameState();
            StringAssert.DoesNotContain("vencida", Deuda.Desc(s));
            Deuda.Tick(s, Deuda.Plazo[0] + 1);
            StringAssert.Contains("vencida", Deuda.Desc(s));
        }
    }
}
