// Darles de fumar a los empleados (Convite.cs) y el pase del porro (Fumada.Convidar).
using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    public sealed class ConviteTests
    {
        static Fumada.Evento Correr(Fumada f, float seg, float paso = 0.02f)
        {
            var ev = Fumada.Evento.Nada;
            for (float t = 0; t < seg - 1e-4f; t += paso) ev |= f.Tick(paso);
            return ev;
        }
        static bool Tiene(Fumada.Evento e, Fumada.Evento x) => (e & x) != 0;
        static Fumada Prendida(int raza = 0) { var f = new Fumada(raza, false); Correr(f, Fumada.Armado + 0.05f); return f; }

        // ---------- el pase ----------
        [Test]
        public void El_pase_va_en_orden_y_gasta_una_pitada()
        {
            var f = Prendida(); Assert.IsTrue(f.Convidar()); f.alcanza = true;
            var e = Correr(f, Fumada.Toma - 0.04f);
            Assert.IsTrue(f.ConPorro, "todavía lo tenés vos"); Assert.IsFalse(Tiene(e, Fumada.Evento.Pasa));
            e = Correr(f, 0.1f); Assert.IsTrue(Tiene(e, Fumada.Evento.Pasa)); Assert.IsTrue(f.LoTieneEl); Assert.IsFalse(f.ConPorro);
            e = Correr(f, Fumada.ChupaEl - Fumada.Toma);
            Assert.IsTrue(Tiene(e, Fumada.Evento.InhalaEl)); Assert.IsTrue(Tiene(e, Fumada.Evento.PegaEl)); Assert.IsFalse(Tiene(e, Fumada.Evento.Pega), "a vos no te pega");
            Assert.AreEqual(Fumada.Pitadas - 1, f.Quedan);
            e = Correr(f, Fumada.ConvidaFin);
            Assert.IsTrue(Tiene(e, Fumada.Evento.Vuelve)); Assert.IsFalse(Tiene(e, Fumada.Evento.SeLoQueda));
            Assert.IsTrue(f.EnLaMano); Assert.IsTrue(f.ConPorro);
        }

        [Test]
        public void Con_la_ultima_se_lo_queda_y_la_mano_vuelve_con_la_herramienta()
        {
            var f = Prendida(); for (int i = 0; i < 2; i++) { Assert.IsTrue(f.Pitar()); Correr(f, Fumada.PitadaFin + 0.05f); }
            Assert.IsTrue(f.Convidar()); f.alcanza = true;
            var e = Correr(f, Fumada.Devuelve + 0.1f);
            Assert.IsTrue(Tiene(e, Fumada.Evento.SeLoQueda)); Assert.IsFalse(Tiene(e, Fumada.Evento.Vuelve));
            Assert.IsFalse(f.ConPorro);
            e = Correr(f, 1f);
            Assert.IsTrue(f.Terminada); Assert.IsFalse(Tiene(e, Fumada.Evento.Suelta), "la colilla la tira él");
        }

        [Test]
        public void Espera_con_el_brazo_estirado_hasta_que_llega()
        {
            var f = Prendida(); f.Convidar();
            var e = Correr(f, 2f);
            Assert.AreEqual(Fumada.Evento.Nada, e); Assert.IsTrue(f.Ofreciendo); Assert.AreEqual(1f, f.Ofrece, 0.01f);
            Assert.Greater(f.espera, 1.5f);
            f.alcanza = true; e = Correr(f, 0.4f);
            Assert.IsTrue(Tiene(e, Fumada.Evento.Pasa));
        }

        [Test]
        public void Arrepentirse_solo_antes_de_que_lo_agarre_e_irse_solo_despues()
        {
            var f = Prendida(); f.Convidar(); Correr(f, 0.5f);
            Assert.AreEqual(Fumada.Evento.Nada, f.SeLoQuedo());
            f.Arrepentirse(); Assert.IsTrue(f.EnLaMano); Assert.AreEqual(Fumada.Pitadas, f.Quedan);
            f.Convidar(); f.alcanza = true; Correr(f, 1f);
            f.Arrepentirse(); Assert.IsTrue(f.LoTieneEl, "ya no");
            Assert.AreEqual(Fumada.Evento.SeLoQueda, f.SeLoQuedo());
            Correr(f, 1f); Assert.IsTrue(f.Terminada);
        }

        [Test]
        public void No_se_convida_armando_pitando_ni_tirando()
        {
            var f = new Fumada(0, false); Correr(f, 1f); Assert.IsFalse(f.Convidar());
            f = Prendida(); f.Pitar(); Assert.IsFalse(f.Convidar());
            f = Prendida(); f.Tirar(); Assert.IsFalse(f.Convidar());
            f = Prendida(); f.Convidar(); Assert.IsFalse(f.Convidar()); Assert.IsFalse(f.Pitar()); Assert.IsFalse(f.Tirar());
        }

        [Test]
        public void Las_curvas_del_pase_no_pegan_saltos([Values(0, 2)] int fumadas)
        {
            var f = Prendida(); for (int i = 0; i < fumadas; i++) { f.Pitar(); Correr(f, Fumada.PitadaFin + 0.05f); }
            f.Convidar(); f.alcanza = true;
            float o = f.Ofrece, m = f.TiendeSuMano, b = f.SuBoca, a = f.Oculta, l = f.Largo;
            bool primero = true;
            while (f.estado == Fumada.Estado.Convidando)
            {
                f.Tick(0.01f);
                if (f.estado != Fumada.Estado.Convidando) break;
                Assert.Less(Mathf.Abs(f.Ofrece - o), 0.08f, "ofrece " + f.t); Assert.Less(Mathf.Abs(f.SuBoca - b), 0.08f, "boca " + f.t);
                if (!primero) Assert.Less(Mathf.Abs(f.TiendeSuMano - m), 0.08f, "tiende " + f.t);
                Assert.Less(Mathf.Abs(f.Oculta - a), 0.08f, "oculta " + f.t); Assert.LessOrEqual(f.Largo, l + 1e-4f, "se consume");
                o = f.Ofrece; m = f.TiendeSuMano; b = f.SuBoca; a = f.Oculta; l = f.Largo; primero = false;
            }
        }

        // ---------- lo que le hace ----------
        [Test]
        public void Hay_un_efecto_por_raza_y_todos_cambian_algo()
        {
            Assert.AreEqual(Razas.Count, Convite.Efectos.Length);
            foreach (var e in Convite.Efectos)
            {
                Assert.IsNotEmpty(e.Nota);
                Assert.IsTrue(e.Paso != 1 || e.Corte != 1 || e.Paga != 1 || e.Manojo != 1, e.Nota);
            }
        }

        [Test]
        public void Las_de_cueva_pegan_como_la_de_arriba_que_les_toca()
        {
            for (int r = Razas.Count; r < Razas.Total; r++) Assert.AreEqual(Convite.Efectos[Razas.Efecto(r)].Nota, Convite.De(r, 1).Nota);
        }

        [Test]
        public void Sin_fumar_trabaja_como_siempre()
        {
            var c = new Colocon(); var t = c.Trabajo;
            Assert.AreEqual(1f, t.Paso); Assert.AreEqual(1f, t.Corte); Assert.AreEqual(1f, t.Paga); Assert.AreEqual(1f, t.Manojo); Assert.AreEqual(1f, t.Erra);
            Assert.AreEqual(0f, c.Cuanto); Assert.AreEqual(-1, c.Efecto);
        }

        [Test]
        public void La_segunda_pega_mas_y_dura_mas_y_la_tercera_lo_sienta()
        {
            var c = new Colocon();
            Assert.IsFalse(c.Pitar(1)); float uno = c.Trabajo.Paso; Assert.AreEqual(Convite.Dura, c.queda);
            c.Tick(10); Assert.IsFalse(c.Pitar(1)); Assert.Greater(c.Trabajo.Paso, uno); Assert.AreEqual(Convite.DuraDos, c.queda);
            Assert.IsTrue(c.Pitar(1)); Assert.IsTrue(c.Palido); Assert.IsFalse(c.Colocado); Assert.AreEqual(1f, c.Trabajo.Paso);
            Assert.IsFalse(c.Pitar(1), "pálido no fuma"); Assert.IsFalse(c.Colocado);
            c.Tick(Convite.Palida + 0.1f); Assert.IsFalse(c.Palido); Assert.IsFalse(c.Colocado);
        }

        [Test]
        public void El_que_va_a_la_antigua_no_erra_nunca_ni_con_dos()
        {
            Assert.AreEqual(0f, Convite.De(4, 1).Erra); Assert.AreEqual(0f, Convite.De(4, 2).Erra);
        }

        [Test]
        public void Se_le_pasa_solo_y_cambiar_de_raza_cambia_el_efecto()
        {
            var c = new Colocon(); c.Pitar(0); c.Tick(5); c.Pitar(5);
            Assert.AreEqual(5, c.Efecto); Assert.AreEqual(2, c.nivel);
            c.Tick(Convite.DuraDos + 1); Assert.IsFalse(c.Colocado); Assert.AreEqual(-1, c.raza);
            c.Pitar(0); c.Cortar(); Assert.IsFalse(c.Colocado);
        }

        [Test]
        public void Se_le_ofrece_al_que_mirás_y_tenés_cerca()
        {
            Vector3 ojos = Vector3.up * 1.6f;
            Assert.IsTrue(Convite.AlAlcance(ojos, Vector3.forward, new Vector3(0, 0, 2), out float centro));
            Assert.IsTrue(Convite.AlAlcance(ojos, Vector3.forward, new Vector3(0.7f, 0, 2), out float costado));
            Assert.Greater(centro, costado);
            Assert.IsFalse(Convite.AlAlcance(ojos, Vector3.forward, new Vector3(0, 0, 5), out _), "lejos");
            Assert.IsFalse(Convite.AlAlcance(ojos, Vector3.forward, new Vector3(0, 0, -2), out _), "atrás");
            Assert.IsFalse(Convite.AlAlcance(ojos, Vector3.forward, new Vector3(3, 0, 0.5f), out _), "al costado");
            Assert.IsTrue(Convite.AlAlcance(ojos, new Vector3(0, -0.9f, 0.4f), new Vector3(0, 0, 1), out _), "mirando para abajo también");
        }

        [Test]
        public void La_indicacion_avisa_la_ultima_y_que_una_mas_lo_sienta()
        {
            Assert.AreEqual("Pasárselo a Leo Pepsi", Convite.Prompt("Leo Pepsi", 0, 3));
            Assert.AreEqual("Darle la última a Leo Pepsi", Convite.Prompt("Leo Pepsi", 1, 1));
            StringAssert.Contains("se sienta", Convite.Prompt("Leo Pepsi", 2, 1));
        }

        [Test]
        public void El_aviso_dice_que_le_pego()
        {
            Assert.AreEqual("Leo Pepsi · Todo va a mil. " + Convite.Efectos[1].Nota, Convite.Pego("Leo Pepsi", 1, 1));
            StringAssert.Contains("doble pegue", Convite.Pego("Leo Pepsi", 1, 2)); StringAssert.Contains("pálido", Convite.PonePalido("Leo Pepsi"));
        }

        [Test]
        public void La_ficha_dice_que_tiene_y_cuanto_le_queda()
        {
            var c = new Colocon(); Assert.AreEqual(Convite.SinFumar, c.Texto);
            c.Pitar(1); c.Tick(30); Assert.AreEqual("Todo va a mil · 60 s", c.Titulo); Assert.AreEqual(Convite.Efectos[1].Nota, c.Texto);
            c.Pitar(1); c.Pitar(1); Assert.AreEqual("Pálido", c.Titulo); Assert.AreEqual(Convite.SeSento, c.Texto);
        }
    }
}
