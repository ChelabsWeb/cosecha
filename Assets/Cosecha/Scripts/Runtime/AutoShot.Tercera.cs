// Línea movil: las capturas de la tercera persona.
// Con -autoshot-tercera C:/carpeta muestra al jugador de atrás y de frente en la chacra, caminando, saltando, aspirando
// adentro de un corral, tirando a la tolva, con la gomera, con la pared pegada a la espalda (la cámara se acerca), arriba
// de la bici y del cuatri, adentro de la casa (se fuerza la primera), bajando en el montacargas (también) y en la cueva,
// con el techo encima. Al final, la fila de Opciones y la del panel de admin.
using System.Collections;
using UnityEngine;

namespace Cosecha
{
    public sealed partial class AutoShot
    {
        IEnumerator RecorrerTercera(Game g)
        {
            var pl = g.player; var vv = g.vehiculos;
            g.SetPaused(false);
            Vector3 Piso(Vector3 p) { p.y = GroundShape.Height(p.x, p.z) + 0.05f; return p; }
            void Mirar(Vector3 desde, Vector3 hacia)
            {
                var d = hacia - (desde + Vector3.up * pl.eyeHeight);
                pl.Teleport(desde, Mathf.Atan2(d.x, d.z), Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude));
            }
            void Poner(Vector3 donde, float rumbo, float pitch = -0.2f) { pl.Teleport(Piso(donde), rumbo, pitch); pl.marcha.rumbo = rumbo; pl.marcha.rapidez = 0; }
            Vector3 P3(Vector2 p) => new Vector3(p.x, 0, p.y);
            // Deja la cruz de la cámara de tercera persona sobre un punto. El rayo de la cámara no sale del ojo sino del
            // hombro (Tercera.Brazo), así que se despeja qué giro deja el punto sobre ese rayo.
            void Apuntar(Vector3 a)
            {
                Vector3 b = Tercera.Brazo(g.EnVehiculo != Vehiculo.Ninguno), w = a - pl.cameraPivot.position;
                float z = Mathf.Sqrt(Mathf.Max(0.01f, w.sqrMagnitude - b.x * b.x - b.y * b.y));
                float p = Mathf.Asin(Mathf.Clamp(w.y / Mathf.Sqrt(b.y * b.y + z * z), -1f, 1f)) - Mathf.Atan2(b.y, z);
                pl.pitch = p; pl.yaw = Mathf.Atan2(w.x, w.z) - Mathf.Atan2(b.x, -b.y * Mathf.Sin(p) + z * Mathf.Cos(p));
            }
            float Desvio(Vector3 a) => Vector3.Angle(pl.cam.transform.forward, a - pl.cam.transform.position);
            string Estado() => $"tercera={g.EnTercera} cuerpo a la vista={(g.cuerpo ? g.cuerpo.Visible : false)} cámara a {pl.LargoCamara:0.00} m";

            // la chacra con todo comprado, para tener herramienta, gomera y los dos vehículos
            g.AdminTodo(); g.AdminMadurar();
            g.S.money = 5000;
            yield return new WaitForSeconds(1.0f);

            // 1) primera persona, y con V a la tercera
            Vector3 medio = Piso(new Vector3(0, 0, -1.5f));
            pl.Teleport(medio, 0, -0.12f);
            yield return new WaitForSeconds(0.6f); yield return Shot("t3_01_primera_persona");
            g.CambiarVista();
            yield return new WaitForSeconds(0.9f); yield return Shot("t3_02_tercera_parado");
            Debug.Log($"[Cosecha] autoshot-tercera: con V · {Estado()} · opción guardada={Opciones.Actual.tercera}");

            // 2) la cámara lo rodea: parado no gira (en el pasto, lejos de la cuadrilla, que si no lo tapa)
            pl.Teleport(Piso(medio + new Vector3(4f, 0, -1f)), 0, -0.1f);
            yield return new WaitForSeconds(0.4f);
            pl.yaw = Mathf.PI * 0.82f; pl.pitch = -0.1f;
            yield return new WaitForSeconds(0.5f); yield return Shot("t3_03_de_frente");
            pl.yaw = Mathf.PI * 0.5f;
            yield return new WaitForSeconds(0.4f); yield return Shot("t3_04_de_costado");

            // 3) caminando y saltando
            pl.Teleport(medio, 0, -0.15f);
            pl.forzarPaso = new Vector2(0, 1);
            yield return new WaitForSeconds(0.85f); yield return Shot("t3_05_caminando");
            // de frente: camina hacia la cámara con la aspiradora en la mano
            pl.forzarPaso = new Vector2(0, -1);
            yield return new WaitForSeconds(0.9f); yield return Shot("t3_05b_caminando_de_frente");
            pl.Teleport(medio, 0, -0.15f);
            pl.forzarPaso = new Vector2(1, 0);
            yield return new WaitForSeconds(0.7f); yield return Shot("t3_06_caminando_de_costado");
            pl.forzarPaso = Vector2.zero;
            yield return new WaitForSeconds(0.4f);
            pl.forzarSalto = true;
            yield return new WaitForSeconds(0.28f); yield return Shot("t3_07_saltando");
            yield return new WaitForSeconds(1.0f);

            // 4) aspirando adentro de un corral: apunta la cruz de la cámara
            var c0 = P3(Corrales.CentroDe(0));
            Plant mejor = null; float md = 99f;
            foreach (var p in g.field.plants) { float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(c0.x, c0.z)); if (d > 1.6f && d < md) { md = d; mejor = p; } }
            int antes = g.S.bag;
            if (mejor != null)
            {
                var hacia = new Vector3(mejor.x, GroundShape.Height(mejor.x, mejor.z) + 0.8f, mejor.z);
                Mirar(Piso(c0), hacia);
                yield return new WaitForSeconds(0.5f);
                // la cruz sale del hombro: se corrige para que el rayo de la cámara pase por la planta
                var cam = pl.cam.transform; var d = hacia - cam.position;
                pl.yaw = Mathf.Atan2(d.x, d.z); pl.pitch = Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude);
                yield return new WaitForSeconds(0.3f);
            }
            g.forzarAspirar = true;
            yield return new WaitForSeconds(0.5f); yield return Shot("t3_08_aspirando");
            yield return new WaitForSeconds(1.6f);
            g.forzarAspirar = false;
            Debug.Log($"[Cosecha] autoshot-tercera: aspirando en tercera juntó {g.S.bag - antes} · {Estado()}");

            // 5) tirando a la tolva
            var hop = g.HopperPos;
            Vector3 desde = Piso(new Vector3(hop.x + 0.8f, 0, hop.z + 4.4f));
            Mirar(desde, hop + Vector3.up * 0.2f);
            if (g.S.bag < 6) g.TankAdd(0, 12);
            yield return new WaitForSeconds(0.6f);
            int vendidos = g.S.sold;
            g.forzarTiro = true; yield return new WaitForSeconds(0.25f);
            yield return Shot("t3_09_tirando_a_la_tolva");
            yield return new WaitForSeconds(0.5f); g.forzarTiro = false;
            yield return new WaitForSeconds(1.4f);
            {
                var m = pl.Mira; Vector3 boca = hop + Vector3.up * 0.2f;
                Debug.Log($"[Cosecha] autoshot-tercera: tirando en tercera de lejos (a {g.DistTolva:0.0} m, tiro libre) entraron {g.S.sold - vendidos}; la cruz pasaba a {Vector3.Cross(m.forward, boca - m.position).magnitude:0.00} m de la boca");
            }
            // y de cerca, donde el juego emboca solo (como en primera persona)
            Vector3 pegado = Piso(new Vector3(hop.x + 0.5f, 0, hop.z + 2.8f));
            Mirar(pegado, hop + Vector3.up * 0.2f);
            int tenia = g.S.bag; if (tenia < 12) { g.TankAdd(0, 12 - tenia); tenia = g.S.bag; }
            yield return new WaitForSeconds(0.6f);
            vendidos = g.S.sold;
            g.forzarTiro = true; yield return new WaitForSeconds(0.25f);
            yield return Shot("t3_09b_tirando_de_cerca");
            yield return new WaitForSeconds(0.6f); g.forzarTiro = false;
            yield return new WaitForSeconds(1.4f);
            Debug.Log($"[Cosecha] autoshot-tercera: tirando en tercera de cerca (a {g.DistTolva:0.0} m) tenía {tenia}, entraron {g.S.sold - vendidos}");

            // 6) la gomera
            pl.Teleport(medio, 0.5f, 0.25f);
            g.Sacar(Extra.Gomera);
            yield return new WaitForSeconds(0.7f); yield return Shot("t3_10a_gomera_en_la_mano");
            g.forzarGomera = true;
            yield return new WaitForSeconds(0.9f); yield return Shot("t3_10_gomera");
            // de costado, para ver la horqueta en la izquierda y la bolsa en la derecha
            pl.yaw += 1.35f;
            yield return new WaitForSeconds(0.5f); yield return Shot("t3_10b_gomera_de_costado");
            pl.yaw -= 1.35f;
            // apuntando el cuerpo gira con la mira y tapa la mano de adelante: se la mira con una cámara aparte
            yield return new WaitForSeconds(0.5f);
            yield return ShotDesde("t3_10f_gomera_de_adelante", g, new Vector3(-1.1f, 0.25f, 1.9f));
            yield return ShotDesde("t3_10g_gomera_del_lado_izquierdo", g, new Vector3(-2.2f, 0.2f, 0.3f));
            g.forzarGomera = false;
            yield return new WaitForSeconds(0.5f);
            Debug.Log($"[Cosecha] autoshot-tercera: con la gomera={g.ConGomera}");
            // la manguera: la pistola en la derecha, y regando sale el agua de su pico
            g.Sacar(Extra.Manguera);
            pl.Teleport(medio, 0.5f, -0.2f);
            yield return new WaitForSeconds(0.7f); yield return Shot("t3_10c_manguera_en_la_mano");
            g.forzarRiego = true;
            yield return new WaitForSeconds(0.9f); yield return Shot("t3_10d_regando");
            Vector3 pico = g.cuerpo ? g.cuerpo.Boca.position : Vector3.zero;
            Debug.Log($"[Cosecha] autoshot-tercera: con la manguera={g.ConManguera}, regando={g.regando}, el pico a {Vector3.Distance(pico, pl.transform.position + Vector3.up * 1.2f):0.00} m del pecho");
            pl.yaw += 1.35f;
            yield return new WaitForSeconds(0.5f); yield return Shot("t3_10e_regando_de_costado");
            yield return ShotDesde("t3_10h_regando_de_adelante", g, new Vector3(1.2f, 0.25f, 1.9f));
            g.forzarRiego = false;
            yield return new WaitForSeconds(0.3f);
            g.Sacar(Extra.Nada);

            // 7) de espaldas al mostrador: la cámara no se mete en el club
            var sf = g.shopSpot.forward;
            pl.Teleport(g.shopSpot.position, Mathf.Atan2(sf.x, sf.z), -0.05f);
            yield return new WaitForSeconds(0.7f); yield return Shot("t3_11_pared_atras");
            Debug.Log($"[Cosecha] autoshot-tercera: de espaldas al mostrador · {Estado()} (el brazo entero mide {Tercera.Brazo(false).magnitude:0.00})");

            // 8) arriba de la bici
            if (vv && vv.bici)
            {
                g.Subirse(Vehiculo.Bici);
                Poner(new Vector3(0, 0, -3.5f), 0);
                yield return new WaitForSeconds(0.8f); yield return Shot("t3_12_bici_quieto");
                pl.forzarPaso = new Vector2(0, 1);
                yield return new WaitForSeconds(1.3f); yield return Shot("t3_13_bici_andando");
                pl.yaw += 70f * Mathf.Deg2Rad;
                yield return new WaitForSeconds(0.35f); yield return Shot("t3_14_bici_doblando");
                pl.forzarPaso = Vector2.zero;
                yield return new WaitForSeconds(1.6f);
                // de frente, en el camino despejado (al lado de un poste la cámara se le viene encima, como tiene que ser)
                Poner(new Vector3(0, 0, -3.5f), 0);
                yield return new WaitForSeconds(0.4f);
                pl.yaw = pl.marcha.rumbo + 2.3f; pl.pitch = -0.08f;
                yield return new WaitForSeconds(0.9f); yield return Shot("t3_15_bici_de_frente");
                Debug.Log($"[Cosecha] autoshot-tercera: en la bici={g.EnVehiculo} · {Estado()}");
                g.Bajarse();
                yield return new WaitForSeconds(0.3f);
            }

            // 9) arriba del cuatri, y aspirando sin bajarse
            if (vv && vv.cuatri)
            {
                g.Subirse(Vehiculo.Cuatri);
                Poner(new Vector3(0, 0, -3.5f), 0);
                yield return new WaitForSeconds(0.8f); yield return Shot("t3_16_cuatri_quieto");
                pl.forzarPaso = new Vector2(0, 1);
                yield return new WaitForSeconds(1.3f); yield return Shot("t3_17_cuatri_andando");
                pl.yaw += 70f * Mathf.Deg2Rad;
                yield return new WaitForSeconds(0.35f); yield return Shot("t3_18_cuatri_doblando");
                pl.forzarPaso = Vector2.zero;
                yield return new WaitForSeconds(1.6f);
                Poner(new Vector3(0, 0, -3.5f), 0);
                yield return new WaitForSeconds(0.4f);
                pl.yaw = pl.marcha.rumbo + 2.3f; pl.pitch = -0.08f;
                yield return new WaitForSeconds(0.9f); yield return Shot("t3_19_cuatri_de_frente");
                // adentro del corral, aspirando
                var tr = Corrales.Tranquera(0); float hc = Corrales.HaciaCamino(0);
                Poner(P3(tr) + new Vector3(hc * 1.5f, 0, 0), Mathf.Atan2(-hc, 0), -0.2f);
                pl.forzarPaso = new Vector2(0, 1);
                yield return new WaitForSeconds(1.1f);
                pl.forzarPaso = Vector2.zero;
                yield return new WaitForSeconds(0.8f);
                g.AdminMadurar();
                int a2 = g.S.bag;
                // la cruz de la cámara a la planta madura más cercana
                var pq = pl.transform.position; Plant cerca = null; float mc = 99f;
                foreach (var p in g.field.plants) { float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(pq.x, pq.z)); if (d > 1.8f && d < mc) { mc = d; cerca = p; } }
                if (cerca != null)
                {
                    var hacia = new Vector3(cerca.x, GroundShape.Height(cerca.x, cerca.z) + 0.8f, cerca.z);
                    Apuntar(hacia);
                    yield return new WaitForSeconds(0.6f);
                    Debug.Log($"[Cosecha] autoshot-tercera: arriba del cuatri la cruz quedó a {Desvio(hacia):0.0}° de la planta (a {mc:0.0} m)");
                }
                g.forzarAspirar = true;
                yield return new WaitForSeconds(0.6f); yield return Shot("t3_20_cuatri_aspirando");
                yield return new WaitForSeconds(0.8f);
                g.forzarAspirar = false;
                Debug.Log($"[Cosecha] autoshot-tercera: en el cuatri={g.EnVehiculo}, aspirando juntó {g.S.bag - a2} · {Estado()}");
                g.Bajarse();
                yield return new WaitForSeconds(0.3f);
            }

            // 10) la casa del Gordo: se fuerza la primera persona, y la V dice por qué
            if (g.casa)
            {
                g.AdminCasa();
                yield return new WaitForSeconds(0.3f);
                g.EntrarCasa();
                yield return new WaitForSeconds(Casa.Fundido * 2f + 1.6f);
                yield return Shot("t3_21_casa_primera_forzada");
                Debug.Log($"[Cosecha] autoshot-tercera: en la casa={g.EnCasa} · {Estado()} (tiene que estar en primera)");
                g.CambiarVista(); g.CambiarVista();     // la apaga y la vuelve a pedir: avisa por qué no se ve
                yield return new WaitForSeconds(0.5f); yield return Shot("t3_22_casa_la_v_avisa");
                g.SalirCasa();
                yield return new WaitForSeconds(Casa.Fundido * 2f + 1.4f);
                // sale con la pared del club pegada a la espalda: la cámara queda cerca, al costado del hombro, y el cuerpo
                // se tiene que seguir viendo (antes se metía en la cabeza, a 0,78 m, y el cuerpo se ocultaba)
                yield return Shot("t3_22b_recien_salido_de_la_casa");
                Debug.Log($"[Cosecha] autoshot-tercera: recién salido, contra la pared · {Estado()}");
                pl.Teleport(medio, 0, -0.12f);
                yield return new WaitForSeconds(0.9f);
                yield return Shot("t3_23_afuera_vuelve_la_tercera");
                Debug.Log($"[Cosecha] autoshot-tercera: afuera de nuevo · {Estado()}");
            }

            // 11) la cueva: en el montacargas va en primera; abajo, tercera con el techo encima
            var cv = g.cueva;
            if (cv)
            {
                g.AdminTodoElJuego();
                yield return new WaitForSeconds(0.6f);
                var boca = cv.Centro;
                Mirar(boca + new Vector3(0.3f, 0.05f, 2.0f), boca + new Vector3(0, 0.6f, 0));
                yield return new WaitForSeconds(0.6f); yield return Shot("t3_24_trampilla");
                g.Trampilla();
                float t0 = Time.time; bool foto = false;
                while ((!g.EnCueva || g.Montado) && Time.time - t0 < 16f)
                {
                    if (!foto && g.Montado && Time.time - t0 > 2.2f)
                    {
                        foto = true; yield return Shot("t3_25_montacargas_primera_forzada");
                        Debug.Log($"[Cosecha] autoshot-tercera: en el montacargas={g.Montado} · {Estado()} (tiene que estar en primera)");
                    }
                    yield return null;
                }
                yield return new WaitForSeconds(1.2f);
                yield return Shot("t3_26_cueva_abajo");
                Debug.Log($"[Cosecha] autoshot-tercera: abajo={g.EnCueva} · {Estado()}");
                foreach (var p in g.field.cuevaActivas) p.g = 1;
                Vector3 Pie(Vector3 p) { p.y = cv.PisoEn(p.x, p.z) + 0.05f; return p; }
                Vector3 Grupo(int gr) { var m = Vector3.zero; int n = 0; foreach (var p in g.field.cueva) if (Macetas.Grupo(p.maceta) == gr) { m += p.root.position; n++; } return n > 0 ? m / n : boca; }
                var g0 = Grupo(0);
                var haciaParada = new Vector3(boca.x - g0.x, 0, boca.z - g0.z).normalized;
                var pie = Pie(g0 + haciaParada * 3.2f);
                Mirar(pie, g0 + Vector3.up * 0.7f);
                yield return new WaitForSeconds(1.0f); yield return Shot("t3_27_cueva_macetas");
                Debug.Log($"[Cosecha] autoshot-tercera: frente a las macetas · {Estado()}");
                int a3 = g.S.bag;
                g.forzarAspirar = true;
                yield return new WaitForSeconds(0.7f); yield return Shot("t3_28_cueva_aspirando");
                yield return new WaitForSeconds(0.8f);
                g.forzarAspirar = false;
                Debug.Log($"[Cosecha] autoshot-tercera: aspirando en la cueva juntó {g.S.bag - a3}");
                // mirando para abajo la cámara sube: el techo la frena
                pl.pitch = -1.1f;
                yield return new WaitForSeconds(0.6f); yield return Shot("t3_29_cueva_techo");
                Debug.Log($"[Cosecha] autoshot-tercera: mirando abajo en la cueva · {Estado()}");
                // y mirando para arriba baja: el piso la frena
                pl.pitch = 0.75f;
                yield return new WaitForSeconds(0.6f); yield return Shot("t3_30_cueva_piso");
                Debug.Log($"[Cosecha] autoshot-tercera: mirando arriba en la cueva · {Estado()}");
                pl.pitch = -0.1f; pl.forzarPaso = new Vector2(0, 1);
                yield return new WaitForSeconds(0.8f); yield return Shot("t3_31_cueva_caminando");
                pl.forzarPaso = Vector2.zero;
            }

            // 12) Opciones y el panel de admin
            g.SetPaused(true); g.OpenOpciones(true);
            yield return new WaitForSecondsRealtime(0.6f); yield return Shot("t3_32_opciones");
            g.OpenOpciones(false); g.SetPaused(false);
            g.ToggleAdmin();
            yield return new WaitForSecondsRealtime(0.5f);
            g.hud.AdminVerMovil();
            yield return new WaitForSecondsRealtime(0.3f); yield return Shot("t3_33_admin");
            g.OpenAdmin(false);
            Application.Quit();
        }

        // Una captura con una cámara aparte, puesta respecto del cuerpo (x a su derecha, y arriba del pecho, z adelante):
        // para mirar lo que la cámara del juego no alcanza a ver, como la mano de adelante cuando apunta.
        IEnumerator ShotDesde(string name, Game g, Vector3 desde)
        {
            var juego = Camera.main;
            if (!juego || !g.cuerpo) yield break;
            Transform cuerpo = g.cuerpo.transform;
            Vector3 pecho = cuerpo.position + Vector3.up * 1.15f;
            var go = new GameObject("CamaraDeCaptura");
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(juego); cam.depth = juego.depth + 10; cam.fieldOfView = 50f;
            go.transform.position = pecho + cuerpo.rotation * desde;
            go.transform.LookAt(pecho);
            yield return Shot(name);
            Destroy(go);
        }
    }
}
