using NUnit.Framework;

namespace Cosecha.Tests
{
    public sealed class UiStackTests
    {
        [Test]
        public void Empieza_sin_paneles()
        {
            var ui = new UiStack();
            Assert.IsFalse(ui.Any);
            Assert.IsNull(ui.Top);
        }

        [Test]
        public void Esc_sin_paneles_abre_la_pausa()
        {
            var ui = new UiStack();
            var (panel, abierto) = ui.Escape();
            Assert.AreEqual(UiPanel.Pausa, panel);
            Assert.IsTrue(abierto);
            Assert.IsTrue(ui.IsOpen(UiPanel.Pausa));
        }

        [Test]
        public void Esc_cierra_el_panel_de_arriba()
        {
            var ui = new UiStack();
            ui.Open(UiPanel.Pausa);
            ui.Open(UiPanel.Mostrador);
            var (panel, abierto) = ui.Escape();
            Assert.AreEqual(UiPanel.Mostrador, panel);
            Assert.IsFalse(abierto);
            Assert.IsTrue(ui.IsOpen(UiPanel.Pausa));
            Assert.AreEqual(UiPanel.Pausa, ui.Top);
        }

        [Test]
        public void Esc_en_opciones_vuelve_a_la_pausa()
        {
            var ui = new UiStack();
            ui.Open(UiPanel.Pausa);
            ui.Open(UiPanel.Opciones);
            var (panel, abierto) = ui.Escape();
            Assert.AreEqual(UiPanel.Opciones, panel);
            Assert.IsFalse(abierto);
            Assert.AreEqual(UiPanel.Pausa, ui.Top);
        }

        [Test]
        public void Esc_con_la_pausa_sola_la_cierra()
        {
            var ui = new UiStack();
            ui.Open(UiPanel.Pausa);
            var (panel, abierto) = ui.Escape();
            Assert.AreEqual(UiPanel.Pausa, panel);
            Assert.IsFalse(abierto);
            Assert.IsFalse(ui.Any);
        }

        [Test]
        public void Abrir_de_nuevo_lo_sube_arriba_sin_duplicarlo()
        {
            var ui = new UiStack();
            ui.Open(UiPanel.Mostrador);
            ui.Open(UiPanel.Pausa);
            ui.Open(UiPanel.Mostrador);
            Assert.AreEqual(UiPanel.Mostrador, ui.Top);
            ui.Close(UiPanel.Mostrador);
            Assert.AreEqual(UiPanel.Pausa, ui.Top);
            ui.Close(UiPanel.Pausa);
            Assert.IsFalse(ui.Any);
        }

        [Test]
        public void Cerrar_uno_que_no_esta_no_hace_nada()
        {
            var ui = new UiStack();
            ui.Open(UiPanel.Pausa);
            ui.Close(UiPanel.Mostrador);
            Assert.AreEqual(UiPanel.Pausa, ui.Top);
        }

        [Test]
        public void Set_abre_o_cierra_segun_el_valor()
        {
            var ui = new UiStack();
            ui.Set(UiPanel.Mostrador, true);
            Assert.IsTrue(ui.IsOpen(UiPanel.Mostrador));
            ui.Set(UiPanel.Mostrador, false);
            Assert.IsFalse(ui.IsOpen(UiPanel.Mostrador));
        }

        // La cuadrilla (12/12): Tab suelta el mouse sobre el HUD; el juego y el HUD siguen a la vista.
        [Test]
        public void Con_la_cuadrilla_abierta_el_HUD_se_sigue_viendo()
        {
            var ui = new UiStack();
            Assert.IsTrue(ui.HudVisible);
            ui.Open(UiPanel.Cuadrilla);
            Assert.IsTrue(ui.HudVisible);
            ui.Open(UiPanel.Mostrador);
            Assert.IsFalse(ui.HudVisible);
        }

        [Test]
        public void Tab_abre_y_cierra_la_cuadrilla()
        {
            var ui = new UiStack();
            Assert.IsTrue(ui.Toggle(UiPanel.Cuadrilla));
            Assert.AreEqual(UiPanel.Cuadrilla, ui.Top);
            Assert.IsFalse(ui.Toggle(UiPanel.Cuadrilla));
            Assert.IsFalse(ui.Any);
        }

        [Test]
        public void Esc_cierra_la_cuadrilla_sin_pausar()
        {
            var ui = new UiStack();
            ui.Open(UiPanel.Cuadrilla);
            Assert.AreEqual((UiPanel.Cuadrilla, false), ui.Escape());
            Assert.IsFalse(ui.Any);
        }

        [Test]
        public void La_mesa_del_brujo_deja_ver_la_plata_y_Esc_te_levanta_sin_pausar()
        {
            var ui = new UiStack();
            ui.Open(UiPanel.Brujo);
            Assert.IsTrue(ui.HudVisible);
            Assert.AreEqual((UiPanel.Brujo, false), ui.Escape());
            Assert.IsFalse(ui.Any);
        }

        [Test]
        public void La_mesa_de_blackjack_tambien_deja_ver_la_plata()
        {
            var ui = new UiStack();
            ui.Open(UiPanel.Blackjack);
            Assert.IsTrue(ui.HudVisible);
            ui.Open(UiPanel.Pausa);
            Assert.IsFalse(ui.HudVisible);
            Assert.AreEqual((UiPanel.Pausa, false), ui.Escape());
            Assert.AreEqual(UiPanel.Blackjack, ui.Top);
        }

        // El admin (F1 o el atajo de la pausa, 25/12): se abre jugando o desde la pausa, y la pausa se va con él,
        // así al cerrarlo volvés derecho a jugar. Con otro menú arriba no hace nada.
        [Test]
        public void F1_jugando_abre_el_admin_y_F1_de_nuevo_lo_cierra()
        {
            var ui = new UiStack();
            Assert.IsTrue(ui.ToggleAdmin());
            Assert.AreEqual(UiPanel.Admin, ui.Top);
            Assert.IsTrue(ui.ToggleAdmin());
            Assert.IsFalse(ui.Any);
        }

        [Test]
        public void F1_en_la_pausa_la_cambia_por_el_admin()
        {
            var ui = new UiStack();
            ui.Open(UiPanel.Pausa);
            Assert.IsTrue(ui.ToggleAdmin());
            Assert.AreEqual(UiPanel.Admin, ui.Top);
            Assert.IsFalse(ui.IsOpen(UiPanel.Pausa));
            Assert.AreEqual((UiPanel.Admin, false), ui.Escape());
            Assert.IsFalse(ui.Any);
        }

        [Test]
        public void F1_con_otro_menu_arriba_no_hace_nada()
        {
            foreach (var p in new[] { UiPanel.Mostrador, UiPanel.NuevaRaza, UiPanel.Cuadrilla, UiPanel.Brujo, UiPanel.Blackjack })
            {
                var ui = new UiStack();
                ui.Open(p);
                Assert.IsFalse(ui.ToggleAdmin(), p.ToString());
                Assert.AreEqual(p, ui.Top);
                Assert.IsFalse(ui.IsOpen(UiPanel.Admin));
            }
        }

        [Test]
        public void F1_en_las_opciones_no_hace_nada_y_la_pausa_sigue_abajo()
        {
            var ui = new UiStack();
            ui.Open(UiPanel.Pausa);
            ui.Open(UiPanel.Opciones);
            Assert.IsFalse(ui.ToggleAdmin());
            Assert.AreEqual(UiPanel.Opciones, ui.Top);
            Assert.IsTrue(ui.IsOpen(UiPanel.Pausa));
        }

        // en mitad de una mano Esc pausa arriba de la mesa: el admin entra por ahí y al cerrarlo seguís sentado
        [Test]
        public void F1_en_la_pausa_de_una_mano_de_blackjack_deja_la_mesa_abajo()
        {
            var ui = new UiStack();
            ui.Open(UiPanel.Blackjack);
            ui.Open(UiPanel.Pausa);
            Assert.IsTrue(ui.ToggleAdmin());
            Assert.AreEqual(UiPanel.Admin, ui.Top);
            Assert.IsFalse(ui.IsOpen(UiPanel.Pausa));
            Assert.AreEqual((UiPanel.Admin, false), ui.Escape());
            Assert.AreEqual(UiPanel.Blackjack, ui.Top);
        }
    }
}
