using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // 15/12: las cotorras y la gomera (PROGRESION.md, tanda 3).
    public sealed class CotorrasTests
    {
        static GameState ConMandarina(float plata = 100000)
        {
            var s = new GameState { money = plata };
            s.Give("tijeras"); s.Give("aspi");
            s.plantas[1] = 4; s.plantas[2] = 4;
            return s;
        }

        static readonly int[] Vacio = { 0, 0, 0, 0, 0, 0 };

        [Test]
        public void Bajan_recien_cuando_abris_Mandarina()
        {
            var s = new GameState();
            Assert.IsFalse(Cotorras.Activas(s));
            s.plantas[1] = 4;
            Assert.IsFalse(Cotorras.Activas(s));
            s.plantas[2] = 4;
            Assert.IsTrue(Cotorras.Activas(s));
        }

        [Test]
        public void Eligen_un_corral_con_comida_y_prefieren_el_mas_lleno()
        {
            var m = new[] { 2, 10, 0, 6, 0, 0 };     // el corral 0 tiene menos de las que les interesan
            Assert.AreEqual(1, Cotorras.ElegirCorral(m, 0f));
            Assert.AreEqual(1, Cotorras.ElegirCorral(m, 0.6f));     // 10 de 16: hasta 0,625 cae en el 1
            Assert.AreEqual(3, Cotorras.ElegirCorral(m, 0.7f));
            Assert.AreEqual(3, Cotorras.ElegirCorral(m, 1f));
            Assert.AreEqual(-1, Cotorras.ElegirCorral(new[] { 2, 1, 0, 0, 0, 0 }, 0.5f));
            Assert.AreEqual(-1, Cotorras.ElegirCorral(Vacio, 0.5f));
        }

        [Test]
        public void La_que_se_corre_se_va_a_la_planta_libre_mas_lejos_tuya()
        {
            var pl = new List<Vector2> { new Vector2(0, 0), new Vector2(5, 0), new Vector2(9, 0), new Vector2(2, 0) };
            var libres = new List<bool> { true, true, false, true };
            Assert.AreEqual(1, Cotorras.ElegirPlanta(pl, libres, new Vector2(0, 0)));
            Assert.AreEqual(0, Cotorras.ElegirPlanta(pl, libres, new Vector2(6, 0)));
            Assert.AreEqual(-1, Cotorras.ElegirPlanta(pl, new List<bool> { false, false, false, false }, Vector2.zero));
        }

        [Test]
        public void Se_asustan_si_pasas_cerca()
        {
            Assert.IsTrue(Cotorras.Asusta(new Vector2(1, 1), new Vector2(2.5f, 1)));
            Assert.IsFalse(Cotorras.Asusta(new Vector2(1, 1), new Vector2(4.5f, 1)));
        }

        [Test]
        public void La_pluma_paga_como_doce_cogollos_de_tu_mejor_raza()
        {
            var s = ConMandarina();
            Assert.AreEqual(12f * Economy.Valor[2], Cotorras.Precio(s), 1e-3f);
            s.SetLv("tost", 2);
            Assert.AreEqual(12f * Economy.Valor[2] * Economy.TostMult(2), Cotorras.Precio(s), 1e-3f);
            s.mayor = 3;                                                   // la venta por mayor no cuenta
            Assert.AreEqual(12f * Economy.Valor[2] * Economy.TostMult(2), Cotorras.Precio(s), 1e-3f);
        }

        // ---------- la bandada ----------
        [Test]
        public void La_primera_bandada_no_corre_hasta_que_abris_Mandarina()
        {
            var b = new BandadaReloj();
            var m = new[] { 10, 10, 10, 0, 0, 0 };
            for (int i = 0; i < 100; i++) Assert.AreEqual(EventoBandada.Nada, b.Tick(1f, false, m, 0.5f));
            Assert.AreEqual(FaseBandada.Lejos, b.Fase);
            Assert.AreEqual(Cotorras.PrimeraEspera, b.Espera, 1e-4f);
        }

        [Test]
        public void Llegan_comen_y_se_van_llenas()
        {
            var b = new BandadaReloj();
            var m = new[] { 10, 0, 8, 0, 0, 0 };
            int llegan = 0;
            for (float t = 0; t < Cotorras.PrimeraEspera + 0.5f; t += 0.5f) if (b.Tick(0.5f, true, m, 0.9f) == EventoBandada.Llegan) llegan++;
            Assert.AreEqual(1, llegan);
            Assert.AreEqual(FaseBandada.Llegan, b.Fase);
            Assert.AreEqual(2, b.Corral);                                  // 0,9 de 18 cae en el corral 2
            Assert.IsTrue(b.EnElCorral); Assert.IsFalse(b.Comen);
            for (float t = 0; t < Cotorras.Vuelo + 0.1f; t += 0.1f) b.Tick(0.1f, true, m, 0.5f);
            Assert.IsTrue(b.Comen);
            var ev = EventoBandada.Nada;
            for (float t = 0; t < Cotorras.Estadia + 0.5f && ev == EventoBandada.Nada; t += 0.5f) ev = b.Tick(0.5f, true, m, 0f);
            Assert.AreEqual(EventoBandada.SeVan, ev);
            Assert.AreEqual(Cotorras.EsperaMin, b.Espera, 1e-4f);
            for (float t = 0; t < Cotorras.Vuelo + 0.1f; t += 0.1f) b.Tick(0.1f, true, m, 0.5f);
            Assert.AreEqual(FaseBandada.Lejos, b.Fase);
            Assert.AreEqual(-1, b.Corral);
            Assert.AreEqual(0, b.Espantadas);
        }

        [Test]
        public void Sin_corral_con_comida_prueban_de_nuevo_al_rato()
        {
            var b = new BandadaReloj();
            for (float t = 0; t < Cotorras.PrimeraEspera + 1; t += 1) b.Tick(1f, true, Vacio, 0.5f);
            Assert.AreEqual(FaseBandada.Lejos, b.Fase);
            Assert.That(b.Espera, Is.GreaterThan(0).And.LessThanOrEqualTo(Cotorras.Reintento));
            Assert.AreEqual(0, b.Visitas);
        }

        [Test]
        public void Una_pedrada_las_espanta_y_tardan_mas_en_volver()
        {
            var b = new BandadaReloj(); b.Llamar();
            Assert.AreEqual(EventoBandada.Llegan, b.Tick(0.1f, true, new[] { 0, 0, 9, 0, 0, 0 }, 0.5f));
            Assert.AreEqual(EventoBandada.SeVan, b.Irse(0f, true));
            Assert.AreEqual(Cotorras.EsperaMin + Cotorras.Castigo, b.Espera, 1e-4f);
            Assert.AreEqual(1, b.Espantadas);
            Assert.AreEqual(EventoBandada.Nada, b.Irse(0f, true));         // ya se estaban yendo
            Assert.AreEqual(1, b.Espantadas);
        }

        [Test]
        public void Lejos_no_hay_a_quien_espantar()
        {
            var b = new BandadaReloj();
            Assert.AreEqual(EventoBandada.Nada, b.Irse(0.5f, true));
            Assert.AreEqual(FaseBandada.Lejos, b.Fase);
        }

        // ---------- la gomera ----------
        [Test]
        public void Estirar_lleva_medio_segundo_y_un_toquecito_no_tira()
        {
            Assert.AreEqual(0f, Gomera.Tension(0f));
            Assert.AreEqual(1f, Gomera.Tension(Gomera.Estirar));
            Assert.AreEqual(1f, Gomera.Tension(5f));
            Assert.IsFalse(Gomera.Sale(Gomera.Tension(0.04f)));
            Assert.IsTrue(Gomera.Sale(Gomera.Tension(0.2f)));
        }

        [Test]
        public void La_bolsa_sigue_a_la_mano_al_estirar_y_al_soltar_se_pasa_y_vuelve()
        {
            float tir = 0, vel = 0; const float dt = 1 / 60f;
            for (int i = 0; i < 30; i++) Gomera.Resorte(ref tir, ref vel, 1f, dt);
            Assert.AreEqual(1f, tir, 0.01f, "estirando llega sin rebotar");
            Assert.AreEqual(0f, vel);
            float min = tir;
            for (int i = 0; i < 120; i++) { Gomera.Resorte(ref tir, ref vel, 0f, dt); min = Mathf.Min(min, tir); }
            Assert.Less(min, -0.05f, "al soltar se pasa para adelante");
            Assert.AreEqual(0f, tir, 0.01f, "y vuelve a quedar quieta");
        }

        [Test]
        public void La_goma_estirada_es_mas_finita()
        {
            Assert.AreEqual(1f, Gomera.Afina(0f), 1e-5f);
            Assert.AreEqual(0.6f, Gomera.Afina(1f), 1e-5f);
            Assert.AreEqual(1f, Gomera.Afina(-0.3f), 1e-5f, "pasada para adelante no engorda");
            Assert.AreEqual(0.6f, Gomera.Afina(2f), 1e-5f);
        }

        [Test]
        public void Estirada_del_todo_sale_mas_del_doble_de_rapido()
        {
            Assert.AreEqual(Gomera.VelMin, Gomera.Velocidad(0f), 1e-4f);
            Assert.AreEqual(Gomera.VelMax, Gomera.Velocidad(1f), 1e-4f);
            Assert.Less(Gomera.Velocidad(0.5f), (Gomera.VelMin + Gomera.VelMax) / 2);
            Assert.Greater(Gomera.VelMax, 2 * Gomera.VelMin);
        }

        [Test]
        public void La_piedra_cae_con_la_gravedad()
        {
            Vector3 p = Vector3.zero, v = new Vector3(0, 0, 20);
            var antes = Gomera.Paso(ref p, ref v, 0.1f);
            Assert.AreEqual(Vector3.zero, antes);
            Assert.AreEqual(20 - 0, v.z, 1e-4f);
            Assert.AreEqual(-Gomera.Gravedad * 0.1f, v.y, 1e-4f);
            Assert.AreEqual(2f, p.z, 1e-4f);
            Assert.Less(p.y, 0);
        }

        [Test]
        public void La_pedrada_se_prueba_en_todo_el_tramo()
        {
            var a = new Vector3(0, 1, 0); var b = new Vector3(0, 1, 3);
            Assert.IsTrue(Gomera.Pega(a, b, new Vector3(0.2f, 1, 1.5f), Cotorras.Golpe));     // en el medio del tramo
            Assert.IsFalse(Gomera.Pega(a, b, new Vector3(0.5f, 1, 1.5f), Cotorras.Golpe));
            Assert.IsFalse(Gomera.Pega(a, b, new Vector3(0, 1, 3.5f), Cotorras.Golpe));       // más allá de la punta
            Assert.IsTrue(Gomera.Pega(a, a, new Vector3(0, 1.2f, 0), Cotorras.Golpe));         // tramo de largo cero
        }

        // ---------- lo que llevás en la mano ----------
        [Test]
        public void La_rueda_pasa_solo_por_lo_que_tenes()
        {
            var s = ConMandarina();
            Assert.AreEqual(Extra.Nada, Extras.Siguiente(s, Extra.Nada));
            s.Give(Riego.Item);
            Assert.AreEqual(Extra.Manguera, Extras.Siguiente(s, Extra.Nada));
            Assert.AreEqual(Extra.Nada, Extras.Siguiente(s, Extra.Manguera));
            s.Give(Cotorras.Gomera);
            Assert.AreEqual(Extra.Gomera, Extras.Siguiente(s, Extra.Manguera));
            Assert.AreEqual(Extra.Nada, Extras.Siguiente(s, Extra.Gomera));
            Assert.AreEqual(Extra.Gomera, Extras.Siguiente(s, Extra.Nada, atras: true));
            s.tools.Remove(Riego.Item);
            Assert.AreEqual(Extra.Gomera, Extras.Siguiente(s, Extra.Nada));
            Assert.AreEqual(ToolKind.Gomera, Extras.Kind(Extra.Gomera, ToolKind.Aspiradora));
            Assert.AreEqual(ToolKind.Aspiradora, Extras.Kind(Extra.Nada, ToolKind.Aspiradora));
        }

        // ---------- el mostrador ----------
        [Test]
        public void La_gomera_aparece_en_el_mostrador_cuando_bajan_las_cotorras()
        {
            var s = ConMandarina(); s.plantas[2] = 0;
            CollectionAssert.DoesNotContain(Tienda.Claves(s, Pestana.Herramientas), Cotorras.Gomera);
            Assert.IsFalse(Economy.CanBuy(s, Cotorras.Gomera, out _, out string bloq));
            Assert.AreEqual("Primero abrí el corral de Mandarina", bloq);
            s.plantas[2] = 4;
            CollectionAssert.Contains(Tienda.Claves(s, Pestana.Herramientas), Cotorras.Gomera);
            Assert.IsTrue(Economy.TryBuy(s, Cotorras.Gomera));
            Assert.AreEqual(100000 - Cotorras.CostoGomera, s.money, 0.01f);
            Assert.IsTrue(Cotorras.TieneGomera(s));
            CollectionAssert.DoesNotContain(Tienda.Claves(s, Pestana.Herramientas), Cotorras.Gomera);
            Assert.AreEqual(ToolKind.Aspiradora, Economy.CurrentTool(s));   // no te cambia la herramienta de cosechar
        }

        [Test]
        public void Sin_plata_el_Gordo_te_la_recomienda()
        {
            var s = ConMandarina(1000);
            s.Give(Riego.Item); s.Give("boq"); s.Give("justo"); s.Give("carre"); s.Give("guantes"); s.Give("bolso"); s.Give("podar"); s.Give("carret"); s.Give(Salto.Item); s.Give("moto"); s.Give(Vehiculos.Bici);   // la bici sale antes que la gomera
            for (int c = 0; c < 3; c++) s.Give(Riego.KeyAspersor(c));
            foreach (var u in Economy.Upgrades) s.SetLv(u.Key, u.Max);
            s.mayor = Economy.Mayor.Length - 1;
            for (int c = 0; c < 3; c++) s.plantas[c] = Economy.PlantasMax;
            Assert.IsTrue(Tienda.Proximo(s, out string nombre, out float costo, out string clave));
            Assert.AreEqual("Gomera", nombre);
            Assert.AreEqual(Cotorras.CostoGomera, costo, 0.01f);
            StringAssert.Contains("ferretería", Tienda.Donde(clave));
        }
    }
}
