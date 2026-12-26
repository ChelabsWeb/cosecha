using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // La bici y el cuatriciclo (PROGRESION.md, tanda 2): la compra, las reglas de cada uno, el manejo y el estacionamiento.
    public sealed class VehiculosTests
    {
        static GameState Con(params string[] tools)
        {
            var s = new GameState { money = 1e6f };
            foreach (var t in tools) s.Give(t);
            return s;
        }

        // ---------- la compra ----------
        [Test]
        public void La_bici_pide_la_aspiradora_y_cuesta_lo_del_sim()
        {
            var s = Con("tijeras");
            Assert.IsFalse(Economy.CanBuy(s, Vehiculos.Bici, out float costo, out string trabado));
            Assert.AreEqual(Vehiculos.CostoBici, costo); Assert.IsNotNull(trabado);
            s.Give("aspi");
            Assert.IsTrue(Economy.CanBuy(s, Vehiculos.Bici, out costo, out trabado));
            Assert.IsNull(trabado);
            Assert.IsTrue(Economy.TryBuy(s, Vehiculos.Bici));
            Assert.IsTrue(Vehiculos.Tiene(s, Vehiculo.Bici));
            Assert.AreEqual(1e6f - Vehiculos.CostoBici, s.money);
        }

        [Test]
        public void El_cuatri_pide_la_bici_y_cuesta_lo_del_sim()
        {
            var s = Con("tijeras", "aspi");
            Assert.IsFalse(Economy.CanBuy(s, Vehiculos.Cuatri, out float costo, out string trabado));
            Assert.AreEqual(Vehiculos.CostoCuatri, costo); Assert.IsNotNull(trabado);
            s.Give(Vehiculos.Bici);
            Assert.IsTrue(Economy.TryBuy(s, Vehiculos.Cuatri));
            Assert.IsTrue(Vehiculos.Tiene(s, Vehiculo.Cuatri));
            Assert.IsTrue(Vehiculos.Alguno(s));
        }

        [Test]
        public void No_se_compran_dos_veces()
        {
            var s = Con("tijeras", "aspi", Vehiculos.Bici);
            Assert.IsFalse(Economy.CanBuy(s, Vehiculos.Bici, out _, out string trabado));
            Assert.AreEqual("Comprado", trabado);
        }

        [Test]
        public void Salen_en_el_mostrador_recien_con_la_aspiradora()
        {
            var s = Con("tijeras");
            CollectionAssert.DoesNotContain(Tienda.Claves(s, Pestana.Herramientas), Vehiculos.Bici);
            s.Give("aspi");
            var claves = Tienda.Claves(s, Pestana.Herramientas);
            CollectionAssert.Contains(claves, Vehiculos.Bici);
            CollectionAssert.Contains(claves, Vehiculos.Cuatri);
            s.Give(Vehiculos.Bici);
            CollectionAssert.DoesNotContain(Tienda.Claves(s, Pestana.Herramientas), Vehiculos.Bici, "comprada, sale de la lista");
        }

        [Test]
        public void Partida_nueva_no_tiene_ninguno()
        {
            var s = new GameState();
            Assert.IsFalse(Vehiculos.Alguno(s));
            Assert.IsFalse(Vehiculos.Tiene(null, Vehiculo.Bici));
            Assert.IsFalse(Vehiculos.Tiene(s, Vehiculo.Ninguno));
            Assert.AreEqual(1f, Vehiculos.TanqueMult(s));
            Assert.AreEqual(1f, Vehiculos.TanqueMult(null));
        }

        [Test]
        public void Una_partida_vieja_carga_sin_vehiculos()
        {
            var s = GameState.FromJson("{\"money\":50,\"tools\":[\"tijeras\",\"aspi\"]}");
            Assert.IsNotNull(s);
            Assert.IsFalse(Vehiculos.Alguno(s));
            Assert.AreEqual(Economy.TanqueBase, Economy.Capacity(s));
        }

        // ---------- el efecto ----------
        [Test]
        public void El_viaje_va_a_uno_coma_siete_y_a_dos_y_medio()
        {
            Assert.AreEqual(1f, Vehiculos.VelMult(Vehiculo.Ninguno));
            Assert.AreEqual(1.7f, Vehiculos.VelMult(Vehiculo.Bici), 1e-5f);
            Assert.AreEqual(2.5f, Vehiculos.VelMult(Vehiculo.Cuatri), 1e-5f);
        }

        [Test]
        public void El_cuatri_agranda_el_tanque_una_vez_y_media()
        {
            var s = Con("tijeras", "aspi");
            int antes = Economy.Capacity(s);
            s.Give(Vehiculos.Bici);
            Assert.AreEqual(antes, Economy.Capacity(s), "la bici no carga más");
            s.Give(Vehiculos.Cuatri);
            Assert.AreEqual(Mathf.RoundToInt(antes * 1.5f), Economy.Capacity(s));
            s.Give("carre"); s.SetLv("moch", 3);
            Assert.AreEqual(Mathf.RoundToInt((Economy.TanqueBase + Economy.TanquePaso * 3) * 3 * 1.5f), Economy.Capacity(s));
            Assert.AreEqual(Mathf.RoundToInt((Economy.TanqueBase + Economy.TanquePaso * 4) * 3 * 1.5f), Economy.Capacity(s, 4), "y el nivel siguiente, para la tienda");
        }

        // ---------- las reglas ----------
        [Test]
        public void La_bici_no_entra_al_corral_ni_cosecha_pero_tira()
        {
            Assert.IsFalse(Vehiculos.EntraACorral(Vehiculo.Bici));
            Assert.IsFalse(Vehiculos.Cosecha(Vehiculo.Bici));
            Assert.IsTrue(Vehiculos.Tira(Vehiculo.Bici));
        }

        [Test]
        public void El_cuatri_entra_al_corral_cosecha_y_tira()
        {
            Assert.IsTrue(Vehiculos.EntraACorral(Vehiculo.Cuatri));
            Assert.IsTrue(Vehiculos.Cosecha(Vehiculo.Cuatri));
            Assert.IsTrue(Vehiculos.Tira(Vehiculo.Cuatri));
        }

        [Test]
        public void Arriba_de_cualquiera_no_hay_manguera_ni_salto_ni_cueva()
        {
            foreach (var v in new[] { Vehiculo.Bici, Vehiculo.Cuatri })
            {
                Assert.IsFalse(Vehiculos.Extras(v), v + " extras");
                Assert.IsFalse(Vehiculos.Salta(v), v + " salta");
                Assert.IsFalse(Vehiculos.Baja(v), v + " baja");
            }
            Assert.IsTrue(Vehiculos.Extras(Vehiculo.Ninguno) && Vehiculos.Salta(Vehiculo.Ninguno) && Vehiculos.Baja(Vehiculo.Ninguno) && Vehiculos.Cosecha(Vehiculo.Ninguno));
        }

        [Test]
        public void Cada_traba_tiene_su_aviso_y_dice_como_bajarse()
        {
            foreach (Traba t in System.Enum.GetValues(typeof(Traba)))
                foreach (var v in new[] { Vehiculo.Bici, Vehiculo.Cuatri })
                    Assert.IsFalse(string.IsNullOrEmpty(Vehiculos.Aviso(v, t)), $"{v} {t}");
            StringAssert.Contains("E", Vehiculos.Aviso(Vehiculo.Bici, Traba.Cosechar));
            StringAssert.Contains("cuatri", Vehiculos.Aviso(Vehiculo.Cuatri, Traba.Extras));
            StringAssert.Contains("bici", Vehiculos.Aviso(Vehiculo.Bici, Traba.Extras));
            Assert.AreNotEqual(Vehiculos.Compra(Vehiculo.Bici), Vehiculos.Compra(Vehiculo.Cuatri));
        }

        [Test]
        public void Las_claves_y_los_nombres_van_y_vuelven()
        {
            Assert.AreEqual(Vehiculo.Bici, Vehiculos.De(Vehiculos.Key(Vehiculo.Bici)));
            Assert.AreEqual(Vehiculo.Cuatri, Vehiculos.De(Vehiculos.Key(Vehiculo.Cuatri)));
            Assert.AreEqual(Vehiculo.Ninguno, Vehiculos.De("aspi"));
            Assert.IsNull(Vehiculos.Key(Vehiculo.Ninguno));
            Assert.IsTrue(Vehiculos.Es(Vehiculos.Bici)); Assert.IsFalse(Vehiculos.Es("tijeras")); Assert.IsFalse(Vehiculos.Es(null));
            Assert.AreEqual("la bici", Vehiculos.Nombre(Vehiculo.Bici)); Assert.AreEqual("el cuatri", Vehiculos.Nombre(Vehiculo.Cuatri)); Assert.AreEqual("", Vehiculos.Nombre(Vehiculo.Ninguno));
            Assert.AreEqual("Bicicleta", Vehiculos.NombreLargo(Vehiculo.Bici)); Assert.AreEqual("Cuatriciclo", Vehiculos.NombreLargo(Vehiculo.Cuatri)); Assert.AreEqual("", Vehiculos.NombreLargo(Vehiculo.Ninguno));
            Assert.AreEqual(Economy.Tool(Vehiculos.Bici).Desc, Vehiculos.DescBici);
            Assert.AreEqual(Economy.Tool(Vehiculos.Cuatri).Desc, Vehiculos.DescCuatri);
            StringAssert.Contains("1,7", Vehiculos.DescBici); StringAssert.Contains("2,5", Vehiculos.DescCuatri); StringAssert.Contains("1,5", Vehiculos.DescCuatri);
        }

        // ---------- manejar ----------
        static Vector2 Andar(ref Marcha m, Vehiculo v, Vector2 deseo, float seg, float velMax = 6.8f)
        {
            Vector2 vel = Vector2.zero; const float dt = 1 / 60f;
            for (float t = 0; t < seg; t += dt) vel = Vehiculos.Manejar(ref m, Vehiculos.Perfil(v), deseo, velMax, dt);
            return vel;
        }

        [Test]
        public void Derecho_llega_a_la_velocidad_pedida_sin_torcerse()
        {
            var m = Vehiculos.Arranque(0);
            var vel = Andar(ref m, Vehiculo.Bici, Vector2.up, 4f);
            Assert.AreEqual(6.8f, vel.y, 0.05f); Assert.AreEqual(0f, vel.x, 1e-3f);
            Assert.AreEqual(0f, m.rumbo, 1e-4f); Assert.AreEqual(0f, m.inclina, 0.05f);
            Assert.Greater(m.rodado, 15f);
        }

        [Test]
        public void No_arranca_de_golpe()
        {
            var m = Vehiculos.Arranque(0);
            var vel = Andar(ref m, Vehiculo.Cuatri, Vector2.up, 0.1f, 10f);
            Assert.Less(vel.magnitude, 3f); Assert.Greater(vel.magnitude, 0.5f);
        }

        [Test]
        public void Soltando_frena_hasta_quedar_quieto()
        {
            var m = Vehiculos.Arranque(0);
            Andar(ref m, Vehiculo.Bici, Vector2.up, 3f);
            var vel = Andar(ref m, Vehiculo.Bici, Vector2.zero, 0.3f);
            Assert.Less(vel.magnitude, 4f, "ya aflojó"); Assert.Greater(vel.magnitude, 0f, "pero sigue rodando");
            vel = Andar(ref m, Vehiculo.Bici, Vector2.zero, 3f);
            Assert.AreEqual(0f, vel.magnitude); Assert.AreEqual(0f, m.rapidez);
        }

        [Test]
        public void No_camina_de_costado_dobla_hacia_donde_queres_ir()
        {
            var m = Vehiculos.Arranque(0);
            Andar(ref m, Vehiculo.Bici, Vector2.up, 2f);
            var vel = Vehiculos.Manejar(ref m, Vehiculos.Perfil(Vehiculo.Bici), Vector2.right, 6.8f, 1 / 60f);
            Assert.Greater(vel.y, 5f, "en el primer cuadro sigue yendo para adelante");
            Assert.Less(vel.x, 0.5f);
            Assert.Greater(m.rumbo, 0f, "y ya empezó a doblar a la derecha");
            vel = Andar(ref m, Vehiculo.Bici, Vector2.right, 3.5f);
            Assert.AreEqual(90f, m.rumbo * Mathf.Rad2Deg, 0.5f);
            Assert.AreEqual(6.8f, vel.x, 0.1f); Assert.AreEqual(0f, vel.y, 0.1f);
        }

        [Test]
        public void Doblando_se_acuesta_para_ese_lado_y_gira_el_manillar()
        {
            var m = Vehiculos.Arranque(0);
            Andar(ref m, Vehiculo.Bici, Vector2.up, 2f);
            Andar(ref m, Vehiculo.Bici, Vector2.right, 0.25f);
            Assert.Greater(m.inclina, 3f); Assert.Greater(m.manillar, 5f); Assert.Greater(m.giro, 30f);
            Assert.LessOrEqual(m.inclina, Vehiculos.Perfil(Vehiculo.Bici).Inclina + 0.01f);
            var c = Vehiculos.Arranque(0);
            Andar(ref c, Vehiculo.Bici, Vector2.up, 2f);
            Andar(ref c, Vehiculo.Bici, Vector2.left, 0.25f);
            Assert.Less(c.inclina, -3f); Assert.Less(c.manillar, -5f);
            Assert.LessOrEqual(Mathf.Abs(c.manillar), Vehiculos.ManillarMax);
        }

        [Test]
        public void El_cuatri_se_inclina_menos_que_la_bici()
        {
            var b = Vehiculos.Arranque(0); var c = Vehiculos.Arranque(0);
            Andar(ref b, Vehiculo.Bici, Vector2.up, 2f); Andar(ref b, Vehiculo.Bici, Vector2.right, 0.3f);
            Andar(ref c, Vehiculo.Cuatri, Vector2.up, 2f); Andar(ref c, Vehiculo.Cuatri, Vector2.right, 0.3f);
            Assert.Greater(b.inclina, c.inclina * 1.5f);
        }

        [Test]
        public void Con_el_deseo_a_la_espalda_da_la_vuelta_sin_irse_lejos()
        {
            var m = Vehiculos.Arranque(0);
            Vector2 pos = Vector2.zero; const float dt = 1 / 60f; float lejos = 0;
            for (float t = 0; t < 2.5f; t += dt)
            {
                pos += Vehiculos.Manejar(ref m, Vehiculos.Perfil(Vehiculo.Cuatri), Vector2.down, 10f, dt) * dt;
                lejos = Mathf.Max(lejos, pos.y);
            }
            Assert.AreEqual(180f, Mathf.Abs(m.rumbo * Mathf.Rad2Deg), 1f, "quedó mirando para atrás");
            Assert.Less(lejos, 1.5f, "no se fue para adelante");
            Assert.Less(pos.y, -3f, "y ya va para el otro lado");
        }

        [Test]
        public void A_fondo_dobla_mas_abierto_que_despacio()
        {
            var lento = Vehiculos.Arranque(0); var rapido = Vehiculos.Arranque(0);
            Andar(ref rapido, Vehiculo.Cuatri, Vector2.up, 3f, 10f);
            const float dt = 1 / 60f;
            Vehiculos.Manejar(ref lento, Vehiculos.Perfil(Vehiculo.Cuatri), Vector2.right, 10f, dt);
            Vehiculos.Manejar(ref rapido, Vehiculos.Perfil(Vehiculo.Cuatri), Vector2.right, 10f, dt);
            Assert.Greater(lento.rumbo, rapido.rumbo * 1.5f);
        }

        [Test]
        public void El_rumbo_no_se_va_de_la_vuelta()
        {
            var m = Vehiculos.Arranque(3.1f);
            Andar(ref m, Vehiculo.Bici, new Vector2(-1, -0.2f), 3f);
            Assert.LessOrEqual(m.rumbo, Mathf.PI + 1e-4f); Assert.GreaterOrEqual(m.rumbo, -Mathf.PI - 1e-4f);
        }

        [Test]
        public void Sin_tiempo_no_cambia_nada()
        {
            var m = Vehiculos.Arranque(0.4f); m.rapidez = 3f;
            var vel = Vehiculos.Manejar(ref m, Vehiculos.Perfil(Vehiculo.Bici), Vector2.right, 6f, 0f);
            Assert.AreEqual(3f, vel.magnitude, 1e-4f); Assert.AreEqual(0.4f, m.rumbo); Assert.AreEqual(0f, m.rodado);
        }

        [Test]
        public void La_rueda_gira_lo_que_avanza()
        {
            float r = 0.33f;
            Assert.AreEqual(360f, Vehiculos.GiroRueda(2 * Mathf.PI * r, r), 0.01f);
            Assert.AreEqual(0f, Vehiculos.GiroRueda(5f, 0f));
        }

        [Test]
        public void El_rumbo_es_el_yaw_del_jugador()
        {
            Assert.AreEqual(0f, Vector2.Distance(Vector2.up, Vehiculos.Rumbo(0)), 1e-5f);
            Assert.AreEqual(0f, Vector2.Distance(Vector2.right, Vehiculos.Rumbo(Mathf.PI / 2)), 1e-5f);
        }

        // ---------- corrales ----------
        [Test]
        public void La_bici_queda_afuera_de_la_tranquera()
        {
            for (int c = 0; c < Razas.Count; c++)
            {
                var t = Corrales.Tranquera(c); float adentro = -Corrales.HaciaCamino(c);
                var p = Vehiculos.FueraDeCorral(Vehiculo.Bici, t + new Vector2(adentro * 0.4f, 0), out bool freno);
                Assert.IsTrue(freno, "corral " + c);
                Assert.AreEqual(-1, Corrales.En(p), "quedó afuera, corral " + c);
                Assert.AreEqual(t.y, p.y, 1e-4f, "sale por donde entró");
                Assert.AreEqual(Vehiculos.MargenCorral, Mathf.Abs(p.x - t.x), 1e-3f);
            }
        }

        [Test]
        public void El_cuatri_y_el_que_va_a_pie_entran()
        {
            var adentro = Corrales.CentroDe(2);
            Assert.AreEqual(adentro, Vehiculos.FueraDeCorral(Vehiculo.Cuatri, adentro, out bool f1)); Assert.IsFalse(f1);
            Assert.AreEqual(adentro, Vehiculos.FueraDeCorral(Vehiculo.Ninguno, adentro, out bool f2)); Assert.IsFalse(f2);
        }

        [Test]
        public void Por_el_camino_la_bici_anda_sin_que_la_frenen()
        {
            for (int c = 0; c < Razas.Count; c++)
            {
                var camino = Corrales.Tranquera(c) + new Vector2(Corrales.HaciaCamino(c) * (Vehiculos.MargenCorral + 0.3f), 0);
                Assert.AreEqual(camino, Vehiculos.FueraDeCorral(Vehiculo.Bici, camino, out bool freno), "corral " + c);
                Assert.IsFalse(freno, "corral " + c);
            }
        }

        [Test]
        public void Adentro_del_corral_la_bici_sale_por_el_borde_mas_cercano()
        {
            var r = Corrales.Valla(0);
            var p = Vehiculos.FueraDeCorral(Vehiculo.Bici, new Vector2(r.center.x, r.yMin + 0.3f), out bool freno);
            Assert.IsTrue(freno); Assert.AreEqual(r.yMin - Vehiculos.MargenCorral, p.y, 1e-4f); Assert.AreEqual(r.center.x, p.x, 1e-4f);
            p = Vehiculos.FueraDeCorral(Vehiculo.Bici, new Vector2(r.center.x, r.yMax - 0.3f), out freno);
            Assert.IsTrue(freno); Assert.AreEqual(r.yMax + Vehiculos.MargenCorral, p.y, 1e-4f);
            p = Vehiculos.FueraDeCorral(Vehiculo.Bici, new Vector2(r.xMin + 0.2f, r.center.y), out freno);
            Assert.IsTrue(freno); Assert.AreEqual(r.xMin - Vehiculos.MargenCorral, p.x, 1e-4f);
            p = Vehiculos.FueraDeCorral(Vehiculo.Bici, new Vector2(r.xMax - 0.2f, r.center.y), out freno);
            Assert.IsTrue(freno); Assert.AreEqual(r.xMax + Vehiculos.MargenCorral, p.x, 1e-4f);
        }

        // ---------- estacionamiento, subirse y bajarse ----------
        [Test]
        public void Estacionan_del_lado_de_la_tolva_y_no_uno_arriba_del_otro()
        {
            foreach (float tolva in new[] { -4.4f, 4.4f })
            {
                var b = Vehiculos.Lugar(Vehiculo.Bici, tolva); var c = Vehiculos.Lugar(Vehiculo.Cuatri, tolva);
                Assert.AreEqual(Mathf.Sign(tolva), Mathf.Sign(b.x)); Assert.AreEqual(Mathf.Sign(tolva), Mathf.Sign(c.x));
                Assert.Greater(Mathf.Abs(b.x), Mathf.Abs(tolva) + 1.5f, "más afuera que la tolva");
                Assert.Greater(Vector2.Distance(b, c), 1.8f);
                Assert.AreEqual(-1, Corrales.En(b, 1f)); Assert.AreEqual(-1, Corrales.En(c, 1f));
                Assert.Less(Vector2.Distance(c, GroundShape.PlayC), GroundShape.PlayLim, "adentro de la zona de juego");
                Assert.AreEqual(Mathf.Sign(tolva), Mathf.Sign(Vehiculos.LugarRumbo(tolva)), "abierto hacia afuera");
            }
        }

        [Test]
        public void Te_subis_solo_si_estas_al_lado()
        {
            var v = new Vector3(5, 0, 5);
            Assert.IsTrue(Vehiculos.Cerca(new Vector3(6, 0, 5.5f), v));
            Assert.IsFalse(Vehiculos.Cerca(new Vector3(5 + Vehiculos.Alcance + 0.1f, 0, 5), v));
            Assert.IsFalse(Vehiculos.Cerca(new Vector3(5, -60, 5), v), "desde la cueva, no");
        }

        [Test]
        public void Con_los_dos_cerca_gana_el_que_miras()
        {
            var yo = Vector3.zero; var bici = new Vector3(-1.2f, 0, 0.3f); var cuatri = new Vector3(1.2f, 0, 0.3f);
            Assert.AreEqual(Vehiculo.Bici, Vehiculos.Elegir(yo, Vector2.left, true, bici, true, cuatri));
            Assert.AreEqual(Vehiculo.Cuatri, Vehiculos.Elegir(yo, Vector2.right, true, bici, true, cuatri));
            Assert.AreEqual(Vehiculo.Ninguno, Vehiculos.Elegir(yo, Vector2.right, false, bici, false, cuatri));
            Assert.AreEqual(Vehiculo.Ninguno, Vehiculos.Elegir(new Vector3(20, 0, 20), Vector2.right, true, bici, true, cuatri), "lejos de los dos");
            Assert.AreEqual(Vehiculo.Bici, Vehiculos.Elegir(yo, Vector2.zero, true, new Vector3(0.5f, 0, 0), true, new Vector3(1.8f, 0, 0)), "sin mirada, el más cercano");
        }

        [Test]
        public void De_espaldas_no_te_subis_salvo_que_lo_tengas_pegado()
        {
            var yo = Vector3.zero; var cuatri = new Vector3(1.6f, 0, 0);
            Assert.AreEqual(Vehiculo.Ninguno, Vehiculos.Elegir(yo, Vector2.left, false, yo, true, cuatri), "mirando para el otro lado");
            Assert.AreEqual(Vehiculo.Ninguno, Vehiculos.Elegir(yo, Vector2.up, false, yo, true, cuatri), "de costado tampoco");
            Assert.AreEqual(Vehiculo.Cuatri, Vehiculos.Elegir(yo, new Vector2(1, 0.6f), false, yo, true, cuatri), "un poco en diagonal alcanza");
            Assert.AreEqual(Vehiculo.Cuatri, Vehiculos.Elegir(yo, Vector2.left, false, yo, true, new Vector3(Vehiculos.Pegado - 0.2f, 0, 0)), "pegado, sin mirarlo");
        }

        [Test]
        public void Al_bajarte_quedas_al_costado_o_atras_y_afuera_del_bulto()
        {
            foreach (var t in new[] { Vehiculo.Bici, Vehiculo.Cuatri })
            {
                var v = new Vector2(3, 4); float c = Vehiculos.Costado(t); var p = Vehiculos.Perfil(t);
                var izq = Vehiculos.Bajada(t, v, 0, 0); var der = Vehiculos.Bajada(t, v, 0, 1); var atras = Vehiculos.Bajada(t, v, 0, 2);
                Assert.AreEqual(3 - c, izq.x, 1e-4f); Assert.AreEqual(4f, izq.y, 1e-4f);
                Assert.AreEqual(3 + c, der.x, 1e-4f);
                Assert.AreEqual(3f, atras.x, 1e-4f); Assert.AreEqual(4 - p.Largo * 0.5f - Vehiculos.Aire, atras.y, 1e-4f);
                Assert.Greater(c - p.Ancho * 0.5f, 0.35f + 0.3f, "el radio del jugador entra con aire: " + t);
                var girado = Vehiculos.Bajada(t, v, Mathf.PI / 2, 0);   // mirando a +x, la izquierda es +z
                Assert.AreEqual(3f, girado.x, 1e-4f); Assert.AreEqual(4 + c, girado.y, 1e-4f);
            }
        }

        [Test]
        public void Las_indicaciones_nombran_al_vehiculo()
        {
            Assert.AreEqual("Subirte a la bici", Vehiculos.Subirte(Vehiculo.Bici)); Assert.AreEqual("Subirte al cuatri", Vehiculos.Subirte(Vehiculo.Cuatri));
            Assert.AreEqual("Bajarte de la bici", Vehiculos.Bajarte(Vehiculo.Bici)); Assert.AreEqual("Bajarte del cuatri", Vehiculos.Bajarte(Vehiculo.Cuatri));
            Assert.AreEqual("Traer la bici", Vehiculos.Traer(Vehiculo.Bici)); Assert.AreEqual("Traer el cuatri", Vehiculos.Traer(Vehiculo.Cuatri));
            Assert.AreEqual("Bajarte de la bici · a la cueva, de a pie", Vehiculos.BajartePara(Vehiculo.Bici, "a la cueva"));
            Assert.AreNotEqual(Vehiculos.Trajiste(Vehiculo.Bici), Vehiculos.Trajiste(Vehiculo.Cuatri));
            StringAssert.Contains("tranquera", Vehiculos.Aviso(Vehiculo.Cuatri, Traba.Saltar)); StringAssert.Contains("bici", Vehiculos.Aviso(Vehiculo.Bici, Traba.Saltar));
            StringAssert.Contains("timbre", Vehiculos.ComoSeManeja(Vehiculo.Bici)); StringAssert.Contains("bocina", Vehiculos.ComoSeManeja(Vehiculo.Cuatri));
        }

        [Test]
        public void Se_trae_desde_su_lugar_si_quedo_lejos()
        {
            var lugar = Vehiculos.Lugar(Vehiculo.Bici, -4.4f);
            var yo = new Vector3(lugar.x + 1, 0, lugar.y);
            Assert.IsTrue(Vehiculos.SePuedeTraer(yo, new Vector3(0, 0, 15), lugar));
            Assert.IsFalse(Vehiculos.SePuedeTraer(yo, new Vector3(lugar.x, 0, lugar.y), lugar), "está en su lugar");
            Assert.IsFalse(Vehiculos.SePuedeTraer(new Vector3(0, 0, 10), new Vector3(0, 0, 15), lugar), "y vos no estás en el estacionamiento");
        }

        // ---------- el panel de admin ----------
        [Test]
        public void El_admin_los_da_y_todo_el_juego_los_incluye()
        {
            CollectionAssert.Contains(Admin.Herramientas(), Vehiculos.Bici);
            CollectionAssert.Contains(Admin.Herramientas(), Vehiculos.Cuatri);
            var s = new GameState();
            Admin.TodoElJuego(s);
            Assert.IsTrue(Vehiculos.Tiene(s, Vehiculo.Bici)); Assert.IsTrue(Vehiculos.Tiene(s, Vehiculo.Cuatri));
            var chacra = new GameState();
            Admin.Todo(chacra);
            Assert.IsTrue(Vehiculos.Tiene(chacra, Vehiculo.Cuatri), "y «Solo la chacra» también");
        }

        [Test]
        public void El_admin_los_deja_al_lado_aunque_falte_la_aspiradora()
        {
            var s = new GameState();
            Assert.IsTrue(Vehiculos.Dar(s, Vehiculo.Cuatri));
            Assert.IsTrue(Vehiculos.Tiene(s, Vehiculo.Cuatri)); Assert.IsFalse(Vehiculos.Tiene(s, Vehiculo.Bici));
            Assert.IsFalse(Vehiculos.Dar(s, Vehiculo.Cuatri), "ya lo tenía");
            Assert.IsFalse(Vehiculos.Dar(s, Vehiculo.Ninguno)); Assert.IsFalse(Vehiculos.Dar(null, Vehiculo.Bici));
        }

        [Test]
        public void Los_perfiles_tienen_sentido()
        {
            var b = Vehiculos.Perfil(Vehiculo.Bici); var c = Vehiculos.Perfil(Vehiculo.Cuatri); var p = Vehiculos.Perfil(Vehiculo.Ninguno);
            Assert.AreEqual(1f, p.Vel);
            Assert.Greater(c.Ancho, b.Ancho); Assert.Less(c.Ancho, 1.7f, "pasa por la tranquera (1,7 m)");
            Assert.Greater(b.Rueda, 0.1f); Assert.Greater(c.Rueda, 0.1f);
            Assert.Less(b.Ojo, 1.66f); Assert.Less(c.Ojo, b.Ojo);
        }

        // ---------- tanda 0 de la vuelta 2: lo que se arregló revisando ----------
        [Test]
        public void Frenado_por_el_borde_o_una_pared_pierde_el_envion()
        {
            // empujando contra el alambrado no avanza nada: la rapidez cae cuadro a cuadro en vez de quedar a fondo
            float r = 6.8f;
            for (int i = 0; i < 20; i++) r = Vehiculos.Choque(r, 0f);
            Assert.Less(r, 0.01f);
            Assert.AreEqual(3f, Vehiculos.Choque(4f, 2f), 1e-5f, "a mitad de camino de lo que de verdad avanzó");
            Assert.AreEqual(4f, Vehiculos.Choque(4f, 3.9f), "avanzando casi todo, no chocó");
            Assert.AreEqual(4f, Vehiculos.Choque(4f, 9f), "más rápido que lo marcado (una bajada): tampoco");
            Assert.AreEqual(0f, Vehiculos.Choque(0f, 0f));
            Assert.AreEqual(1f, Vehiculos.Choque(2f, -5f), 1e-5f, "nunca queda negativa");
        }

        [Test]
        public void No_te_bajas_del_otro_lado_de_una_valla()
        {
            var r = Corrales.Valla(0);
            // la bici frenada sobre el camino, pegada a la valla y paralela a ella: el costado de adentro queda en el corral
            var bici = new Vector2(r.xMax + 0.4f, r.center.y);
            var adentro = Vehiculos.Bajada(Vehiculo.Bici, bici, 0f, 0);      // a la izquierda yendo hacia +z
            var afuera = Vehiculos.Bajada(Vehiculo.Bici, bici, 0f, 1);
            Assert.GreaterOrEqual(Corrales.En(adentro), 0, "el caso que fallaba: ese costado cae adentro del corral");
            Assert.IsTrue(Vehiculos.CruzaValla(bici, adentro));
            Assert.IsFalse(Vehiculos.CruzaValla(bici, afuera));
            // el cuatri adentro del corral: bajarte adentro vale, afuera no
            var cuatri = new Vector2(r.xMax - 0.9f, r.center.y);
            Assert.IsFalse(Vehiculos.CruzaValla(cuatri, cuatri + new Vector2(-1.4f, 0)));
            Assert.IsTrue(Vehiculos.CruzaValla(cuatri, cuatri + new Vector2(1.4f, 0)));
            // y de un corral al de enfrente tampoco
            Assert.IsTrue(Vehiculos.CruzaValla(Corrales.CentroDe(0), Corrales.CentroDe(1)));
        }
    }
}
