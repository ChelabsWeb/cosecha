using NUnit.Framework;

namespace Cosecha.Tests
{
    // Hallazgos (ROADMAP §6c): el copo de crema y la barra Dubai que aparecen entre las plantas.
    // Se comen por un power up o se venden. Números aprobados por el usuario el 11/12/26.
    public sealed class HallazgosTests
    {
        static GameState Nuevo() => new GameState();

        // ---------- cuándo y qué aparece ----------
        [Test]
        public void La_espera_va_de_dos_a_tres_minutos()
        {
            Assert.AreEqual(120f, Hallazgos.Espera(0f), 1e-4f);
            Assert.AreEqual(180f, Hallazgos.Espera(1f), 1e-4f);
            Assert.AreEqual(150f, Hallazgos.Espera(0.5f), 1e-4f);
        }

        [Test]
        public void El_copo_es_lo_comun_y_la_barra_lo_raro()
        {
            Assert.AreEqual(Hallazgo.Barra, Hallazgos.Tipo(0f));
            Assert.AreEqual(Hallazgo.Barra, Hallazgos.Tipo(0.19f));
            Assert.AreEqual(Hallazgo.Copo, Hallazgos.Tipo(0.2f));
            Assert.AreEqual(Hallazgo.Copo, Hallazgos.Tipo(0.99f));
            int barras = 0;
            for (int i = 0; i < 1000; i++) if (Hallazgos.Tipo(i / 1000f) == Hallazgo.Barra) barras++;
            Assert.AreEqual(200, barras);
        }

        [Test]
        public void Al_arrancar_no_hay_nada_y_aparece_al_cumplirse_la_espera()
        {
            var r = new HallazgoReloj(0.5f);   // espera de 150 s
            Assert.AreEqual(Hallazgo.Ninguno, r.Actual);
            Assert.AreEqual(HallazgoEvento.Nada, r.Tick(149f, 0.9f));
            Assert.AreEqual(Hallazgo.Ninguno, r.Actual);
            Assert.AreEqual(HallazgoEvento.Aparece, r.Tick(1.5f, 0.9f));
            Assert.AreEqual(Hallazgo.Copo, r.Actual);
        }

        [Test]
        public void Aparece_uno_a_la_vez()
        {
            var r = new HallazgoReloj(0f);
            r.Tick(120f, 0.1f);
            Assert.AreEqual(Hallazgo.Barra, r.Actual);
            for (int i = 0; i < 59; i++) Assert.AreEqual(HallazgoEvento.Nada, r.Tick(1f, 0.9f));
            Assert.AreEqual(Hallazgo.Barra, r.Actual);
        }

        [Test]
        public void Si_no_lo_agarras_en_60_s_se_derrite_y_vuelve_a_esperar()
        {
            var r = new HallazgoReloj(0f);
            r.Tick(120f, 0.9f);
            Assert.AreEqual(HallazgoEvento.Nada, r.Tick(59.9f, 0.9f));
            Assert.AreEqual(HallazgoEvento.SeDerrite, r.Tick(0.2f, 0.5f));
            Assert.AreEqual(Hallazgo.Ninguno, r.Actual);
            Assert.AreEqual(150f, r.Espera, 1e-3f);
        }

        [Test]
        public void El_derretido_arranca_en_los_ultimos_15_segundos()
        {
            Assert.AreEqual(0f, Hallazgos.Derretido(0f), 1e-5f);
            Assert.AreEqual(0f, Hallazgos.Derretido(45f), 1e-5f);
            Assert.AreEqual(0.5f, Hallazgos.Derretido(52.5f), 1e-5f);
            Assert.AreEqual(1f, Hallazgos.Derretido(60f), 1e-5f);
            Assert.AreEqual(1f, Hallazgos.Derretido(99f), 1e-5f);
        }

        [Test]
        public void Cae_entre_la_planta_y_su_vecina_mas_cercana_del_mismo_corral()
        {
            var p = new UnityEngine.Vector2(0, 0);
            var mismas = new[] { new UnityEngine.Vector2(0, 0), new UnityEngine.Vector2(3, 0), new UnityEngine.Vector2(0, 1.2f) };
            var l = Hallazgos.Lugar(p, mismas);
            Assert.AreEqual(0f, l.x, 1e-5f);
            Assert.AreEqual(0.6f, l.y, 1e-5f);
        }

        [Test]
        public void Sin_vecina_cae_al_pie_de_la_planta()
        {
            var p = new UnityEngine.Vector2(2, 5);
            var l = Hallazgos.Lugar(p, new[] { p });
            Assert.AreEqual(p, l);
            Assert.AreEqual(p, Hallazgos.Lugar(p, new UnityEngine.Vector2[0]));
        }

        // ---------- comer ----------
        [Test]
        public void Comer_el_copo_da_azucar_velocidad_por_14_durante_30_s()
        {
            var r = new HallazgoReloj(0f);
            r.Tick(120f, 0.9f);
            Assert.AreEqual(Hallazgo.Copo, r.Comer(0.5f));
            Assert.AreEqual(Hallazgo.Ninguno, r.Actual);
            Assert.AreEqual(1.4f, r.VelMult, 1e-5f);
            Assert.AreEqual(1, r.CosechaMult);
            r.Tick(29.9f, 0.5f);
            Assert.AreEqual(1.4f, r.VelMult, 1e-5f);
            r.Tick(0.2f, 0.5f);
            Assert.AreEqual(1f, r.VelMult, 1e-5f);
        }

        [Test]
        public void Comer_la_barra_da_cosecha_doble_durante_20_s()
        {
            var r = new HallazgoReloj(0f);
            r.Tick(120f, 0.1f);
            Assert.AreEqual(Hallazgo.Barra, r.Comer(0.5f));
            Assert.AreEqual(2, r.CosechaMult);
            Assert.AreEqual(1f, r.VelMult, 1e-5f);
            r.Tick(19.9f, 0.5f);
            Assert.AreEqual(2, r.CosechaMult);
            r.Tick(0.2f, 0.5f);
            Assert.AreEqual(1, r.CosechaMult);
        }

        [Test]
        public void Comer_otro_igual_vuelve_a_llenar_el_tiempo_sin_sumar()
        {
            var r = new HallazgoReloj(0f);
            r.Tick(120f, 0.9f); r.Comer(0f);
            r.Tick(20f, 0.9f);
            Assert.AreEqual(10f, r.Azucar, 1e-3f);
            r.Tick(100f, 0.9f);   // aparece otro copo (espera de 120 s)
            Assert.AreEqual(Hallazgo.Copo, r.Actual);
            r.Comer(0f);
            Assert.AreEqual(Hallazgos.AzucarDura, r.Azucar, 1e-3f);
        }

        [Test]
        public void Los_dos_power_ups_se_pueden_tener_a_la_vez()
        {
            var r = new HallazgoReloj(0f);
            r.Tick(120f, 0.9f); r.Comer(0f);
            r.Forzar(Hallazgo.Barra); r.Comer(0f);   // por ahora no pasa jugando (2 min entre uno y otro), pero no se pisan
            Assert.AreEqual(1.4f, r.VelMult, 1e-5f);
            Assert.AreEqual(2, r.CosechaMult);
        }

        [Test]
        public void Sin_nada_en_el_piso_comer_no_hace_nada()
        {
            var r = new HallazgoReloj(0.3f);
            Assert.AreEqual(Hallazgo.Ninguno, r.Comer(0.5f));
            Assert.AreEqual(1f, r.VelMult, 1e-5f);
            Assert.AreEqual(1, r.CosechaMult);
        }

        [Test]
        public void Agarrarlo_reinicia_la_espera_del_proximo()
        {
            var r = new HallazgoReloj(0f);
            r.Tick(120f, 0.9f);
            r.Tick(30f, 0.9f);
            r.Comer(1f);
            Assert.AreEqual(180f, r.Espera, 1e-3f);
        }

        [Test]
        public void Descartar_lo_saca_sin_dar_power_up()
        {
            var r = new HallazgoReloj(0f);
            r.Tick(120f, 0.1f);
            r.Descartar(1f);
            Assert.AreEqual(Hallazgo.Ninguno, r.Actual);
            Assert.AreEqual(1, r.CosechaMult);
            Assert.AreEqual(1f, r.VelMult, 1e-5f);
            Assert.AreEqual(180f, r.Espera, 1e-3f);
        }

        // ---------- vender ----------
        [Test]
        public void La_mejor_raza_es_el_ultimo_corral_abierto()
        {
            var s = Nuevo();
            Assert.AreEqual(0, Hallazgos.MejorRaza(s));
            s.plantas[1] = 4; s.plantas[2] = 4;
            Assert.AreEqual(2, Hallazgos.MejorRaza(s));
        }

        [Test]
        public void El_copo_vale_15_pistachos_y_la_barra_40_de_la_mejor_raza()
        {
            var s = Nuevo();
            Assert.AreEqual(15f * Economy.Valor[0], Hallazgos.Precio(s, Hallazgo.Copo), 1e-3f);
            Assert.AreEqual(40f * Economy.Valor[0], Hallazgos.Precio(s, Hallazgo.Barra), 1e-3f);
            s.plantas[1] = 4; s.plantas[2] = 4;
            Assert.AreEqual(15f * Economy.Valor[2], Hallazgos.Precio(s, Hallazgo.Copo), 1e-3f);
            Assert.AreEqual(0f, Hallazgos.Precio(s, Hallazgo.Ninguno), 1e-5f);
        }

        [Test]
        public void El_Tostadero_sube_el_precio_y_la_venta_por_mayor_no()
        {
            var s = Nuevo();
            s.SetLv("tost", 2); s.mayor = 3;
            Assert.AreEqual(40f * Economy.Valor[0] * Economy.TostMult(2), Hallazgos.Precio(s, Hallazgo.Barra), 1e-3f);
        }

        [Test]
        public void Vender_cobra_lo_que_vale_y_lo_saca_del_piso()
        {
            var s = Nuevo();
            var r = new HallazgoReloj(0f);
            r.Tick(120f, 0.1f);
            float antes = s.money;
            float v = r.Vender(s, 0.5f);
            Assert.AreEqual(40f, v, 1e-3f);
            Assert.AreEqual(antes + 40f, s.money, 1e-3f);
            Assert.AreEqual(40f, s.earned, 1e-3f);
            Assert.AreEqual(Hallazgo.Ninguno, r.Actual);
            Assert.AreEqual(1, r.CosechaMult);   // vender no da power up
            Assert.AreEqual(150f, r.Espera, 1e-3f);
        }

        [Test]
        public void Vender_sin_nada_no_cobra()
        {
            var s = Nuevo();
            var r = new HallazgoReloj(0f);
            Assert.AreEqual(0f, r.Vender(s, 0.5f), 1e-5f);
            Assert.AreEqual(0f, s.money, 1e-5f);
        }

        // ---------- textos ----------
        [Test]
        public void Nombres_y_rotulos()
        {
            Assert.AreEqual("Copo de crema", Hallazgos.Nombre(Hallazgo.Copo));
            Assert.AreEqual("Barra Dubai", Hallazgos.Nombre(Hallazgo.Barra));
            Assert.AreEqual("Azúcar · 12 s", Hallazgos.Rotulo("Azúcar", 11.2f));
            Assert.AreEqual("Subidón Dubai · 1 s", Hallazgos.Rotulo("Subidón Dubai", 0.01f));
        }
    }
}
