using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // 23/12: bug del agarre. Cogollos cortados que quedaban en el piso (sobre todo con la aspiradora y el corte justo,
    // que corta al soltar) y cogollos del pasto que no se levantaban si no los mirabas de frente.
    public sealed class AgarreTests
    {
        // ───────── lo que cortás ─────────
        [Test]
        public void LoCortadoVieneAunqueSueltesElBotonOMiresParaOtroLado()
        {
            // recién cortado: sin apretar, lejos y de espaldas igual viene (el corte justo corta justo al soltar)
            Assert.IsTrue(Agarre.Atrae(cortado: true, aprieta: false, lugar: false, d: 5f, dPies: 5f, ang: 3f, alcance: 2.5f, cono: 0.3f, pull: 0));
        }

        [Test]
        public void LoCortadoQueNoLlegaEntraIgualAlRato()
        {
            Assert.IsFalse(Agarre.Vence(true, Agarre.Plazo - 0.1f));
            Assert.IsTrue(Agarre.Vence(true, Agarre.Plazo + 0.1f));
            Assert.IsFalse(Agarre.Vence(false, 99f), "lo del pasto no entra solo");
        }

        // ───────── lo que está tirado ─────────
        [Test]
        public void LoDelPastoSoloVieneApretandoYConLugar()
        {
            Assert.IsFalse(Agarre.Atrae(false, aprieta: false, lugar: true, d: 0.5f, dPies: 0.5f, ang: 0, alcance: 4.6f, cono: 0.4f, pull: 0));
            Assert.IsFalse(Agarre.Atrae(false, aprieta: true, lugar: false, d: 0.5f, dPies: 0.5f, ang: 0, alcance: 4.6f, cono: 0.4f, pull: 0));
            Assert.IsTrue(Agarre.Atrae(false, aprieta: true, lugar: true, d: 0.5f, dPies: 0.5f, ang: 0, alcance: 4.6f, cono: 0.4f, pull: 0));
        }

        [Test]
        public void ALosPiesVieneAunqueNoLoMires()
        {
            // a 1 m de los pies, 80° fuera de la mira: antes no venía
            Assert.IsTrue(Agarre.Atrae(false, true, true, d: 1.7f, dPies: 1f, ang: 1.4f, alcance: 2.5f, cono: 0.3f, pull: 0));
            Assert.IsFalse(Agarre.Atrae(false, true, true, d: 2.2f, dPies: Agarre.Cerca + 0.2f, ang: 1.4f, alcance: 2.5f, cono: 0.3f, pull: 0));
        }

        [Test]
        public void DeLejosHayQueApuntarle()
        {
            Assert.IsTrue(Agarre.Atrae(false, true, true, d: 3f, dPies: 3f, ang: 0.3f * Agarre.Cono - 0.01f, alcance: 2.5f, cono: 0.3f, pull: 0));
            Assert.IsFalse(Agarre.Atrae(false, true, true, d: 3f, dPies: 3f, ang: 0.3f * Agarre.Cono + 0.01f, alcance: 2.5f, cono: 0.3f, pull: 0));
            Assert.IsFalse(Agarre.Atrae(false, true, true, d: 3.6f, dPies: 3.6f, ang: 0, alcance: 2.5f, cono: 0.3f, pull: 0), "pasado el alcance + 1 m");
            Assert.IsTrue(Agarre.Atrae(false, true, true, d: 3f, dPies: 3f, ang: 2f, alcance: 2.5f, cono: 0.3f, pull: 0.5f), "con tirón vale fuera de la mira");
        }

        // ───────── entrar a la boquilla ─────────
        [Test]
        public void EntraSiPasaPorLaBocaAunqueSeaRapido()
        {
            var boca = new Vector3(0, 1, 0);
            // un cuadro largo: antes a 0,6 m de un lado, después a 0,6 m del otro; nunca quedó adentro en un cuadro
            Assert.IsTrue(Agarre.Entra(new Vector3(-0.6f, 1, 0), new Vector3(0.6f, 1, 0), boca));
            Assert.IsFalse(Agarre.Entra(new Vector3(-0.6f, 1.6f, 0), new Vector3(0.6f, 1.6f, 0), boca), "pasa por arriba");
            Assert.IsTrue(Agarre.Entra(new Vector3(0.3f, 1, 0), new Vector3(0.3f, 1, 0), boca), "quieto adentro");
        }

        [Test]
        public void DistanciaAlSegmento()
        {
            var a = Vector3.zero; var b = new Vector3(2, 0, 0);
            Assert.AreEqual(1f, Agarre.DistSegmento(a, b, new Vector3(1, 1, 0)), 1e-5f);
            Assert.AreEqual(1f, Agarre.DistSegmento(a, b, new Vector3(-1, 0, 0)), 1e-5f, "antes del principio");
            Assert.AreEqual(1f, Agarre.DistSegmento(a, b, new Vector3(3, 0, 0)), 1e-5f, "después del final");
            Assert.AreEqual(Mathf.Sqrt(2), Agarre.DistSegmento(a, a, new Vector3(1, 1, 0)), 1e-5f, "segmento de largo cero");
        }
    }
}
