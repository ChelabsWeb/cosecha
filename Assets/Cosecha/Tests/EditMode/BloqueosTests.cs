using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // El club y el mostrador frenan a los cogollos sueltos: lo que entra sale por donde entró, y los tiros errados
    // de los empleados caen en pasto libre (24/12: se metían abajo del mostrador).
    public sealed class BloqueosTests
    {
        // Las mismas cajas que trae Game.budBlockers: el club atrás y el mostrador adelante, pegados.
        static readonly Bounds[] Cajas =
        {
            new Bounds(new Vector3(0, 1.75f, -12.4f), new Vector3(10.3f, 3.5f, 6.2f)),
            new Bounds(new Vector3(0, 0.54f, -8.45f), new Vector3(6.3f, 1.08f, 1.9f)),
        };
        const int Club = 0, Mostrador = 1;

        [Test]
        public void Lo_que_esta_afuera_no_se_toca()
        {
            var p = new Vector3(6, 0.3f, -5);
            Assert.AreEqual(Vector3.zero, Bloqueos.Sacar(Cajas, Mostrador, p + Vector3.forward, ref p));
            Assert.AreEqual(new Vector3(6, 0.3f, -5), p);
        }

        [Test]
        public void El_que_entra_de_frente_al_mostrador_queda_adelante()
        {
            // venía del campo (z mayor) y en un cuadro se metió un metro adentro
            Vector3 antes = new Vector3(1, 0.5f, -6.9f), p = new Vector3(1, 0.4f, -8.5f);
            var n = Bloqueos.Sacar(Cajas, Mostrador, antes, ref p);
            Assert.AreEqual(Vector3.forward, n);
            Assert.Greater(p.z, Cajas[Mostrador].max.z, "queda del lado del campo");
            Assert.Less(p.z, Cajas[Mostrador].max.z + 0.1f, "pegado al frente");
            Assert.AreEqual(1f, p.x, 1e-4f);
        }

        [Test]
        public void El_que_cae_de_arriba_queda_apoyado_en_el_mostrador()
        {
            Vector3 antes = new Vector3(0, 1.5f, -8.4f), p = new Vector3(0, 0.9f, -8.45f);
            var n = Bloqueos.Sacar(Cajas, Mostrador, antes, ref p);
            Assert.AreEqual(Vector3.up, n);
            Assert.Greater(p.y, Cajas[Mostrador].max.y);
            Assert.Less(p.y, Cajas[Mostrador].max.y + 0.1f);
        }

        [Test]
        public void El_que_entra_de_costado_sale_por_ese_costado()
        {
            Vector3 antes = new Vector3(4, 0.5f, -8.3f), p = new Vector3(2.6f, 0.4f, -8.4f);
            var n = Bloqueos.Sacar(Cajas, Mostrador, antes, ref p);
            Assert.AreEqual(Vector3.right, n);
            Assert.Greater(p.x, Cajas[Mostrador].max.x);
        }

        [Test]
        public void El_que_ya_estaba_adentro_sale_por_el_costado_libre_mas_cercano()
        {
            // abajo del mostrador, más cerca del fondo que del frente: el fondo da al club, así que sale por adelante
            Vector3 p = new Vector3(0, 0.2f, -9.2f);
            var n = Bloqueos.Sacar(Cajas, Mostrador, p, ref p);
            Assert.AreEqual(Vector3.forward, n);
            Assert.Greater(p.z, Cajas[Mostrador].max.z);
            for (int k = 0; k < Cajas.Length; k++) { var q = p; Assert.AreEqual(Vector3.zero, Bloqueos.Sacar(Cajas, k, q, ref q), "no queda adentro de la caja " + k); }
        }

        [Test]
        public void Un_cogollo_rapido_no_atraviesa_la_pared_del_club()
        {
            // de un cuadro al otro pasó del frente del club a tres metros adentro
            Vector3 antes = new Vector3(-3, 2.5f, -8.9f), p = new Vector3(-3, 2.3f, -12f);
            var n = Bloqueos.Sacar(Cajas, Club, antes, ref p);
            Assert.AreEqual(Vector3.forward, n);
            Assert.Greater(p.z, Cajas[Club].max.z);
        }

        [Test]
        public void Libre_mira_el_piso_con_margen()
        {
            Assert.IsFalse(Bloqueos.Libre(new Vector2(0, -8.4f), Cajas, 0), "abajo del mostrador");
            Assert.IsFalse(Bloqueos.Libre(new Vector2(3.5f, -8.4f), Cajas, 0.6f), "pegado al costado, dentro del margen");
            Assert.IsTrue(Bloqueos.Libre(new Vector2(3.5f, -8.4f), Cajas, 0.1f));
            Assert.IsTrue(Bloqueos.Libre(new Vector2(6.5f, -6f), Cajas, 0.6f));
            Assert.IsTrue(Bloqueos.Libre(new Vector2(0, 0), null, 1f));
        }

        [Test]
        public void Un_tiro_errado_nunca_cae_adentro_del_club_ni_abajo_del_mostrador()
        {
            var aro = new Vector2(4.4f, -7.8f);   // la tolva del club, pegada al mostrador
            int girados = 0;
            for (int i = 0; i < 200; i++)
                for (int j = 0; j < 5; j++)
                {
                    float ra = (i + 0.5f) / 200, rd = j / 4f;
                    var p = Peones.Errada(aro, ra, rd, Cajas);
                    Assert.IsTrue(Bloqueos.Libre(p, Cajas, Peones.ErraMargen - 1e-3f), $"cae en {p}");
                    float d = (p - aro).magnitude;
                    Assert.GreaterOrEqual(d, Peones.ErraCerca - 1e-3f); Assert.LessOrEqual(d, Peones.ErraLejos + 1e-3f);
                    float a = ra * Mathf.PI * 2;
                    if ((p - (aro + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d)).magnitude > 0.01f) girados++;
                }
            Assert.Greater(girados, 0, "algunos apuntaban al club y se corrieron");
        }

        [Test]
        public void Sin_nada_alrededor_el_errado_cae_donde_apuntaba()
        {
            var aro = new Vector2(0, 10);          // en el medio del campo: ni cajas ni borde cerca
            var p = Peones.Errada(aro, 0.25f, 0.5f, Cajas);
            Assert.AreEqual(0f, p.x, 1e-3f);
            Assert.AreEqual(10 + 3f, p.y, 1e-3f);
        }

        // ---------- el borde del mapa ----------
        // 24/12 (noche): la tolva del fondo queda a 2,5 m del borde invisible que frena al jugador. Lo que se pasaba de
        // largo, o un errado de un empleado, caía del otro lado y no se podía juntar. Ahora los cogollos rebotan en el borde.
        static readonly Vector2 C = GroundShape.Norte;   // la punta del norte: el borde es redondo de ahí para allá
        const float RB = GroundShape.BudLim;
        static float Dist(Vector3 p) => GroundShape.Radio(p.x, p.z);
        // Contra el borde de ese lado, donde lo que se pasa de largo pega.
        static readonly Vector2 JuntoAlBorde = new Vector2(0, C.y + RB - 1.7f);

        [Test]
        public void El_borde_de_los_cogollos_queda_adentro_del_tope_del_jugador()
        {
            Assert.Less(GroundShape.BudLim, GroundShape.PlayLim, "lo que rebota queda donde se puede pisar");
            Assert.Greater(GroundShape.BudLim, GroundShape.Radio(Tolvas.Fondo.x, Tolvas.Fondo.y) + 1.5f, "sin tapar la tolva del fondo");
        }

        [Test]
        public void Adentro_del_borde_no_se_toca()
        {
            Vector3 p = new Vector3(3, 1, 20), v = new Vector3(2, 1, 9);
            Assert.IsFalse(Bloqueos.Cerco(RB, new Vector3(3, 1, 19.8f), ref p, ref v, out float golpe));
            Assert.AreEqual(new Vector3(3, 1, 20), p); Assert.AreEqual(new Vector3(2, 1, 9), v); Assert.AreEqual(0f, golpe);
        }

        [Test]
        public void El_que_se_pasa_del_borde_vuelve_para_adentro()
        {
            Vector3 p = new Vector3(0, 1.2f, C.y + RB + 0.8f), v = new Vector3(4, 3, 6);
            Assert.IsTrue(Bloqueos.Cerco(RB, new Vector3(0, 1.2f, C.y + RB - 0.1f), ref p, ref v, out float golpe));
            Assert.LessOrEqual(Dist(p), RB, "queda del lado de adentro");
            Assert.Greater(Dist(p), RB - 0.1f, "pegado al borde");
            Assert.AreEqual(1.2f, p.y, 1e-5f, "la altura no cambia: el borde es una pared");
            Assert.AreEqual(6f, golpe, 1e-4f, "pegó con lo que traía hacia afuera");
            Assert.AreEqual(-6f * Bloqueos.ReboteCerco, v.z, 1e-4f, "vuelve más despacio");
            Assert.AreEqual(4f, v.x, 1e-4f, "de costado sigue igual");
            Assert.AreEqual(3f, v.y, 1e-4f);
        }

        // Lo que ya estaba afuera (salió de la boquilla con vos parado contra el borde, o lo soltaste ahí) no se
        // teletransporta al borde: si viene volviendo sigue; si se iba, se da vuelta donde está.
        // El costado del mapa es derecho: rebota igual en cualquier punto del camino, y de largo sigue.
        [Test]
        public void En_el_costado_largo_rebota_de_costado()
        {
            for (float z = GroundShape.PlayC.y; z <= C.y; z += 20f)
                foreach (float lado in new[] { -1f, 1f })
                {
                    Vector3 p = new Vector3(lado * (RB + 0.3f), 1, z), v = new Vector3(lado * 6, 0, 4);
                    Assert.IsTrue(Bloqueos.Cerco(RB, new Vector3(lado * (RB - 0.1f), 1, z - 0.1f), ref p, ref v, out float golpe));
                    Assert.AreEqual(6f, golpe, 1e-3f); Assert.AreEqual(4f, v.z, 1e-3f, "a lo largo no se frena");
                    Assert.AreEqual(z, p.z, 1e-3f); Assert.AreEqual(lado * (RB - Bloqueos.Piel), p.x, 1e-3f);
                }
        }

        [Test]
        public void El_que_ya_estaba_afuera_y_viene_volviendo_sigue_igual()
        {
            Vector3 antes = new Vector3(C.x - RB - 2.1f, 0.5f, C.y);
            Vector3 p = new Vector3(C.x - RB - 2f, 0.5f, C.y), v = new Vector3(5, 0, 1);   // afuera, yendo hacia el centro
            Assert.IsFalse(Bloqueos.Cerco(RB, antes, ref p, ref v, out float golpe));
            Assert.AreEqual(new Vector3(C.x - RB - 2f, 0.5f, C.y), p);
            Assert.AreEqual(new Vector3(5, 0, 1), v);
            Assert.AreEqual(0f, golpe);
        }

        [Test]
        public void El_que_ya_estaba_afuera_y_se_iba_se_da_vuelta_sin_saltar()
        {
            Vector3 antes = new Vector3(0, 1.3f, C.y + RB + 0.5f);
            Vector3 p = new Vector3(0, 1.3f, C.y + RB + 0.75f), v = new Vector3(1, 2, 15);
            Assert.IsTrue(Bloqueos.Cerco(RB, antes, ref p, ref v, out float golpe));
            Assert.AreEqual(new Vector3(0, 1.3f, C.y + RB + 0.75f), p, "no lo mueve: se da vuelta donde está");
            Assert.AreEqual(15f, golpe, 1e-4f);
            Assert.AreEqual(-15f * Bloqueos.ReboteCerco, v.z, 1e-4f);
            Assert.AreEqual(1f, v.x, 1e-4f); Assert.AreEqual(2f, v.y, 1e-4f);
        }

        // Tiros hacia afuera desde cerca del borde, de un lado y del otro (parado contra el tope la boquilla asoma):
        // en ningún cuadro el cogollo se mueve más de lo que le da su velocidad, y todos terminan a mano.
        [Test]
        public void Un_tiro_desde_al_lado_del_borde_rebota_sin_saltar()
        {
            const float dt = 1 / 60f, boquilla = 0.7f;
            for (float r = RB - 4f; r <= GroundShape.PlayLim + boquilla; r += 0.1f)
                for (int i = -2; i <= 2; i++)
                    foreach (float fuerza in new[] { 8f, 15f })
                    {
                        float a = Mathf.PI / 2 + i * 0.5f;   // hacia afuera, derecho y cruzado
                        Vector3 p = new Vector3(C.x, 1.4f, C.y + r);
                        Vector3 v = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * fuerza + Vector3.up * 1.6f;
                        float lejos = Dist(p);
                        for (float t = 0; t < 6; t += dt)
                        {
                            Vector3 antes = p;
                            v.y -= 12 * dt; float paso = v.magnitude * dt; p += v * dt;
                            Bloqueos.Cerco(RB, antes, ref p, ref v, out _);
                            if (p.y < 0.06f) { p.y = 0.06f; if (v.y < 0) v.y *= -0.35f; v.x *= 0.75f; v.z *= 0.75f; }
                            Assert.LessOrEqual((p - antes).magnitude, paso + 0.05f, $"salta desde {r:0.0} m, ángulo {i}, fuerza {fuerza}, t {t:0.00}");
                            lejos = Mathf.Max(lejos, Dist(p));
                        }
                        Assert.LessOrEqual(lejos, Mathf.Max(RB, r + fuerza * dt) + 1e-3f, $"desde {r:0.0} m no se aleja más de donde salió");
                    }
        }

        // Tiros de todos los ángulos y fuerzas desde la tolva del fondo, a muchos y a pocos cuadros por segundo:
        // ninguno termina del otro lado del tope del jugador.
        [Test]
        public void Ningun_tiro_desde_al_lado_del_borde_queda_afuera()
        {
            int rebotes = 0;
            foreach (float dt in new[] { 1 / 120f, 1 / 30f, 0.2f })
                for (int i = 0; i < 72; i++)
                    for (int f = 0; f < 4; f++)
                    {
                        float a = i / 72f * Mathf.PI * 2, fuerza = 6 + 6 * f;
                        Vector3 p = new Vector3(JuntoAlBorde.x, 1.4f, JuntoAlBorde.y);
                        Vector3 v = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * fuerza + Vector3.up * (1.6f + f);
                        for (float t = 0; t < 8; t += dt)
                        {
                            Vector3 antes = p;
                            v.y -= 12 * dt; p += v * dt;
                            if (Bloqueos.Cerco(RB, antes, ref p, ref v, out _)) rebotes++;
                            if (p.y < 0.06f) { p.y = 0.06f; if (v.y < 0) v.y *= -0.35f; v.x *= 0.75f; v.z *= 0.75f; }
                            Assert.LessOrEqual(Dist(p), RB + 1e-3f, $"dt {dt}, ángulo {i}, fuerza {fuerza}");
                        }
                        Assert.Less(Dist(p), GroundShape.PlayLim);
                    }
            Assert.Greater(rebotes, 0, "los que iban para el fondo pegaron en el borde");
        }

        [Test]
        public void Un_errado_de_un_aro_pegado_al_borde_cae_adentro()
        {
            int girados = 0;
            for (int i = 0; i < 200; i++)
                for (int j = 0; j < 5; j++)
                {
                    float ra = (i + 0.5f) / 200, rd = j / 4f;
                    var p = Peones.Errada(JuntoAlBorde, ra, rd, Cajas);
                    Assert.IsTrue(Bloqueos.EnCerco(p, Peones.ErraMargen - 1e-3f), $"cae en {p}, a {(p - C).magnitude:0.00} m del centro");
                    float d = (p - JuntoAlBorde).magnitude;
                    Assert.GreaterOrEqual(d, Peones.ErraCerca - 1e-3f); Assert.LessOrEqual(d, Peones.ErraLejos + 1e-3f);
                    float a = ra * Mathf.PI * 2;
                    if ((p - (JuntoAlBorde + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d)).magnitude > 0.01f) girados++;
                }
            Assert.Greater(girados, 0, "los que apuntaban al fondo se corrieron");
        }

        [Test]
        public void AlCerco_trae_adentro_lo_que_cae_del_otro_lado_del_borde()
        {
            // una pluma de una cotorra golpeada en vuelo, tres metros afuera: baja en la misma dirección, adentro
            Vector3 afuera = new Vector3(C.x + (RB + 3f) * 0.6f, 4.2f, C.y + (RB + 3f) * 0.8f);
            Vector3 p = Bloqueos.AlCerco(afuera, 0.5f);
            Assert.AreEqual(4.2f, p.y, 1e-5f, "la altura no se toca");
            Vector2 d = new Vector2(p.x, p.z) - C;
            Assert.AreEqual(RB - 0.5f, d.magnitude, 1e-3f);
            Assert.AreEqual(0.6f, d.normalized.x, 1e-3f); Assert.AreEqual(0.8f, d.normalized.y, 1e-3f);
            Assert.IsTrue(Bloqueos.EnCerco(new Vector2(p.x, p.z), 0.5f - 1e-3f));
            // lo que ya está adentro queda donde está
            Vector3 adentro = new Vector3(C.x + 2f, 1f, C.y - 5f);
            Assert.AreEqual(adentro, Bloqueos.AlCerco(adentro, 0.5f));
        }

        [Test]
        public void EnCerco_mide_desde_el_centro_de_la_zona_de_juego()
        {
            Assert.IsTrue(Bloqueos.EnCerco(C, 0));
            Assert.IsTrue(Bloqueos.EnCerco(C + Vector2.up * (RB - 0.7f), 0.6f));
            Assert.IsFalse(Bloqueos.EnCerco(C + Vector2.up * (RB - 0.5f), 0.6f), "dentro del margen");
            Assert.IsFalse(Bloqueos.EnCerco(C + Vector2.right * (RB + 1f), 0));
        }
    }
}
