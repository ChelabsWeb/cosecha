using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // Fumar con un pegue por raza (ROADMAP punto 4): cómico y visual, sin premio de juego.
    public sealed class FumarTests
    {
        static Fumada.Evento Correr(Fumada f, float hasta, float paso = 0.02f)
        {
            var ev = Fumada.Evento.Nada;
            for (float t = 0; t < hasta - 1e-4f; t += paso) ev |= f.Tick(paso);
            return ev;
        }
        static bool Tiene(Fumada.Evento e, Fumada.Evento x) => (e & x) != 0;

        static Fumada Prendida(int raza = 0, bool primera = false)
        {
            var f = new Fumada(raza, primera);
            Correr(f, Fumada.Armado + 0.05f);
            return f;
        }

        // ───────── armarlo y prenderlo ─────────
        [Test]
        public void Al_armarlo_saca_el_porro_sube_la_llama_y_prende_en_orden()
        {
            var f = new Fumada(2, primera: false);
            Assert.AreEqual(Fumada.Estado.Armando, f.estado);
            Assert.IsTrue(f.MuestraHerramienta); Assert.IsFalse(f.ConPorro);
            var e = Correr(f, Fumada.Saca + 0.02f);
            Assert.IsTrue(Tiene(e, Fumada.Evento.Saca)); Assert.IsFalse(Tiene(e, Fumada.Evento.Llama));
            Assert.IsTrue(f.ConPorro); Assert.IsFalse(f.MuestraHerramienta); Assert.IsFalse(f.Encendido);
            e = Correr(f, Fumada.LlamaOn - Fumada.Saca);
            Assert.IsTrue(Tiene(e, Fumada.Evento.Llama)); Assert.IsTrue(f.Llama);
            e = Correr(f, Fumada.Prende - Fumada.LlamaOn);
            Assert.IsTrue(Tiene(e, Fumada.Evento.Prende)); Assert.IsTrue(f.Encendido);
            Correr(f, Fumada.Armado - Fumada.Prende);
            Assert.IsTrue(f.EnLaMano); Assert.IsFalse(f.Llama);
            Assert.AreEqual(Fumada.Pitadas, f.Quedan);
        }

        [Test]
        public void Mientras_se_arma_no_se_puede_pitar_ni_tirar()
        {
            var f = new Fumada(0, false);
            Correr(f, 1f);
            Assert.IsFalse(f.Pitar()); Assert.IsFalse(f.Tirar());
        }

        // ───────── pitadas ─────────
        [Test]
        public void Cada_pitada_inhala_pega_y_vuelve_a_la_mano()
        {
            var f = Prendida();
            Assert.IsTrue(f.Pitar());
            Assert.IsFalse(f.Pitar());                                   // no se pisa con otra
            var e = Correr(f, Fumada.Sube + 0.02f);
            Assert.IsTrue(Tiene(e, Fumada.Evento.Inhala)); Assert.IsFalse(Tiene(e, Fumada.Evento.Pega));
            e = Correr(f, Fumada.Chupa - Fumada.Sube);
            Assert.IsTrue(Tiene(e, Fumada.Evento.Pega));
            Assert.AreEqual(1, f.pitadas);
            Correr(f, Fumada.PitadaFin);
            Assert.IsTrue(f.EnLaMano);
            Assert.AreEqual(2, f.Quedan);
        }

        [Test]
        public void Con_la_ultima_pitada_tira_la_colilla_y_termina()
        {
            var f = Prendida();
            var todo = Fumada.Evento.Nada;
            for (int i = 0; i < Fumada.Pitadas; i++) { Assert.IsTrue(f.Pitar()); todo |= Correr(f, Fumada.PitadaFin + 0.02f); }
            Assert.AreEqual(Fumada.Estado.Tirando, f.estado);
            var e = Correr(f, Fumada.Vuelve + 0.05f);
            Assert.IsTrue(Tiene(e, Fumada.Evento.Suelta)); Assert.IsTrue(Tiene(e, Fumada.Evento.Termina));
            Assert.IsTrue(f.Terminada);
            Assert.AreEqual(Fumada.Evento.Nada, f.Tick(1f));            // terminada no hace nada más
        }

        [Test]
        public void Se_puede_tirar_antes_de_terminarlo()
        {
            var f = Prendida();
            Assert.IsTrue(f.Tirar());
            Assert.IsFalse(f.Pitar());
            Assert.IsTrue(f.ConPorro);
            Correr(f, Fumada.Suelta + 0.02f);
            Assert.IsFalse(f.ConPorro);                                  // ya la soltó
            Assert.IsFalse(f.MuestraHerramienta);                        // la mano todavía está abajo
            Correr(f, Fumada.Vuelve);
            Assert.IsTrue(f.MuestraHerramienta);
        }

        [Test]
        public void Cada_evento_sale_una_vez_por_pitada()
        {
            var f = Prendida();
            int inhala = 0, pega = 0, suelta = 0, termina = 0;
            for (int i = 0; i < 400; i++)
            {
                if (f.EnLaMano) f.Pitar();
                var e = f.Tick(0.03f);
                if (Tiene(e, Fumada.Evento.Inhala)) inhala++;
                if (Tiene(e, Fumada.Evento.Pega)) pega++;
                if (Tiene(e, Fumada.Evento.Suelta)) suelta++;
                if (Tiene(e, Fumada.Evento.Termina)) termina++;
            }
            Assert.AreEqual(3, inhala); Assert.AreEqual(3, pega); Assert.AreEqual(1, suelta); Assert.AreEqual(1, termina);
        }

        static int Anillos(Fumada f)
        {
            Assert.IsTrue(f.Pitar()); int n = 0;
            for (int i = 0; i < 200 && !f.EnLaMano; i++) if (Tiene(f.Tick(0.02f), Fumada.Evento.Anillo)) n++;
            return n;
        }

        [Test]
        public void Sin_tos_cada_pitada_larga_tres_anillos()
        {
            var f = Prendida(0, primera: false);
            Assert.AreEqual(3, Anillos(f));
            Assert.AreEqual(3, Anillos(f));
        }

        [Test]
        public void La_primera_de_tu_vida_hace_toser_y_las_siguientes_no()
        {
            var f = Prendida(0, primera: true);
            Assert.IsTrue(f.Tose(1)); Assert.IsFalse(f.Tose(2));
            Assert.AreEqual(0, Anillos(f));
            Assert.AreEqual(3, Anillos(f));
        }

        [Test]
        public void Cof_cof_hace_toser_siempre()
        {
            var f = Prendida(3, primera: false);
            for (int n = 1; n <= Fumada.Pitadas; n++) Assert.IsTrue(f.Tose(n));
            Assert.AreEqual(0, Anillos(f));
        }

        // ───────── curvas de la mano ─────────
        [Test]
        public void La_mano_baja_para_cambiar_y_vuelve_a_subir()
        {
            var f = new Fumada(0, false);
            Assert.AreEqual(0f, f.Oculta, 1e-4f);
            Correr(f, Fumada.Saca);
            Assert.AreEqual(1f, f.Oculta, 0.02f);                       // abajo justo cuando cambia
            Correr(f, 0.4f);
            Assert.AreEqual(0f, f.Oculta, 1e-4f);
        }

        [Test]
        public void Al_pitar_la_mano_llega_a_la_boca_y_vuelve()
        {
            var f = Prendida();
            Assert.AreEqual(0f, f.Boca, 1e-4f);
            f.Pitar();
            Correr(f, (Fumada.Sube + Fumada.Chupa) / 2);
            Assert.AreEqual(1f, f.Boca, 1e-4f);
            Assert.Greater(f.Inhalando, 0.9f);
            Correr(f, Fumada.Baja - (Fumada.Sube + Fumada.Chupa) / 2 + 0.02f);
            Assert.AreEqual(0f, f.Boca, 1e-4f);
        }

        [Test]
        public void Las_curvas_no_saltan()
        {
            // ningún cuadro mueve la mano o la brasa de golpe: eso es lo que se ve como un tirón
            var f = new Fumada(0, false);
            float oc = f.Oculta, bo = f.Boca, ti = f.Tiro, en = f.Encendedor, la = f.Largo;
            const float dt = 1 / 60f;
            for (int i = 0; i < 2000 && !f.Terminada; i++)
            {
                if (f.EnLaMano) { if (f.Quedan > 0) f.Pitar(); }
                f.Tick(dt);
                Assert.Less(Mathf.Abs(f.Oculta - oc), 0.15f, "oculta t=" + f.t + " " + f.estado);
                Assert.Less(Mathf.Abs(f.Boca - bo), 0.15f, "boca t=" + f.t + " " + f.estado);
                Assert.Less(Mathf.Abs(f.Encendedor - en), 0.15f, "encendedor t=" + f.t);
                Assert.Less(Mathf.Abs(f.Largo - la), 0.02f, "largo t=" + f.t);
                if (f.estado == Fumada.Estado.Tirando && f.t > 0.12f) Assert.Less(Mathf.Abs(f.Tiro - ti), 0.35f, "tiro t=" + f.t);
                oc = f.Oculta; bo = f.Boca; ti = f.Tiro; en = f.Encendedor; la = f.Largo;
            }
            Assert.IsTrue(f.Terminada);
        }

        [Test]
        public void La_brasa_se_aviva_al_chupar_y_el_porro_se_achica()
        {
            var f = new Fumada(0, false);
            Assert.AreEqual(0f, f.Brasa, 1e-4f);
            Correr(f, Fumada.Armado + 0.05f);
            Assert.AreEqual(Fumada.BrasaQuieta, f.Brasa, 1e-4f);
            Assert.AreEqual(1f, f.Largo, 1e-4f);
            f.Pitar(); Correr(f, Fumada.Chupa - 0.01f);
            Assert.Greater(f.Brasa, 0.95f);
            Correr(f, Fumada.PitadaFin);
            Assert.Less(f.Largo, 1f); Assert.Greater(f.Largo, Fumada.LargoFinal);
            f.Pitar(); Correr(f, Fumada.PitadaFin + 0.02f);
            f.Pitar(); Correr(f, Fumada.PitadaFin + 0.02f);
            Assert.AreEqual(Fumada.LargoFinal, f.Largo, 1e-4f);
        }

        // ───────── reglas ─────────
        [Test]
        public void Sin_papel_no_se_fuma()
        {
            var s = new GameState { bag = 5 };
            Assert.IsFalse(Fumar.Puede(s, out string porQue));
            StringAssert.Contains("papel", porQue);
        }

        [Test]
        public void Sin_cogollos_no_se_fuma()
        {
            var s = new GameState { papel = 1, bag = 0 };
            Assert.IsFalse(Fumar.Puede(s, out string porQue));
            StringAssert.Contains("cogollo", porQue);
            s.bag = 1;
            Assert.IsTrue(Fumar.Puede(s, out porQue));
            Assert.IsNull(porQue);
        }

        [Test]
        public void El_papel_llega_a_los_tres_minutos_cerca_del_mostrador()
        {
            var s = new GameState { time = 100 };
            Assert.IsFalse(Fumar.TocaPapel(s, cerca: true));
            s.time = 180;
            Assert.IsFalse(Fumar.TocaPapel(s, cerca: false));
            Assert.IsTrue(Fumar.TocaPapel(s, cerca: true));
            s.papel = 1;
            Assert.IsFalse(Fumar.TocaPapel(s, cerca: true));
        }

        [Test]
        public void El_pegue_sube_y_baja_suave()
        {
            Assert.AreEqual(0f, Fumar.Intensidad(0, Fumar.Duracion), 1e-5f);                 // recién empieza
            Assert.AreEqual(1f, Fumar.Intensidad(15, Fumar.Duracion / 2), 1e-5f);            // en el medio, entero
            Assert.AreEqual(0.5f, Fumar.Intensidad(40, Fumar.Fundido / 2), 1e-5f);           // se va apagando
            Assert.AreEqual(1f, Fumar.Intensidad(20, Fumar.Duracion), 1e-5f);                // renovado por otra pitada: no vuelve a cero
            Assert.AreEqual(0f, Fumar.Intensidad(10, 0), 1e-5f);
            Assert.AreEqual(0f, Fumar.Intensidad(10, -3), 1e-5f);
        }

        [Test]
        public void La_nota_de_cata_sale_una_vez_por_raza()
        {
            var s = new GameState();
            Assert.IsTrue(Fumar.PrimeraDe(s, 3));
            Fumar.Probada(s, 3);
            Assert.IsFalse(Fumar.PrimeraDe(s, 3));
            Assert.IsTrue(Fumar.PrimeraDe(s, 4));
        }

        [Test]
        public void Cada_raza_tiene_su_pegue_con_nombre_y_nota()
        {
            for (int i = 0; i < Razas.Count; i++)
            {
                Assert.IsFalse(string.IsNullOrEmpty(Fumar.Pegues[i].Nombre), "raza " + i);
                Assert.IsFalse(string.IsNullOrEmpty(Fumar.Pegues[i].Nota), "raza " + i);
            }
        }
    }
}
