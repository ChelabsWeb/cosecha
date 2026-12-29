// La cuota en la cara del Gordo y la corrida (ROADMAP §9.6): el fajo, el tiro, el botín, por dónde camina y la cadena entera.
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    public class BilletazoTests
    {
        // ---------- el fajo ----------
        [Test]
        public void El_fajo_sale_espera_el_clic_se_suelta_una_vez_y_la_mano_vuelve()
        {
            var f = new Fajo(); Assert.IsFalse(f.Tirar(), "mientras lo saca, no"); Assert.AreEqual(1f, f.Oculta, 1e-4f);
            for (float t = 0; t < 1f; t += 0.02f) Assert.IsFalse(f.Tick(0.02f));
            Assert.AreEqual(Fajo.Fase.EnMano, f.fase); Assert.IsTrue(f.EnLaMano); Assert.AreEqual(0f, f.Oculta, 1e-4f); Assert.AreEqual(0f, f.Brazo, 1e-4f);
            Assert.IsTrue(f.Tirar()); int veces = 0; float min = 0, max = 0;
            for (float t = 0; t < 1f; t += 0.01f) { if (f.Tick(0.01f)) { veces++; Assert.IsFalse(f.EnLaMano); } min = Mathf.Min(min, f.Brazo); max = Mathf.Max(max, f.Brazo); }
            Assert.AreEqual(1, veces); Assert.AreEqual(Fajo.Fase.Listo, f.fase); Assert.Less(min, -0.8f, "carga para atrás"); Assert.Greater(max, 0.95f, "y estira");
        }

        static Dio Volar(Vector3 ojo, Vector3 mira, Vector3 cara, Vector3 pies)
        {
            Vector3 mano = ojo + new Vector3(0.14f, -0.08f, -0.45f), p = mano, v = Billetazo.Sale(mano, ojo, mira, Vector3.Distance(ojo, cara));
            for (float t = 0; t < Billetazo.Dura; t += 1 / 60f)
            {
                var antes = p; v += Vector3.down * Billetazo.Gravedad / 60f; p += v / 60f;
                var d = Billetazo.Pega(antes, p, cara, pies); if (d != Dio.Nada) return d;
                if (p.y < pies.y) break;
            }
            return Dio.Nada;
        }

        [Test]
        public void Pega_donde_apunta_la_cruz_de_cerca_y_de_lejos()
        {
            Vector3 pies = Vector3.zero, cara = new Vector3(0, 1.85f, -0.1f);
            foreach (float d in new[] { 2.5f, 3.4f, 6f, 11f })
            {
                var ojo = new Vector3(0.4f, 1.65f, d);
                Assert.AreEqual(Dio.Cara, Volar(ojo, cara - ojo, cara, pies), "a la cara, desde " + d);
                Assert.AreEqual(Dio.Cuerpo, Volar(ojo, new Vector3(0, 0.95f, 0) - ojo, cara, pies), "a la panza, desde " + d);
                Assert.AreEqual(Dio.Nada, Volar(ojo, new Vector3(1.6f, 1.8f, 0) - ojo, cara, pies), "al costado, desde " + d);
            }
        }

        [Test]
        public void Los_billetes_sueltos_son_una_parte_chica_de_la_cuota_y_caen_afuera_del_mostrador()
        {
            foreach (float m in Deuda.Monto) { float suma = Billetazo.CadaUno(m) * Billetazo.Sueltos; Assert.Greater(suma, 0); Assert.Less(suma, m * 0.15f + 1); }
            var camino = Camino.DelPueblo(Corrida.Radio);
            for (int i = 0; i < Billetazo.Sueltos; i++) for (float a = 0; a <= 1; a += 0.25f)
            {
                var c = Billetazo.Cae(i, a); var q = Pueblo.Punto(Local.Club, c.x, c.y);
                Assert.Greater(c.y, 2f, "del lado de afuera"); Assert.Less(GroundShape.Radio(q.x, q.y), GroundShape.PlayLim, "a mano"); Assert.Less(Vector2.Distance(q, camino.Sacar(q)), 1.5f);
            }
        }

        [Test]
        public void Saca_lo_que_llevas_y_si_no_llevas_un_poco_de_plata()
        {
            var s = new GameState { money = 10000, bag = 34 };
            var b = Billetazo.Saca(s, 900); Assert.AreEqual(34, b.cogollos); Assert.AreEqual(0f, b.plata);
            s.bag = 0; b = Billetazo.Saca(s, 900); Assert.AreEqual(0, b.cogollos); Assert.AreEqual(450f, b.plata, "hasta media cuota");
            s.money = 1000; Assert.AreEqual(120f, Billetazo.Saca(s, 900).plata);
            s.money = 0; Assert.IsTrue(Billetazo.Saca(s, 900).Nada); Assert.IsTrue(Billetazo.Saca(null, 900).Nada);
            StringAssert.Contains("34", Billetazo.TeSaco(new Botin { cogollos = 34 })); StringAssert.Contains("$450", Billetazo.TeSaco(new Botin { plata = 450 })); StringAssert.DoesNotContain("$", Billetazo.TeSaco(new Botin()));
        }

        // ---------- por dónde camina ----------
        [Test]
        public void El_camino_rodea_los_locales_y_llega()
        {
            var c = Camino.DelPueblo(Corrida.Radio);
            Vector2 club = Pueblo.Punto(Local.Club, 0, 2.75f);
            var metas = new List<Vector2> { new Vector2(0, 40), new Vector2(18.5f, 9.5f), new Vector2(18.5f, 22), new Vector2(9.5f, 32.5f), new Vector2(0, -18), new Vector2(-9, -12), Pueblo.Isla + new Vector2(0.9f, 0.9f), new Vector2(-12, 11) };
            foreach (var de in new[] { club, new Vector2(18.5f, 5.5f), new Vector2(0, -18) }) foreach (var a in metas)
            {
                Vector2 p = de; float andado = 0;
                for (int i = 0; i < 4000 && Vector2.Distance(p, c.Sacar(a)) > 0.2f; i++)
                {
                    var s = c.Siguiente(p, a); var q = Vector2.MoveTowards(p, s, 0.1f); andado += Vector2.Distance(p, q); p = q;
                    Assert.Less(Vector2.Distance(p, c.Sacar(p)), 0.02f, $"adentro de una caja en {p}, de {de} a {a}");
                }
                Assert.Less(Vector2.Distance(p, c.Sacar(a)), 0.25f, $"llega de {de} a {a}: quedó en {p}"); Assert.Less(andado, Vector2.Distance(de, a) * 2.2f + 12f, "sin vueltas de más");
            }
        }

        [Test]
        public void Un_local_tapa_la_vista_y_un_mostrador_no()
        {
            var c = Camino.DelPueblo(Corrida.Radio); var o = Pueblo.OrigenDe(Local.Vivero);
            Assert.IsFalse(c.SeVen(o + new Vector2(6, 0), o - new Vector2(6, 0)), "el vivero en el medio");
            Vector2 a = Pueblo.Punto(Local.Vivero, -4, Pueblo.MostradorDesde + 0.5f), b = Pueblo.Punto(Local.Vivero, 4, Pueblo.MostradorDesde + 0.5f);
            Assert.IsTrue(c.SeVen(a, b), "por arriba del mostrador se ve");
        }

        [Test]
        public void Apuntando_con_el_fajo_la_camara_se_corre_al_costado_y_se_acerca()
        {
            Vector3 b = Tercera.Brazo(false), f = b + Tercera.PorFajo;
            Assert.Greater(f.x, b.x + 0.2f); Assert.Less(Tercera.Fondo(f), Tercera.Fondo(b)); Assert.Greater(Tercera.Fondo(f), 1.5f, "que el cuerpo se siga viendo");
        }

        // ---------- la corrida ----------
        const float Dt = 1 / 60f;
        static Corrida Nueva() { var c = new Corrida(new Vector2(0, -10.25f), Pueblo.Punto(Local.Club, 0, 2.75f), Camino.DelPueblo(Corrida.Radio)); return c; }

        // Corre la cadena con un jugador que se mueve como diga «paso». Devuelve todo lo que pasó.
        static Corrida.Evento Correr(Corrida c, Vector2 yo, System.Func<Vector2, float, Vector2> paso, float dura, float vel = 4f, System.Func<Vector2, bool> escondido = null, System.Action<Vector2> mira = null, bool hasta = true)
        {
            var todo = Corrida.Evento.Nada; c.Empezar(yo);
            for (float t = 0; t < dura; t += Dt)
            {
                yo = paso(yo, t);
                todo |= c.Tick(Dt, new Corrida.Mundo { yo = yo, vel = vel, escondido = escondido != null && escondido(yo) });
                mira?.Invoke(yo);
                if (hasta && !c.Activa) break;
            }
            return todo;
        }

        [Test]
        public void Al_que_se_queda_parado_lo_agarra_le_saca_una_vez_y_vuelve_a_su_lugar()
        {
            var c = Nueva(); int saca = 0; var yo = Pueblo.Punto(Local.Club, 1, 6);
            c.Empezar(yo); var todo = Corrida.Evento.Nada;
            for (float t = 0; t < 60 && c.Activa; t += Dt) { var e = c.Tick(Dt, new Corrida.Mundo { yo = yo, vel = 4 }); if ((e & Corrida.Evento.Saca) != 0) saca++; todo |= e; if (c.fase == Corrida.Fase.Agarra && c.t > 1f) Assert.AreEqual(0.82f, Vector2.Distance(c.p, yo), 0.05f); }
            Assert.AreEqual(1, saca); Assert.IsTrue((todo & Corrida.Evento.Agarra) != 0 && (todo & Corrida.Evento.Suelta) != 0 && (todo & Corrida.Evento.Llega) != 0); Assert.IsTrue((todo & Corrida.Evento.Zafaste) == 0, "no zafó");
            Assert.IsFalse(c.Activa); Assert.AreEqual(0f, Vector2.Distance(c.p, new Vector2(0, -10.25f)), 0.01f);
        }

        [Test]
        public void Al_que_corre_derecho_enseguida_no_llega_a_agarrarlo_y_se_cansa()
        {
            foreach (float vel in new[] { 4f, 4 * Mathf.Pow(1.1f, 6) })
            {
                // con buenas zapatillas el camino se termina antes de que se canse: al llegar al fondo sigue de largo en el lugar (una cinta)
                var c = Nueva(); c.Empezar(Pueblo.Punto(Local.Club, 0, 2.6f)); var yo = Pueblo.Punto(Local.Club, 0, 2.6f); var todo = Corrida.Evento.Nada;
                for (float t = 0; t < 60 && c.fase != Corrida.Fase.Vuelve; t += Dt)
                {
                    yo.y += vel * Dt; todo |= c.Tick(Dt, new Corrida.Mundo { yo = yo, vel = vel });
                    if (yo.y > 180 && !c.Valla) { yo.y -= 100; c.p.y = Mathf.Max(c.p.y - 100, 20); }
                }
                Assert.IsTrue((todo & Corrida.Evento.Agarra) == 0, "a " + vel + " m/s"); Assert.IsTrue((todo & Corrida.Evento.SeCansa) != 0 && (todo & Corrida.Evento.Zafaste) != 0);
            }
        }

        [Test]
        public void Al_que_se_demora_lo_alcanza_en_el_primer_tiron()
        {
            var c = Nueva(); var todo = Correr(c, Pueblo.Punto(Local.Club, 0, 3.5f), (p, t) => t < Corrida.GolpeDura + Corrida.EnojoDura + 1f ? p : p + Vector2.up * 4f * Dt, 20);
            Assert.IsTrue((todo & Corrida.Evento.Agarra) != 0); Assert.IsTrue((todo & Corrida.Evento.Bufa) == 0, "antes de quedarse sin aire");
        }

        [Test]
        public void Es_mas_rapido_que_vos_y_nunca_atraviesa_un_local()
        {
            var c = Nueva(); var camino = Camino.DelPueblo(Corrida.Radio); float max = 0;
            // dando vueltas a la ferretería
            var centro = Pueblo.Planta(Local.Ferreteria).center;
            Correr(c, Pueblo.Punto(Local.Club, 0, 4), (p, t) => { float a = 2.4f + t * 0.55f; return Vector2.MoveTowards(p, centro + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 6.2f, 4 * Dt); }, 40, 4, null, yo =>
            {
                if (c.fase == Corrida.Fase.Corre || c.fase == Corrida.Fase.Busca) { max = Mathf.Max(max, c.v.magnitude); Assert.Less(Vector2.Distance(c.p, camino.Sacar(c.p)), 0.03f, "adentro de una pared en " + c.p); }
            });
            Assert.Greater(max, 4.4f); Assert.Less(max, 4 * Corrida.MasRapido + 0.05f);
        }

        [Test]
        public void Escondido_entre_las_plantas_de_lejos_te_pierde_te_busca_y_se_vuelve()
        {
            var c = Nueva(); var meta = Corrales.CentroDe(0) + new Vector2(-7, 7); bool pasoLaValla = false;
            var todo = Correr(c, Pueblo.Punto(Local.Club, -3, 6), (p, t) => Vector2.MoveTowards(p, meta, 6.5f * Dt), 60, 4, yo => Corrales.En(yo, -1f) >= 0, yo => pasoLaValla |= c.Valla && c.alto > 1f);
            Assert.IsTrue((todo & Corrida.Evento.Busca) != 0, "te busca: " + todo);
            Assert.IsTrue((todo & Corrida.Evento.Zafaste) != 0 && (todo & Corrida.Evento.Agarra) == 0, "zafaste: " + todo); Assert.IsTrue(pasoLaValla, "la valla se salta"); Assert.IsFalse(c.Activa);
        }

        [Test]
        public void En_la_cueva_estas_a_salvo()
        {
            var c = Nueva(); c.Empezar(new Vector2(0, 5)); var todo = Corrida.Evento.Nada;
            for (float t = 0; t < 60 && c.Activa; t += Dt) todo |= c.Tick(Dt, new Corrida.Mundo { yo = new Vector2(0, 12), vel = 4, aSalvo = t > 5 });
            Assert.IsTrue((todo & Corrida.Evento.Zafaste) != 0); Assert.IsTrue((todo & Corrida.Evento.Agarra) == 0); Assert.IsFalse(c.Activa);
        }

        [Test]
        public void Vuelve_siempre_a_atender_aunque_lo_lleves_al_fondo()
        {
            var c = Nueva(); float volviendo = 0;
            Correr(c, Pueblo.Punto(Local.Club, 0, 2.6f), (p, t) => p.y > 185 ? p : p + Vector2.up * 12 * Dt, 120, 4, null, yo => { if (c.fase == Corrida.Fase.Vuelve) volviendo += Dt; });
            Assert.IsFalse(c.Activa); Assert.Less(volviendo, 20f, "no deja el club vacío un minuto");
        }

        [Test]
        public void El_panzazo_pasa_entre_el_mostrador_y_el_toldo()
        {
            Vector2 de = new Vector2(0, -0.95f), a = new Vector2(0, 2.75f);      // en la planta del club: el mostrador va de 0 a 1,8
            Corrida.Panzazo(0, de, a, out var p, out float alto, out float cab); Assert.AreEqual(de, p); Assert.AreEqual(0f, alto); Assert.AreEqual(0f, cab);
            Corrida.Panzazo(1, de, a, out p, out alto, out cab); Assert.AreEqual(0f, Vector2.Distance(a, p), 1e-4f); Assert.AreEqual(0f, alto, 1e-4f); Assert.AreEqual(0f, cab, 1e-3f);
            for (float k = 0; k <= 1; k += 0.01f)
            {
                Corrida.Panzazo(k, de, a, out p, out alto, out cab);
                // el eje del cuerpo, de los pies a la cabeza, inclinado «cab» grados para adelante
                float s = Mathf.Sin(cab * Mathf.Deg2Rad), c = Mathf.Cos(cab * Mathf.Deg2Rad);
                for (float l = 0; l <= 1.95f; l += 0.15f)
                {
                    float z = p.y + l * s, y = alto + l * c, r = l > 0.9f && l < 1.5f ? 0.36f : 0.14f;
                    if (z > 0.05f && z < 1.75f) { Assert.Greater(y - r * s, 1.0f, $"se hunde en el mostrador en {k:0.00}, a {l:0.0} m de los pies"); Assert.Less(y, 2.3f, $"pega en el toldo en {k:0.00}"); }
                }
            }
        }

        // ---------- la medalla ----------
        [Test]
        public void La_medalla_no_tapa_lo_que_dice_el_Gordo()
        {
            var size = new Vector2(1920, 1080); var globo = new Rect(800, 400, 320, 90);
            Assert.AreEqual(new Vector2(300, 440), HudLogic.SinPisar(new Vector2(300, 440), globo, 72, size, 72), "lejos del globo, queda donde estaba");
            Assert.AreEqual(new Vector2(300, 440), HudLogic.SinPisar(new Vector2(300, 440), default, 72, size, 72), "callado, también");
            Assert.AreEqual(new Vector2(960, 328), HudLogic.SinPisar(new Vector2(960, 420), globo, 72, size, 72), "arriba");
            var alto = new Rect(1300, 80, 320, 90);
            var p = HudLogic.SinPisar(new Vector2(1460, 100), alto, 72, size, 72); Assert.AreEqual(1300f - 72, p.x, "sin lugar arriba, al costado que tiene más"); Assert.AreEqual(125f, p.y);
        }

        [Test]
        public void La_medalla_va_a_su_lugar_o_al_borde_hacia_donde_esta()
        {
            var size = new Vector2(1920, 1080);
            var p = HudLogic.EnBorde(new Vector3(0.5f, 0.6f, 8), new Vector3(0, 1, 8), size, 96, out bool borde, out _); Assert.IsFalse(borde); Assert.AreEqual(960f, p.x, 0.5f);
            p = HudLogic.EnBorde(new Vector3(1.8f, 0.5f, 5), new Vector3(9, 0, 5), size, 96, out borde, out float r); Assert.IsTrue(borde); Assert.AreEqual(1824f, p.x, 1f); Assert.AreEqual(0f, r, 0.05f);
            p = HudLogic.EnBorde(new Vector3(0.5f, 0.5f, -5), new Vector3(-0.2f, 0, -5), size, 96, out borde, out r); Assert.IsTrue(borde); Assert.Greater(p.y, 700f, "atrás: abajo"); Assert.Greater(r, 0.5f);
            p = HudLogic.EnBorde(new Vector3(0.1f, 0.5f, -5), new Vector3(-8, 0, -1), size, 96, out borde, out _); Assert.AreEqual(96f, p.x, 1f, "atrás a la izquierda: a la izquierda");
        }
    }
}
