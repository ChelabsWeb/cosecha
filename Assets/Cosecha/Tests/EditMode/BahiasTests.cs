using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // Los lugares para dejar los vehículos en cada parcela (26/12, ROADMAP §9 tanda G4).
    public sealed class BahiasTests
    {
        [Test]
        public void Hay_una_por_parcela_salvo_la_primera_y_cruza_el_camino()
        {
            Assert.IsFalse(Bahias.Hay(0)); Assert.IsFalse(Bahias.Hay(Corrales.Cuantos)); Assert.AreEqual(Corrales.Cuantos - 1, Bahias.Cuantas);
            for (int c = Bahias.Primera; c < Corrales.Cuantos; c++)
            {
                Assert.IsTrue(Bahias.Hay(c));
                var p = Bahias.Centro(c);
                Assert.Less(p.x * Corrales.CentroDe(c).x, 0, "enfrente del corral " + c); Assert.AreEqual(Corrales.Tranquera(c).y, p.y, 1e-3f, "frente a la entrada");
            }
        }

        [Test]
        public void No_pisan_corrales_ni_camino_ni_pistaccio_ni_pueblo_y_quedan_adentro()
        {
            for (int c = Bahias.Primera; c < Corrales.Cuantos; c++)
            {
                var r = Bahias.Planta(c);
                for (int o = 0; o < Corrales.Cuantos; o++) Assert.IsFalse(r.Overlaps(Corrales.Valla(o)), $"{c} con el corral {o}");
                Assert.Greater(Mathf.Min(Mathf.Abs(r.xMin), Mathf.Abs(r.xMax)), Corrales.MedioCamino);
                Assert.Greater(Vector2.Distance(r.center, Tolvas.Fondo), 8f);
                foreach (var l in Pueblo.Nuevos) Assert.IsFalse(r.Overlaps(Pueblo.Planta(l)));
                foreach (float x in new[] { r.xMin, r.xMax }) foreach (float z in new[] { r.yMin, r.yMax }) Assert.Less(GroundShape.Radio(x, z), GroundShape.PlayLim);
                for (int o = 0; o < Corrales.Cuantos; o++) Assert.IsFalse(r.Contains(Cano.Lugar(o)));
            }
        }

        [Test]
        public void Entran_la_bici_y_el_cuatri_con_su_acoplado()
        {
            for (int c = Bahias.Primera; c < Corrales.Cuantos; c++)
            {
                var r = Bahias.Planta(c); float d = Bahias.AlNorte(c) ? 1 : -1;
                Vector2 q = Bahias.Lugar(c, Vehiculo.Cuatri), b = Bahias.Lugar(c, Vehiculo.Bici), e = Acoplado.Eje(Acoplado.Bocha(q, Bahias.Rumbo(c)), Bahias.Rumbo(c));
                float media = Vehiculos.Perfil(Vehiculo.Bici).Largo / 2 + Vehiculos.Perfil(Vehiculo.Cuatri).Largo / 2;
                Assert.Greater(Mathf.Abs(b.y - q.y), media, "no se tocan");
                foreach (var p in new[] { q, b, e - new Vector2(0, d * 0.9f) }) Assert.IsTrue(r.Contains(p), $"{c}: {p} en {r}");
                Assert.Greater((q.y - e.y) * d, 0, "el acoplado va detrás");
                Assert.Greater(q.x * Mathf.Sign(r.center.x) - Acoplado.Ancho / 2, Corrales.MedioCamino, "sin salirse al camino");
            }
        }

        [Test]
        public void El_cuatri_mira_al_pistaccio_mas_cercano()
        {
            Assert.IsFalse(Bahias.AlNorte(1), "del segundo corral conviene el club"); Assert.IsTrue(Bahias.AlNorte(2)); Assert.IsTrue(Bahias.AlNorte(3));
            Assert.IsFalse(Bahias.AlNorte(4)); Assert.IsFalse(Bahias.AlNorte(5));
            Assert.AreEqual(1f, Vehiculos.Rumbo(Bahias.Rumbo(3)).y, 1e-4f); Assert.AreEqual(-1f, Vehiculos.Rumbo(Bahias.Rumbo(4)).y, 1e-4f);
        }

        [Test]
        public void Se_abre_con_su_corral()
        {
            var s = new GameState();
            for (int c = 0; c < Corrales.Cuantos; c++) Assert.IsFalse(Bahias.Abierta(s, c));
            s.plantas[2] = 64; Assert.IsTrue(Bahias.Abierta(s, 2)); Assert.IsFalse(Bahias.Abierta(s, 3)); Assert.IsFalse(Bahias.Abierta(null, 2)); Assert.IsFalse(Bahias.Abierta(s, 0), "enfrente del primero está la plaza");
        }

        [Test]
        public void El_piso_es_de_tierra_hasta_el_camino_y_no_crece_nada()
        {
            for (int c = Bahias.Primera; c < Corrales.Cuantos; c++)
            {
                var p = Bahias.Centro(c);
                Assert.AreEqual(1f, Bahias.Tierra(p.x, p.y), 1e-4f); Assert.AreEqual(1f, Bahias.Tierra(p.x * 0.5f, p.y), 1e-4f, "llega al camino"); Assert.Less(GroundShape.GrassMask(p.x, p.y), 0.05f);
                Assert.IsTrue(Bahias.Ocupa(p, 0)); Assert.AreEqual(0f, Bahias.Tierra(p.x, p.y + Bahias.Largo)); Assert.IsFalse(Bahias.Ocupa(p + Vector2.up * Bahias.Largo, 0.5f));
                Assert.AreEqual(0f, Bahias.Tierra(p.x * 3, p.y)); Assert.AreEqual(0f, Bahias.Tierra(Corrales.CentroDe(c).x, p.y), "no se mete en el corral");
            }
        }
    }
}
