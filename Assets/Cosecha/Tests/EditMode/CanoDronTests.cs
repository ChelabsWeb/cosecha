using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // 15/12: el caño de vacío y el dron (PROGRESION.md, tanda 4).
    public sealed class CanoDronTests
    {
        static readonly Vector3 TolvaClub = new Vector3(4.4f, 1.4f, -7.8f);

        static GameState ConFrutilla(float plata = 100000)
        {
            var s = new GameState { money = plata };
            s.Give("tijeras"); s.Give("aspi");
            s.plantas[1] = 4; s.plantas[2] = 4; s.plantas[3] = 4;
            return s;
        }

        static List<Vector3> Bocas()
        {
            var b = new List<Vector3>();
            for (int c = 0; c < Razas.Count; c++) { var l = Cano.Lugar(c); b.Add(new Vector3(l.x, 1.36f, l.y)); }
            return b;
        }

        // ---------- caño ----------
        [Test]
        public void El_cano_se_vende_con_Frutilla_y_cuesta_lo_simulado()
        {
            var s = ConFrutilla();
            s.plantas[3] = 0;
            Assert.IsFalse(Economy.CanBuy(s, Cano.Item, out _, out string bloq));
            Assert.IsNotNull(bloq);
            s.plantas[3] = 4;
            Assert.IsTrue(Economy.CanBuy(s, Cano.Item, out float c, out bloq), bloq);
            Assert.AreEqual(Cano.Costo, c);
            Assert.IsTrue(Economy.TryBuy(s, Cano.Item));
            Assert.IsTrue(Cano.Tiene(s));
            Assert.AreEqual(100000 - Cano.Costo, s.money, 0.01f);
        }

        [Test]
        public void El_cano_esta_en_riego_y_el_dron_en_el_taller()
        {
            var s = ConFrutilla(); s.SetLv("emp", 1);
            var k = Tienda.Claves(s, Pestana.Riego); k.AddRange(Tienda.Claves(s, Pestana.Taller));
            CollectionAssert.Contains(k, Cano.Item);
            CollectionAssert.Contains(k, Dron.Item);
            s.Give(Cano.Item); s.Give(Dron.Item);
            k = Tienda.Claves(s, Pestana.Riego); k.AddRange(Tienda.Claves(s, Pestana.Taller));
            CollectionAssert.DoesNotContain(k, Cano.Item);
            CollectionAssert.DoesNotContain(k, Dron.Item);
        }

        [Test]
        public void Cada_boca_queda_afuera_del_corral_contra_su_tranquera_y_dentro_del_camino()
        {
            for (int c = 0; c < Razas.Count; c++)
            {
                var l = Cano.Lugar(c);
                Assert.AreEqual(-1, Corrales.En(l), $"boca {c} adentro de un corral");
                Assert.Less(Mathf.Abs(l.x), Corrales.MedioCamino, $"boca {c} fuera del camino");
                Assert.Greater(Mathf.Abs(l.x), Corrales.MedioCamino - 0.6f, $"boca {c} en el medio del camino");
                Assert.Less(Vector2.Distance(l, Corrales.Tranquera(c)), Corrales.Pilar + 1.1f);
                // del otro lado del cartel: no se pisan
                Assert.Greater(Vector2.Distance(l, Corrales.Cartel(c)), 3f);
            }
        }

        [Test]
        public void La_boca_queda_cerca_de_todo_el_corral()
        {
            for (int c = 0; c < Razas.Count; c++)
            {
                var l = Cano.Lugar(c); float peor = 0;
                for (int k = 0; k < Economy.PlantasMax; k++) peor = Mathf.Max(peor, Vector2.Distance(l, Corrales.Planta(c, k)));
                Assert.Less(peor, Corrales.Ancho * 1.25f, $"corral {c}");   // la planta más lejos del corral
                Assert.Less(Vector2.Distance(l, Corrales.CentroDe(c)), Corrales.Ancho / 2 + 2f);
            }
        }

        [Test]
        public void Cercana_solo_cuenta_las_bocas_de_corrales_abiertos_con_el_cano()
        {
            var s = ConFrutilla(); var b = Bocas();
            var cerca5 = b[5] + Vector3.right * 0.2f;
            Assert.AreEqual(-1, Cano.Cercana(s, cerca5, b));            // sin caño no hay bocas
            s.Give(Cano.Item);
            Assert.AreEqual(3, Cano.Cercana(s, cerca5, b));             // el 5 está cerrado: la más cerca abierta es la del 3
            s.plantas[5] = 4;
            Assert.AreEqual(5, Cano.Cercana(s, cerca5, b));
            Assert.AreEqual(0, Cano.Cercana(s, b[0], b));
        }

        [Test]
        public void El_tronco_corre_por_el_medio_del_camino_y_baja_a_la_tolva()
        {
            var t = Cano.Tronco(13f, TolvaClub);
            Assert.AreEqual(0, t[0].x, 1e-4f); Assert.AreEqual(13f, t[0].z, 1e-4f);
            for (int i = 0; i < t.Count - 1; i++) Assert.AreEqual(Cano.Alto, t[i].y, 1e-4f);
            var fin = t[t.Count - 1];
            Assert.AreEqual(TolvaClub.x, fin.x, 1e-4f); Assert.AreEqual(TolvaClub.z, fin.z, 1e-4f);
            Assert.AreEqual(TolvaClub.y + Cano.Caida, fin.y, 1e-4f);
            // todos los tramos son derechos (en un solo eje): se arma con codos de 90°
            for (int i = 1; i < t.Count; i++)
            {
                var d = t[i] - t[i - 1]; int ejes = 0;
                if (Mathf.Abs(d.x) > 1e-4f) ejes++; if (Mathf.Abs(d.y) > 1e-4f) ejes++; if (Mathf.Abs(d.z) > 1e-4f) ejes++;
                Assert.AreEqual(1, ejes, $"tramo {i}");
            }
        }

        [Test]
        public void La_ruta_de_un_tiro_sale_de_la_boca_y_termina_en_la_tolva()
        {
            var salida = new Vector3(1.4f, 3.3f, 13f);
            var r = Cano.Ruta(salida, TolvaClub);
            Assert.AreEqual(salida, r[0]);
            Assert.AreEqual(new Vector3(0, Cano.Alto, 13f), r[2]);
            Assert.AreEqual(Cano.Tronco(13f, TolvaClub)[Cano.Tronco(13f, TolvaClub).Count - 1], r[r.Count - 1]);
            float largo = Tubo.Largo(r);
            Assert.That(largo, Is.InRange(25f, 32f));
            Assert.Less(largo / Cano.Velocidad, 2.5f);   // llega en menos de dos segundos y medio
        }

        [Test]
        public void Los_arcos_cuelgan_el_cano_cada_pocos_metros_sin_pisar_corrales()
        {
            var todos = Cano.Arcos(Corrales.ZFondo, TolvaClub);
            Assert.Less(todos[0].y, Corrales.Todo.yMin, "uno antes del primer corral");
            for (int i = 1; i < todos.Count; i++)
                Assert.That(todos[i].y - todos[i - 1].y, Is.InRange(4f, Corrales.Largo + 4f), "ni amontonados ni con el caño colgando en el aire");
            foreach (var x in todos)
            {
                Assert.Greater(x.y, TolvaClub.z + 4f, "ningún arco delante del mostrador");
                Assert.AreEqual(-1, Corrales.En(new Vector2(Cano.AnchoArco * Cano.EstiraArco, x.y), 0.1f), "los postes no caen adentro de un corral");
                Assert.AreEqual(-1, Corrales.En(new Vector2(-Cano.AnchoArco * Cano.EstiraArco, x.y), 0.1f));
                Assert.Greater(Vector2.Distance(new Vector2(Cano.AnchoArco * Cano.EstiraArco, x.y), Tolvas.Fondo), 2f, "ni encima del pistaccio del camino");
            }
            // solo llegan hasta donde llega el caño
            float punta = Corrales.ZHueco(0);
            var a = Cano.Arcos(punta, TolvaClub);
            Assert.Greater(a.Count, 1); Assert.Less(a.Count, todos.Count);
            Assert.Less(a[a.Count - 1].y, punta);
            Assert.Greater(Cano.AnchoArco * Cano.EstiraArco, Corrales.MedioCamino, "los postes dejan libre el camino");
        }

        [Test]
        public void Desde_la_ultima_parcela_el_bulto_llega_en_menos_de_ocho_segundos()
        {
            var l = Cano.Lugar(Razas.Count - 1);
            Assert.Less(Tubo.Largo(Cano.Ruta(new Vector3(l.x, 3.3f, l.y), TolvaClub)) / Cano.Velocidad, 8f);
        }

        [Test]
        public void Redondear_conserva_las_puntas_y_no_alarga_el_recorrido()
        {
            var p = new List<Vector3> { Vector3.zero, new Vector3(0, 0, 5), new Vector3(5, 0, 5), new Vector3(5, -2, 5) };
            var r = Tubo.Redondear(p, 0.45f);
            Assert.AreEqual(p[0], r[0]); Assert.AreEqual(p[3], r[r.Count - 1]);
            Assert.Greater(r.Count, p.Count);
            Assert.LessOrEqual(Tubo.Largo(r), Tubo.Largo(p) + 1e-3f);
            Assert.Greater(Tubo.Largo(r), Tubo.Largo(p) - 0.5f);
            // ningún punto se aleja de la polilínea original más que el radio
            foreach (var q in r) Assert.Less(Mathf.Min(Dist(q, p[0], p[1]), Dist(q, p[1], p[2]), Dist(q, p[2], p[3])), 0.2f);
        }

        static float Dist(Vector3 q, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(q - a, ab) / ab.sqrMagnitude);
            return Vector3.Distance(q, a + ab * t);
        }

        [Test]
        public void En_recorre_el_tubo_a_la_distancia_pedida()
        {
            var p = new List<Vector3> { Vector3.zero, new Vector3(0, 0, 2), new Vector3(3, 0, 2) };
            Assert.AreEqual(new Vector3(0, 0, 1), Tubo.En(p, 1, out var d));
            Assert.AreEqual(Vector3.forward, d);
            Assert.AreEqual(new Vector3(1, 0, 2), Tubo.En(p, 3, out d));
            Assert.AreEqual(Vector3.right, d);
            Assert.AreEqual(p[2], Tubo.En(p, 99, out _));
            Assert.AreEqual(p[0], Tubo.En(p, -1, out _));
        }

        [Test]
        public void La_malla_del_tubo_tiene_un_anillo_por_punto_y_las_tapas()
        {
            var p = new List<Vector3> { Vector3.zero, new Vector3(0, 0, 1), new Vector3(0, 0, 2) };
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            Tubo.Malla(p, 0.1f, 8, v, n, t, true, true);
            Assert.AreEqual(3 * 9 + 2 * 10, v.Count);
            Assert.AreEqual(v.Count, n.Count);
            Assert.AreEqual(2 * 8 * 6 + 2 * 8 * 3, t.Count);
            for (int i = 0; i < 27; i++) Assert.AreEqual(0.1f, new Vector2(v[i].x, v[i].y).magnitude, 1e-4f);
        }

        // ---------- dron ----------
        [Test]
        public void El_dron_pide_un_empleado_y_sigue_duplicando_el_ritmo()
        {
            var s = ConFrutilla();
            Assert.IsFalse(Economy.CanBuy(s, Dron.Item, out _, out _));
            s.SetLv("emp", 1);
            Assert.IsTrue(Economy.CanBuy(s, Dron.Item, out float c, out _));
            Assert.AreEqual(Economy.Tool(Dron.Item).Cost, c);
            float antes = Economy.EmpPeriod(s);
            Economy.TryBuy(s, Dron.Item);
            Assert.AreEqual(antes / 2, Economy.EmpPeriod(s), 1e-4f);
        }

        [Test]
        public void Elegir_va_al_cogollo_quieto_mas_cerca_y_espera_que_se_quede_quieto()
        {
            var pos = new List<Vector3> { new Vector3(10, 0, 0), new Vector3(2, 0, 0), new Vector3(1, 0, 0) };
            var quieto = new List<float> { 5, 5, 0.3f };
            Assert.AreEqual(1, Dron.Elegir(pos, quieto, new Vector3(0, 4, 0)));
            quieto[2] = 4;
            Assert.AreEqual(2, Dron.Elegir(pos, quieto, new Vector3(0, 4, 0)));
            Assert.AreEqual(-1, Dron.Elegir(pos, new List<float> { 0, 0, 0 }, Vector3.zero));
        }

        [Test]
        public void Volar_llega_sin_pasarse_ni_ir_mas_rapido_que_el_crucero()
        {
            Vector3 p = Vector3.zero, v = Vector3.zero, meta = new Vector3(12, 0, 0);
            float maxV = 0, maxX = 0;
            for (int i = 0; i < 600; i++) { Dron.Volar(ref p, ref v, meta, 1 / 60f); maxV = Mathf.Max(maxV, v.magnitude); maxX = Mathf.Max(maxX, p.x); }
            Assert.Less((p - meta).magnitude, 0.02f);
            Assert.LessOrEqual(maxV, Dron.Vel + 1e-3f);
            Assert.LessOrEqual(maxX, meta.x + 0.05f);
        }

        [Test]
        public void El_piloto_va_engancha_sube_lleva_y_suelta_en_la_boca()
        {
            var pil = new DronPiloto(new Vector3(0, Dron.Crucero, 0));
            var blanco = new Vector3(6, 0.1f, 3); var boca = new Vector3(4.4f, 1.4f, -7.8f);
            Assert.IsTrue(pil.Ir(blanco, boca));
            Assert.IsFalse(pil.Ir(blanco, boca));            // ya está ocupado
            var visto = new List<FaseDron>(); bool engancho = false, solto = false; Vector3 garraAlEnganchar = default, alSoltar = default;
            for (int i = 0; i < 60 * 30 && !solto; i++)
            {
                var e = pil.Tick(1 / 60f, true, Vector3.zero);
                if (visto.Count == 0 || visto[visto.Count - 1] != pil.Fase) visto.Add(pil.Fase);
                if (e == EventoDron.Engancha) { engancho = true; garraAlEnganchar = pil.GarraPos; }
                if (e == EventoDron.Suelta) { solto = true; alSoltar = pil.Pos; }
            }
            Assert.IsTrue(engancho && solto, string.Join(",", visto));
            CollectionAssert.AreEqual(new[] { FaseDron.Va, FaseDron.Baja, FaseDron.Sube, FaseDron.Lleva, FaseDron.Suelta }, visto);
            Assert.Less((garraAlEnganchar - blanco).magnitude, 0.25f, "la garra llega al cogollo");
            Assert.Less(new Vector2(alSoltar.x - boca.x, alSoltar.z - boca.z).magnitude, 0.3f, "suelta arriba de la boca");
            Assert.AreEqual(boca.y + Dron.SobreBoca, alSoltar.y, 0.3f);
            for (int i = 0; i < 60; i++) pil.Tick(1 / 60f, true, Vector3.zero);
            Assert.IsTrue(pil.Libre);
        }

        [Test]
        public void Si_el_cogollo_desaparece_antes_de_engancharlo_el_dron_desiste()
        {
            var pil = new DronPiloto(new Vector3(0, Dron.Crucero, 0));
            pil.Ir(new Vector3(3, 0, 0), Vector3.zero);
            pil.Tick(0.1f, true, Vector3.zero);
            Assert.AreEqual(EventoDron.Pierde, pil.Tick(0.1f, false, Vector3.zero));
            Assert.IsTrue(pil.Libre);
        }

        [Test]
        public void Viaja_alto_y_solo_baja_cuando_esta_encima()
        {
            var pil = new DronPiloto(new Vector3(0, Dron.Crucero, 0));
            var blanco = new Vector3(10, 0.1f, 0);
            pil.Ir(blanco, Vector3.zero);
            for (int i = 0; i < 600 && pil.Fase == FaseDron.Va; i++)
            {
                pil.Tick(1 / 60f, true, Vector3.zero);
                if (Mathf.Abs(pil.Pos.x - blanco.x) > 1.5f) Assert.Greater(pil.Pos.y, Dron.Crucero - 0.3f, $"x {pil.Pos.x}");
            }
            Assert.AreEqual(FaseDron.Baja, pil.Fase);
        }

        [Test]
        public void Se_inclina_para_donde_acelera_sin_pasarse_del_maximo()
        {
            var a = Dron.Inclina(new Vector3(0, 0, Dron.Vel), 0);
            Assert.AreEqual(Dron.InclinaMax, a.x, 1e-3f); Assert.AreEqual(0, a.y, 1e-3f);
            var b = Dron.Inclina(new Vector3(100, 0, 0), 0);
            Assert.AreEqual(-Dron.InclinaMax, b.y, 1e-3f);
            Assert.AreEqual(Vector2.zero, Dron.Inclina(Vector3.zero, 1.2f));
        }

        [Test]
        public void La_ronda_da_vueltas_a_la_altura_de_crucero()
        {
            var c = new Vector3(0, 0, 10);
            for (float t = 0; t < 30; t += 0.7f)
            {
                var p = Dron.Ronda(c, t);
                Assert.AreEqual(Dron.RadioRonda, new Vector2(p.x - c.x, p.z - c.z).magnitude, 1e-3f);
                Assert.AreEqual(Dron.Crucero, p.y, 0.3f);
            }
        }
    }
}
