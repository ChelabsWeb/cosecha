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
    }
}
