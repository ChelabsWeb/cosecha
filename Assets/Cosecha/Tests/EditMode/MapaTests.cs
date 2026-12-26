// El mapa alargado (ROADMAP §9, tanda G1): el círculo del club estirado hacia el norte sobre el camino, con una parcela
// cada tantos metros. La punta del club queda como estaba.
using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    public class MapaTests
    {
        [Test]
        public void El_eje_es_un_segmento_sobre_el_camino_que_arranca_en_el_centro_de_siempre()
        {
            Assert.AreEqual(new Vector2(0, 11.5f), GroundShape.PlayC, "la punta del club no se movió");
            Assert.AreEqual(GroundShape.PlayC, GroundShape.Eje(new Vector2(20, -30)));
            Assert.AreEqual(GroundShape.Norte, GroundShape.Eje(new Vector2(-8, 900)));
            Assert.AreEqual(new Vector2(0, 100), GroundShape.Eje(new Vector2(17, 100)), "en el medio, el punto del camino de al lado");
            Assert.AreEqual(17f, GroundShape.Radio(17, 100), 1e-4f);
            Assert.AreEqual(17f, GroundShape.Radio(-17, 150), 1e-4f);
            Assert.AreEqual(5f, GroundShape.Radio(3, GroundShape.Norte.y + 4), 1e-4f);
        }

        [Test]
        public void De_punta_a_punta_hay_un_minuto_a_pie()
        {
            float largo = Mapa.CaminoHasta - Mapa.CaminoDesde;
            Assert.That(largo, Is.InRange(210f, 250f));
            Assert.That(largo / 4f, Is.InRange(50f, 65f), "a 4 m/s, las primeras zapatillas");
            Assert.Less(Mapa.CaminoHasta, GroundShape.Norte.y + GroundShape.PlayLim - 8f, "el camino termina adentro del mapa, con lugar para la casa de juego");
        }

        [Test]
        public void El_contorno_da_toda_la_vuelta_a_la_distancia_pedida_y_sin_saltos()
        {
            foreach (float r in new[] { 10f, GroundShape.PlayR, 165f })
            {
                float paso = Mapa.Perimetro(r) / 400f;
                Vector2 antes = Mapa.Contorno(0, r);
                for (int i = 1; i <= 400; i++)
                {
                    var p = Mapa.Contorno(i / 400f, r);
                    Assert.AreEqual(r, GroundShape.Radio(p.x, p.y), 1e-2f, $"r {r}, {i}");
                    Assert.LessOrEqual(Vector2.Distance(p, antes), paso * 1.01f, "parejo");
                    Assert.Greater(Vector2.Distance(p, antes), paso * 0.97f, "parejo");
                    antes = p;
                }
                Assert.Less(Vector2.Distance(Mapa.Contorno(0, r), Mapa.Contorno(1, r)), 1e-2f, "cierra");
            }
        }

        [Test]
        public void La_vuelta_es_la_inversa_del_contorno()
        {
            for (int i = 0; i < 360; i += 3)
            {
                var p = Mapa.Contorno(i / 360f, GroundShape.PlayR);
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(i, Mapa.Vuelta(p.x, p.y))), 0.1f, $"{i}°");
            }
        }

        [Test]
        public void Cada_parcela_queda_a_un_tranco_de_la_anterior()
        {
            for (int c = 1; c < Razas.Count; c++)
            {
                float d = Corrales.CentroDe(c).y - Corrales.CentroDe(c - 1).y;
                Assert.That(d, Is.InRange(30f, 40f), $"del corral {c} al {c + 1}");
            }
            // la esquina del primero que da al club y al camino queda donde estaba: creció hacia afuera y hacia el norte
            Assert.AreEqual(-2f, Corrales.Valla(0).xMax, 1e-3f); Assert.AreEqual(0.4f, Corrales.Valla(0).yMin, 1e-3f);
        }

        [Test]
        public void La_segunda_boca_esta_a_mano_de_los_corrales_que_se_abren_cuando_la_compras()
        {
            var f = Tolvas.Fondo;
            Assert.Less(Vector2.Distance(f, Corrales.Tranquera(3)), Corrales.Cada / 2 + 2);
            Assert.Less(Vector2.Distance(f, Corrales.Tranquera(4)), Corrales.Cada / 2 + 2);
            Assert.Greater(Mathf.Abs(f.x), Corrales.MedioCamino + 0.8f, "al costado: por el camino pasa el cuatri");
            Assert.AreEqual(1f, GroundShape.PathRaw(f.x, f.y), 1e-3f, "sobre un claro de tierra pegado al camino");
            for (float x = 0; x < f.x; x += 0.2f) Assert.Greater(GroundShape.PathRaw(x, f.y), 0.5f, "se llega sin pisar pasto");
        }

        [Test]
        public void La_torreta_va_al_borde_del_camino_al_lado_de_cada_corral()
        {
            for (int c = 0; c < Razas.Count; c++)
            {
                var l = AutoGomera.Lugar(c);
                Assert.AreEqual(-1, Corrales.En(l, 0.3f), $"corral {c}");
                Assert.AreEqual(Mathf.Sign(Corrales.CentroDe(c).x), Mathf.Sign(l.x), "del lado de su corral");
                Assert.Greater(Mathf.Abs(l.x), 1.2f, "no en el medio del camino");
                for (int k = 0; k < Corrales.Plantas; k += 9)
                {
                    var p = Corrales.Planta(c, k);
                    Assert.IsTrue(AutoGomera.Apuntar(new Vector3(l.x, 3, l.y), new Vector3(p.x, 1, p.y), AutoGomera.Vel, out _), "llega a todo el corral");
                }
                foreach (var a in Cano.Arcos(Corrales.ZFondo, new Vector3(-4.4f, 1.4f, -7.8f)))
                    Assert.Greater(Mathf.Abs(a.y - l.y), 0.8f, "ni pegada a un arco del caño");
            }
        }

        [Test]
        public void Desde_una_punta_se_ven_las_sierras_de_la_otra()
        {
            float largo = GroundShape.Norte.y - GroundShape.PlayC.y;
            Assert.Less(largo + Paisaje.CapaRadio[1], Paisaje.NieblaHasta, "la niebla no se come las dos primeras capas");
            Assert.Less(largo + GroundShape.PlayR + Paisaje.CapaRadio[2], Paisaje.Horizonte, "ni las corta la cámara");
        }

        [Test]
        public void El_piso_es_llano_en_todo_el_camino()
        {
            for (float z = Mapa.CaminoDesde; z < Mapa.CaminoHasta; z += 1f)
                foreach (float x in new[] { -14f, 0f, 14f })
                    Assert.Less(Mathf.Abs(GroundShape.Height(x, z)), 0.45f, $"({x}, {z})");
        }
    }
}
