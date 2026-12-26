using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // 16/12: la cueva, tanda 5 (CAPITULO2.md): el rancho con la cama y el pizarrón de pedidos.
    // Decidido por el usuario: el NPC viene después (los pedidos salen en el pizarrón); dormir pasa una noche fija;
    // el plazo de los pedidos se cuenta en noches dormidas.
    public sealed class RanchoTests
    {
        // «razas»: cuántas de cueva tiene abiertas (la primera viene sola).
        static GameState Rico(int razas = Razas.Cueva, float plata = 1e9f)
        {
            var s = new GameState { money = plata };
            for (int c = 0; c < Razas.Count; c++) s.plantas[c] = 4;
            for (int i = 1; i < razas; i++) s.SetLv(Macetas.KeySemilla(i), 1);
            return s;
        }

        static void Luz(GameState s, int g, int nivel) { while (Macetas.Luz(s, g) < nivel) Assert.IsTrue(Macetas.TryBuy(s, Macetas.KeyLuz(g))); }

        // ───────── el pizarrón ─────────

        [Test]
        public void Sin_grupo_prendido_el_pizarron_no_pide_nada()
        {
            var s = Rico();
            Assert.IsFalse(Rancho.Abierto(s));
            Assert.IsFalse(Rancho.Primero(s, 0.3f));
            Assert.IsFalse(Rancho.Hay(s));
            var a = Rancho.Dormir(s, 0.3f);
            Assert.IsFalse(a.nuevo);
            Assert.AreEqual(1, s.noches, "la noche cuenta igual");
        }

        [Test]
        public void Al_prender_el_primer_grupo_aparece_el_primer_pedido_con_dos_noches()
        {
            var s = Rico();
            Luz(s, 0, 1);
            Assert.IsTrue(Rancho.Abierto(s));
            Assert.IsTrue(Rancho.Primero(s, 0.5f));
            Assert.IsTrue(Rancho.Hay(s));
            Assert.AreEqual(Rancho.Plazo, s.ranNoches);
            Assert.GreaterOrEqual(Rancho.Raza(s), 0);
            Assert.Greater(s.ranPide, 0);
            Assert.Greater(s.ranPremio, 0f);
            Assert.IsFalse(Rancho.Primero(s, 0.5f), "con uno corriendo no arma otro");
        }

        [Test]
        public void El_pedido_es_de_una_raza_de_cueva_abierta()
        {
            var s = Rico(razas: 2);
            Luz(s, 0, 1);
            bool primera = false, segunda = false;
            for (int i = 0; i < 20; i++)
            {
                s.ranRaza = 0; s.ranUltima = 0;
                Rancho.Nuevo(s, i / 20f);
                Assert.IsTrue(Razas.EsDeCueva(Rancho.Raza(s)), "abajo no se piden razas de la chacra");
                Assert.Less(Rancho.Raza(s), Razas.PrimeraCueva + 2);
                primera |= Rancho.Raza(s) == Razas.PrimeraCueva; segunda |= Rancho.Raza(s) == Razas.PrimeraCueva + 1;
            }
            Assert.IsTrue(primera && segunda, "salen las dos abiertas");
        }

        [Test]
        public void Un_pedido_viejo_de_una_raza_de_la_chacra_pasa_a_la_primera_de_cueva()
        {
            var s = Rico();
            Luz(s, 0, 1);
            s.ranRaza = 3 + 1; s.ranUltima = 2 + 1; s.ranPide = 40; s.ranLleva = 12; s.ranNoches = 1; s.ranPremio = 123f;
            Assert.IsTrue(Rancho.Migrar(s));
            Assert.AreEqual(Razas.PrimeraCueva, Rancho.Raza(s));
            Assert.AreEqual(40, s.ranPide); Assert.AreEqual(12, s.ranLleva); Assert.AreEqual(1, s.ranNoches);
            Assert.AreEqual(Rancho.Premio(s, Razas.PrimeraCueva, 40), s.ranPremio);
            Assert.AreEqual(0, s.ranUltima);
            Assert.IsFalse(Rancho.Migrar(s), "ya está al día");
            var vacio = Rico();
            Assert.IsFalse(Rancho.Migrar(vacio), "sin pedido no hay nada que cambiar");
        }

        [Test]
        public void El_primero_sale_una_sola_vez_y_los_demas_llegan_con_la_manana()
        {
            var s = Rico();
            Luz(s, 0, 1);
            Rancho.Primero(s, 0.1f);
            Assert.IsTrue(Rancho.Entrega(s, Rancho.Raza(s), s.ranPide));
            Assert.IsFalse(Rancho.Hay(s));
            Assert.IsFalse(Rancho.Primero(s, 0.1f), "después del primero, despierto no aparece otro");
            var a = Rancho.Dormir(s, 0.7f);
            Assert.IsTrue(a.nuevo);
            Assert.IsFalse(a.vencio);
            Assert.IsTrue(Rancho.Hay(s));
        }

        [Test]
        public void Pide_dos_cosechas_de_un_grupo_redondeado_a_cinco_y_crece_con_la_lampara()
        {
            var s = Rico();
            Luz(s, 0, 1);
            int sodio = Rancho.Pedido(s);
            int porPlanta = Economy.YieldP(s.Lv("rinde")) + Macetas.Extra[1];
            Assert.AreEqual(Mathf.Max(Rancho.Minimo, Mathf.RoundToInt(Rancho.Cosechas * Macetas.PorGrupo * porPlanta / 5f) * 5), sodio);
            Assert.AreEqual(0, sodio % 5);
            Assert.GreaterOrEqual(sodio, Rancho.Minimo);
            Luz(s, 1, 3);   // otro grupo con el sol de bolsillo: manda la mejor lámpara
            Assert.Greater(Rancho.Pedido(s), sodio);
        }

        [Test]
        public void El_premio_es_uno_y_medio_lo_que_vale_en_la_jaula()
        {
            var s = Rico();
            Assert.AreEqual(Mathf.Round(1.5f * 40 * Economy.ValorCogollo(s, 2)), Rancho.Premio(s, 2, 40));
        }

        [Test]
        public void Otra_raza_no_cuenta_y_al_completar_paga_el_premio_una_vez()
        {
            var s = Rico();
            Luz(s, 0, 1);
            Rancho.Primero(s, 0.4f);
            int r = Rancho.Raza(s), otra = Razas.PrimeraCueva + (r + 1) % Razas.Cueva, pide = s.ranPide;
            float premio = s.ranPremio, plata = s.money, ganado = s.earned;
            Assert.IsFalse(Rancho.Entrega(s, otra, 500));
            Assert.AreEqual(0, s.ranLleva);
            Assert.IsFalse(Rancho.Entrega(s, r, pide - 1));
            Assert.AreEqual(pide - 1, s.ranLleva);
            Assert.AreEqual(1, Rancho.Falta(s));
            Assert.AreEqual(plata, s.money);
            Assert.IsTrue(Rancho.Entrega(s, r, 5), "se puede pasar: el último tiro completa");
            Assert.AreEqual(plata + premio, s.money);
            Assert.AreEqual(ganado + premio, s.earned);
            Assert.AreEqual(1, s.ranHechos);
            Assert.IsFalse(Rancho.Entrega(s, r, 50), "ya cerrado, no vuelve a pagar");
            Assert.AreEqual(plata + premio, s.money);
        }

        [Test]
        public void Sin_pedido_o_con_cero_no_pasa_nada()
        {
            var s = Rico();
            Assert.IsFalse(Rancho.Entrega(s, 0, 10));
            Luz(s, 0, 1);
            Rancho.Primero(s, 0f);
            Assert.IsFalse(Rancho.Entrega(s, Rancho.Raza(s), 0));
            Assert.IsFalse(Rancho.Entrega(null, 0, 10));
        }

        // ───────── la cama ─────────

        [Test]
        public void Dormir_le_saca_una_noche_y_a_la_segunda_vence_sin_multa_y_llega_otro()
        {
            var s = Rico();
            Luz(s, 0, 1);
            Rancho.Primero(s, 0.2f);
            int primera = Rancho.Raza(s);
            float plata = s.money, multa = s.multa;
            var a = Rancho.Dormir(s, 0.2f);
            Assert.IsFalse(a.vencio); Assert.IsFalse(a.nuevo);
            Assert.AreEqual(1, s.ranNoches);
            Assert.AreEqual("vence si dormís", Rancho.Queda(s));
            a = Rancho.Dormir(s, 0.2f);
            Assert.IsTrue(a.vencio);
            Assert.IsTrue(a.nuevo, "el pizarrón no queda vacío a la mañana");
            Assert.AreEqual(1, s.ranFallados);
            Assert.AreEqual(plata, s.money, "vencer no cuesta plata");
            Assert.AreEqual(multa, s.multa, "ni suma deuda");
            Assert.AreEqual(Rancho.Plazo, s.ranNoches);
            Assert.AreNotEqual(primera, Rancho.Raza(s), "no repite la raza del que venció");
            Assert.AreEqual(2, s.noches);
        }

        [Test]
        public void Con_una_sola_raza_abierta_la_repite()
        {
            var s = Rico(razas: 1);
            Luz(s, 0, 1);
            Rancho.Primero(s, 0.9f);
            Assert.AreEqual(Razas.PrimeraCueva, Rancho.Raza(s));
            Rancho.Entrega(s, Razas.PrimeraCueva, s.ranPide);
            Rancho.Dormir(s, 0.9f);
            Assert.AreEqual(Razas.PrimeraCueva, Rancho.Raza(s));
        }

        [Test]
        public void El_sueno_va_a_negro_se_queda_y_vuelve()
        {
            Assert.AreEqual(0f, Rancho.Negro(0));
            Assert.AreEqual(1f, Rancho.Negro(Rancho.SuenoIda + 0.5f));
            Assert.AreEqual(0f, Rancho.Negro(Rancho.SuenoTotal));
            Assert.Greater(Rancho.Negro(Rancho.SuenoIda / 2), 0f);
            Assert.Less(Rancho.Negro(Rancho.SuenoIda / 2), 1f);
            int cruces = 0;
            for (float t = 0; t < Rancho.SuenoTotal; t += 0.05f) if (Rancho.CruzaNegro(t, t + 0.05f)) cruces++;
            Assert.AreEqual(1, cruces, "la noche pasa una sola vez");
        }

        [Test]
        public void La_noche_se_adelanta_de_a_un_segundo()
        {
            Assert.AreEqual(300, Rancho.Pasos(Rancho.Noche));
            Assert.AreEqual(0, Rancho.Pasos(0));
            Assert.AreEqual(1, Rancho.Pasos(0.4f));
        }

        [Test]
        public void Durante_la_noche_la_humedad_sube_como_si_estuvieras()
        {
            var a = Rico(); var b = Rico();
            Luz(a, 0, 2); Luz(b, 0, 2);
            for (int i = 0; i < Rancho.Pasos(Rancho.Noche); i++) Humedad.Tick(a, Rancho.Paso);
            Humedad.Tick(b, Rancho.Noche);
            Assert.AreEqual(Humedad.Nivel(b, 0), Humedad.Nivel(a, 0), 1e-4f);
            Assert.Greater(Humedad.Nivel(a, 0), Humedad.Umbral, "LED sin ventilar: una noche alcanza para el moho");
        }

        // ───────── textos y guardado ─────────

        [Test]
        public void La_tiza_dice_lo_que_hay()
        {
            var s = Rico();
            StringAssert.Contains("Prendé un grupo", Rancho.Tiza(s));
            Luz(s, 0, 1);
            Rancho.Primero(s, 0.5f);
            string t = Rancho.Tiza(s);
            StringAssert.Contains(Razas.Nombres[Rancho.Raza(s)], t);
            StringAssert.Contains($"0/{s.ranPide}", t);
            StringAssert.Contains("2 noches", t);
            Rancho.Entrega(s, Rancho.Raza(s), s.ranPide);
            StringAssert.Contains("Mañana", Rancho.Tiza(s));
        }

        [Test]
        public void El_pedido_y_las_noches_se_guardan()
        {
            var s = Rico();
            Luz(s, 0, 1);
            Rancho.Primero(s, 0.5f);
            Rancho.Entrega(s, Rancho.Raza(s), 3);
            Rancho.Dormir(s, 0.5f);
            var t = GameState.FromJson(JsonUtility.ToJson(s));
            Assert.AreEqual(s.ranRaza, t.ranRaza);
            Assert.AreEqual(3, t.ranLleva);
            Assert.AreEqual(s.ranPide, t.ranPide);
            Assert.AreEqual(1, t.ranNoches);
            Assert.AreEqual(s.ranPremio, t.ranPremio);
            Assert.AreEqual(1, t.noches);
        }
    }
}
