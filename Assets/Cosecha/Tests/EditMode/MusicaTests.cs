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
            Assert.AreEqual("Radio: Etirwer · Kistol (2 de 7)", MusicaLogic.Rotulo("Etirwer · Kistol", 1, 7));
        }

        [Test]
        public void Con_la_radio_apagada_o_todo_callado_no_suena()
        {
            Assert.AreEqual(MusicaLogic.Volumen, MusicaLogic.Objetivo(false, false), 1e-6f);
            Assert.AreEqual(0f, MusicaLogic.Objetivo(true, false));
            Assert.AreEqual(0f, MusicaLogic.Objetivo(false, true));
        }

        [Test]
        public void La_perilla_de_musica_de_opciones_baja_el_fondo()
        {
            Assert.AreEqual(MusicaLogic.Volumen, MusicaLogic.Objetivo(false, false, 1f), 1e-6f);
            Assert.AreEqual(MusicaLogic.Volumen * 0.25f, MusicaLogic.Objetivo(false, false, 0.25f), 1e-6f);
            Assert.AreEqual(0f, MusicaLogic.Objetivo(false, false, 0f));
            Assert.AreEqual(MusicaLogic.Volumen, MusicaLogic.Objetivo(false, false, 3f), 1e-6f, "la perilla no pasa de 1");
            Assert.AreEqual(0f, MusicaLogic.Objetivo(true, false, 1f), "callada con M manda sobre la perilla");
            Assert.AreEqual(0f, MusicaLogic.Objetivo(false, true, 1f), "apagada manda sobre la perilla");
        }

        [Test]
        public void La_perilla_guardada_en_opciones_llega_redondeada_a_su_paso()
        {
            var o = new Opciones { volMusica = 0.25f };
            Assert.AreEqual(MusicaLogic.Volumen * Ajustes.Vol(0.25f), MusicaLogic.Objetivo(false, false, Ajustes.Vol(o.volMusica)), 1e-6f);
        }

        [Test]
        public void Un_tema_largo_da_paso_cuando_le_queda_el_cruce()
        {
            float largo = 206f;
            Assert.IsFalse(MusicaLogic.TocaCambiar(100f, largo, 100f, 11));
            Assert.IsFalse(MusicaLogic.TocaCambiar(largo - MusicaLogic.Cruce - 0.1f, largo, largo - MusicaLogic.Cruce - 0.1f, 11));
            Assert.IsTrue(MusicaLogic.TocaCambiar(largo - MusicaLogic.Cruce, largo, largo - MusicaLogic.Cruce, 11));
        }

        [Test]
        public void Un_loop_corto_se_repite_hasta_cumplir_su_rato_al_aire()
        {
            // 28,7 s de loop: en la primera vuelta no cambia aunque esté por terminar; recién en la que pasa el mínimo.
            float largo = 28.7f, alAire = 0f, dt = 0.05f; int vueltas = 0; float t = 0f;
            Assert.IsFalse(MusicaLogic.TocaCambiar(largo - 0.1f, largo, largo - 0.1f, 11));
            while (!MusicaLogic.TocaCambiar(t, largo, alAire, 11) && alAire < 1000f)
            {
                t += dt; alAire += dt;
                if (t >= largo) { t -= largo; vueltas++; }
            }
            Assert.GreaterOrEqual(alAire + MusicaLogic.Cruce, MusicaLogic.MinimoAlAire);
            Assert.Less(alAire, MusicaLogic.MinimoAlAire + largo);
            Assert.AreEqual(5, vueltas);
        }

        [Test]
        public void Con_un_solo_tema_no_hay_a_quien_darle_paso()
        {
            Assert.IsFalse(MusicaLogic.TocaCambiar(205f, 206f, 500f, 1));
            Assert.IsFalse(MusicaLogic.TocaCambiar(205f, 206f, 500f, 0));
            Assert.IsFalse(MusicaLogic.TocaCambiar(0f, 0f, 500f, 11));
        }

        [Test]
        public void El_tema_guardado_se_busca_por_su_clave()
        {
            var claves = new[] { "01_milonga", "08_montego", "09_maccary_bay" };
            Assert.AreEqual(2, MusicaLogic.IndiceDe(claves, "09_maccary_bay", 1));
            Assert.AreEqual(1, MusicaLogic.IndiceDe(claves, "un_tema_que_se_saco", 1));
            Assert.AreEqual(1, MusicaLogic.IndiceDe(claves, "", 1));
            Assert.AreEqual(1, MusicaLogic.IndiceDe(claves, null, 1));
            Assert.AreEqual(2, MusicaLogic.IndiceDe(claves, null, 99));
            Assert.AreEqual(-1, MusicaLogic.IndiceDe(new string[0], "08_montego", 0));
            Assert.AreEqual(-1, MusicaLogic.IndiceDe(null, "08_montego", 0));
        }

        [Test]
        public void El_parlante_se_mueve_igual_con_la_musica_fuerte_o_bajita()
        {
            float picoA = 0f, picoB = 0f;
            float fuerte = MusicaLogic.Pulso(0.30f, ref picoA, 0.016f);
            float bajita = MusicaLogic.Pulso(0.03f, ref picoB, 0.016f);
            Assert.AreEqual(1f, fuerte, 1e-5f);
            Assert.AreEqual(1f, bajita, 1e-5f);
            Assert.AreEqual(0.5f, MusicaLogic.Pulso(0.15f, ref picoA, 0f), 1e-5f);
        }

        [Test]
        public void En_silencio_el_parlante_queda_quieto()
        {
            float pico = 0f;
            Assert.AreEqual(0f, MusicaLogic.Pulso(0f, ref pico, 0.016f));
            pico = 0.3f;
            Assert.AreEqual(0f, MusicaLogic.Pulso(0f, ref pico, 0.016f));
        }

        [Test]
        public void El_pico_se_olvida_y_un_pasaje_suave_vuelve_a_mover_el_parlante()
        {
            float pico = 0.3f;
            float antes = MusicaLogic.Pulso(0.03f, ref pico, 0.016f);
            for (int i = 0; i < 60 * 20; i++) MusicaLogic.Pulso(0.03f, ref pico, 1f / 60f);
            float despues = MusicaLogic.Pulso(0.03f, ref pico, 1f / 60f);
            Assert.Less(antes, 0.2f);
            Assert.AreEqual(1f, despues, 1e-3f);
        }
    }
}
