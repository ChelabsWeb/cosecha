using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // La tercera persona: cuándo vale, la cámara con su choque, la mira y la postura del cuerpo.
    public sealed class TerceraTests
    {
        // ---------- cuándo vale ----------
        [Test]
        public void Sin_la_opcion_nunca_hay_tercera()
        {
            Assert.IsFalse(Tercera.Activa(false, false, false, false, false, false));
            Assert.IsTrue(Tercera.Activa(true, false, false, false, false, false));
        }

        [Test]
        public void La_casa_las_mesas_el_montacargas_fumar_y_dormir_fuerzan_la_primera()
        {
            Assert.IsFalse(Tercera.Activa(true, true, false, false, false, false), "en la casa");
            Assert.IsFalse(Tercera.Activa(true, true, true, false, false, false), "sentado");
            Assert.IsFalse(Tercera.Activa(true, false, false, true, false, false), "en el montacargas");
            Assert.IsFalse(Tercera.Activa(true, false, false, false, true, false), "fumando");
            Assert.IsFalse(Tercera.Activa(true, false, false, false, false, true), "durmiendo");
            Assert.IsFalse(Tercera.Forzada(false, false, false, false, false));
        }

        [Test]
        public void Cada_lugar_forzado_dice_por_que()
        {
            Assert.IsNull(Tercera.Motivo(false, false, false, false, false));
            StringAssert.Contains("casa", Tercera.Motivo(true, false, false, false, false));
            StringAssert.Contains("mesa", Tercera.Motivo(true, true, false, false, false));
            StringAssert.Contains("montacargas", Tercera.Motivo(false, false, true, false, false));
            StringAssert.Contains("Fumando", Tercera.Motivo(false, false, false, true, false));
            Assert.IsNotNull(Tercera.Motivo(false, false, false, false, true));
            Assert.AreNotEqual(Tercera.Aviso(true), Tercera.Aviso(false));
            StringAssert.Contains("V", Tercera.Aviso(true));
        }

        [Test]
        public void La_opcion_se_guarda_y_arranca_apagada()
        {
            Assert.IsFalse(new Opciones().tercera);
            var o = new Opciones { tercera = true };
            Assert.IsTrue(Opciones.FromJson(o.ToJson()).tercera);
            var vieja = Opciones.FromJson("{\"fumar\":false,\"timba\":true}");
            Assert.IsFalse(vieja.tercera, "unas opciones viejas siguen en primera persona");
            Assert.IsFalse(vieja.fumar);
        }

        // ---------- la cámara ----------
        [Test]
        public void El_brazo_va_atras_arriba_y_a_la_derecha()
        {
            var b = Tercera.Brazo(false);
            Assert.Greater(b.x, 0.2f); Assert.Greater(b.y, 0f); Assert.Less(b.z, -2f);
            var r = Tercera.Brazo(true);
            Assert.Greater(r.magnitude, b.magnitude, "arriba de un vehículo se aleja");
            Assert.Greater(r.y, b.y);
        }

        [Test]
        public void Sin_nada_que_la_tape_usa_el_largo_entero()
        {
            Assert.AreEqual(3.1f, Tercera.Libre(3.1f, false, 0f));
            Assert.AreEqual(3.1f, Tercera.Libre(3.1f, true, 8f), "lo que choca está más lejos");
        }

        [Test]
        public void Con_una_pared_atras_se_queda_antes()
        {
            float l = Tercera.Libre(3.1f, true, 1.5f);
            Assert.AreEqual(1.5f - Tercera.Aire, l, 1e-5f);
            Assert.AreEqual(Tercera.Minimo, Tercera.Libre(3.1f, true, 0.05f), 1e-5f, "pegado a la pared no pasa del mínimo");
            Assert.AreEqual(0.1f, Tercera.Libre(0.1f, true, 0.05f), 1e-5f, "y nunca más que lo pedido");
        }

        [Test]
        public void Se_acerca_al_instante_y_se_aleja_de_a_poco()
        {
            Assert.AreEqual(1f, Tercera.Seguir(3f, 1f, 1 / 60f), "acercarse no espera");
            float v = Tercera.Seguir(1f, 3f, 1 / 60f);
            Assert.Greater(v, 1f); Assert.Less(v, 1.3f);
            for (int i = 0; i < 240; i++) v = Tercera.Seguir(v, 3f, 1 / 60f);
            Assert.AreEqual(3f, v);
        }

        [Test]
        public void El_pase_tarda_lo_que_dice_y_el_cuerpo_aparece_a_mitad_de_camino()
        {
            float k = 0; int n = 0;
            while (k < 1 && n < 1000) { k = Tercera.Pase(k, true, 1 / 60f); n++; }
            Assert.AreEqual(Tercera.Cambio, n / 60f, 0.03f);
            Assert.AreEqual(0f, Tercera.Curva(0)); Assert.AreEqual(1f, Tercera.Curva(1)); Assert.AreEqual(0.5f, Tercera.Curva(0.5f), 1e-5f);
            Assert.IsFalse(Tercera.SeVe(0.3f, 3f)); Assert.IsTrue(Tercera.SeVe(0.9f, 3f));
            Assert.IsFalse(Tercera.SeVe(1f, Tercera.MuyCerca - 0.1f), "con la cámara encima no se dibuja");
            Assert.AreEqual(0f, Tercera.Pase(0.1f, false, 1f));
        }

        // ---------- la mira ----------
        [Test]
        public void En_primera_persona_la_mira_es_la_camara()
        {
            var ojo = new Vector3(2, 1.65f, 3);
            Assert.AreEqual(ojo, Tercera.Mira(ojo, Vector3.forward, ojo));
        }

        [Test]
        public void En_tercera_la_mira_arranca_al_lado_de_los_ojos_y_apunta_como_la_camara()
        {
            var ojo = new Vector3(0, 1.65f, 0);
            var cam = ojo + new Vector3(0.55f, 0.3f, -3.1f);
            var m = Tercera.Mira(cam, Vector3.forward, ojo);
            Assert.AreEqual(0f, m.z, 1e-4f, "a la altura de los ojos, no tres metros atrás");
            Assert.AreEqual(cam.x, m.x, 1e-4f); Assert.AreEqual(cam.y, m.y, 1e-4f);
            // lo que tapa la cruz está sobre el rayo de la cámara: desde la mira, justo adelante
            var blanco = cam + Vector3.forward * 9f;
            Assert.AreEqual(0f, Vector3.Angle(Vector3.forward, blanco - m), 1e-3f);
            Assert.Less(Vector3.Distance(m, ojo), 0.7f);
        }

        [Test]
        public void Con_la_camara_adelante_de_los_ojos_la_mira_no_retrocede()
        {
            var ojo = Vector3.zero; var cam = new Vector3(0, 0, 0.5f);
            Assert.AreEqual(cam, Tercera.Mira(cam, Vector3.forward, ojo));
        }

        // ---------- hacia dónde mira el cuerpo ----------
        [Test]
        public void Parado_no_gira_asi_la_camara_lo_rodea()
        {
            Assert.AreEqual(0.7f, Tercera.Yaw(0.7f, 2.5f, Vector2.zero, false, false, 0, 1 / 60f));
        }

        [Test]
        public void Caminando_gira_hacia_donde_va()
        {
            float y = 0;
            for (int i = 0; i < 90; i++) y = Tercera.Yaw(y, 0, new Vector2(3, 0), false, false, 0, 1 / 60f);
            Assert.AreEqual(90f, y * Mathf.Rad2Deg, 0.5f);
        }

        [Test]
        public void Usando_la_herramienta_mira_a_la_mira_aunque_camine_para_otro_lado()
        {
            float y = 0;
            for (int i = 0; i < 90; i++) y = Tercera.Yaw(y, -1.2f, new Vector2(3, 0), true, false, 0, 1 / 60f);
            Assert.AreEqual(-1.2f, y, 0.01f);
        }

        [Test]
        public void Arriba_del_vehiculo_mira_a_su_rumbo()
        {
            Assert.AreEqual(2.1f, Tercera.Yaw(0, -1f, new Vector2(0, 5), true, true, 2.1f, 1 / 60f));
        }

        [Test]
        public void El_giro_va_por_el_lado_corto()
        {
            float y = 3.0f;
            y = Tercera.Yaw(y, -3.0f, Vector2.zero, true, false, 0, 1 / 60f);
            Assert.IsTrue(y > 3.0f || y < -3.0f, "cruza por atrás, no da toda la vuelta");
        }

        // ---------- la postura ----------
        [Test]
        public void Las_direcciones_salen_en_los_ejes_del_cuerpo()
        {
            Assert.Less(Vector3.Distance(Vector3.down, Tercera.Dir(0, 0, 1)), 1e-5f);
            Assert.Less(Vector3.Distance(Vector3.forward, Tercera.Dir(90, 0, 1)), 1e-5f);
            Assert.Less(Vector3.Distance(Vector3.up, Tercera.Dir(180, 0, -1)), 1e-5f);
            Assert.Less(Tercera.Dir(0, 30, -1).x, -0.4f, "la izquierda se abre a la izquierda");
            Assert.Greater(Tercera.Dir(0, 30, 1).x, 0.4f);
            Assert.Greater(Tercera.Dir(-40, 0, 1).z * -1, 0.5f, "negativo va para atrás");
        }

        [Test]
        public void Parado_los_brazos_cuelgan_y_las_piernas_estan_derechas()
        {
            var p = Tercera.Pose(new EstadoCuerpo());
            Assert.Less(Vector3.Angle(Vector3.down, p.brazoL), 6f); Assert.Less(Vector3.Angle(Vector3.down, p.brazoR), 6f);
            Assert.AreEqual(0f, p.piernaL); Assert.AreEqual(0f, p.piernaR); Assert.AreEqual(0f, p.torso); Assert.AreEqual(0f, p.sube);
            Assert.AreEqual(0f, p.rodillaL); Assert.AreEqual(0f, p.rodillaR);
            Assert.IsFalse(p.alManillar); Assert.IsFalse(p.alPedal);
        }

        [Test]
        public void Caminando_las_piernas_van_cruzadas_y_los_brazos_al_reves()
        {
            var p = Tercera.Pose(new EstadoCuerpo { rapidez = 4, paso = Mathf.PI / 2 });
            Assert.AreEqual(-p.piernaL, p.piernaR, 1e-4f);
            Assert.Greater(Mathf.Abs(p.piernaL), 25f);
            // pierna izquierda adelante (negativo) → brazo izquierdo atrás
            Assert.Less(p.piernaL, 0); Assert.Less(p.brazoL.z, -0.3f); Assert.Greater(p.brazoR.z, 0.3f);
            var medio = Tercera.Pose(new EstadoCuerpo { rapidez = 4, paso = 0 });
            Assert.Greater(medio.sube, 0.03f, "en el medio del paso el cuerpo sube");
            // la rodilla dobla en la pierna que viene avanzando (con el paso en 0, la izquierda), y la otra va derecha
            Assert.Greater(medio.rodillaL, 40f); Assert.Less(medio.rodillaR, 8f);
            var otro = Tercera.Pose(new EstadoCuerpo { rapidez = 4, paso = Mathf.PI });
            Assert.Greater(otro.rodillaR, 40f); Assert.Less(otro.rodillaL, 8f);
        }

        [Test]
        public void Despacio_el_paso_es_mas_chico_y_quieto_no_hay_paso()
        {
            var rapido = Tercera.Pose(new EstadoCuerpo { rapidez = 4, paso = Mathf.PI / 2 });
            var lento = Tercera.Pose(new EstadoCuerpo { rapidez = 1.5f, paso = Mathf.PI / 2 });
            Assert.Less(Mathf.Abs(lento.piernaL), Mathf.Abs(rapido.piernaL));
            var quieto = Tercera.Pose(new EstadoCuerpo { rapidez = 0.1f, paso = Mathf.PI / 2 });
            Assert.AreEqual(0f, quieto.piernaL);
        }

        [Test]
        public void En_el_aire_abre_los_brazos_y_recoge_las_piernas()
        {
            var p = Tercera.Pose(new EstadoCuerpo { enElAire = true, rapidez = 4, paso = 1 });
            Assert.Less(p.brazoL.x, -0.4f); Assert.Greater(p.brazoR.x, 0.4f);
            Assert.Less(p.piernaL, -15f); Assert.Greater(p.piernaR, 8f);
            Assert.Greater(p.rodillaL, 30f); Assert.Greater(p.rodillaR, 30f);
        }

        [Test]
        public void En_la_bici_va_sentado_con_las_manos_al_manillar_y_pedalea()
        {
            var a = Tercera.Pose(new EstadoCuerpo { vehiculo = Vehiculo.Bici, pedal = Mathf.PI / 2, rapidez = 6 });
            var b = Tercera.Pose(new EstadoCuerpo { vehiculo = Vehiculo.Bici, pedal = -Mathf.PI / 2, rapidez = 6 });
            Assert.IsTrue(a.alManillar); Assert.IsTrue(a.alPedal); Assert.IsFalse(a.derechaOcupada);
            Assert.AreEqual(a.rodillaL, b.rodillaR, 1e-4f); Assert.Greater(a.rodillaL, 40f, "sentado, las rodillas van dobladas");
            Assert.Less(a.rodillaL, a.rodillaR, "la pierna que baja se estira");
            Assert.Less(a.piernaL, 0); Assert.Less(a.piernaR, 0, "las dos piernas van adelante");
            Assert.AreEqual(a.piernaL, b.piernaR, 1e-4f, "media vuelta de plato: se cambian");
            Assert.AreEqual(2 * Tercera.PedalBici, Mathf.Abs(a.piernaL - a.piernaR), 1e-3f);
            Assert.AreEqual(Tercera.TorsoBici, a.torso); Assert.AreEqual(0f, a.sube);
            Assert.Greater(a.brazoL.z, 0.5f, "sin puños, igual van adelante");
        }

        [Test]
        public void En_el_cuatri_las_piernas_van_abiertas_y_no_pedalea()
        {
            var a = Tercera.Pose(new EstadoCuerpo { vehiculo = Vehiculo.Cuatri, pedal = 1.3f, rapidez = 9 });
            Assert.AreEqual(a.piernaL, a.piernaR); Assert.AreEqual(Tercera.PiernaCuatri, a.piernaL);
            Assert.AreEqual(Tercera.AbreCuatri, a.abre); Assert.IsTrue(a.alManillar); Assert.IsTrue(a.alPedal);
            Assert.AreEqual(Tercera.RodillaCuatri, a.rodillaL); Assert.AreEqual(a.rodillaL, a.rodillaR);
        }

        [Test]
        public void Aspirando_el_brazo_derecho_sigue_a_la_mira()
        {
            var nivel = Tercera.Pose(new EstadoCuerpo { gesto = Gesto.Aspira });
            var arriba = Tercera.Pose(new EstadoCuerpo { gesto = Gesto.Aspira, mira = 0.6f });
            var abajo = Tercera.Pose(new EstadoCuerpo { gesto = Gesto.Aspira, mira = -0.6f });
            Assert.IsTrue(nivel.derechaOcupada);
            Vector3 An(Postura p) => Tercera.Tramo(p.brazoR, p.codoR);      // el antebrazo, que es el que lleva la herramienta
            Assert.Greater(An(nivel).z, 0.9f, "apunta adelante");
            Assert.Less(nivel.codoR, -40f, "con el codo doblado, no con el brazo tieso");
            Assert.Greater(An(arriba).y, An(nivel).y + 0.3f); Assert.Less(An(abajo).y, An(nivel).y - 0.3f);
            Assert.Greater(nivel.brazoL.z, 0.4f, "la izquierda la sostiene");
            Assert.Less(arriba.cabeza, 0, "y la cabeza mira para arriba"); Assert.Greater(abajo.cabeza, 0);
        }

        [Test]
        public void Arriba_del_cuatri_aspira_con_la_derecha_y_la_izquierda_sigue_en_el_manillar()
        {
            var p = Tercera.Pose(new EstadoCuerpo { vehiculo = Vehiculo.Cuatri, gesto = Gesto.Aspira });
            var sin = Tercera.Pose(new EstadoCuerpo { vehiculo = Vehiculo.Cuatri });
            Assert.IsTrue(p.alManillar); Assert.IsTrue(p.derechaOcupada);
            Assert.AreEqual(sin.brazoL, p.brazoL, "la izquierda no se mueve");
            Assert.AreNotEqual(sin.brazoR, p.brazoR);
        }

        [Test]
        public void Con_la_gomera_la_izquierda_va_estirada_y_la_derecha_tira_para_atras()
        {
            var floja = Tercera.Pose(new EstadoCuerpo { gesto = Gesto.Gomera, tension = 0 });
            var tensa = Tercera.Pose(new EstadoCuerpo { gesto = Gesto.Gomera, tension = 1 });
            Assert.Greater(floja.brazoL.z, 0.9f); Assert.Greater(floja.codoL, -10f);
            Assert.Less(tensa.codoR, floja.codoR - 40f, "más tensión, más dobla el codo");
        }

        [Test]
        public void Arrancando_a_mano_van_las_dos_y_se_agacha()
        {
            var p = Tercera.Pose(new EstadoCuerpo { gesto = Gesto.Arranca, mira = -0.5f });
            Assert.Greater(Tercera.Tramo(p.brazoL, p.codoL).z, 0.5f); Assert.Greater(Tercera.Tramo(p.brazoR, p.codoR).z, 0.5f); Assert.Greater(p.torso, 5f);
            var c = Tercera.Pose(new EstadoCuerpo { gesto = Gesto.Corta });
            Assert.IsTrue(c.derechaOcupada); Assert.Less(c.codoR, -30f);
        }

        // tanda 0 de la vuelta 2: parado frente a la planta (lo normal arrancando a mano) las manos quedaban duras
        [Test]
        public void Arrancando_parado_las_manos_alternan_con_el_reloj()
        {
            var a = Tercera.Pose(new EstadoCuerpo { gesto = Gesto.Arranca, mira = -0.5f, reloj = 0f });
            var b = Tercera.Pose(new EstadoCuerpo { gesto = Gesto.Arranca, mira = -0.5f, reloj = Mathf.PI * 0.5f / Tercera.ArrancaRitmo });
            Assert.Greater(Vector3.Angle(Tercera.Tramo(a.brazoR, a.codoR), Tercera.Tramo(b.brazoR, b.codoR)) + Vector3.Angle(a.brazoR, b.brazoR), 5f, "la derecha se movió sin caminar");
            Assert.Greater(Vector3.Angle(Tercera.Tramo(a.brazoL, a.codoL), Tercera.Tramo(b.brazoL, b.codoL)) + Vector3.Angle(a.brazoL, b.brazoL), 5f, "y la izquierda");
        }

        // tanda 0 de la vuelta 2: al pasar a tercera el cuerpo aparecía mirando para donde había quedado la última vez
        [Test]
        public void Al_entrar_a_tercera_el_cuerpo_mira_lo_que_miras()
        {
            Assert.AreEqual(2.5f, Tercera.YawAlEntrar(2.5f, false, -1f));
            Assert.AreEqual(-1f, Tercera.YawAlEntrar(2.5f, true, -1f), "arriba de un vehículo, su rumbo");
            // y desde ahí, parado, se queda (la cámara lo puede rodear)
            Assert.AreEqual(2.5f, Tercera.Yaw(Tercera.YawAlEntrar(2.5f, false, 0), 0.3f, Vector2.zero, false, false, 0, 1 / 60f));
        }

        [Test]
        public void El_segundo_tramo_dobla_el_codo_para_adelante_y_la_rodilla_para_atras()
        {
            Assert.Less(Vector3.Distance(Vector3.forward, Tercera.Tramo(Vector3.down, -90)), 1e-5f, "codo");
            Assert.Less(Vector3.Distance(Vector3.back, Tercera.Tramo(Vector3.down, 90)), 1e-5f, "rodilla");
            Assert.Less(Vector3.Distance(Vector3.down, Tercera.Tramo(Vector3.down, 0)), 1e-5f);
        }

        // ---------- dos huesos ----------
        [Test]
        public void La_articulacion_respeta_los_dos_largos_y_dobla_hacia_donde_se_le_pide()
        {
            Vector3 cadera = new Vector3(0.1f, 0.95f, 0.2f), pedal = new Vector3(0.19f, 0.33f, 0.45f);
            const float muslo = 0.39f, pantorrilla = 0.53f;
            var rodilla = Tercera.Articulacion(cadera, pedal, muslo, pantorrilla, new Vector3(0, 0.3f, 1));
            Assert.AreEqual(muslo, Vector3.Distance(cadera, rodilla), 1e-4f);
            Assert.AreEqual(pantorrilla, Vector3.Distance(rodilla, pedal), 1e-4f);
            Vector3 recta = Vector3.Lerp(cadera, pedal, 0.5f);
            Assert.Greater(rodilla.z, recta.z, "la rodilla va para adelante");
            var alReves = Tercera.Articulacion(cadera, pedal, muslo, pantorrilla, new Vector3(0, -0.3f, -1));
            Assert.Less(alReves.z, recta.z);
        }

        [Test]
        public void Si_no_llega_el_miembro_queda_estirado_hacia_la_meta()
        {
            Vector3 hombro = new Vector3(0, 1.4f, 0), lejos = new Vector3(0, 1.4f, 3f);
            var codo = Tercera.Articulacion(hombro, lejos, 0.3f, 0.3f, Vector3.down);
            Assert.Less(Vector3.Distance(codo, hombro + Vector3.forward * 0.3f), 1e-3f);
        }

        [Test]
        public void Con_la_meta_encima_o_el_doblez_alineado_igual_devuelve_un_punto_a_su_largo()
        {
            Vector3 a = new Vector3(1, 1, 1);
            Assert.AreEqual(0.3f, Vector3.Distance(a, Tercera.Articulacion(a, a, 0.3f, 0.3f, Vector3.up)), 1e-4f);
            Assert.AreEqual(0.3f, Vector3.Distance(a, Tercera.Articulacion(a, a, 0.3f, 0.3f, Vector3.zero)), 1e-4f);
            // el doblez pedido en la misma línea que la meta: elige un costado cualquiera, pero sigue midiendo bien
            var k = Tercera.Articulacion(a, a + Vector3.forward * 0.4f, 0.3f, 0.3f, Vector3.forward);
            Assert.AreEqual(0.3f, Vector3.Distance(a, k), 1e-4f);
            Assert.AreEqual(0.3f, Vector3.Distance(k, a + Vector3.forward * 0.4f), 1e-4f);
            var k2 = Tercera.Articulacion(a, a + Vector3.right * 0.4f, 0.3f, 0.3f, Vector3.right);
            Assert.AreEqual(0.3f, Vector3.Distance(k2, a + Vector3.right * 0.4f), 1e-4f);
            // muy cerca: no puede doblar más que plegado del todo
            var k3 = Tercera.Articulacion(a, a + Vector3.forward * 0.01f, 0.4f, 0.1f, Vector3.up);
            Assert.AreEqual(0.4f, Vector3.Distance(a, k3), 1e-4f);
        }

        [Test]
        public void La_cabeza_acompana_a_la_camara_hasta_donde_da_el_cuello()
        {
            var p = Tercera.Pose(new EstadoCuerpo { miraYaw = 0.5f });
            Assert.AreEqual(0.5f * Mathf.Rad2Deg, p.cabezaYaw, 1e-3f);
            Assert.AreEqual(70f, Tercera.Pose(new EstadoCuerpo { miraYaw = 3f }).cabezaYaw);
            Assert.AreEqual(-70f, Tercera.Pose(new EstadoCuerpo { miraYaw = -3f }).cabezaYaw);
        }

        [Test]
        public void El_gesto_sale_de_lo_que_hace_el_juego()
        {
            Assert.AreEqual(Gesto.Nada, Tercera.GestoDe(false, false, false, false, ToolKind.Aspiradora));
            Assert.AreEqual(Gesto.Aspira, Tercera.GestoDe(true, false, false, false, ToolKind.Aspiradora));
            Assert.AreEqual(Gesto.Corta, Tercera.GestoDe(true, false, false, false, ToolKind.Tijeras));
            Assert.AreEqual(Gesto.Arranca, Tercera.GestoDe(true, false, false, false, ToolKind.Mano));
            Assert.AreEqual(Gesto.Tira, Tercera.GestoDe(true, true, false, false, ToolKind.Aspiradora));
            Assert.AreEqual(Gesto.Riega, Tercera.GestoDe(false, false, true, false, ToolKind.Aspiradora));
            Assert.AreEqual(Gesto.Gomera, Tercera.GestoDe(false, false, true, true, ToolKind.Aspiradora));
        }

        // ---------- tanda 2 de la mascota: la cámara contra la pared y la aspiradora en la mano ----------
        [Test]
        public void El_brazo_se_parte_en_un_tramo_al_hombro_y_otro_para_atras()
        {
            foreach (bool rodando in new[] { false, true })
            {
                var b = Tercera.Brazo(rodando);
                var c = Tercera.Costado(b);
                Assert.AreEqual(0f, c.z); Assert.AreEqual(b.x, c.x); Assert.AreEqual(b.y, c.y);
                Assert.AreEqual(-b.z, Tercera.Fondo(b), 1e-5f);
                // sin nada que tape, la cámara queda donde quedaba con el brazo entero
                Assert.Less((Tercera.Camara(b, c.magnitude, Tercera.Fondo(b)) - b).magnitude, 1e-4f);
            }
            Assert.AreEqual(0f, Tercera.Fondo(new Vector3(0.5f, 0.3f, 2f)), "un brazo hacia adelante no tiene fondo");
            Assert.AreEqual(Vector3.zero, Tercera.Camara(Vector3.zero, 1f, 0f), "sin brazo (primera persona) queda en los ojos");
        }

        [Test]
        public void El_tramo_del_hombro_se_acorta_hasta_quedar_en_nada()
        {
            Assert.AreEqual(0.63f, Tercera.LibreCostado(0.63f, false, 0f));
            Assert.AreEqual(0.63f, Tercera.LibreCostado(0.63f, true, 2f), "lo que choca está más lejos");
            Assert.AreEqual(0.3f - Tercera.Aire, Tercera.LibreCostado(0.63f, true, 0.3f), 1e-5f);
            Assert.AreEqual(0f, Tercera.LibreCostado(0.63f, true, 0.02f), "con una pared pegada al hombro, la cámara vuelve a los ojos");
            var b = Tercera.Brazo(false);
            Assert.Less(Tercera.Camara(b, 0f, 1f).x, 1e-5f);
            Assert.AreEqual(-1f, Tercera.Camara(b, 0f, 1f).z, 1e-5f);
            Assert.Less((Tercera.Camara(b, 99f, 1f) - new Vector3(b.x, b.y, -1f)).magnitude, 1e-4f, "nunca más que lo pedido");
            Assert.AreEqual(0f, Tercera.Camara(b, -1f, -1f).magnitude, 1e-5f);
        }

        [Test]
        public void Con_la_pared_en_la_espalda_el_cuerpo_se_sigue_viendo()
        {
            // recién salido de la casa: la pared del club queda a un metro y pico de los ojos. Con el brazo de un solo tramo
            // la cámara quedaba a 0,78 m de los ojos, metida en la cabeza, y el cuerpo se ocultaba.
            const float pared = 0.87f;      // lo que recorre la esfera hasta tocarla
            var b = Tercera.Brazo(false);
            float antes = Tercera.Libre(b.magnitude, true, pared + 0.01f);
            Assert.IsFalse(Tercera.SeVe(1f, antes), "así era antes");
            float fondo = Tercera.Libre(Tercera.Fondo(b), true, pared);
            Vector3 cam = Tercera.Camara(b, Tercera.Costado(b).magnitude, fondo);
            Assert.IsTrue(Tercera.SeVe(1f, cam.magnitude), $"la cámara queda a {cam.magnitude:0.00} m de los ojos");
            Assert.Greater(cam.x, 0.5f, "al costado del hombro, no adentro de la cabeza");
            // pegado del todo a la pared sí se oculta: no hay de dónde mirarlo
            Vector3 pegada = Tercera.Camara(b, Tercera.Costado(b).magnitude, Tercera.Libre(Tercera.Fondo(b), true, 0.05f));
            Assert.IsFalse(Tercera.SeVe(1f, pegada.magnitude));
        }

        [Test]
        public void Con_la_aspiradora_en_la_mano_el_brazo_derecho_casi_no_bracea()
        {
            float min = 999, max = -999, minI = 999, maxI = -999, codoMin = 999, codoMax = -999;
            for (float paso = 0; paso < Mathf.PI * 2; paso += 0.1f)
            {
                var p = Tercera.Pose(new EstadoCuerpo { rapidez = 4, paso = paso, lleva = true });
                float d = Mathf.Atan2(p.brazoR.z, -p.brazoR.y) * Mathf.Rad2Deg, i = Mathf.Atan2(p.brazoL.z, -p.brazoL.y) * Mathf.Rad2Deg;
                min = Mathf.Min(min, d); max = Mathf.Max(max, d); minI = Mathf.Min(minI, i); maxI = Mathf.Max(maxI, i);
                codoMin = Mathf.Min(codoMin, -p.codoR); codoMax = Mathf.Max(codoMax, -p.codoR);
                Assert.IsFalse(p.derechaOcupada, "no es un gesto: arriba de un vehículo la mano igual iría al puño");
            }
            Assert.Less(max - min, (maxI - minI) * 0.4f, "el derecho se mueve mucho menos que el izquierdo");
            Assert.Greater(max - min, 4f, "pero no va duro como un palo");
            Assert.Greater(maxI - minI, 45f, "el izquierdo bracea como siempre");
            Assert.Greater(min, 0f, "siempre un poco adelante");
            Assert.Greater(codoMin, 28f, "el codo doblado: la aspiradora apunta adelante y abajo");
            Assert.Less(codoMax, 45f);
            Assert.Greater(codoMax - codoMin, 5f, "y acompaña cada paso");
        }

        [Test]
        public void Parado_con_la_aspiradora_la_sostiene_con_el_codo_doblado()
        {
            var p = Tercera.Pose(new EstadoCuerpo { lleva = true });
            Assert.AreEqual(Tercera.LlevaCodo, -p.codoR, 1e-4f);
            Assert.AreEqual(Tercera.LlevaBrazo, Mathf.Atan2(p.brazoR.z, -p.brazoR.y) * Mathf.Rad2Deg, 0.01f);
            Assert.Less(Vector3.Angle(Vector3.down, p.brazoL), 6f, "el izquierdo cuelga");
            var sin = Tercera.Pose(new EstadoCuerpo());
            Assert.Less(Vector3.Angle(Vector3.down, sin.brazoR), 6f, "sin la aspiradora, el derecho también");
        }

        [Test]
        public void Llevarla_no_cambia_los_gestos_ni_el_vehiculo_ni_el_salto()
        {
            foreach (var gesto in new[] { Gesto.Aspira, Gesto.Tira, Gesto.Corta, Gesto.Gomera })
            {
                var a = Tercera.Pose(new EstadoCuerpo { gesto = gesto, mira = 0.2f, rapidez = 3, paso = 1f });
                var b = Tercera.Pose(new EstadoCuerpo { gesto = gesto, mira = 0.2f, rapidez = 3, paso = 1f, lleva = true });
                Assert.Less((a.brazoR - b.brazoR).magnitude, 1e-5f, gesto.ToString()); Assert.AreEqual(a.codoR, b.codoR, 1e-4f, gesto.ToString());
            }
            var bici = Tercera.Pose(new EstadoCuerpo { vehiculo = Vehiculo.Bici, lleva = true });
            var biciSin = Tercera.Pose(new EstadoCuerpo { vehiculo = Vehiculo.Bici });
            Assert.Less((bici.brazoR - biciSin.brazoR).magnitude, 1e-5f);
            var aire = Tercera.Pose(new EstadoCuerpo { enElAire = true, lleva = true });
            var aireSin = Tercera.Pose(new EstadoCuerpo { enElAire = true });
            Assert.Less((aire.brazoR - aireSin.brazoR).magnitude, 1e-5f);
        }
    }
}
