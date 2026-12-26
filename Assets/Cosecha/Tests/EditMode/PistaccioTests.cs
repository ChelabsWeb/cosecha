using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // Pistaccio en el mundo (Pistaccio.cs): qué reacción toca, cuándo, y la pose de cada pieza.
    public class PistaccioTests
    {
        static PistaMundo Cerca => new PistaMundo { distancia = 3f };
        static PistaMundo Lejos => new PistaMundo { distancia = 30f };
        static PistaMundo AbajoDeTodo => new PistaMundo { distancia = 2f, abajo = true };

        // Corre el reloj «seg» segundos y devuelve la última reacción que arrancó sola.
        static Reaccion Pasa(ref PistaEstado e, PistaMundo m, float seg, float paso = 0.1f)
        {
            var ultima = Reaccion.Nada;
            for (float t = 0; t < seg - 1e-4f; t += paso) { var r = Pistaccio.Tick(ref e, m, paso); if (r != Reaccion.Nada) ultima = r; }
            return ultima;
        }

        // Un estado «de entre casa»: el jugador al lado hace un rato, nada pasando.
        static PistaEstado Tranquilo()
        {
            var e = Pistaccio.Nuevo();
            Pasa(ref e, Cerca, 4f);
            Assert.AreEqual(Reaccion.Nada, e.reaccion);
            return e;
        }

        // ---------- dónde está ----------
        [Test]
        public void Esta_en_la_punta_del_cartel_al_lado_de_la_tolva()
        {
            // la tolva del club, a la izquierda del camino (que corre por x = 0), y el cartel «Vendé acá» (club.py)
            var boca = new Vector3(-4.4f, 1.4f, -7.8f);
            var poste = Pistaccio.Poste(boca);
            Assert.AreEqual(-3.47f, poste.x, 1e-3f); Assert.AreEqual(1.86f, poste.y, 1e-3f); Assert.AreEqual(-7.22f, poste.z, 1e-3f);
            var p = Pistaccio.Lugar(boca);
            Assert.AreEqual(poste.y + Pistaccio.TablaAlto, p.y, 1e-4f, "los pies arriba de la tablita, y la tablita arriba del poste");
            float aLaTolva = new Vector2(p.x - boca.x, p.z - boca.z).magnitude;
            Assert.Less(aLaTolva, 1.2f, "al lado de la tolva");
            Assert.Greater(aLaTolva, 0.66f + 0.2f, "pero afuera de por donde entran los tiros");
            Assert.Less(p.x, poste.x, "sale del poste hacia la tolva: del otro lado está la punta del toldo");
            Assert.Greater(p.z, poste.z - 1e-4f);
            // con la tolva del otro lado del camino queda espejado
            var q = Pistaccio.Lugar(new Vector3(4.4f, 1.4f, -7.8f));
            Assert.AreEqual(-p.x, q.x, 1e-4f); Assert.AreEqual(p.y, q.y, 1e-4f); Assert.AreEqual(p.z, q.z, 1e-4f);
            Assert.AreEqual(1f, Pistaccio.AlCamino(boca)); Assert.AreEqual(-1f, Pistaccio.AlCamino(new Vector3(4.4f, 1.4f, -7.8f)));
        }

        [Test]
        public void Como_esta_mas_alto_que_tus_ojos_se_agacha_a_mirarte()
        {
            float pies = 1.89f, ojos = 1.65f;
            Assert.AreEqual(0f, Pistaccio.Agacha(0.9f, ojos, 2f), "si está más bajo que tus ojos no hace falta");
            float lejos = Pistaccio.Agacha(pies, ojos, 6f), cerca = Pistaccio.Agacha(pies, ojos, 1.5f);
            Assert.Greater(lejos, 2f); Assert.Greater(cerca, lejos + 8f, "más cerca, más se agacha");
            Assert.AreEqual(Mathf.Atan2(pies + Pistaccio.AltoOjos - ojos, 1.5f) * Mathf.Rad2Deg, cerca, 0.01f, "justo lo que hace falta para mirarte");
            Assert.AreEqual(Pistaccio.AgachaMax, Pistaccio.Agacha(pies, ojos, 0f), "debajo de él, hasta el tope");
            Assert.AreEqual(Pistaccio.AgachaMax, Pistaccio.Agacha(9f, ojos, 2f));
            // y entra en la pose: solo cuando te tiene cerca, y nunca más que el tope aunque abra la boca
            var e = Tranquilo();
            Assert.AreEqual(Pistaccio.Pose(e, 0f, 0f).inclina, Pistaccio.Pose(e, 0f, 0f, 20f).inclina, 1e-4f);
            Assert.AreEqual(Pistaccio.Pose(e, 0f, 1f).inclina + 20f, Pistaccio.Pose(e, 0f, 1f, 20f).inclina, 1e-4f);
            Assert.AreEqual(Pistaccio.Pose(e, 0f, 1f, 99f).inclina, Pistaccio.Pose(e, 0f, 1f, Pistaccio.AgachaMax).inclina, 1e-4f);
            Pistaccio.Forzar(ref e, Reaccion.Susto);
            for (float t = 0; t < e.dura; t += 0.03f) { e.t = t; Assert.LessOrEqual(Pistaccio.Pose(e, 0f, 1f, Pistaccio.AgachaMax).inclina, Pistaccio.InclinaTope); }
            Pistaccio.Forzar(ref e, Reaccion.Dormido); e.t = 3f;
            Assert.AreEqual(3f, Pistaccio.Pose(e, 0f, 1f, 20f).inclina, 1e-3f, "dormido no mira a nadie");
        }

        // ---------- prioridades ----------
        [Test]
        public void El_susto_le_gana_al_festejo_y_el_festejo_al_saludo()
        {
            Assert.Greater(Pistaccio.Prioridad(Reaccion.Susto), Pistaccio.Prioridad(Reaccion.Contento));
            Assert.Greater(Pistaccio.Prioridad(Reaccion.Contento), Pistaccio.Prioridad(Reaccion.Habla));
            Assert.Greater(Pistaccio.Prioridad(Reaccion.Habla), Pistaccio.Prioridad(Reaccion.Dormido));
            Assert.Greater(Pistaccio.Prioridad(Reaccion.Dormido), Pistaccio.Prioridad(Reaccion.Nada));
        }

        [Test]
        public void Cada_reaccion_dura_lo_suyo_y_dormido_no_termina_solo()
        {
            Assert.AreEqual(Pistaccio.DuraHabla, Pistaccio.Dura(Reaccion.Habla, 0.5f), 1e-4f);
            Assert.AreEqual(Pistaccio.DuraSusto, Pistaccio.Dura(Reaccion.Susto, 0.5f), 1e-4f);
            Assert.AreEqual(Pistaccio.DuraContento, Pistaccio.Dura(Reaccion.Contento, 0f), 1e-4f);
            Assert.AreEqual(Pistaccio.DuraContento + Pistaccio.DuraContentoMas, Pistaccio.Dura(Reaccion.Contento, 3f), 1e-4f, "la fuerza se recorta a 1");
            Assert.IsTrue(float.IsPositiveInfinity(Pistaccio.Dura(Reaccion.Dormido, 0f)));
            Assert.AreEqual(0f, Pistaccio.Dura(Reaccion.Nada, 1f));
        }

        [Test]
        public void Un_susto_corta_el_festejo()
        {
            var e = Tranquilo();
            Assert.IsTrue(Pistaccio.Pedir(ref e, Reaccion.Contento, 0.5f));
            Pistaccio.Tick(ref e, Cerca, 0.3f);
            Assert.IsTrue(Pistaccio.Pedir(ref e, Reaccion.Susto, 0.8f));
            Assert.AreEqual(Reaccion.Susto, e.reaccion);
            Assert.AreEqual(0f, e.t);
            Assert.AreEqual(0.8f, e.fuerza, 1e-4f);
        }

        [Test]
        public void Asustado_no_festeja_ni_saluda()
        {
            var e = Tranquilo();
            Pistaccio.Pedir(ref e, Reaccion.Susto, 1f);
            Pistaccio.Tick(ref e, Cerca, 0.3f);
            int veces = e.veces;
            Assert.IsFalse(Pistaccio.Pedir(ref e, Reaccion.Contento, 1f));
            Assert.IsFalse(Pistaccio.Pedir(ref e, Reaccion.Habla, 1f));
            Assert.AreEqual(Reaccion.Susto, e.reaccion);
            Assert.AreEqual(veces, e.veces);
        }

        [Test]
        public void No_se_le_pide_nada_ni_dormirse()
        {
            var e = Tranquilo();
            Assert.IsFalse(Pistaccio.Pedir(ref e, Reaccion.Nada, 1f));
            Assert.IsFalse(Pistaccio.Pedir(ref e, Reaccion.Dormido, 1f), "dormirse es cosa del tiempo, no de un evento");
            Assert.AreEqual(Reaccion.Nada, e.reaccion);
        }

        [Test]
        public void La_misma_reaccion_no_arranca_dos_veces_en_dos_segundos()
        {
            var e = Tranquilo();
            Assert.IsTrue(Pistaccio.Pedir(ref e, Reaccion.Susto, 0.7f));
            Pasa(ref e, Cerca, Pistaccio.NoRepite - 0.2f);
            int veces = e.veces;
            Assert.IsFalse(Pistaccio.Pedir(ref e, Reaccion.Susto, 0.7f), "todavía no pasaron los dos segundos");
            Assert.AreEqual(veces, e.veces);
            Pasa(ref e, Cerca, 0.4f);
            Assert.IsTrue(Pistaccio.Pedir(ref e, Reaccion.Susto, 0.7f));
            Assert.AreEqual(veces + 1, e.veces);
        }

        [Test]
        public void Tampoco_repite_aunque_la_anterior_ya_haya_terminado()
        {
            // el saludo dura 1,5 s: a los 1,7 ya terminó, pero todavía no pasaron los 2 s
            var e = Tranquilo();
            Assert.IsTrue(Pistaccio.Pedir(ref e, Reaccion.Habla, 0.5f));
            Pasa(ref e, Cerca, 1.7f);
            Assert.AreEqual(Reaccion.Nada, e.reaccion);
            Assert.IsFalse(Pistaccio.Pedir(ref e, Reaccion.Habla, 0.5f));
        }

        [Test]
        public void Un_festejo_mas_grande_agranda_el_que_esta_sin_volver_a_empezar()
        {
            var e = Tranquilo();
            Assert.IsTrue(Pistaccio.Pedir(ref e, Reaccion.Contento, 0.3f));
            Pistaccio.Tick(ref e, Cerca, 0.4f);
            int veces = e.veces; float dura = e.dura, t = e.t;
            Assert.IsFalse(Pistaccio.Pedir(ref e, Reaccion.Contento, 0.9f));
            Assert.AreEqual(veces, e.veces, "no vuelve a empezar");
            Assert.AreEqual(t, e.t, 1e-5f);
            Assert.AreEqual(0.9f, e.fuerza, 1e-4f);
            Assert.Greater(e.dura, dura, "y dura más");
            // uno más chico no lo achica
            Assert.IsFalse(Pistaccio.Pedir(ref e, Reaccion.Contento, 0.2f));
            Assert.AreEqual(0.9f, e.fuerza, 1e-4f);
        }

        [Test]
        public void La_fuerza_se_recorta_entre_cero_y_uno()
        {
            var e = Tranquilo();
            Pistaccio.Pedir(ref e, Reaccion.Susto, 7f);
            Assert.AreEqual(1f, e.fuerza);
            var f = Tranquilo();
            Pistaccio.Pedir(ref f, Reaccion.Susto, -3f);
            Assert.AreEqual(0f, f.fuerza);
        }

        [Test]
        public void Ocupado_es_estar_en_medio_de_algo()
        {
            var e = Tranquilo();
            Assert.IsFalse(Pistaccio.Ocupado(e));
            Pistaccio.Pedir(ref e, Reaccion.Habla, 0.5f);
            Assert.IsTrue(Pistaccio.Ocupado(e));
            Pistaccio.Forzar(ref e, Reaccion.Dormido);
            Assert.IsTrue(Pistaccio.Ocupado(e), "dormido es lo que hace hasta que lo despierten");
        }

        // ---------- el admin ----------
        [Test]
        public void El_admin_arranca_la_que_sea_sin_esperas()
        {
            var e = Tranquilo();
            Pistaccio.Pedir(ref e, Reaccion.Susto, 1f);
            Pistaccio.Forzar(ref e, Reaccion.Habla);
            Assert.AreEqual(Reaccion.Habla, e.reaccion, "aunque esté asustado");
            Pistaccio.Forzar(ref e, Reaccion.Habla);
            Assert.AreEqual(0f, e.t, "y aunque la acabe de hacer");
            Pistaccio.Forzar(ref e, Reaccion.Contento, 5f);
            Assert.AreEqual(1f, e.fuerza);
            Pistaccio.Forzar(ref e, Reaccion.Dormido);
            Assert.AreEqual(Reaccion.Dormido, e.reaccion);
            Assert.GreaterOrEqual(e.lejos, Pistaccio.DuermeTras);
            int veces = e.veces;
            Pistaccio.Forzar(ref e, Reaccion.Nada);
            Assert.AreEqual(Reaccion.Nada, e.reaccion);
            Assert.AreEqual(veces + 1, e.veces, "la vista se entera del cambio");
            Assert.IsFalse(e.despierta);
        }

        // ---------- la carga ----------
        [Test]
        public void El_festejo_crece_con_la_carga()
        {
            Assert.AreEqual(Pistaccio.FuerzaMin, Pistaccio.FuerzaCarga(1), 1e-4f);
            Assert.AreEqual(Pistaccio.FuerzaMin, Pistaccio.FuerzaCarga(0), 1e-4f);
            Assert.AreEqual(1f, Pistaccio.FuerzaCarga(Pistaccio.CargaGrande), 1e-4f);
            Assert.AreEqual(1f, Pistaccio.FuerzaCarga(Pistaccio.CargaGrande * 20), 1e-4f);
            float antes = 0;
            foreach (int n in new[] { 1, 5, 25, 100, 500 })
            {
                float f = Pistaccio.FuerzaCarga(n);
                Assert.Greater(f, antes, $"con {n}");
                antes = f;
            }
            Assert.Greater(Pistaccio.Dura(Reaccion.Contento, Pistaccio.FuerzaCarga(500)), Pistaccio.Dura(Reaccion.Contento, Pistaccio.FuerzaCarga(1)));
        }

        [Test]
        public void Una_carga_a_la_tolva_lo_pone_contento()
        {
            var e = Tranquilo();
            Assert.IsFalse(Pistaccio.Carga(ref e, 0));
            Assert.IsFalse(Pistaccio.Carga(ref e, -4));
            Assert.AreEqual(Reaccion.Nada, e.reaccion);
            Assert.IsTrue(Pistaccio.Carga(ref e, 1));
            Assert.AreEqual(Reaccion.Contento, e.reaccion);
            Assert.AreEqual(Pistaccio.FuerzaMin, e.fuerza, 1e-4f);
        }

        [Test]
        public void Los_bultos_seguidos_se_suman_en_un_festejo_mas_grande()
        {
            var e = Tranquilo();
            Assert.IsTrue(Pistaccio.Carga(ref e, 25));
            float primera = e.fuerza; int veces = e.veces;
            for (int i = 0; i < 6; i++) { Pistaccio.Tick(ref e, Cerca, 0.15f); Pistaccio.Carga(ref e, 25); }
            Assert.Greater(e.fuerza, primera + 0.15f);
            Assert.AreEqual(veces, e.veces, "un solo festejo que crece, no siete");
            Assert.AreEqual(Reaccion.Contento, e.reaccion);
        }

        [Test]
        public void La_cuenta_de_la_carga_se_le_va()
        {
            var e = Tranquilo();
            Pistaccio.Carga(ref e, 300);
            Pasa(ref e, Cerca, 1f);
            Assert.Less(e.carga, 300f);
            Assert.Greater(e.carga, 100f);
            Pasa(ref e, Cerca, 40f);
            Assert.AreEqual(0f, e.carga);
            Assert.IsTrue(Pistaccio.Carga(ref e, 1));
            Assert.AreEqual(Pistaccio.FuerzaMin, e.fuerza, 1e-4f, "un cogollo suelto, festejo chico");
        }

        // ---------- el tiempo: saludar, dormirse, despertarse ----------
        [Test]
        public void Sin_tiempo_no_pasa_nada()
        {
            var e = Pistaccio.Nuevo();
            var copia = e;
            Assert.AreEqual(Reaccion.Nada, Pistaccio.Tick(ref e, Cerca, 0f));
            Assert.AreEqual(Reaccion.Nada, Pistaccio.Tick(ref e, Cerca, -1f));
            Assert.AreEqual(copia.lejos, e.lejos);
            Assert.AreEqual(copia.cerca, e.cerca);
        }

        [Test]
        public void La_primera_vez_que_pasas_te_saluda()
        {
            var e = Pistaccio.Nuevo();
            Assert.AreEqual(Reaccion.Habla, Pistaccio.Tick(ref e, Cerca, 0.02f));
            Assert.AreEqual(Reaccion.Habla, e.reaccion);
            Assert.IsFalse(e.despierta);
            Assert.AreEqual(Reaccion.Nada, Pasa(ref e, Cerca, Pistaccio.DuraHabla + 0.2f));
            Assert.AreEqual(Reaccion.Nada, e.reaccion, "el saludo termina solo");
        }

        [Test]
        public void Si_volves_enseguida_no_te_saluda_de_nuevo()
        {
            var e = Tranquilo();
            Assert.AreEqual(Reaccion.Nada, Pasa(ref e, new PistaMundo { distancia = 12f }, Pistaccio.SaludaTras - 3f));
            Assert.AreEqual(Reaccion.Nada, Pasa(ref e, Cerca, 1f));
            // y después de un rato largo, sí
            Assert.AreEqual(Reaccion.Nada, Pasa(ref e, new PistaMundo { distancia = 12f }, Pistaccio.SaludaTras + 1f));
            Assert.AreEqual(Reaccion.Habla, Pasa(ref e, Cerca, 0.3f));
        }

        [Test]
        public void El_borde_de_cerca_no_titila()
        {
            var e = Tranquilo();
            Pistaccio.Tick(ref e, new PistaMundo { distancia = (Pistaccio.Cerca + Pistaccio.SeAleja) * 0.5f }, 0.1f);
            Assert.IsTrue(e.cerca, "ya estabas cerca: hasta SeAleja lo seguís estando");
            Pistaccio.Tick(ref e, new PistaMundo { distancia = Pistaccio.SeAleja + 0.2f }, 0.1f);
            Assert.IsFalse(e.cerca);
            Pistaccio.Tick(ref e, new PistaMundo { distancia = (Pistaccio.Cerca + Pistaccio.SeAleja) * 0.5f }, 0.1f);
            Assert.IsFalse(e.cerca, "y para volver a estarlo hay que entrar hasta Cerca");
            Assert.Less(Pistaccio.Cerca, Pistaccio.SeAleja);
            Assert.Less(Pistaccio.SeAleja, Pistaccio.Atento);
        }

        [Test]
        public void Si_hace_rato_que_no_pasas_se_duerme()
        {
            var e = Tranquilo();
            Assert.AreEqual(Reaccion.Nada, Pasa(ref e, Lejos, Pistaccio.DuermeTras - 1f));
            Assert.AreEqual(Reaccion.Nada, e.reaccion);
            Assert.AreEqual(Reaccion.Dormido, Pasa(ref e, Lejos, 2f));
            Assert.AreEqual(Reaccion.Dormido, e.reaccion);
            Assert.AreEqual(Reaccion.Nada, Pasa(ref e, Lejos, 120f), "y sigue durmiendo");
            Assert.AreEqual(Reaccion.Dormido, e.reaccion);
        }

        [Test]
        public void Con_vos_en_la_cueva_se_duerme_enseguida()
        {
            var e = Tranquilo();
            Assert.AreEqual(Reaccion.Nada, Pasa(ref e, AbajoDeTodo, Pistaccio.DuermeAbajo - 1f));
            Assert.IsFalse(e.cerca, "abajo no cuenta como cerca aunque estés justo debajo");
            Assert.AreEqual(Reaccion.Dormido, Pasa(ref e, AbajoDeTodo, 2f));
            Assert.Less(Pistaccio.DuermeAbajo, Pistaccio.DuermeTras);
        }

        [Test]
        public void Se_despierta_cuando_te_acercas_y_te_saluda()
        {
            var e = Tranquilo();
            Pasa(ref e, Lejos, Pistaccio.DuermeTras + 5f);
            Assert.AreEqual(Reaccion.Dormido, e.reaccion);
            Assert.AreEqual(Reaccion.Nada, Pistaccio.Tick(ref e, new PistaMundo { distancia = Pistaccio.Cerca + 1f }, 0.1f), "todavía no llegaste");
            Assert.AreEqual(Reaccion.Habla, Pistaccio.Tick(ref e, Cerca, 0.1f));
            Assert.AreEqual(Reaccion.Habla, e.reaccion);
            Assert.IsTrue(e.despierta, "abre los ojos de a poco");
            Pasa(ref e, Cerca, Pistaccio.DuraHabla + 0.2f);
            Assert.AreEqual(Reaccion.Nada, e.reaccion);
            Assert.IsFalse(e.despierta);
        }

        [Test]
        public void Un_susto_lo_despierta()
        {
            var e = Tranquilo();
            Pasa(ref e, Lejos, Pistaccio.DuermeTras + 5f);
            Assert.IsTrue(Pistaccio.Pedir(ref e, Reaccion.Susto, 0.8f));
            Assert.AreEqual(Reaccion.Susto, e.reaccion);
            Assert.IsTrue(e.despierta);
            // se le pasa el susto y, como seguís lejos, al rato se vuelve a dormir (no en el acto)
            Pasa(ref e, Lejos, Pistaccio.DuraSusto + 0.3f);
            Assert.AreEqual(Reaccion.Nada, e.reaccion, "queda desvelado un rato");
            Assert.AreEqual(Reaccion.Dormido, Pasa(ref e, Lejos, Pistaccio.Desvelo));
            Assert.AreEqual(Reaccion.Dormido, e.reaccion, "seguís lejos: se duerme otra vez");
        }

        [Test]
        public void Dormido_por_el_admin_con_vos_al_lado_sigue_durmiendo()
        {
            var e = Tranquilo();
            Pistaccio.Forzar(ref e, Reaccion.Dormido);
            Assert.AreEqual(Reaccion.Nada, Pasa(ref e, Cerca, 6f));
            Assert.AreEqual(Reaccion.Dormido, e.reaccion);
            // te vas y volvés: ahí sí se despierta
            Pasa(ref e, Lejos, 1f);
            Assert.AreEqual(Reaccion.Habla, Pasa(ref e, Cerca, 0.2f));
            Assert.IsTrue(e.despierta);
        }

        [Test]
        public void Con_vos_al_lado_no_se_duerme()
        {
            var e = Tranquilo();
            Assert.AreEqual(Reaccion.Nada, Pasa(ref e, Cerca, Pistaccio.DuermeTras * 3f, 0.5f));
            Assert.AreEqual(Reaccion.Nada, e.reaccion);
            Assert.AreEqual(0f, e.lejos);
        }

        // ---------- hacia dónde mira ----------
        [Test]
        public void Te_sigue_con_el_cuerpo_hasta_donde_le_da()
        {
            Assert.AreEqual(30f, Pistaccio.Giro(0f, 30f, true, 5f), 0.01f);
            Assert.AreEqual(Pistaccio.GiroMax, Pistaccio.Giro(0f, 170f, true, 5f), 0.01f);
            Assert.AreEqual(-Pistaccio.GiroMax, Pistaccio.Giro(0f, -170f, true, 5f), 0.01f);
            Assert.AreEqual(-40f, Pistaccio.Giro(0f, 320f, true, 5f), 0.01f, "por el lado corto");
            float poco = Pistaccio.Giro(0f, 60f, true, 0.05f);
            Assert.Greater(poco, 0f); Assert.Less(poco, 30f, "gira de a poco, no de golpe");
            Assert.AreEqual(20f, Pistaccio.Giro(20f, 60f, true, 0f), 1e-4f);
            Assert.AreEqual(20f, Pistaccio.Giro(20f, 60f, true, -1f), 1e-4f);
        }

        [Test]
        public void Solo_o_dormido_vuelve_al_frente()
        {
            Assert.AreEqual(0f, Pistaccio.Giro(50f, 60f, false, 5f), 0.01f);
            var e = Tranquilo();
            Assert.IsTrue(Pistaccio.TeSigue(e, Cerca));
            Assert.IsTrue(Pistaccio.TeSigue(e, new PistaMundo { distancia = Pistaccio.Atento - 0.5f }), "te sigue desde antes de tenerte al lado");
            Assert.IsFalse(Pistaccio.TeSigue(e, new PistaMundo { distancia = Pistaccio.Atento + 0.5f }));
            Assert.IsFalse(Pistaccio.TeSigue(e, AbajoDeTodo));
            Pistaccio.Forzar(ref e, Reaccion.Dormido);
            Assert.IsFalse(Pistaccio.TeSigue(e, Cerca));
        }

        [Test]
        public void Si_el_cuerpo_no_llega_te_mira_de_costado()
        {
            Assert.AreEqual(0f, Pistaccio.OjosAlCostado(30f, 30f, true), 1e-6f);
            Assert.AreEqual(Pistaccio.OjoCorre, Pistaccio.OjosAlCostado(Pistaccio.GiroMax, Pistaccio.GiroMax + Pistaccio.OjoDesde, true), 1e-6f);
            Assert.AreEqual(Pistaccio.OjoCorre, Pistaccio.OjosAlCostado(Pistaccio.GiroMax, 170f, true), 1e-6f, "hasta el tope");
            Assert.AreEqual(-Pistaccio.OjoCorre, Pistaccio.OjosAlCostado(-Pistaccio.GiroMax, -170f, true), 1e-6f);
            Assert.AreEqual(0f, Pistaccio.OjosAlCostado(0f, 170f, false));
        }

        // ---------- el parpadeo ----------
        [Test]
        public void Parpadea_una_vez_por_ciclo_y_casi_siempre_tiene_los_ojos_abiertos()
        {
            Assert.AreEqual(0f, Pistaccio.Parpadeo(-1f));
            for (int ciclo = 0; ciclo < 6; ciclo++)
            {
                float max = 0; int cerrados = 0, pasos = 0;
                for (float t = 0; t < Pistaccio.CadaParpadeo; t += 0.005f, pasos++)
                {
                    float p = Pistaccio.Parpadeo(ciclo * Pistaccio.CadaParpadeo + t);
                    Assert.GreaterOrEqual(p, 0f); Assert.LessOrEqual(p, 1f);
                    if (p > 0) cerrados++;
                    max = Mathf.Max(max, p);
                }
                Assert.Greater(max, 0.95f, $"en el ciclo {ciclo} llega a cerrarlos");
                Assert.Less(cerrados, pasos * 0.08f, "un parpadeo corto");
            }
        }

        static float RelojConParpadeo()
        {
            float mejor = 0, cuando = 0;
            for (float t = 0; t < Pistaccio.CadaParpadeo; t += 0.004f) { float p = Pistaccio.Parpadeo(t); if (p > mejor) { mejor = p; cuando = t; } }
            Assert.Greater(mejor, 0.95f);
            return cuando;
        }

        // ---------- la pose ----------
        [Test]
        public void Quieto_igual_esta_vivo()
        {
            var e = Tranquilo();
            var a = Pistaccio.Pose(e, 0f, 0f);
            Assert.AreEqual(1f, a.ojo); Assert.AreEqual(1f, a.fruto);
            Assert.AreEqual(0f, a.parpado, "los párpados escondidos");
            Assert.AreEqual(0f, a.sube);
            // respira y balancea la hoja: la pose cambia con el reloj aunque no pase nada
            float altoMin = 9, altoMax = -9, hojaMin = 999, hojaMax = -999;
            for (float t = 0; t < 12f; t += 0.05f)
            {
                var p = Pistaccio.Pose(e, t, 0f);
                altoMin = Mathf.Min(altoMin, p.alto); altoMax = Mathf.Max(altoMax, p.alto);
                hojaMin = Mathf.Min(hojaMin, p.hojaZ); hojaMax = Mathf.Max(hojaMax, p.hojaZ);
                Assert.Less(Mathf.Abs(p.boca), 5f, "en reposo la boca casi cerrada");
            }
            Assert.Greater(altoMax - altoMin, 0.02f, "respira");
            Assert.Less(altoMax - altoMin, 0.06f, "sin exagerar");
            Assert.Greater(hojaMax - hojaMin, 10f, "balancea la hoja");
        }

        [Test]
        public void Cuando_te_tiene_cerca_se_inclina_hacia_vos()
        {
            var e = Tranquilo();
            Assert.Greater(Pistaccio.Pose(e, 0f, 1f).inclina, Pistaccio.Pose(e, 0f, 0f).inclina + 3f);
            Assert.AreEqual(Pistaccio.Pose(e, 0f, 1f).inclina, Pistaccio.Pose(e, 0f, 9f).inclina, 1e-4f, "atento se recorta a 1");
        }

        [Test]
        public void Quieto_tambien_parpadea()
        {
            var e = Tranquilo();
            var p = Pistaccio.Pose(e, RelojConParpadeo(), 0f);
            Assert.Greater(p.parpado, 100f, "el párpado baja casi hasta dormido");
        }

        [Test]
        public void Hablando_abre_y_cierra_la_boca_por_silabas()
        {
            var e = Tranquilo();
            Pistaccio.Forzar(ref e, Reaccion.Habla);
            e.t = 0.5f / Pistaccio.Silabas;                       // el pico de la primera sílaba
            var abierta = Pistaccio.Pose(e, 0f, 1f);
            Assert.AreEqual(Pistaccio.BocaHabla, abierta.boca, 0.1f, "el ángulo de la lámina");
            Assert.Less(abierta.frutoX, -3f, "asoma la lengua");
            e.t = 1f / Pistaccio.Silabas;                         // entre sílaba y sílaba
            var entre = Pistaccio.Pose(e, 0f, 1f);
            Assert.Less(entre.boca, abierta.boca * 0.5f);
            Assert.Greater(entre.boca, 0f, "sin cerrarla del todo");
            Assert.AreEqual(abierta.inclina, entre.inclina, 0.01f, "no cabecea con cada sílaba");
            e.t = e.dura;                                         // al final la cierra
            Assert.AreEqual(0f, Pistaccio.Pose(e, 0f, 1f).boca, 0.01f);
        }

        [Test]
        public void Contento_salta_con_los_ojos_achinados()
        {
            var e = Tranquilo();
            Pistaccio.Forzar(ref e, Reaccion.Contento, 1f);
            e.t = 0.2f;
            var p = Pistaccio.Pose(e, RelojConParpadeo(), 1f);
            Assert.AreEqual(Pistaccio.ParpadoContento, p.parpado, 0.5f, "los ojos de contento (y no parpadea encima)");
            Assert.That(-p.parpado, Is.InRange(105f, 125f), "de abajo se tiene que ver medio ojo: más tapa todo, menos no achina");
            Assert.Greater(p.sube, 0.1f, "está en el aire");
            Assert.Greater(p.alto, 1.02f, "y estirado");
            Assert.Greater(p.boca, Pistaccio.BocaContento - 0.5f);
            Assert.Less(p.frutoX, -3f);
            // en el piso se aplasta
            e.t = 0.34f;
            var piso = Pistaccio.Pose(e, 0f, 1f);
            Assert.Less(piso.sube, 0.01f);
            Assert.Less(piso.alto, 1f);
            Assert.Greater(piso.ancho, 1f);
            // al final vuelve
            e.t = e.dura;
            var fin = Pistaccio.Pose(e, 0f, 1f);
            Assert.AreEqual(0f, fin.sube, 1e-4f);
            Assert.AreEqual(0f, fin.parpado, 0.01f);
        }

        [Test]
        public void Con_mas_carga_salta_mas_alto()
        {
            float Max(float fuerza)
            {
                var e = Tranquilo();
                Pistaccio.Forzar(ref e, Reaccion.Contento, fuerza);
                float max = 0;
                for (float t = 0; t < e.dura; t += 0.01f) { e.t = t; max = Mathf.Max(max, Pistaccio.Pose(e, 0f, 1f).sube); }
                return max;
            }
            float chico = Max(Pistaccio.FuerzaMin), grande = Max(1f);
            Assert.Greater(chico, 0.04f, "hasta el chico se ve");
            Assert.Greater(grande, chico * 1.8f);
            Assert.Less(grande, 0.25f, "sin salirse del posadero");
        }

        [Test]
        public void Asustado_abre_los_ojos_y_la_boca_y_se_le_para_la_hoja()
        {
            var e = Tranquilo();
            Pistaccio.Forzar(ref e, Reaccion.Susto);
            e.t = 0.2f;
            var p = Pistaccio.Pose(e, RelojConParpadeo(), 1f);
            Assert.AreEqual(1.25f, p.ojo, 0.01f, "los ojos de la lámina");
            Assert.AreEqual(0f, p.parpado, 0.01f, "no parpadea asustado");
            Assert.Greater(p.boca, 20f); Assert.LessOrEqual(p.boca, Pistaccio.BocaSusto + 0.01f);
            Assert.AreEqual(28f, p.hojaX, 3f);
            Assert.AreEqual(0.88f, p.fruto, 0.01f, "la lengua se esconde");
            Assert.AreEqual(16f, p.pieAbre, 0.1f);
            Assert.Greater(p.sube, 0.03f, "el brinco");
            Assert.LessOrEqual(p.mandibula, Pistaccio.MandibulaTope);
            // se le pasa
            e.t = e.dura;
            var fin = Pistaccio.Pose(e, 0f, 1f);
            Assert.AreEqual(1f, fin.ojo, 0.01f);
            Assert.AreEqual(0f, fin.boca, 0.05f);
            Assert.AreEqual(0f, fin.sube, 1e-4f);
        }

        [Test]
        public void Dormido_cierra_la_boca_baja_los_parpados_y_deja_caer_la_hoja()
        {
            var e = Tranquilo();
            Pistaccio.Forzar(ref e, Reaccion.Dormido);
            e.t = 3f;
            var p = Pistaccio.Pose(e, RelojConParpadeo(), 1f);
            Assert.AreEqual(Pistaccio.ParpadoDormido, p.parpado, 0.01f);
            Assert.AreEqual(Pistaccio.BocaCerrada, p.boca, 0.01f);
            Assert.AreEqual(74f, p.hojaZ, 2.5f, "la hoja caída de la lámina");
            Assert.Less(p.alto, 0.99f, "un poco aplastado");
            Assert.Greater(p.ancho, 1.01f);
            Assert.AreEqual(0f, p.sube);
            Assert.AreEqual(0f, p.mandibula, "con la boca cerrada no baja la mandíbula");
            // respira hondo: el alto cambia con el reloj
            float min = 9, max = -9;
            for (float t = 0; t < 8f; t += 0.05f) { float a = Pistaccio.Pose(e, t, 0f).alto; min = Mathf.Min(min, a); max = Mathf.Max(max, a); }
            Assert.Greater(max - min, 0.03f);
            // se va durmiendo: al principio los párpados van por la mitad
            e.t = 0.6f;
            float medio = Pistaccio.Pose(e, 0f, 0f).parpado;
            Assert.Greater(medio, Pistaccio.ParpadoAsoma); Assert.Less(medio, Pistaccio.ParpadoDormido);
        }

        [Test]
        public void Recien_despierto_abre_los_ojos_de_a_poco()
        {
            var e = Tranquilo();
            Pasa(ref e, Lejos, Pistaccio.DuermeTras + 5f);
            Pistaccio.Tick(ref e, Cerca, 0.01f);
            Assert.IsTrue(e.despierta);
            e.t = 0f;
            Assert.AreEqual(Pistaccio.ParpadoDormido, Pistaccio.Pose(e, 0f, 1f).parpado, 0.01f, "arranca con los ojos cerrados");
            e.t = Pistaccio.Despereza * 0.5f;
            float medio = Pistaccio.Pose(e, RelojConParpadeo(), 1f).parpado;
            Assert.Greater(medio, Pistaccio.ParpadoAsoma); Assert.Less(medio, Pistaccio.ParpadoDormido);
            e.t = Pistaccio.Despereza + 0.01f;
            Assert.AreEqual(0f, Pistaccio.Pose(e, 0f, 1f).parpado, 0.01f, "ya los abrió");
            // del susto los abre de golpe
            var s = Tranquilo();
            Pistaccio.Forzar(ref s, Reaccion.Dormido);
            Pistaccio.Pedir(ref s, Reaccion.Susto, 1f);
            s.t = 0.13f;
            Assert.AreEqual(0f, Pistaccio.Pose(s, 0f, 1f).parpado, 0.01f);
            // y si lo despierta un festejo, van los ojos de contento
            var c = Tranquilo();
            Pistaccio.Forzar(ref c, Reaccion.Dormido);
            Pistaccio.Pedir(ref c, Reaccion.Contento, 1f);
            c.t = 0.2f;
            Assert.AreEqual(Pistaccio.ParpadoContento, Pistaccio.Pose(c, 0f, 1f).parpado, 0.5f);
        }

        [Test]
        public void Con_la_boca_abierta_no_se_le_pierde_la_cara()
        {
            // los ojos van en la cáscara de arriba: lo que abre la boca menos lo que se inclina el cuerpo es lo que
            // quedan mirando al cielo. Parado a la altura de tus ojos, más de 18° y ya no le ves la cara.
            foreach (var r in new[] { Reaccion.Habla, Reaccion.Contento, Reaccion.Susto })
            {
                var e = Tranquilo();
                Pistaccio.Forzar(ref e, r, 1f);
                for (float t = 0.2f; t < e.dura; t += 0.02f)
                {
                    e.t = t;
                    var p = Pistaccio.Pose(e, 0f, 1f);
                    Assert.Less(p.boca - p.inclina, 18f, $"{r} a los {t:0.00} s");
                    Assert.LessOrEqual(p.boca, Pistaccio.BocaTope);
                    Assert.LessOrEqual(p.mandibula, Pistaccio.MandibulaTope + 1e-4f);
                }
            }
        }

        [Test]
        public void El_pase_entre_poses_mezcla_todos_los_numeros()
        {
            var campos = typeof(PistaPose).GetFields();
            Assert.Greater(campos.Length, 15);
            object a = new PistaPose(), b = new PistaPose();
            for (int i = 0; i < campos.Length; i++) { campos[i].SetValue(a, (float)-i); campos[i].SetValue(b, (float)(i + 2)); }
            PistaPose pa = (PistaPose)a, pb = (PistaPose)b;
            object medio = PistaPose.Lerp(pa, pb, 0.5f), cero = PistaPose.Lerp(pa, pb, 0f), uno = PistaPose.Lerp(pa, pb, 1f);
            for (int i = 0; i < campos.Length; i++)
            {
                Assert.AreEqual(1f, (float)campos[i].GetValue(medio), 1e-4f, campos[i].Name);
                Assert.AreEqual((float)-i, (float)campos[i].GetValue(cero), 1e-4f, campos[i].Name);
                Assert.AreEqual((float)(i + 2), (float)campos[i].GetValue(uno), 1e-4f, campos[i].Name);
            }
        }

        // ---------- las señales ----------
        [Test]
        public void El_signo_del_susto_salta_y_se_va()
        {
            var e = Tranquilo();
            Assert.AreEqual(0f, Pistaccio.SenalSusto(e));
            Pistaccio.Forzar(ref e, Reaccion.Susto);
            Assert.AreEqual(0f, Pistaccio.SenalSusto(e), 1e-4f, "arranca de cero");
            e.t = 0.1f; Assert.Greater(Pistaccio.SenalSusto(e), 0.8f, "aparece de golpe");
            e.t = 0.5f; Assert.AreEqual(1f, Pistaccio.SenalSusto(e), 0.1f);
            e.t = Pistaccio.SenalDura; Assert.AreEqual(0f, Pistaccio.SenalSusto(e));
            Assert.Less(Pistaccio.SenalDura, Pistaccio.DuraSusto);
            Pistaccio.Forzar(ref e, Reaccion.Contento);
            e.t = 0.3f; Assert.AreEqual(0f, Pistaccio.SenalSusto(e));
        }

        [Test]
        public void Las_zetas_suben_de_a_una_mientras_duerme()
        {
            var e = Tranquilo();
            Pistaccio.Zeta(e, 0, out float sube, out float tam);
            Assert.AreEqual(0f, tam, "despierto no hay zetas");
            Pistaccio.Forzar(ref e, Reaccion.Dormido);
            e.t = 0.5f;
            for (int i = 0; i < Pistaccio.Zetas; i++) { Pistaccio.Zeta(e, i, out _, out tam); Assert.AreEqual(0f, tam, "todavía está cerrando los ojos"); }
            e.t = 1.2f + Pistaccio.ZetaCada * 0.5f;
            Pistaccio.Zeta(e, 0, out sube, out tam);
            Assert.AreEqual(0.5f, sube, 0.01f); Assert.Greater(tam, 0.7f);
            Pistaccio.Zeta(e, 1, out float sube1, out float tam1);
            Assert.Greater(tam1, 0f); Assert.Less(sube1, sube, "la segunda viene atrás");
            Pistaccio.Zeta(e, 2, out _, out float tam2);
            Assert.AreEqual(0f, tam2, "la tercera todavía no salió");
            Pistaccio.Zeta(e, -1, out _, out tam); Assert.AreEqual(0f, tam);
            Pistaccio.Zeta(e, Pistaccio.Zetas, out _, out tam); Assert.AreEqual(0f, tam);
            // después de un rato largo siguen saliendo
            e.t = 300f; float alguna = 0;
            for (int i = 0; i < Pistaccio.Zetas; i++) { Pistaccio.Zeta(e, i, out sube, out tam); Assert.LessOrEqual(sube, 1f); alguna = Mathf.Max(alguna, tam); }
            Assert.Greater(alguna, 0.2f);
        }

        // ---------- el sonido y los textos ----------
        [Test]
        public void De_lejos_no_se_lo_oye()
        {
            Assert.AreEqual(1f, Pistaccio.Volumen(0f));
            Assert.AreEqual(1f, Pistaccio.Volumen(-3f));
            Assert.AreEqual(0.5f, Pistaccio.Volumen(Pistaccio.SeOyeHasta * 0.5f), 1e-4f);
            Assert.AreEqual(0f, Pistaccio.Volumen(Pistaccio.SeOyeHasta));
            Assert.AreEqual(0f, Pistaccio.Volumen(500f));
            Assert.Greater(Pistaccio.RoncaCada, 2f, "el ronquido no es una ametralladora");
        }

        [Test]
        public void Los_textos_del_admin_van_en_minuscula_y_son_distintos()
        {
            var nombres = new System.Collections.Generic.HashSet<string>();
            var estados = new System.Collections.Generic.HashSet<string>();
            foreach (Reaccion r in System.Enum.GetValues(typeof(Reaccion)))
            {
                string n = Pistaccio.Nombre(r);
                Assert.IsNotEmpty(n); Assert.AreNotEqual(n.ToUpperInvariant(), n, "sin mayúsculas sostenidas");
                Assert.IsTrue(nombres.Add(n), n);
                var e = Tranquilo();
                Pistaccio.Forzar(ref e, r);
                string s = Pistaccio.Estado(e);
                Assert.IsNotEmpty(s); Assert.AreNotEqual(s.ToUpperInvariant(), s);
                Assert.IsTrue(estados.Add(s), s);
            }
            var solo = Tranquilo();
            Pasa(ref solo, new PistaMundo { distancia = 12f }, 1f);
            Assert.IsTrue(estados.Add(Pistaccio.Estado(solo)), "quieto y solo dice otra cosa que quieto y mirándote");
        }
    }
}
