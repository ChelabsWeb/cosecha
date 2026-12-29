// La isla (Isla.cs): la costa rodea la franja de juego sin pisarla, la caleta se camina y el mar está donde tiene que estar.
using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    public class IslaTests
    {
        static float H(Vector2 p) => GroundShape.Height(p.x, p.y);

        [Test]
        public void La_playa_no_llega_al_alambrado_en_ningun_lado()
        {
            float R = GroundShape.PlayLim + GroundShape.AlambradoAfuera;
            for (float a = 0; a < 1; a += 0.002f)
            {
                var p = Mapa.Contorno(a, R);
                Assert.Greater(Isla.Tierra(p.x, p.y), Isla.Playa, $"({p.x:0}, {p.y:0})");
                Assert.Less(Mathf.Abs(H(p)), 1.3f, $"el borde sigue llano en ({p.x:0}, {p.y:0})");
            }
        }

        [Test]
        public void Para_cualquier_lado_que_salgas_terminas_en_el_mar()
        {
            for (float a = 0; a < 1; a += 0.004f)
            {
                bool mar = false; float altoAntes = 99;
                for (float r = 34; r < 230; r += 1f)
                {
                    var p = Mapa.Contorno(a, r); float d = Isla.Tierra(p.x, p.y), h = H(p);
                    if (d < -1f) { mar = true; Assert.Less(h, Isla.Mar, $"abajo del agua en ({p.x:0}, {p.y:0})"); }
                    else if (d > 1f) Assert.Greater(h, Isla.Mar, $"arriba del agua en ({p.x:0}, {p.y:0})");
                    altoAntes = h;
                }
                Assert.IsTrue(mar, $"vuelta {a:0.00}"); Assert.Less(altoAntes, Isla.Mar - 2f, "y afuera es hondo");
            }
        }

        [Test]
        public void El_mar_abierto_queda_al_este_y_la_loma_al_oeste()
        {
            for (float z = 60; z < 190; z += 10)
            {
                float este = 0, oeste = 0;
                for (float r = 34; r < 100; r += 2) { este = Mathf.Max(este, GroundShape.Height(r, z)); oeste = Mathf.Max(oeste, GroundShape.Height(-r, z)); }
                Assert.Less(este, 1.5f, $"al este se ve el agua, z={z}"); Assert.Greater(oeste, 6f, $"al oeste cierra la loma, z={z}");
                Assert.Less(Isla.Tierra(60, z), 0, "a 60 m del camino ya es mar");
            }
        }

        [Test]
        public void La_playa_baja_pareja_y_empalma_con_el_pasto_y_con_el_fondo()
        {
            float antes = Isla.Altura(0.1f, 20f);
            Assert.AreEqual(0.1f, antes);
            for (float d = 20; d > -40; d -= 0.1f)
            {
                float h = Isla.Altura(0.1f, d);
                Assert.LessOrEqual(h, antes + 1e-4f, $"d={d}"); Assert.Less(antes - h, 0.045f, $"sin escalón en d={d}");
                antes = h;
            }
            Assert.AreEqual(Isla.Mar, Isla.Altura(0.1f, 0), 1e-3f, "la orilla está a la altura del agua");
            Assert.Greater(antes, Isla.Mar - Isla.HondoMax - 0.01f);
        }

        [Test]
        public void El_tajamar_y_los_hitos_quedan_en_tierra_firme()
        {
            foreach (var p in new[] { Paisaje.Molino, Paisaje.Tanque, Paisaje.Monte }) Assert.Greater(Isla.Tierra(p.x, p.y), 4f);
            for (float a = 0; a < 6.28f; a += 0.3f)
            {
                var p = Paisaje.Tajamar + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (Paisaje.TajamarRadio * 1.18f + Paisaje.TajamarOrilla);
                Assert.Greater(Isla.Tierra(p.x, p.y), Isla.Playa, "el tajamar es agua dulce: no se junta con el mar");
            }
        }

        // ---------- la caleta ----------
        [Test]
        public void Del_club_al_muelle_se_llega_caminando()
        {
            for (int i = 0; i + 1 < Isla.Sendero.Length; i++)
                for (float k = 0; k <= 1; k += 0.02f)
                {
                    var p = Vector2.Lerp(Isla.Sendero[i], Isla.Sendero[i + 1], k);
                    Assert.IsTrue(Isla.Adentro(p), $"({p.x:0.0}, {p.y:0.0})"); Assert.AreEqual(-1, Corrales.En(p, 1f), "sin pisar un corral");
                    Assert.Greater(GroundShape.PathRaw(p.x, p.y), 0.99f, "por el sendero");
                    Assert.Greater(H(p), Isla.Mar + 0.3f, "en seco");
                }
            for (float x = Isla.MuelleDesde.x; x >= Isla.MuelleHasta.x; x -= 0.5f) Assert.IsTrue(Isla.Adentro(new Vector2(x, Isla.MuelleDesde.y)), $"muelle x={x}");
            Assert.Less(Vector2.Distance(Isla.Sendero[0], new Vector2(0, -7)), 8f, "arranca en la explanada");
        }

        [Test]
        public void El_muelle_sale_de_la_arena_y_termina_donde_flota_un_bote()
        {
            Assert.Less(Mathf.Abs(H(Isla.MuelleDesde) - Isla.MuelleAlto), 0.35f, "se sube de un paso");
            Assert.Less(H(Isla.MuelleHasta), Isla.Mar - 0.8f, "en la punta hay hondo");
            Assert.Greater(Isla.MuelleAlto, Isla.Mar + 0.6f, "las tablas quedan secas");
            Assert.IsTrue(Isla.EnMuelle(Vector2.Lerp(Isla.MuelleDesde, Isla.MuelleHasta, 0.5f))); Assert.IsFalse(Isla.EnMuelle(Isla.Lote));
        }

        [Test]
        public void En_la_caleta_no_te_metes_al_mar_mas_que_hasta_los_tobillos()
        {
            int n = 0;
            for (float x = -64; x < -33; x += 0.5f)
                for (float z = -26; z < 12; z += 0.5f)
                {
                    var p = new Vector2(x, z);
                    if (!Isla.Adentro(p) || Isla.EnMuelle(p) || GroundShape.Radio(x, z) < GroundShape.PlayLim) continue;
                    n++; Assert.Greater(H(p), Isla.Mar - 0.4f, $"({x}, {z})");
                }
            Assert.Greater(n * 0.25f, 180f, "la playa tiene más de 180 m² para caminar");
        }

        [Test]
        public void El_que_se_pasa_vuelve_al_borde_y_puede_correr_pegado()
        {
            // en el campo es lo de siempre: el punto del borde de la franja
            var p = new Vector2(40, 100); float d = Isla.Afuera(p, out var q);
            Assert.AreEqual(40 - GroundShape.PlayLim, d, 1e-3f); Assert.AreEqual(GroundShape.PlayLim, q.x, 1e-3f); Assert.AreEqual(100, q.y, 1e-3f);
            Assert.Less(Isla.Afuera(new Vector2(3, 50), out q), 0); Assert.AreEqual(new Vector2(3, 50), q, "adentro no se toca");
            // desde cualquier lado de la caleta, el lugar que devuelve está permitido
            for (float x = -70; x < -20; x += 1.7f)
                for (float z = -30; z < 14; z += 1.3f)
                {
                    Isla.Afuera(new Vector2(x, z), out q);
                    Assert.LessOrEqual(Isla.Afuera(q, out _), 1e-3f, $"({x}, {z})");
                }
            // con ruedas, a la playa sí y al muelle no
            Assert.Greater(Isla.Afuera(Isla.MuelleHasta, out _, 0, true), 5f); Assert.LessOrEqual(Isla.Afuera(Isla.Lote, out _, 0, true), 0);
        }

        [Test]
        public void El_alambrado_se_corta_solo_para_el_sendero()
        {
            float R = GroundShape.PlayLim + GroundShape.AlambradoAfuera; int cortes = 0; bool antes = false; float largo = 0, paso = Mapa.Perimetro(R) / 4000f;
            for (int i = 0; i <= 4000; i++)
            {
                var p = Mapa.Contorno(i / 4000f, R); bool c = Isla.EnElPaso(p);
                if (c) { largo += paso; Assert.IsTrue(Isla.Adentro(p, -1.2f), "por el hueco se pasa"); }
                if (c && !antes) cortes++; antes = c;
            }
            Assert.AreEqual(1, cortes); Assert.That(largo, Is.InRange(3f, 5f));
        }

        [Test]
        public void El_lote_de_la_casa_es_plano_y_seco()
        {
            float min = 99, max = -99;
            for (float a = 0; a < 6.28f; a += 0.3f) for (float r = 0; r <= 4.5f; r += 0.5f) { float h = H(Isla.Lote + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); min = Mathf.Min(min, h); max = Mathf.Max(max, h); }
            Assert.Greater(min, Isla.Mar + 0.8f); Assert.Less(max - min, 0.8f);
        }

        [Test]
        public void Las_islas_lejanas_no_se_tocan_con_esta_ni_las_corta_la_camara()
        {
            foreach (var w in Isla.Vecinas)
            {
                Assert.Less(Isla.Tierra(w.en.x, w.en.y), -w.ancho - 40f, "hay mar en el medio");
                Assert.Less(Vector2.Distance(w.en, new Vector2(0, -6)) + w.ancho, Paisaje.Horizonte, "se ven enteras desde el club");
            }
            for (int i = 0; i < Isla.Vecinas.Length; i++)
            {
                float alto = 0; for (float a = 0; a < 6.28f; a += 0.1f) { for (float k = 0; k <= 1; k += 0.1f) alto = Mathf.Max(alto, Isla.PerfilVecina(i, k, a)); Assert.Less(Isla.PerfilVecina(i, 1, a), 0.01f, "termina en el agua"); }
                Assert.Greater(alto, 0.6f);
            }
        }

        // ---------- la llegada ----------
        static Viaje Navegar(System.Func<float, Vector2> mandos, out float seg, System.Action<Viaje> mira = null)
        {
            var v = new Viaje(); v.Largar(); seg = 0;
            while (v.fase == FaseBote.Navega && seg < 200) { var m = mandos(seg); v.Tick(m.y, m.x, 1f / 60); seg += 1f / 60; mira?.Invoke(v); }
            return v;
        }

        [Test]
        public void Sin_tocar_nada_el_bote_llega_solo_y_a_fondo_llega_antes()
        {
            var v = Navegar(_ => Vector2.zero, out float solo); Assert.AreEqual(FaseBote.Atraca, v.fase); Assert.Less(Vector2.Distance(v.pos, Bote.Amarra), 0.05f);
            Navegar(_ => new Vector2(0, 1), out float fondo); Navegar(_ => new Vector2(0, -1), out float lento);
            Assert.That(solo, Is.InRange(18f, 32f), "un viaje corto"); Assert.Less(fondo, solo - 5f); Assert.Less(lento, 70f, "frenando también llega");
        }

        [Test]
        public void Se_maneje_como_se_maneje_no_toca_la_costa_ni_el_muelle_y_atraca_derecho()
        {
            foreach (int modo in new[] { 0, 1, 2, 3 })
            {
                System.Func<float, Vector2> m = t => modo == 0 ? new Vector2(1, 1) : modo == 1 ? new Vector2(-1, 1) : modo == 2 ? new Vector2(Mathf.Sin(t * 2) > 0 ? 1 : -1, 1) : new Vector2(1, -1);
                Vector2 antes = new Viaje().pos; float rumbo = new Viaje().rumbo;
                var v = Navegar(m, out _, x =>
                {
                    Assert.Less(Vector2.Distance(x.pos, antes), 0.25f, "sin saltos"); antes = x.pos;
                    Assert.Less(Mathf.Abs(Mathf.DeltaAngle(rumbo * Mathf.Rad2Deg, x.rumbo * Mathf.Rad2Deg)), 4f, $"no gira de golpe (modo {modo}, s={x.s:0.0})"); rumbo = x.rumbo;
                    var f = new Vector2(Mathf.Sin(x.rumbo), Mathf.Cos(x.rumbo));
                    foreach (float k in new[] { -0.5f, 0f, 0.5f })
                    {
                        var p = x.pos + f * k * Bote.Largo; Assert.Less(H(p), Isla.Mar - 0.3f, $"hay agua abajo en ({p.x:0}, {p.y:0})");
                        if (p.x > Isla.MuelleHasta.x - 0.4f) Assert.Greater(p.y - Isla.MuelleDesde.y, Isla.MuelleMedio + Bote.Manga / 2 + 0.1f, "al costado del muelle");
                    }
                });
                Assert.AreEqual(Bote.AmarraRumbo, v.rumbo, 0.03f, "queda paralelo al muelle");
            }
        }

        [Test]
        public void Al_atracar_salta_al_muelle_y_termina()
        {
            var v = Navegar(_ => new Vector2(0, 1), out _); float t = 0;
            while (v.fase != FaseBote.Llego && t < 5) { v.Tick(0, 0, 1f / 60); t += 1f / 60; }
            Assert.AreEqual(FaseBote.Llego, v.fase); Assert.Less(t, 2f);
            Assert.IsTrue(Isla.EnMuelle(Bote.Baja)); Assert.IsTrue(Isla.Adentro(Bote.Baja));
            var de = new Vector3(0, 0, 0); var a = new Vector3(1, 0.5f, 1);
            Assert.AreEqual(de, Bote.Salto(de, a, 0)); Assert.Less(Vector3.Distance(a, Bote.Salto(de, a, 1)), 1e-4f); Assert.Greater(Bote.Salto(de, a, 0.5f).y, 0.6f);
            var y = new Viaje(); y.Ya(); y.Tick(0, 0, 1f / 60); Assert.AreEqual(FaseBote.Llego, y.fase, "salteado");
        }

        [Test]
        public void Una_partida_nueva_llega_en_bote_y_una_de_antes_ya_estaba()
        {
            Assert.IsFalse(new GameState().llego);
            Assert.IsTrue(GameState.FromJson("{\"money\":120,\"time\":300}").llego, "las guardadas arrancan donde siempre");
            var s = new GameState(); Assert.IsFalse(GameState.FromJson(JsonUtility.ToJson(s)).llego); s.llego = true; Assert.IsTrue(GameState.FromJson(JsonUtility.ToJson(s)).llego);
        }

        [Test]
        public void El_mar_se_oye_mas_en_la_orilla_que_en_el_campo()
        {
            Assert.AreEqual(1f, Sfx.Rumor(0), 1e-4f); Assert.AreEqual(1f, Sfx.Rumor(-20), 1e-4f); Assert.Less(Sfx.Rumor(50), 0.15f); Assert.Greater(Sfx.Rumor(50), 0.05f);
        }

        [Test]
        public void El_volcan_larga_rondas_de_anillos_cada_tanto()
        {
            int n = 0; float dt = 1 / 30f, fin = VolcanFuma.Primera + VolcanFuma.Cada * 2.5f;
            for (float t = 0; t < fin; t += dt) n += VolcanFuma.Salen(t, t + dt);
            Assert.AreEqual(3 * VolcanFuma.PorRonda, n, "tres rondas"); Assert.AreEqual(0, VolcanFuma.Salen(0, VolcanFuma.Primera - 0.1f));
            Assert.Less(VolcanFuma.PorRonda * VolcanFuma.Entre, VolcanFuma.Cada * 0.5f, "después descansa");
        }
    }
}
