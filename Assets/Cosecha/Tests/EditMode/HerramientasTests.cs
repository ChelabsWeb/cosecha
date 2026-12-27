// Línea chacra, vuelta 2: la guadaña y el ciclón con modelo propio (Herramientas.cs). Lo que se puede probar sin escena.
using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    public class HerramientasTests
    {
        [Test]
        public void El_abanico_sale_del_reposo_se_arma_a_la_derecha_y_termina_cruzando_el_centro()
        {
            Assert.AreEqual(0f, Herramientas.Abanico(0), 1e-4f, "en reposo no gira");
            Assert.AreEqual(Herramientas.AbanicoDesde, Herramientas.Abanico(Herramientas.AbanicoArma), 1e-3f, "armada");
            Assert.AreEqual(Herramientas.AbanicoHasta, Herramientas.Abanico(1), 1e-3f, "remate");
            Assert.AreEqual(Herramientas.AbanicoHasta, Herramientas.Abanico(7), 1e-3f); Assert.AreEqual(0f, Herramientas.Abanico(-1), 1e-4f);
            Assert.Greater(Herramientas.AbanicoDesde, 0f); Assert.Less(Herramientas.AbanicoHasta, 0f);
            // sube mientras se arma y después baja siempre: un solo golpe, sin rebote ni saltos
            float antes = Herramientas.Abanico(0);
            for (float k = 0.01f; k <= 1f; k += 0.01f)
            {
                float a = Herramientas.Abanico(k);
                if (k <= Herramientas.AbanicoArma) Assert.GreaterOrEqual(a, antes - 1e-3f); else Assert.LessOrEqual(a, antes + 1e-3f);
                Assert.Less(Mathf.Abs(a - antes), 6f, "sin saltos");
                antes = a;
            }
        }

        [Test]
        public void Poner_la_boquilla_comun_no_muestra_un_cuerpo_escondido()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                var r = go.GetComponent<Renderer>(); var comun = new[] { r };
                r.enabled = false;                                   // el cuerpo, escondido en primera persona
                Herramientas.Kit(null, comun, false); Assert.IsFalse(r.enabled);
                r.enabled = true;
                Herramientas.Kit(null, comun, true); Assert.IsTrue(r.enabled); Assert.IsTrue(r.forceRenderingOff, "con el ciclón puesto no se ve");
                Herramientas.Kit(null, comun, false); Assert.IsFalse(r.forceRenderingOff);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void El_abanico_solo_avanza_mientras_se_corta()
        {
            Assert.AreEqual(0f, Herramientas.Avance(false, 0.8f));
            Assert.AreEqual(0.8f, Herramientas.Avance(true, 0.8f), 1e-5f);
            Assert.AreEqual(1f, Herramientas.Avance(true, 3f)); Assert.AreEqual(0f, Herramientas.Avance(true, -1f));
        }
    }
}
