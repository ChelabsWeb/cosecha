using NUnit.Framework;

namespace Cosecha.Tests
{
    public class BlackjackTests
    {
        static Carta C(int v, int p = 0) => new Carta(v, p);

        static GameState Rica(float plata = 1000) => new GameState { money = plata, earned = 1000 };

        // El zapato se reparte así: vos, Gordo, vos, Gordo (la tapada), y después en orden.
        static Blackjack Mesa(params Carta[] orden) { var b = new Blackjack(1); b.Cargar(orden); return b; }

        static void Gordo(Blackjack b, GameState s) { while (b.GordoPaso(s)) { } }

        // ---------- cuentas ----------
        [Test]
        public void Puntos_cuenta_figuras_como_diez_y_el_as_como_once_si_no_se_pasa()
        {
            Assert.AreEqual(21, Blackjack.Puntos(new[] { C(1), C(13) }, out bool blanda));
            Assert.IsTrue(blanda);
            Assert.AreEqual(13, Blackjack.Puntos(new[] { C(1), C(5), C(7) }, out blanda));
            Assert.IsFalse(blanda);
            Assert.AreEqual(12, Blackjack.Puntos(new[] { C(1), C(1) }, out blanda));
            Assert.IsTrue(blanda);
            Assert.AreEqual(20, Blackjack.Puntos(new[] { C(11), C(12) }, out _));
        }

        // ---------- zapato ----------
        [Test]
        public void El_zapato_tiene_seis_mazos_y_cada_carta_sale_con_su_numero()
        {
            var b = new Blackjack(3); var s = Rica();
            Assert.AreEqual(312, b.TotalZapato);
            Assert.AreEqual(312, b.EnZapato);
            b.Repartir(s, 10);
            Assert.AreEqual(308, b.EnZapato);
            var ids = new System.Collections.Generic.HashSet<int>();
            foreach (var c in b.Manos[0].Cartas) Assert.IsTrue(c.Id > 0 && ids.Add(c.Id));
            foreach (var c in b.Gordo) Assert.IsTrue(c.Id > 0 && ids.Add(c.Id));
        }

        [Test]
        public void Seis_mazos_traen_veinticuatro_de_cada_valor()
        {
            // se reparte hasta la carta de corte, plantándose siempre: salen unas 234 cartas y ninguna más de 24 veces
            var b = new Blackjack(11); var s = Rica(1e7f);
            var cuenta = new int[14]; int vistas = 0;
            while (true)
            {
                b.Repartir(s, 10);
                if (b.Mezclo && vistas > 0) break;
                if (b.Fase == FaseBJ.Seguro) b.Asegurar(s, false);
                while (b.Fase == FaseBJ.Juega) b.Plantarse();
                Gordo(b, s);
                foreach (var c in b.Manos[0].Cartas) { cuenta[c.Valor]++; vistas++; }
                foreach (var c in b.Gordo) { cuenta[c.Valor]++; vistas++; }
            }
            for (int v = 1; v <= 13; v++) Assert.LessOrEqual(cuenta[v], 24, $"valor {v}");
            Assert.That(vistas, Is.InRange(312 * 0.75 - 8, 312 * 0.75 + 22));
        }

        [Test]
        public void Pasada_la_carta_de_corte_se_mezcla_antes_de_la_ronda_que_sigue()
        {
            var b = new Blackjack(5); var s = Rica(1e7f);
            int antes = b.EnZapato, rondas = 0;
            while (rondas++ < 200)
            {
                antes = b.EnZapato; bool corte = b.PasoElCorte;
                b.Repartir(s, 10);
                if (b.Mezclo)
                {
                    Assert.IsTrue(corte);
                    Assert.LessOrEqual(antes, 312 - (int)(312 * Blackjack.Corte) + 8);
                    Assert.AreEqual(308, b.EnZapato);
                    return;
                }
                Assert.IsFalse(corte);
                if (b.Fase == FaseBJ.Seguro) b.Asegurar(s, false);
                while (b.Fase == FaseBJ.Juega) b.Plantarse();
                Gordo(b, s);
            }
            Assert.Fail("no se mezcló nunca");
        }

        // ---------- repartir ----------
        [Test]
        public void Repartir_cobra_la_apuesta_y_da_dos_cartas_a_cada_uno_con_una_tapada()
        {
            var s = Rica(100);
            var b = Mesa(C(10), C(9), C(5), C(7));
            Assert.IsTrue(b.Repartir(s, 50));
            Assert.AreEqual(50, s.money, 1e-3);
            Assert.AreEqual(1, b.Manos.Count);
            Assert.AreEqual(2, b.Manos[0].Cartas.Count); Assert.AreEqual(2, b.Gordo.Count);
            Assert.IsTrue(b.Tapada);
            Assert.AreEqual(9, b.PuntosGordoVisibles);
            Assert.AreEqual(FaseBJ.Juega, b.Fase);
            Assert.AreEqual(15, b.ManoActiva.Puntos);
        }

        [Test]
        public void No_reparte_sin_plata_fuera_de_los_limites_con_la_timba_cerrada_o_con_una_mano_en_juego()
        {
            Assert.IsFalse(Mesa(C(10), C(9), C(5), C(7)).Repartir(Rica(10), 50));
            Assert.IsFalse(Mesa(C(10), C(9), C(5), C(7)).Repartir(Rica(), 5));
            Assert.IsFalse(Mesa(C(10), C(9), C(5), C(7)).Repartir(Rica(1e6f), Blackjack.Maximo + 10));
            var s = Rica(); var b = Mesa(C(10), C(9), C(5), C(7));
            Assert.IsTrue(b.Repartir(s, 50));
            Assert.IsFalse(b.Repartir(s, 50));
            Assert.IsFalse(Mesa().Repartir(new GameState { money = 1000, earned = 0 }, 50));   // el Gordo todavía no te invitó
        }

        [Test]
        public void Blackjack_de_entrada_paga_tres_a_dos()
        {
            var s = Rica(100);
            var b = Mesa(C(1), C(9), C(13), C(7));
            b.Repartir(s, 40);
            Assert.AreEqual(FaseBJ.Fin, b.Fase);
            Assert.AreEqual(ResultadoBJ.Blackjack, b.Resultado);
            Assert.AreEqual(160, s.money, 1e-3);   // 60 que quedaban + 40 × 2,5
            Assert.AreEqual(60, s.bjNeto, 1e-3);
            Assert.AreEqual(1, s.bj);
        }

        // ---------- el Gordo espía la tapada ----------
        [Test]
        public void Con_figura_arriba_el_Gordo_espia_y_si_tiene_blackjack_perdes_enseguida()
        {
            var s = Rica(100);
            var b = Mesa(C(10), C(13), C(9), C(1));
            b.Repartir(s, 40);
            Assert.AreEqual(FaseBJ.Fin, b.Fase);
            Assert.IsFalse(b.Tapada);
            Assert.AreEqual(ResultadoBJ.Pierde, b.Resultado);
            Assert.AreEqual(60, s.money, 1e-3);
        }

        [Test]
        public void Si_los_dos_tienen_blackjack_es_empate()
        {
            var s = Rica(100);
            var b = Mesa(C(1), C(10), C(12), C(1));
            b.Repartir(s, 40);
            Assert.AreEqual(ResultadoBJ.Empata, b.Resultado);
            Assert.AreEqual(100, s.money, 1e-3);
        }

        [Test]
        public void Con_figura_arriba_y_sin_blackjack_se_juega_normal()
        {
            var s = Rica(100);
            var b = Mesa(C(10), C(13), C(7), C(5));
            b.Repartir(s, 40);
            Assert.AreEqual(FaseBJ.Juega, b.Fase);
            Assert.IsTrue(b.Tapada);
        }

        // ---------- seguro y pago parejo ----------
        [Test]
        public void Con_un_as_arriba_primero_ofrece_seguro()
        {
            var s = Rica(100);
            var b = Mesa(C(10), C(1), C(7), C(5));
            b.Repartir(s, 40);
            Assert.AreEqual(FaseBJ.Seguro, b.Fase);
            Assert.AreEqual(20, b.CostoSeguro, 1e-3);
            Assert.IsFalse(b.PagoParejo);
            Assert.IsFalse(b.Pedir());
            Assert.IsFalse(b.Plantarse());
        }

        [Test]
        public void El_seguro_paga_dos_a_uno_si_el_Gordo_tiene_blackjack()
        {
            var s = Rica(100);
            var b = Mesa(C(10), C(1), C(7), C(13));
            b.Repartir(s, 40);
            Assert.IsTrue(b.Asegurar(s, true));
            Assert.AreEqual(FaseBJ.Fin, b.Fase);
            Assert.AreEqual(ResultadoBJ.Pierde, b.Resultado);
            Assert.AreEqual(60, b.PagoSeguro, 1e-3);
            Assert.AreEqual(100, s.money, 1e-3);   // perdés 40 de la mano y el seguro te devuelve 20 + 40
            Assert.AreEqual(0, s.bjNeto, 1e-3);
        }

        [Test]
        public void Si_el_Gordo_no_tiene_blackjack_el_seguro_se_pierde_y_la_mano_sigue()
        {
            var s = Rica(100);
            var b = Mesa(C(10), C(1), C(9), C(6), C(10));
            b.Repartir(s, 40);
            b.Asegurar(s, true);
            Assert.AreEqual(FaseBJ.Juega, b.Fase);
            Assert.AreEqual(40, s.money, 1e-3);
            b.Plantarse(); Gordo(b, s);   // Gordo A+6 = 17 blando, se planta · vos 19
            Assert.AreEqual(ResultadoBJ.Gana, b.Resultado);
            Assert.AreEqual(0, b.PagoSeguro, 1e-3);
            Assert.AreEqual(120, s.money, 1e-3);   // 40 + 80 de la mano
            Assert.AreEqual(20, s.bjNeto, 1e-3);
        }

        [Test]
        public void Sin_seguro_y_sin_blackjack_del_Gordo_la_mano_sigue_igual()
        {
            var s = Rica(100);
            var b = Mesa(C(10), C(1), C(9), C(6));
            b.Repartir(s, 40);
            Assert.IsTrue(b.Asegurar(s, false));
            Assert.AreEqual(FaseBJ.Juega, b.Fase);
            Assert.AreEqual(60, s.money, 1e-3);
            Assert.AreEqual(0, b.Seguro, 1e-3);
        }

        [Test]
        public void Pago_parejo_te_da_uno_a_uno_tenga_o_no_blackjack_el_Gordo()
        {
            var s = Rica(100);
            var b = Mesa(C(1), C(1), C(13), C(10));
            b.Repartir(s, 40);
            Assert.IsTrue(b.PagoParejo);
            b.Asegurar(s, true);
            Assert.AreEqual(140, s.money, 1e-3);

            var s2 = Rica(100);
            var b2 = Mesa(C(1), C(1), C(13), C(7));
            b2.Repartir(s2, 40);
            b2.Asegurar(s2, true);
            Assert.AreEqual(ResultadoBJ.Blackjack, b2.Resultado);
            Assert.AreEqual(140, s2.money, 1e-3);
        }

        [Test]
        public void Sin_plata_para_el_seguro_solo_se_puede_decir_que_no()
        {
            var s = Rica(50);
            var b = Mesa(C(10), C(1), C(7), C(5));
            b.Repartir(s, 40);
            Assert.IsFalse(b.PuedeAsegurar(s));
            Assert.IsFalse(b.Asegurar(s, true));
            Assert.IsTrue(b.Asegurar(s, false));
        }

        // ---------- pedir, plantarse y el Gordo ----------
        [Test]
        public void Pedir_y_pasarte_pierde_sin_que_juegue_el_Gordo()
        {
            var s = Rica(100);
            var b = Mesa(C(10), C(9), C(6), C(7), C(8));
            b.Repartir(s, 20);
            Assert.IsTrue(b.Pedir());
            Assert.AreEqual(24, b.Manos[0].Puntos);
            Assert.AreEqual(FaseBJ.Fin, b.Fase);
            Assert.AreEqual(ResultadoBJ.TePasaste, b.Resultado);
            Assert.IsFalse(b.Tapada);
            Assert.AreEqual(2, b.Gordo.Count);
            Assert.AreEqual(80, s.money, 1e-3);
            Assert.AreEqual(-20, s.bjNeto, 1e-3);
        }

        [Test]
        public void Con_veintiuno_no_se_pide_mas_y_juega_el_Gordo()
        {
            var s = Rica(100);
            var b = Mesa(C(10), C(9), C(6), C(7), C(5));
            b.Repartir(s, 20); b.Pedir();
            Assert.AreEqual(21, b.Manos[0].Puntos);
            Assert.AreEqual(FaseBJ.Gordo, b.Fase);
        }

        [Test]
        public void El_Gordo_destapa_y_pide_hasta_diecisiete_y_ahi_se_planta()
        {
            var s = Rica(100);
            var b = Mesa(C(10), C(9), C(9), C(2), C(3), C(4));   // vos 19 · Gordo 9+2, pide 3 (14) y 4 (18)
            b.Repartir(s, 20);
            Assert.IsTrue(b.Plantarse());
            Assert.AreEqual(FaseBJ.Gordo, b.Fase);
            Assert.IsTrue(b.GordoPaso(s)); Assert.IsFalse(b.Tapada); Assert.AreEqual(2, b.Gordo.Count);
            Assert.IsTrue(b.GordoPaso(s)); Assert.AreEqual(3, b.Gordo.Count);
            Assert.IsTrue(b.GordoPaso(s)); Assert.AreEqual(4, b.Gordo.Count);
            Assert.IsFalse(b.GordoPaso(s));
            Assert.AreEqual(18, b.PuntosGordo);
            Assert.AreEqual(ResultadoBJ.Gana, b.Resultado);
            Assert.AreEqual(120, s.money, 1e-3);
        }

        [Test]
        public void El_Gordo_se_planta_con_diecisiete_blando_y_pide_con_dieciseis_blando()
        {
            var s = Rica(100);
            var b = Mesa(C(10), C(6), C(8), C(1));   // vos 18 · Gordo 6+A = 17 blando
            b.Repartir(s, 20); b.Plantarse(); Gordo(b, s);
            Assert.AreEqual(2, b.Gordo.Count);
            Assert.AreEqual(ResultadoBJ.Gana, b.Resultado);

            var b2 = Mesa(C(10), C(5), C(8), C(1), C(2));   // Gordo 5+A = 16 blando: pide (18)
            b2.Repartir(s, 20); b2.Plantarse(); Gordo(b2, s);
            Assert.AreEqual(3, b2.Gordo.Count);
            Assert.AreEqual(ResultadoBJ.Empata, b2.Resultado);
        }

        [Test]
        public void Si_el_Gordo_se_pasa_ganas_y_si_empatan_te_devuelve()
        {
            var s = Rica(100);
            var b = Mesa(C(10), C(10), C(6), C(6), C(10));
            b.Repartir(s, 20); b.Plantarse(); Gordo(b, s);
            Assert.AreEqual(ResultadoBJ.GordoSePasa, b.Resultado);
            Assert.AreEqual(120, s.money, 1e-3);

            var b2 = Mesa(C(10), C(10), C(8), C(8));
            b2.Repartir(s, 20); b2.Plantarse(); Gordo(b2, s);
            Assert.AreEqual(ResultadoBJ.Empata, b2.Resultado);
            Assert.AreEqual(120, s.money, 1e-3);
        }

        // ---------- doblar ----------
        [Test]
        public void Doblar_duplica_la_apuesta_da_una_sola_carta_y_planta()
        {
            var s = Rica(100);
            var b = Mesa(C(6), C(10), C(5), C(7), C(10), C(2));   // vos 11, doblás y sacás 10 · Gordo 17
            b.Repartir(s, 30);
            Assert.IsTrue(b.PuedeDoblar(s));
            Assert.IsTrue(b.Doblar(s));
            Assert.AreEqual(40, s.money, 1e-3);
            Assert.AreEqual(60, b.Manos[0].Apuesta, 1e-3);
            Assert.IsTrue(b.Manos[0].Doblada);
            Assert.AreEqual(3, b.Manos[0].Cartas.Count);
            Assert.AreEqual(FaseBJ.Gordo, b.Fase);
            Gordo(b, s);
            Assert.AreEqual(ResultadoBJ.Gana, b.Resultado);
            Assert.AreEqual(160, s.money, 1e-3);
            Assert.AreEqual(60, s.bjNeto, 1e-3);
        }

        [Test]
        public void Solo_se_dobla_con_dos_cartas_y_si_alcanza_la_plata()
        {
            var s = Rica(50);
            var b = Mesa(C(6), C(10), C(5), C(7), C(2));
            b.Repartir(s, 30);
            Assert.IsFalse(b.PuedeDoblar(s));   // quedan 20, no alcanzan los 30
            s.money = 100;
            b.Pedir();
            Assert.IsFalse(b.PuedeDoblar(s));   // ya tiene tres cartas
            Assert.IsFalse(b.Doblar(s));
        }

        // ---------- separar ----------
        [Test]
        public void Separar_arma_dos_manos_con_la_misma_apuesta_y_se_juegan_de_a_una()
        {
            var s = Rica(100);
            // vos 8+8 · Gordo 6 y 10 tapada · mano 1 recibe 3 (11), dobla y saca 9 (20) · mano 2 recibe 10 (18) y se planta
            var b = Mesa(C(8), C(6), C(8, 1), C(10), C(3), C(9), C(10, 2), C(5));
            b.Repartir(s, 20);
            Assert.IsTrue(b.PuedeSeparar(s));
            Assert.IsTrue(b.Separar(s));
            Assert.AreEqual(2, b.Manos.Count);
            Assert.AreEqual(60, s.money, 1e-3);
            Assert.AreEqual(0, b.Activa);
            Assert.AreEqual(2, b.Manos[0].Cartas.Count); Assert.AreEqual(1, b.Manos[1].Cartas.Count);
            Assert.AreEqual(11, b.ManoActiva.Puntos);
            Assert.IsTrue(b.Doblar(s));                       // doblar después de separar
            Assert.AreEqual(40, s.money, 1e-3);
            Assert.AreEqual(1, b.Activa);
            Assert.AreEqual(18, b.ManoActiva.Puntos);         // la segunda recibió su carta al tocarle
            b.Plantarse();
            Assert.AreEqual(FaseBJ.Gordo, b.Fase);
            Gordo(b, s);                                      // Gordo 6+10 = 16, pide 5 = 21
            Assert.AreEqual(21, b.PuntosGordo);
            Assert.AreEqual(ResultadoBJ.Pierde, b.Manos[0].Resultado);
            Assert.AreEqual(ResultadoBJ.Pierde, b.Manos[1].Resultado);
            Assert.AreEqual(ResultadoBJ.Pierde, b.Resultado);
            Assert.AreEqual(40, s.money, 1e-3);
            Assert.AreEqual(-60, s.bjNeto, 1e-3);
        }

        [Test]
        public void Se_separan_dos_cartas_del_mismo_valor_aunque_sean_figuras_distintas()
        {
            var s = Rica();
            var b = Mesa(C(10), C(6), C(13), C(9));
            b.Repartir(s, 20);
            Assert.IsTrue(b.PuedeSeparar(s));
            var b2 = Mesa(C(9), C(6), C(10), C(9));
            b2.Repartir(s, 20);
            Assert.IsFalse(b2.PuedeSeparar(s));
            var b3 = Mesa(C(8), C(6), C(8), C(9));
            b3.Repartir(Rica(30), 20);
            Assert.IsFalse(b3.PuedeSeparar(Rica(10)));       // no alcanza para la segunda apuesta
        }

        [Test]
        public void Los_ases_separados_reciben_una_sola_carta_y_veintiuno_no_es_blackjack()
        {
            var s = Rica(100);
            var b = Mesa(C(1), C(9), C(1, 2), C(8), C(13), C(5));   // A+K y A+5 · Gordo 17
            b.Repartir(s, 20);
            Assert.IsTrue(b.Separar(s));
            Assert.AreEqual(FaseBJ.Gordo, b.Fase);
            Assert.IsTrue(b.Manos[0].Ases && b.Manos[1].Ases);
            Assert.AreEqual(2, b.Manos[0].Cartas.Count); Assert.AreEqual(2, b.Manos[1].Cartas.Count);
            Assert.IsFalse(b.Manos[0].EsBlackjack);
            Gordo(b, s);
            Assert.AreEqual(ResultadoBJ.Gana, b.Manos[0].Resultado);
            Assert.AreEqual(40, b.Manos[0].Pago, 1e-3);           // 1 a 1, no 3 a 2
            Assert.AreEqual(ResultadoBJ.Pierde, b.Manos[1].Resultado);
        }

        [Test]
        public void Los_ases_no_se_vuelven_a_separar_y_lo_demas_hasta_cuatro_manos()
        {
            var s = Rica(1000);
            var b = Mesa(C(1), C(9), C(1, 2), C(8), C(1, 3), C(5));
            b.Repartir(s, 20); b.Separar(s);
            Assert.AreEqual(2, b.Manos.Count);                     // el As que llegó no se separa: ya terminó

            var b2 = Mesa(C(8), C(9), C(8, 1), C(10), C(8, 2), C(8, 3), C(8, 0), C(2), C(2), C(2), C(2));
            b2.Repartir(s, 20);
            Assert.IsTrue(b2.Separar(s));                          // 8 | 8 → la primera recibe 8
            Assert.IsTrue(b2.Separar(s));                          // otra vez: 3 manos, recibe 8
            Assert.IsTrue(b2.Separar(s));                          // 4 manos, recibe 8
            Assert.AreEqual(4, b2.Manos.Count);
            Assert.IsFalse(b2.PuedeSeparar(s));                    // tope de 4
        }

        [Test]
        public void Si_todas_tus_manos_se_pasan_el_Gordo_no_saca()
        {
            var s = Rica(100);
            var b = Mesa(C(8), C(6), C(8, 1), C(10), C(6), C(10), C(9), C(10, 1));
            b.Repartir(s, 20); b.Separar(s);
            b.Pedir();                                             // 8+6+10 = 24
            Assert.AreEqual(1, b.Activa);
            b.Pedir();                                             // 8+9+10 = 27
            Assert.AreEqual(FaseBJ.Fin, b.Fase);
            Assert.AreEqual(2, b.Gordo.Count);
            Assert.IsFalse(b.Tapada);
            Assert.AreEqual(60, s.money, 1e-3);
        }

        // ---------- rendirse ----------
        [Test]
        public void Rendirse_devuelve_la_mitad_y_solo_se_puede_de_entrada()
        {
            var s = Rica(100);
            var b = Mesa(C(10), C(10), C(6), C(9));
            b.Repartir(s, 40);
            Assert.IsTrue(b.PuedeRendirse);
            Assert.IsTrue(b.Rendirse());
            Assert.AreEqual(FaseBJ.Fin, b.Fase);
            Assert.AreEqual(ResultadoBJ.Rendido, b.Resultado);
            Assert.AreEqual(80, s.money, 1e-3);
            Assert.AreEqual(2, b.Gordo.Count);

            var b2 = Mesa(C(10), C(10), C(2), C(9), C(3));
            b2.Repartir(s, 20); b2.Pedir();
            Assert.IsFalse(b2.PuedeRendirse);

            var b3 = Mesa(C(8), C(10), C(8), C(9), C(3));
            b3.Repartir(s, 20); b3.Separar(s);
            Assert.IsFalse(b3.PuedeRendirse);
        }

        // ---------- rondas, fichas y frases ----------
        [Test]
        public void Despues_de_una_mano_se_puede_repartir_otra()
        {
            var s = Rica(100);
            var b = Mesa(C(10), C(9), C(6), C(7), C(8));
            b.Repartir(s, 20); b.Pedir();
            Assert.AreEqual(FaseBJ.Fin, b.Fase);
            b.Cargar(new[] { C(10), C(9), C(9), C(8) });
            Assert.IsTrue(b.Repartir(s, 20));
            Assert.AreEqual(1, b.Manos.Count);
            Assert.AreEqual(2, b.Manos[0].Cartas.Count);
            Assert.AreEqual(2, b.Rondas);
        }

        [Test]
        public void Las_fichas_arman_el_monto_de_las_grandes_para_abajo()
        {
            CollectionAssert.AreEqual(new[] { 0, 3, 1, 1, 1, 1, 0 }, Fichas.Desglose(6330));
            CollectionAssert.AreEqual(new[] { 0, 3, 1, 1, 1, 4, 2 }, Fichas.Desglose(71330));
            CollectionAssert.AreEqual(new[] { 1, 0, 0, 0, 0, 0, 0 }, Fichas.Desglose(9));
            CollectionAssert.AreEqual(new[] { 1, 1, 0, 0, 0, 0, 0 }, Fichas.Desglose(15));   // el 3 a 2 de una apuesta de $10
            Assert.AreEqual(6325, Fichas.Suma(Fichas.Desglose(6329)), 1e-3);
            Assert.IsTrue(Fichas.PuedeSumar(0, 3, 300));
            Assert.IsFalse(Fichas.PuedeSumar(100, 3, 300));         // 350 no te alcanza
            Assert.IsFalse(Fichas.PuedeSumar(Blackjack.Maximo - 10, 2, 1e7f));
            Assert.IsFalse(Fichas.PuedeSumar(0, 0, 1e7f));          // la de $5 no se apuesta
            Assert.IsFalse(Fichas.PuedeSumar(0, 9, 1e7f));
            Assert.IsTrue(Fichas.PuedeSumar(75000, 6, 1e7f));        // la de $25.000 llega justo al tope de $100.000
            Assert.IsFalse(Fichas.PuedeSumar(75010, 6, 1e7f));
        }

        [Test]
        public void Frase_del_Gordo_para_cada_resultado()
        {
            foreach (ResultadoBJ r in System.Enum.GetValues(typeof(ResultadoBJ)))
            {
                Assert.IsFalse(string.IsNullOrEmpty(Blackjack.Frase(r, 3)));
                Assert.IsFalse(string.IsNullOrEmpty(Blackjack.Titulo(r)));
            }
            Assert.AreEqual("A", new Carta(1, 0).Nombre); Assert.AreEqual("K", new Carta(13, 2).Nombre); Assert.AreEqual("10", new Carta(10, 1).Nombre);
        }

        // ---------- con estrategia básica la casa se queda con menos del 1 % ----------
        // Tabla de 6 mazos, el Gordo se planta con 17 blando, doblar después de separar y rendirse.
        enum Jugar { Pedir, Plantarse, Doblar, Separar, Rendirse }

        static Jugar Basica(ManoBJ m, int arriba, bool puedeSeparar, bool puedeRendirse)
        {
            int p = m.Puntos; bool blanda = m.Blanda; bool dos = m.Cartas.Count == 2;
            if (dos && puedeSeparar)
            {
                int v = Blackjack.ValorDe(m.Cartas[0]);
                bool sep = v switch
                {
                    11 => true, 8 => true, 10 => false, 5 => false,
                    9 => arriba <= 9 && arriba != 7,
                    7 => arriba <= 7, 6 => arriba <= 6, 4 => arriba == 5 || arriba == 6,
                    _ => arriba <= 7,   // 2 y 3
                };
                if (sep) return Jugar.Separar;
            }
            if (dos && puedeRendirse && !blanda && ((p == 16 && arriba >= 9) || (p == 15 && arriba == 10))) return Jugar.Rendirse;
            if (blanda)
            {
                if (p >= 19) return Jugar.Plantarse;
                if (p == 18) return arriba >= 3 && arriba <= 6 && dos ? Jugar.Doblar : arriba >= 9 ? Jugar.Pedir : Jugar.Plantarse;
                if (p == 17) return arriba >= 3 && arriba <= 6 && dos ? Jugar.Doblar : Jugar.Pedir;
                if (p >= 15) return arriba >= 4 && arriba <= 6 && dos ? Jugar.Doblar : Jugar.Pedir;
                return arriba >= 5 && arriba <= 6 && dos ? Jugar.Doblar : Jugar.Pedir;
            }
            if (p >= 17) return Jugar.Plantarse;
            if (p >= 13) return arriba <= 6 ? Jugar.Plantarse : Jugar.Pedir;
            if (p == 12) return arriba >= 4 && arriba <= 6 ? Jugar.Plantarse : Jugar.Pedir;
            if (p == 11) return dos && arriba != 11 ? Jugar.Doblar : Jugar.Pedir;
            if (p == 10) return dos && arriba <= 9 ? Jugar.Doblar : Jugar.Pedir;
            if (p == 9) return dos && arriba >= 3 && arriba <= 6 ? Jugar.Doblar : Jugar.Pedir;
            return Jugar.Pedir;
        }

        [Test]
        public void Con_estrategia_basica_el_retorno_queda_entre_noventa_y_ocho_y_cien_por_ciento()
        {
            var b = new Blackjack(7);
            var s = Rica(1e7f);
            double apostado = 0, neto = 0;
            int rondas = 200000;
            for (int i = 0; i < rondas; i++)
            {
                s.money = 1e7f;
                b.Repartir(s, 10);
                if (b.Fase == FaseBJ.Seguro) b.Asegurar(s, false);
                while (b.Fase == FaseBJ.Juega)
                {
                    var m = b.ManoActiva; int arriba = Blackjack.ValorDe(b.Gordo[0]);
                    switch (Basica(m, arriba, b.PuedeSeparar(s), b.PuedeRendirse))
                    {
                        case Jugar.Separar: b.Separar(s); break;
                        case Jugar.Rendirse: b.Rendirse(); break;
                        case Jugar.Doblar: if (!b.Doblar(s)) b.Pedir(); break;
                        case Jugar.Pedir: b.Pedir(); break;
                        default: b.Plantarse(); break;
                    }
                }
                Gordo(b, s);
                apostado += 10; neto += b.Pago - b.Puesto;
            }
            double ventaja = -neto / apostado;   // la ventaja de la casa sobre la apuesta inicial
            Assert.That(ventaja, Is.InRange(-0.01, 0.02), $"ventaja de la casa {ventaja:P2}");
        }
    }
}
