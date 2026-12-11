using NUnit.Framework;

namespace Cosecha.Tests
{
    // Lógica pura de la música: orden de los temas, fundidos y rótulo.
    public sealed class MusicaTests
    {
        [Test]
        public void Sin_temas_no_hay_siguiente()
        {
            Assert.AreEqual(-1, MusicaLogic.Siguiente(-1, 0));
            Assert.AreEqual(-1, MusicaLogic.Siguiente(3, 0));
        }

        [Test]
        public void Al_arrancar_suena_el_primero()
        {
            Assert.AreEqual(0, MusicaLogic.Siguiente(-1, 7));
        }

        [Test]
        public void Siguiente_avanza_y_da_la_vuelta()
        {
            Assert.AreEqual(1, MusicaLogic.Siguiente(0, 7));
            Assert.AreEqual(6, MusicaLogic.Siguiente(5, 7));
            Assert.AreEqual(0, MusicaLogic.Siguiente(6, 7));
            Assert.AreEqual(0, MusicaLogic.Siguiente(0, 1));
        }

        [Test]
        public void El_fundido_de_entrada_tarda_lo_que_dice()
        {
            float v = 0f, dt = 1f / 60f;
            int cuadros = 0;
            while (v < MusicaLogic.Volumen && cuadros < 10000) { v = MusicaLogic.Fundido(v, MusicaLogic.Volumen, dt, MusicaLogic.Entrada); cuadros++; }
            Assert.AreEqual(MusicaLogic.Entrada, cuadros * dt, 2 * dt);
        }

        [Test]
        public void El_fundido_no_se_pasa_del_objetivo()
        {
            Assert.AreEqual(0.35f, MusicaLogic.Fundido(0.34f, 0.35f, 1f, 2.5f), 1e-6f);
            Assert.AreEqual(0f, MusicaLogic.Fundido(0.01f, 0f, 1f, 0.4f), 1e-6f);
        }

        [Test]
        public void Fundido_de_cero_segundos_salta_al_objetivo()
        {
            Assert.AreEqual(0.2f, MusicaLogic.Fundido(0.9f, 0.2f, 0.016f, 0f), 1e-6f);
        }

        [Test]
        public void Callarse_es_mas_rapido_que_entrar()
        {
            float baja = MusicaLogic.Volumen - MusicaLogic.Fundido(MusicaLogic.Volumen, 0f, 0.1f, MusicaLogic.Silencio);
            float sube = MusicaLogic.Fundido(0f, MusicaLogic.Volumen, 0.1f, MusicaLogic.Entrada);
            Assert.Greater(baja, sube);
        }

        [Test]
        public void El_rotulo_cuenta_desde_uno()
        {
            Assert.AreEqual("Música: Etirwer · Kistol (2 de 7)", MusicaLogic.Rotulo("Etirwer · Kistol", 1, 7));
        }
    }
}
