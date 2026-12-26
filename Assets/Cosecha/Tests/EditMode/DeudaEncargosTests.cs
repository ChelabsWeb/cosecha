using NUnit.Framework;

namespace Cosecha.Tests
{
    // 15/12: la deuda en cuotas y los encargos del Gordo (PROGRESION.md, tanda 5).
    public sealed class DeudaEncargosTests
    {
        static GameState ConAspi(float plata = 0)
        {
            var s = new GameState { money = plata };
            s.Give("tijeras"); s.Give("aspi");
            return s;
        }

        // ───────── deuda ─────────

        [Test]
        public void Las_ocho_cuotas_suman_lo_que_costaba_la_quebrada()
        {
            float t = 0; foreach (var m in Deuda.Monto) t += m;
            Assert.AreEqual(8, Deuda.Cuotas);
            Assert.AreEqual(Deuda.Total, t);
            Assert.AreEqual(Deuda.Total, Deuda.Resta(new GameState()));
            Assert.IsNull(Economy.Tool("campo"));
        }

        [Test]
        public void Las_cuotas_suben_y_cada_una_tiene_su_texto()
        {
            for (int i = 1; i < Deuda.Cuotas; i++) Assert.Greater(Deuda.Monto[i], Deuda.Monto[i - 1]);
            Assert.AreEqual(Deuda.Cuotas, Deuda.Texto.Length);
        }

        [Test]
        public void Pagar_cobra_la_cuota_y_pasa_a_la_siguiente()
        {
            var s = new GameState { money = Deuda.Monto[0] + 50 };
            Assert.AreEqual("Cuota 1 de 8", Deuda.Nombre(s));
            Assert.AreEqual(0, Deuda.Pagar(s));
            Assert.AreEqual(50f, s.money);
            Assert.AreEqual(1, s.cuotas);
            Assert.AreEqual(Deuda.Monto[1], Deuda.Proxima(s));
            Assert.AreEqual("Cuota 2 de 8", Deuda.Nombre(s));
            Assert.AreEqual(-1, Deuda.Pagar(s), "no alcanza");
            Assert.AreEqual(50f, s.money);
        }

        [Test]
        public void Se_paga_desde_la_tienda_arriba_de_todo()
        {
            var s = ConAspi(Deuda.Monto[0]);
            var k = Tienda.Claves(s, Pestana.Herramientas);
            Assert.AreEqual(Deuda.Key, k[0]);
            Assert.IsTrue(Economy.CanBuy(s, Deuda.Key, out float c, out string b));
            Assert.AreEqual(Deuda.Monto[0], c); Assert.IsNull(b);
            Assert.IsTrue(Economy.TryBuy(s, Deuda.Key));
            Assert.AreEqual(1, s.cuotas);
            Assert.IsFalse(s.Has(Deuda.Key), "no queda como herramienta comprada");
            Assert.AreEqual("Cuota 2 de 8", Tienda.Nombre(Deuda.Key, s));
            StringAssert.StartsWith("Quedan", Economy.Effect(s, Deuda.Key));
        }

        [Test]
        public void La_ultima_cuota_cierra_la_chacra()
        {
            var s = new GameState { cuotas = 7, money = Deuda.Monto[7] + 100 };
            StringAssert.Contains("La última", Deuda.Desc(s));
            Assert.AreEqual(7, Deuda.Pagar(s));
            Assert.IsTrue(Deuda.Saldada(s));
            Assert.IsTrue(s.won);
            Assert.AreEqual(0f, Deuda.Proxima(s));
            Assert.IsFalse(Economy.CanBuy(s, Deuda.Key, out _, out string b));
            Assert.AreEqual("Saldada", b);
            CollectionAssert.DoesNotContain(Tienda.Claves(s, Pestana.Herramientas), Deuda.Key);
        }

        [Test]
        public void La_multa_se_suma_a_la_cuota_en_curso_y_se_borra_al_pagar()
        {
            var s = new GameState { cuotas = 2, multa = 40, money = Deuda.Monto[2] + 650 };
            Assert.AreEqual(Deuda.Monto[2] + 40, Deuda.Proxima(s));
            StringAssert.Contains("multas", Deuda.Desc(s));
            Assert.AreEqual(Deuda.Total - Deuda.Monto[0] - Deuda.Monto[1] + 40, Deuda.Resta(s));
            Deuda.Pagar(s);
            Assert.AreEqual(610f, s.money);
            Assert.AreEqual(0f, s.multa);
            Assert.AreEqual(Deuda.Monto[3], Deuda.Proxima(s));
        }

        [Test]
        public void La_barra_muestra_cuanto_de_la_cuota_tenes()
        {
            Assert.AreEqual(0.5f, Deuda.Avance(new GameState { money = Deuda.Monto[0] / 2 }), 1e-4);
            Assert.AreEqual(1f, Deuda.Avance(new GameState { money = 5000 }));
        }

        // ───────── encargos ─────────

        [Test]
        public void Arrancan_con_la_aspiradora_y_terminan_con_la_deuda()
        {
            Assert.IsFalse(Encargos.Activos(new GameState()));
            var s = ConAspi();
            Assert.IsTrue(Encargos.Activos(s));
            s.cuotas = Deuda.Cuotas;
            Assert.IsFalse(Encargos.Activos(s));
        }

        [Test]
        public void El_primero_llega_al_minuto_y_los_demas_cada_dos()
        {
            var s = ConAspi();
            Assert.AreEqual(EventoEncargo.Nada, Encargos.Tick(s, 59, false, 0));
            Assert.AreEqual(EventoEncargo.Nuevo, Encargos.Tick(s, 1.5f, false, 0));
            Assert.IsTrue(Encargos.Hay(s));
            Assert.AreEqual(0, Encargos.Raza(s), "solo está el primer corral");
            Assert.AreEqual(Encargos.Plazo, s.encResta);
            // se vence y el siguiente espera Entre
            Assert.AreEqual(EventoEncargo.Vencido, Encargos.Tick(s, Encargos.Plazo + 0.1f, false, 0));
            Assert.AreEqual(EventoEncargo.Nada, Encargos.Tick(s, 100, false, 0));
            Assert.AreEqual(EventoEncargo.Nuevo, Encargos.Tick(s, 21, false, 0));
        }

        [Test]
        public void Sin_aspiradora_o_en_la_casa_no_corre_el_reloj()
        {
            var s = new GameState();
            Assert.AreEqual(EventoEncargo.Nada, Encargos.Tick(s, 500, false, 0));
            s = ConAspi();
            Assert.AreEqual(EventoEncargo.Nada, Encargos.Tick(s, 500, true, 0));
            Assert.AreEqual(0f, s.encEspera);
            Encargos.Tick(s, 61, false, 0);
            float resta = s.encResta;
            Encargos.Tick(s, 30, true, 0);
            Assert.AreEqual(resta, s.encResta);
        }

        [Test]
        public void Pide_tu_ritmo_de_cuarenta_segundos_redondeado_a_cinco()
        {
            // 1,5 cogollos por segundo → 60; el corral da de sobra
            Assert.AreEqual(60, Encargos.Pedido(1.5f, 16, 2, 15));
            Assert.AreEqual(45, Encargos.Pedido(1.1f, 16, 2, 15));
            // sin ritmo, el mínimo
            Assert.AreEqual(Encargos.Minimo, Encargos.Pedido(0, 16, 2, 15));
        }

        [Test]
        public void Nunca_pide_mas_de_lo_que_da_el_corral()
        {
            // 4 plantas de 1 cogollo con rebrote de 40 s: dan 16 en el plazo; el tope es el 60 %, unos 10
            Assert.AreEqual(16f, Encargos.DaElCorral(4, 1, 40), 1e-4);
            Assert.AreEqual(10, Encargos.Pedido(50f, 4, 1, 40));
        }

        [Test]
        public void El_ritmo_es_una_media_que_sube_al_entregar_y_baja_con_el_tiempo()
        {
            float r = Encargos.Suma(0, 90);
            Assert.AreEqual(1f, r, 1e-4);
            Assert.AreEqual(r * System.Math.Exp(-1), Encargos.Decae(r, Encargos.Tau), 1e-4);
            Assert.AreEqual(r, Encargos.Decae(r, -5), 1e-6);
        }

        [Test]
        public void No_repite_la_raza_del_anterior_si_hay_otra()
        {
            var p = new[] { 8, 4, 4, 0, 0, 0 };
            Assert.AreEqual(1, Encargos.ElegirRaza(p, 0, 0f));
            Assert.AreEqual(2, Encargos.ElegirRaza(p, 0, 0.99f));
            Assert.AreEqual(0, Encargos.ElegirRaza(new[] { 8, 0, 0, 0, 0, 0 }, 0, 0.5f), "si hay uno solo, repite");
            Assert.AreEqual(-1, Encargos.ElegirRaza(new[] { 0, 0, 0, 0, 0, 0 }, -1, 0.5f));
        }

        [Test]
        public void Entregar_la_raza_pedida_completa_y_paga_el_premio()
        {
            var s = ConAspi(); s.plantas[1] = 4;
            Encargos.Tick(s, 61, false, 0.99f);
            Assert.AreEqual(1, Encargos.Raza(s));
            int pide = s.encPide;
            float premio = s.encPremio;
            Assert.AreEqual(Encargos.Extra * pide * Economy.ValorCogollo(s, 1), premio, 0.5f);
            Assert.IsFalse(Encargos.Entrega(s, 0, 100), "otra raza no cuenta");
            Assert.AreEqual(0, s.encLleva);
            Assert.IsFalse(Encargos.Entrega(s, 1, pide - 1));
            Assert.AreEqual(1, Encargos.Falta(s));
            Assert.IsTrue(Encargos.Entrega(s, 1, 5));
            Assert.AreEqual(premio, s.money);
            Assert.AreEqual(premio, s.earned);
            Assert.AreEqual(1, s.encHechos);
            Assert.IsFalse(Encargos.Hay(s));
        }

        [Test]
        public void Si_se_vence_la_mitad_del_premio_va_a_la_deuda()
        {
            var s = ConAspi(500);
            Encargos.Tick(s, 61, false, 0);
            float premio = s.encPremio;
            Assert.AreEqual(EventoEncargo.Vencido, Encargos.Tick(s, Encargos.Plazo, false, 0));
            Assert.AreEqual(Encargos.Multa(premio), s.multa);
            Assert.AreEqual(500f, s.money, "no te saca plata");
            Assert.AreEqual(1, s.encFallados);
            Assert.AreEqual(Deuda.Monto[0] + s.multa, Deuda.Proxima(s));
        }

        [Test]
        public void El_premio_y_el_pedido_quedan_fijos_aunque_cambie_el_ritmo()
        {
            var s = ConAspi(); s.encRitmo = 1.5f;
            Encargos.Tick(s, 61, false, 0);
            int pide = s.encPide; float premio = s.encPremio;
            Encargos.Entrega(s, 3, 500);   // otra raza: sube el ritmo, no el pedido
            Assert.AreEqual(pide, s.encPide);
            Assert.AreEqual(premio, s.encPremio);
            Assert.Greater(s.encRitmo, 1.5f);
        }

        [Test]
        public void Con_la_deuda_saldada_se_cierra_el_que_corria()
        {
            var s = ConAspi();
            Encargos.Tick(s, 61, false, 0);
            s.cuotas = Deuda.Cuotas;
            Assert.AreEqual(EventoEncargo.Nada, Encargos.Tick(s, 1, false, 0));
            Assert.IsFalse(Encargos.Hay(s));
            Assert.AreEqual(0f, s.multa);
        }

        [Test]
        public void Textos_del_encargo()
        {
            var s = ConAspi(); s.encRitmo = 0.75f;   // 0,75 por segundo durante 40 s
            Encargos.Nuevo(s, 0);
            Assert.AreEqual($"Traeme 30 de {Razas.Nombres[0]}", Encargos.Frase(s));
            StringAssert.Contains("en 2 minutos", Encargos.Grito(s));
            Assert.AreEqual("1:05", Encargos.Reloj(64.2f));
            Assert.AreEqual("0:00", Encargos.Reloj(-3));
        }

        [Test]
        public void Una_partida_vieja_arranca_sin_deuda_pagada_ni_encargo()
        {
            var s = GameState.FromJson("{\"money\":10}");
            Assert.AreEqual(0, s.cuotas);
            Assert.IsFalse(Encargos.Hay(s));
            Assert.AreEqual(Deuda.Monto[0], Deuda.Proxima(s));
        }
    }
}
