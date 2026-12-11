using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // Lógica pura del HUD: tramos del tanque, frase del Gordo y anillos de rebrote.
    public sealed class HudLogicTests
    {
        // ───────── tanque ─────────
        [Test]
        public void Tanque_vacio_no_tiene_tramos()
        {
            Assert.AreEqual(0, HudLogic.Tramos(new int[0], 10).Count);
        }

        [Test]
        public void Tandas_seguidas_de_la_misma_raza_van_en_un_solo_tramo()
        {
            var t = HudLogic.Tramos(new[] { 0, 0, 0, 2, 2, 0 }, 10);
            Assert.AreEqual(3, t.Count);
            Assert.AreEqual(0, t[0].raza); Assert.AreEqual(0.3f, t[0].frac, 1e-5f);
            Assert.AreEqual(2, t[1].raza); Assert.AreEqual(0.2f, t[1].frac, 1e-5f);
            Assert.AreEqual(0, t[2].raza); Assert.AreEqual(0.1f, t[2].frac, 1e-5f);
        }

        [Test]
        public void Tanque_lleno_suma_el_cien_por_ciento()
        {
            var t = HudLogic.Tramos(new[] { 1, 1, 3, 3, 3 }, 5);
            float sum = 0; foreach (var x in t) sum += x.frac;
            Assert.AreEqual(1f, sum, 1e-5f);
        }

        [Test]
        public void Pasado_el_maximo_lo_que_sobra_se_suma_al_ultimo_tramo()
        {
            var tank = new List<int>();
            for (int i = 0; i < 6; i++) tank.Add(i % 2);          // 0,1,0,1,0,1: seis tramos de uno
            var t = HudLogic.Tramos(tank, 6, 4);
            Assert.AreEqual(4, t.Count);
            Assert.AreEqual(1, t[3].raza);                         // conserva el color del último que entró
            Assert.AreEqual(3f / 6, t[3].frac, 1e-5f);             // él más los dos que sobraron
            float sum = 0; foreach (var x in t) sum += x.frac;
            Assert.AreEqual(1f, sum, 1e-5f);
        }

        [Test]
        public void Reusa_la_lista_que_le_pasan_y_la_limpia()
        {
            var into = new List<HudLogic.Tramo> { new HudLogic.Tramo(5, 1) };
            var t = HudLogic.Tramos(new[] { 2 }, 4, HudLogic.MaxTramos, into);
            Assert.AreSame(into, t);
            Assert.AreEqual(1, t.Count); Assert.AreEqual(2, t[0].raza);
        }

        [Test]
        public void Capacidad_cero_no_divide_por_cero()
        {
            Assert.AreEqual(0, HudLogic.Tramos(new[] { 1, 1 }, 0).Count);
        }

        // ───────── el Gordo ─────────
        [Test]
        public void Recien_comprado_gana_a_todo()
        {
            var f = HudLogic.GordoFrase("Tijera", 10, 10, 0, "Corral 2", 500);
            Assert.AreEqual("¿Tijera? Buena compra. Ahora a laburar, nene.", f);
        }

        [Test]
        public void Con_el_tanque_lleno_te_manda_a_la_tolva()
        {
            var f = HudLogic.GordoFrase(null, 10, 10, 9999, "Corral 2", 5);
            Assert.AreEqual("Tenés el tanque lleno. Primero vaciá eso en la tolva.", f);
        }

        [Test]
        public void Si_no_queda_nada_por_comprar_habla_de_la_deuda()
        {
            var f = HudLogic.GordoFrase(null, 0, 10, 50, null, 0);
            Assert.AreEqual("Ya no te queda nada por comprar. Ahora, a pagar la deuda.", f);
        }

        [Test]
        public void Si_te_alcanza_te_apura()
        {
            var f = HudLogic.GordoFrase(null, 0, 10, 150, "Corral 2", 150);
            Assert.AreEqual("Con $150 te alcanza para Corral 2. ¿Qué esperás?", f);
        }

        [Test]
        public void Si_no_te_alcanza_te_dice_cuanto_falta()
        {
            var f = HudLogic.GordoFrase(null, 0, 10, 120, "Corral 2", 150);
            Assert.AreEqual("¿Corral 2? Te faltan $30. Andá a cosechar.", f);
        }

        // ───────── anillos de rebrote ─────────
        [Test]
        public void De_cerca_el_anillo_esta_entero()
        {
            Assert.IsTrue(HudLogic.RingCercano(5.9f));
            Assert.IsFalse(HudLogic.RingCercano(6f));
            Assert.AreEqual(1f, HudLogic.RingAlpha(3, 500), 1e-5f);
        }

        [Test]
        public void A_media_distancia_queda_en_ochenta_y_se_funde_hasta_desaparecer()
        {
            Assert.AreEqual(0.8f, HudLogic.RingAlpha(8, 500), 1e-5f);
            Assert.AreEqual(0.8f, HudLogic.RingAlpha(10, 500), 1e-5f);
            float medio = HudLogic.RingAlpha(12, 500);
            Assert.Less(medio, 0.8f); Assert.Greater(medio, 0f);
            Assert.AreEqual(0f, HudLogic.RingAlpha(14, 500), 1e-5f);
            Assert.AreEqual(0f, HudLogic.RingAlpha(20, 500), 1e-5f);
        }

        [Test]
        public void Se_aparta_de_la_mira()
        {
            Assert.AreEqual(0f, HudLogic.RingAlpha(3, 0), 1e-5f);
            Assert.AreEqual(0.5f, HudLogic.RingAlpha(3, 30), 1e-5f);
            Assert.AreEqual(1f, HudLogic.RingAlpha(3, 60), 1e-5f);
        }

        [Test]
        public void Los_segundos_redondean_para_arriba_y_nunca_son_negativos()
        {
            Assert.AreEqual(30, HudLogic.RingSegundos(0, 30));
            Assert.AreEqual(15, HudLogic.RingSegundos(0.5f, 30));
            Assert.AreEqual(1, HudLogic.RingSegundos(0.99f, 30));
            Assert.AreEqual(0, HudLogic.RingSegundos(1, 30));
            Assert.AreEqual(0, HudLogic.RingSegundos(1.2f, 30));
        }

        [Test]
        public void Dos_anillos_pegados_dejan_solo_el_primero()
        {
            var puestos = new List<Vector2> { new Vector2(100, 100) };
            Assert.IsTrue(HudLogic.RingTapado(puestos, new Vector2(120, 110)));
            Assert.IsFalse(HudLogic.RingTapado(puestos, new Vector2(140, 100)));
            Assert.IsFalse(HudLogic.RingTapado(new List<Vector2>(), new Vector2(0, 0)));
        }
    }
}
