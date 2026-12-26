using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    public class AjustesTests
    {
        // ───────── sonido ─────────
        [TestCase(0.5f, 0.5f)]
        [TestCase(-1f, 0f)]
        [TestCase(3f, 1f)]
        [TestCase(0.52f, 0.5f)]
        [TestCase(0.53f, 0.55f)]
        public void El_volumen_queda_entre_cero_y_uno_de_a_cinco(float v, float espera)
            => Assert.AreEqual(espera, Ajustes.Vol(v), 0.0001f);

        [Test] public void Un_volumen_roto_vuelve_al_tope() => Assert.AreEqual(1f, Ajustes.Vol(float.NaN));

        [Test]
        public void Un_grupo_suena_el_general_por_el_suyo()
        {
            Assert.AreEqual(0.25f, Ajustes.Suena(0.5f, 0.5f), 0.0001f);
            Assert.AreEqual(0f, Ajustes.Suena(0f, 1f));
            Assert.AreEqual(1f, Ajustes.Suena(1f, 1f));
        }

        [Test]
        public void El_volumen_se_lee_en_porcentaje()
        {
            Assert.AreEqual("80\u00a0%", Ajustes.Pct(0.8f));
            Assert.AreEqual("0\u00a0%", Ajustes.Pct(-2f));
            Assert.AreEqual("100\u00a0%", Ajustes.Pct(1f));
        }

        // ───────── mouse ─────────
        [TestCase(1f, 1f)]
        [TestCase(0.1f, Ajustes.SensMin)]
        [TestCase(9f, Ajustes.SensMax)]
        [TestCase(1.24f, 1.2f)]
        [TestCase(0f, Ajustes.SensBase)]
        [TestCase(-3f, Ajustes.SensBase)]
        public void La_sensibilidad_queda_en_su_rango(float v, float espera)
            => Assert.AreEqual(espera, Ajustes.Sens(v), 0.0001f);

        [Test] public void Una_sensibilidad_rota_vuelve_a_la_de_siempre() => Assert.AreEqual(Ajustes.SensBase, Ajustes.Sens(float.NaN));

        [Test]
        public void La_sensibilidad_se_escribe_con_coma()
        {
            Assert.AreEqual("1,0", Ajustes.SensTexto(1f));
            Assert.AreEqual("2,5", Ajustes.SensTexto(7f));
            Assert.AreEqual("0,3", Ajustes.SensTexto(0.3f));
        }

        [Test]
        public void Invertir_da_vuelta_solo_el_eje_de_arriba_y_abajo()
        {
            Assert.AreEqual(4f, Ajustes.MirarY(4f, false));
            Assert.AreEqual(-4f, Ajustes.MirarY(4f, true));
            Assert.AreEqual(0f, Ajustes.MirarY(0f, true));
        }

        // ───────── cámara ─────────
        [TestCase(70f, 70f)]
        [TestCase(40f, Ajustes.FovMin)]
        [TestCase(140f, Ajustes.FovMax)]
        [TestCase(77f, 75f)]
        [TestCase(78f, 80f)]
        [TestCase(0f, Ajustes.FovBase)]
        public void El_campo_de_vision_queda_en_su_rango_de_a_cinco(float v, float espera)
            => Assert.AreEqual(espera, Ajustes.Fov(v), 0.0001f);

        [Test] public void Un_campo_de_vision_roto_vuelve_al_de_siempre() => Assert.AreEqual(Ajustes.FovBase, Ajustes.Fov(float.NaN));
        [Test] public void El_campo_de_vision_se_lee_en_grados() => Assert.AreEqual("85°", Ajustes.FovTexto(85f));

        [Test]
        public void Con_menos_movimiento_no_hay_vaiven()
        {
            Assert.AreEqual(0f, Ajustes.Movimiento(3.5f, true));
            Assert.AreEqual(3.5f, Ajustes.Movimiento(3.5f, false));
        }

        // ───────── tamaño de la interfaz ─────────
        [TestCase(768, 1)]
        [TestCase(899, 1)]
        [TestCase(900, 0)]
        [TestCase(1080, 0)]
        [TestCase(1440, 0)]
        [TestCase(0, 0)]
        public void En_pantallas_bajas_la_interfaz_arranca_un_paso_mas_grande(int alto, int paso)
            => Assert.AreEqual(paso, Ajustes.TamanoInicial(alto));

        [Test]
        public void Lo_que_eligio_el_jugador_le_gana_a_la_pantalla()
        {
            Assert.AreEqual(0, Ajustes.Tamano(0, 768));
            Assert.AreEqual(2, Ajustes.Tamano(2, 1080));
            Assert.AreEqual(1, Ajustes.Tamano(Ajustes.SinElegir, 768));
            Assert.AreEqual(0, Ajustes.Tamano(Ajustes.SinElegir, 1080));
        }

        [Test]
        public void Un_paso_que_no_existe_vale_como_sin_elegir()
        {
            Assert.AreEqual(1, Ajustes.Tamano(7, 768));
            Assert.AreEqual(0, Ajustes.Tamano(-4, 1080));
        }

        [Test]
        public void Los_tres_pasos_son_cien_ciento_quince_y_ciento_treinta()
        {
            Assert.AreEqual(3, Ajustes.Tamanos.Length);
            Assert.AreEqual("100\u00a0%", Ajustes.TamanoTexto(0));
            Assert.AreEqual("115\u00a0%", Ajustes.TamanoTexto(1));
            Assert.AreEqual("130\u00a0%", Ajustes.TamanoTexto(2));
            Assert.AreEqual("130\u00a0%", Ajustes.TamanoTexto(9));
        }

        [Test]
        public void El_lienzo_se_achica_para_agrandar_la_interfaz()
        {
            Assert.AreEqual(new Vector2Int(1920, 1080), Ajustes.Lienzo(0));
            Assert.AreEqual(new Vector2Int(1670, 939), Ajustes.Lienzo(1));
            Assert.AreEqual(new Vector2Int(1477, 831), Ajustes.Lienzo(2));
            Assert.AreEqual(Ajustes.Lienzo(2), Ajustes.Lienzo(5));
            Assert.AreEqual(Ajustes.Lienzo(0), Ajustes.Lienzo(-1));
        }

        [Test]
        public void A_1366_por_768_un_texto_de_veinte_nunca_baja_de_catorce_reales()
        {
            for (int paso = 0; paso < Ajustes.Tamanos.Length; paso++)
                Assert.GreaterOrEqual(20f * 768f / Ajustes.Lienzo(paso).y, 14f, "paso " + paso);
        }

        [Test]
        public void Una_pieza_se_achica_lo_justo_para_entrar()
        {
            Assert.AreEqual(1f, Ajustes.Encaje(400, 300, 800, 600));
            Assert.AreEqual(0.5f, Ajustes.Encaje(1600, 300, 800, 600), 0.0001f);
            Assert.AreEqual(0.5f, Ajustes.Encaje(400, 1200, 800, 600), 0.0001f);
            Assert.AreEqual(0.25f, Ajustes.Encaje(1600, 2400, 800, 600), 0.0001f);
        }

        [Test]
        public void Sin_medidas_no_se_achica_nada()
        {
            Assert.AreEqual(1f, Ajustes.Encaje(0, 300, 800, 600));
            Assert.AreEqual(1f, Ajustes.Encaje(400, 300, 0, 600));
            Assert.AreEqual(1f, Ajustes.Encaje(400, float.NaN, 800, 600));
        }

        // ───────── pantalla y calidad ─────────
        [Test]
        public void El_modo_de_pantalla_que_no_existe_es_completa()
        {
            Assert.AreEqual(Ajustes.Ventana, Ajustes.Modo(1));
            Assert.AreEqual(Ajustes.Completa, Ajustes.Modo(0));
            Assert.AreEqual(Ajustes.Completa, Ajustes.Modo(8));
            Assert.AreEqual(2, Ajustes.Modos.Length);
        }

        [TestCase(1920, 1080, 1536, 864)]
        [TestCase(1366, 768, 1280, 720)]
        [TestCase(3840, 2160, 3072, 1728)]
        [TestCase(1280, 720, 1280, 720)]
        [TestCase(1024, 600, 1024, 600)]
        [TestCase(0, 0, 1280, 720)]
        public void La_ventana_entra_en_el_monitor(int w, int h, int ancho, int alto)
            => Assert.AreEqual(new Vector2Int(ancho, alto), Ajustes.VentanaDe(w, h));

        [Test]
        public void La_calidad_automatica_no_fija_la_escala()
        {
            Assert.AreEqual(-1f, Ajustes.EscalaFija(Ajustes.Automatica));
            Assert.AreEqual(-1f, Ajustes.EscalaFija(12));
            Assert.AreEqual(Calidad.Min, Ajustes.EscalaFija(Ajustes.Liviana));
            Assert.AreEqual(Calidad.Max, Ajustes.EscalaFija(Ajustes.Nitida));
            Assert.AreEqual(3, Ajustes.Calidades.Length);
        }

        // ───────── cosechar: mantener o alternar ─────────
        [Test]
        public void Manteniendo_cosecha_mientras_aprieta()
        {
            Assert.IsTrue(Ajustes.Gatillo(false, false, false, true, true));
            Assert.IsFalse(Ajustes.Gatillo(false, true, false, false, true));
        }

        [Test]
        public void Alternando_un_toque_prende_y_otro_apaga()
        {
            bool on = false;
            on = Ajustes.Gatillo(true, on, true, true, true); Assert.IsTrue(on, "el primer toque prende");
            on = Ajustes.Gatillo(true, on, false, true, true); Assert.IsTrue(on, "sigue con el botón todavía apretado");
            on = Ajustes.Gatillo(true, on, false, false, true); Assert.IsTrue(on, "sigue con el botón suelto");
            on = Ajustes.Gatillo(true, on, true, true, true); Assert.IsFalse(on, "el segundo toque apaga");
            on = Ajustes.Gatillo(true, on, false, false, true); Assert.IsFalse(on);
        }

        [Test]
        public void Si_no_se_puede_cosechar_se_apaga_solo()
        {
            Assert.IsFalse(Ajustes.Gatillo(true, true, false, false, false));
            Assert.IsFalse(Ajustes.Gatillo(true, false, true, true, false));
            Assert.IsFalse(Ajustes.Gatillo(false, false, false, true, false));
        }

        // ───────── la pausa ─────────
        [TestCase(0f, "menos de un minuto")]
        [TestCase(59f, "menos de un minuto")]
        [TestCase(60f, "1 minuto")]
        [TestCase(27 * 60f + 30f, "27 minutos")]
        [TestCase(3600f, "1 h")]
        [TestCase(3600f + 12 * 60f, "1 h 12 min")]
        [TestCase(-5f, "menos de un minuto")]
        public void El_tiempo_de_partida_se_cuenta_en_minutos(float seg, string espera)
            => Assert.AreEqual(espera, Ajustes.Jugado(seg));

        [TestCase(0f, "recién guardada")]
        [TestCase(1f, "guardada hace 1 s")]
        [TestCase(12.7f, "guardada hace 12 s")]
        [TestCase(125f, "guardada hace 2 min")]
        [TestCase(-1f, "sin guardar")]
        public void Dice_hace_cuanto_se_guardo(float seg, string espera)
            => Assert.AreEqual(espera, Ajustes.Guardada(seg));

        [Test] public void Una_cuenta_rota_dice_sin_guardar() => Assert.AreEqual("sin guardar", Ajustes.Guardada(float.NaN));

        // ───────── formas además de colores ─────────
        [TestCase("Mono con Navaja", "MN")]
        [TestCase("Zorrino Default", "ZD")]
        [TestCase("Gota Azul", "GA")]
        [TestCase("Champiñón", "CH")]
        [TestCase("  Oro   Negro ", "ON")]
        [TestCase("x", "X")]
        [TestCase("", "")]
        [TestCase(null, "")]
        public void La_sigla_es_la_inicial_de_la_primera_y_la_ultima_palabra(string nombre, string espera)
            => Assert.AreEqual(espera, HudLogic.Sigla(nombre));

        [Test]
        public void Ninguna_raza_comparte_sigla_con_otra()
        {
            var vistas = new System.Collections.Generic.HashSet<string>();
            foreach (var n in Razas.Nombres) Assert.IsTrue(vistas.Add(HudLogic.Sigla(n)), "repetida: " + n);
        }

        [Test]
        public void Ningun_hongo_comparte_sigla_con_otro()
        {
            var vistas = new System.Collections.Generic.HashSet<string>();
            foreach (var n in Hongos.Nombres) Assert.IsTrue(vistas.Add(HudLogic.Sigla(n)), "repetida: " + n);
        }

        [Test]
        public void Sobre_un_color_oscuro_la_letra_va_clara()
        {
            Assert.IsTrue(HudLogic.EsOscuro(new Color(0.15f, 0.16f, 0.25f)));
            Assert.IsFalse(HudLogic.EsOscuro(new Color(0.95f, 0.8f, 0.3f)));
            Assert.IsFalse(HudLogic.EsOscuro(Color.white)); Assert.IsTrue(HudLogic.EsOscuro(Color.black));
        }

        // ───────── la cuota en la pausa ─────────
        [Test]
        public void En_la_pausa_la_cuota_dice_cuando_vence()
        {
            var s = new GameState(); s.cuotaT = 0;
            StringAssert.StartsWith("vence en ", Pendientes.CuotaPausa(s));
            s.cuotaT = Deuda.Plazo[0] + 5;
            StringAssert.StartsWith("vencida", Pendientes.CuotaPausa(s));
            s.cuotas = Deuda.Cuotas;
            Assert.AreEqual("", Pendientes.CuotaPausa(s)); Assert.AreEqual("", Pendientes.CuotaPausa(null));
        }

        // ───────── se guardan y las viejas siguen cargando ─────────
        [Test]
        public void Las_opciones_nuevas_van_y_vuelven_del_archivo()
        {
            var o = new Opciones { volGeneral = 0.6f, volMusica = 0.25f, volEfectos = 0.9f, sensibilidad = 1.7f, invertirY = true, fov = 85f,
                                   pantalla = Ajustes.Ventana, calidad = Ajustes.Liviana, interfaz = 2, formas = true, menosMovimiento = true, alternar = true };
            var b = Opciones.FromJson(o.ToJson());
            Assert.AreEqual(0.6f, b.volGeneral, 0.0001f); Assert.AreEqual(0.25f, b.volMusica, 0.0001f); Assert.AreEqual(0.9f, b.volEfectos, 0.0001f);
            Assert.AreEqual(1.7f, b.sensibilidad, 0.0001f); Assert.IsTrue(b.invertirY); Assert.AreEqual(85f, b.fov, 0.0001f);
            Assert.AreEqual(Ajustes.Ventana, b.pantalla); Assert.AreEqual(Ajustes.Liviana, b.calidad); Assert.AreEqual(2, b.interfaz);
            Assert.IsTrue(b.formas); Assert.IsTrue(b.menosMovimiento); Assert.IsTrue(b.alternar);
        }

        [Test]
        public void Un_archivo_de_opciones_viejo_carga_con_lo_nuevo_de_fabrica()
        {
            var o = Opciones.FromJson("{\"fumar\":false,\"timba\":true,\"tercera\":true}");
            Assert.IsFalse(o.fumar); Assert.IsTrue(o.timba); Assert.IsTrue(o.tercera);
            Assert.AreEqual(1f, o.volGeneral); Assert.AreEqual(1f, o.volMusica); Assert.AreEqual(1f, o.volEfectos);
            Assert.AreEqual(Ajustes.SensBase, o.sensibilidad); Assert.IsFalse(o.invertirY); Assert.AreEqual(Ajustes.FovBase, o.fov);
            Assert.AreEqual(Ajustes.Completa, o.pantalla); Assert.AreEqual(Ajustes.Automatica, o.calidad);
            Assert.AreEqual(Ajustes.SinElegir, o.interfaz);
            Assert.IsFalse(o.formas); Assert.IsFalse(o.menosMovimiento); Assert.IsFalse(o.alternar);
        }

        [Test]
        public void Unas_opciones_rotas_se_acomodan_al_leerlas()
        {
            var o = Opciones.FromJson("{\"volGeneral\":7,\"volMusica\":-2,\"sensibilidad\":99,\"fov\":10,\"pantalla\":5,\"calidad\":-3,\"interfaz\":40}");
            Assert.AreEqual(1f, o.volGeneral); Assert.AreEqual(0f, o.volMusica);
            Assert.AreEqual(Ajustes.SensMax, o.sensibilidad, 0.0001f); Assert.AreEqual(Ajustes.FovMin, o.fov);
            Assert.AreEqual(Ajustes.Completa, o.pantalla); Assert.AreEqual(Ajustes.Automatica, o.calidad);
            Assert.AreEqual(Ajustes.SinElegir, o.interfaz);
        }
    }
}
