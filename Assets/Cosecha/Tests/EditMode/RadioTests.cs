using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // La radio del mostrador: cuándo la E es de la radio y cuándo del mostrador, la indicación y el dial.
    public sealed class RadioTests
    {
        static readonly Vector3 radio = new Vector3(-2f, 1.08f, -8.25f);
        static readonly Vector2 alClub = new Vector2(0, -1);   // el frente del club mira al campo (+Z): al mostrador se lo mira hacia −Z

        [Test]
        public void Parado_enfrente_y_mirandola_la_radio_es_tuya()
        {
            Assert.IsTrue(Radio.Apuntada(new Vector3(-2f, 0, -6.9f), alClub, radio));
        }

        [Test]
        public void Frente_al_Gordo_la_E_sigue_siendo_del_mostrador()
        {
            // el lugar del mostrador (ShopSpot) está al medio, 2,6 m delante del club: desde ahí, mirando al Gordo, la radio no cuenta
            var frenteAlGordo = new Vector3(0, 0, -6.7f);
            Assert.IsFalse(Radio.Apuntada(frenteAlGordo, alClub, radio));
            // ni a medio camino entre el Gordo y la radio, si seguís mirando derecho al mostrador
            Assert.IsFalse(Radio.Apuntada(new Vector3(-0.8f, 0, -6.9f), alClub, radio));
        }

        [Test]
        public void Desde_el_medio_alcanza_con_girar_hacia_ella()
        {
            var p = new Vector3(-0.8f, 0, -6.9f);
            var d = new Vector2(radio.x - p.x, radio.z - p.z).normalized;
            Assert.IsTrue(Radio.Apuntada(p, d, radio));
        }

        [Test]
        public void De_espaldas_no()
        {
            Assert.IsFalse(Radio.Apuntada(new Vector3(-2f, 0, -6.9f), new Vector2(0, 1), radio));
        }

        [Test]
        public void Lejos_no_aunque_la_mires()
        {
            Assert.IsFalse(Radio.Apuntada(new Vector3(-2f, 0, radio.z + Radio.Alcance + 0.1f), alClub, radio));
            Assert.IsTrue(Radio.Apuntada(new Vector3(-2f, 0, radio.z + Radio.Alcance - 0.1f), alClub, radio));
        }

        [Test]
        public void Pegado_a_ella_no_importa_para_donde_mires()
        {
            Assert.IsTrue(Radio.Apuntada(new Vector3(-2f, 0, radio.z + 0.5f), new Vector2(0, 1), radio));
            Assert.IsTrue(Radio.Apuntada(new Vector3(-2f, 0, radio.z + 0.5f), Vector2.zero, radio));
        }

        [Test]
        public void La_altura_no_cuenta()
        {
            Assert.IsTrue(Radio.Apuntada(new Vector3(-2f, 0.6f, -6.9f), alClub, radio));
        }

        [Test]
        public void Va_del_lado_del_mostrador_donde_no_esta_la_tolva()
        {
            Assert.Less(Radio.Lugar(4.4f).x, 0f);
            Assert.Greater(Radio.Lugar(-4.4f).x, 0f);
            Assert.AreEqual(Radio.AltoMostrador, Radio.Lugar(4.4f).y);
        }

        [Test]
        public void La_indicacion_cambia_si_esta_apagada()
        {
            StringAssert.Contains("Otro tema", Radio.Indicacion(true));
            StringAssert.Contains("apaga", Radio.Indicacion(true));
            StringAssert.Contains("Prender", Radio.Indicacion(false));
        }

        [Test]
        public void La_aguja_recorre_el_dial_de_punta_a_punta()
        {
            Assert.AreEqual(0f, Radio.Dial(0, 11));
            Assert.AreEqual(1f, Radio.Dial(10, 11));
            Assert.AreEqual(0.5f, Radio.Dial(5, 11), 1e-6f);
            Assert.AreEqual(0.5f, Radio.Dial(0, 1));
            Assert.AreEqual(0.5f, Radio.Dial(-1, 11));
            Assert.AreEqual(1f, Radio.Dial(40, 11));
        }
    }
}
