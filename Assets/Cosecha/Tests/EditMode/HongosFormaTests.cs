using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // Línea cueva (vuelta 2): las cuentas de lo que se ve en la galería de hongos (antes vivían en HongosVista, sin pruebas).
    public sealed class HongosFormaTests
    {
        static GameState Abierta()
        {
            var s = new GameState();
            s.SetLv(Macetas.KeyNivel, 1);
            return s;
        }

        [Test]
        public void El_hongo_crece_de_un_boton_a_su_tamano_sin_achicarse_nunca()
        {
            float antes = HongosForma.Tamano(0, Hongos.Normal);
            Assert.Greater(antes, 0.05f, "recién cortado queda un botón, no desaparece");
            Assert.Less(antes, 0.12f);
            for (float g = 0.02f; g < 1f; g += 0.02f)
            {
                float t = HongosForma.Tamano(g, Hongos.Normal);
                Assert.GreaterOrEqual(t, antes, "g = " + g);
                antes = t;
            }
            Assert.Less(antes, 1f, "antes de madurar le falta un pelo");
            Assert.AreEqual(1f, HongosForma.Tamano(1f, Hongos.Normal));
            Assert.AreEqual(1f, HongosForma.Tamano(3f, Hongos.Normal), "pasado de maduro no sigue creciendo");
            Assert.AreEqual(HongosForma.Tamano(0, Hongos.Normal), HongosForma.Tamano(-1f, Hongos.Normal));
        }

        [Test]
        public void El_gigante_es_el_mas_grande_y_el_dorado_algo_mas_que_el_comun()
        {
            Assert.AreEqual(HongosForma.GiganteEscala, HongosForma.Tamano(1f, Hongos.Gigante));
            Assert.AreEqual(HongosForma.DoradoEscala, HongosForma.Tamano(1f, Hongos.Dorado));
            Assert.Greater(HongosForma.Escala(Hongos.Gigante), HongosForma.Escala(Hongos.Dorado));
            Assert.Greater(HongosForma.Escala(Hongos.Dorado), HongosForma.Escala(Hongos.Normal));
            Assert.AreEqual(1f, HongosForma.Escala(99), "un tipo desconocido se ve común");
        }

        [Test]
        public void El_salto_de_recien_maduro_sube_y_vuelve_a_su_tamano()
        {
            Assert.AreEqual(1f, HongosForma.Salto(0, Hongos.Normal), 1e-4f);
            Assert.AreEqual(1f + HongosForma.SaltoAlto, HongosForma.Salto(0.5f, Hongos.Normal), 1e-4f);
            Assert.AreEqual(1f, HongosForma.Salto(1, Hongos.Normal), 1e-4f);
            Assert.AreEqual(HongosForma.GiganteEscala, HongosForma.Salto(1, Hongos.Gigante), 1e-4f);
            Assert.AreEqual(HongosForma.Salto(1, Hongos.Normal), HongosForma.Salto(7, Hongos.Normal), 1e-4f, "pasado de tiempo no rebota");
        }

        [Test]
        public void El_vuelo_va_del_cantero_a_la_canasta_haciendo_un_arco()
        {
            var a = new Vector3(2, -95, 3); var b = new Vector3(4, -93.6f, 3.5f);
            Assert.Less(Vector3.Distance(a, HongosForma.Vuelo(a, b, 0)), 1e-4f);
            Assert.Less(Vector3.Distance(b, HongosForma.Vuelo(a, b, 1)), 1e-4f);
            Assert.Less(Vector3.Distance(b, HongosForma.Vuelo(a, b, 5)), 1e-4f, "no se pasa de la canasta");
            var medio = HongosForma.Vuelo(a, b, 0.5f);
            Assert.Greater(medio.y, Mathf.Lerp(a.y, b.y, 0.25f) + 0.4f, "a mitad de camino va por arriba");
            Assert.Less(Vector3.Distance(a, HongosForma.Vuelo(a, b, 0.2f)), Vector3.Distance(a, HongosForma.Vuelo(a, b, 0.8f)));
            Assert.AreEqual(1f, HongosForma.VueloTamano(0, Hongos.Normal), 1e-4f);
            Assert.AreEqual(HongosForma.VueloChico, HongosForma.VueloTamano(1, Hongos.Normal), 1e-4f, "llega chico");
            Assert.AreEqual(HongosForma.GiganteEscala, HongosForma.VueloTamano(0, Hongos.Gigante), 1e-4f, "el gigante sale gigante");
        }

        [Test]
        public void El_colmo_de_la_canasta_asoma_con_el_primer_hongo_y_se_llena_al_final()
        {
            Assert.AreEqual(0, HongosForma.Colmo(0, 5));
            Assert.AreEqual(1, HongosForma.Colmo(0.001f, 5), "con uno ya asoma");
            Assert.AreEqual(3, HongosForma.Colmo(0.5f, 5));
            Assert.AreEqual(5, HongosForma.Colmo(1f, 5));
            Assert.AreEqual(5, HongosForma.Colmo(3f, 5));
            Assert.AreEqual(0, HongosForma.Colmo(0.5f, 0), "sin piezas no hay nada que mostrar");
        }

        [Test]
        public void Se_ven_solo_los_canteros_armados()
        {
            var s = Abierta();
            Assert.IsTrue(HongosForma.CanteroALaVista(s, 0), "el primero de Champiñón viene con el nivel");
            Assert.IsFalse(HongosForma.CanteroALaVista(s, 1));
            Assert.IsFalse(HongosForma.CanteroALaVista(s, 4), "la Gota Azul está cerrada");
            s.SetLv(Hongos.KeyEspecie(0), 2); s.SetLv(Hongos.KeyEspecie(1), 1);
            Assert.IsTrue(HongosForma.CanteroALaVista(s, 2)); Assert.IsFalse(HongosForma.CanteroALaVista(s, 3));
            Assert.IsTrue(HongosForma.CanteroALaVista(s, 4)); Assert.IsFalse(HongosForma.CanteroALaVista(s, 5));
            Assert.IsFalse(HongosForma.CanteroALaVista(s, -1));
            Assert.IsFalse(HongosForma.CanteroALaVista(s, 24), "no hay cantero 25");
            Assert.IsFalse(HongosForma.CanteroALaVista(new GameState(), 0), "con la galería cerrada no se ve ninguno");
        }

        [Test]
        public void El_cartel_dice_el_nombre_y_si_falta_armarla()
        {
            var s = Abierta();
            Assert.AreEqual(Hongos.Nombres[0], HongosForma.Cartel(s, 0));
            StringAssert.StartsWith(Hongos.Nombres[3], HongosForma.Cartel(s, 3));
            StringAssert.Contains("se arma en el tablero", HongosForma.Cartel(s, 3));
        }

        [Test]
        public void Al_dorado_se_le_cambia_el_sombrero_y_no_el_pie()
        {
            Assert.IsTrue(HongosForma.EsSombrero("M_Hongo_champi", 0, 2));
            Assert.IsFalse(HongosForma.EsSombrero("M_HongoPie", 0, 2));
            Assert.IsTrue(HongosForma.EsSombrero("M_Glow_Azul", 1, 2), "la Gota Azul brilla entera");
            Assert.IsFalse(HongosForma.EsSombrero("M_Glow_Azul", 0, 2));
            Assert.IsTrue(HongosForma.EsSombrero("Cualquiera", 3, 1), "de un solo material, entero");
            Assert.IsFalse(HongosForma.EsSombrero(null, 3, 2));
        }
    }
}
