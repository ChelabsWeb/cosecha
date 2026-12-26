// Un pistaccio en la escena (Pistaccio.cs y, lo que come, Comilon.cs): el del club, el del fondo o uno del caño. El
// modelo es Pistaccio.fbx (mascota_v3.py). Son piezas
// sueltas, sin esqueleto: cada una gira sobre su pivote, como los peones. Acá solo se aplica la pose que calcula
// Pistaccio.Pose; el giro del cuerpo hacia el jugador y el pase entre una reacción y la otra.
// Los ojos, los párpados y la hoja cuelgan de la cáscara de arriba: se mueven solos cuando abre la boca.
// Va en su propio archivo: Unity necesita un MonoBehaviour por archivo para guardarlo en la escena.
using UnityEngine;

namespace Cosecha
{
    public enum PistaLugar { Club, Fondo, Cano }

    [DefaultExecutionOrder(90)]
    public sealed class PistaccioVista : MonoBehaviour
    {
        public PistaLugar lugar;
        [Tooltip("La instancia de Pistaccio.fbx.")]
        public Transform modelo;
        [Tooltip("El «!» que le salta arriba con el susto.")]
        public Transform senal;
        [Tooltip("Las «z» que suben mientras duerme.")]
        public Transform[] zetas;

        public const float AltoCabeza = 0.5f;       // de los pies a donde salen las «z» (metros del modelo)
        public const float AltoSenal = 0.72f;       // y el «!», por arriba de la hoja

        Transform giro, cuerpo, arriba, abajo, fruto, hoja, ojoD, ojoI, parpadoD, parpadoI, pieD, pieI;
        Quaternion qArriba = Quaternion.identity, qArribaInv = Quaternion.identity, qAbajo, qFruto, qHoja, qParpadoD, qParpadoI, qPieD, qPieI;
        Vector3 pOjoD, pOjoI, sOjoD, sOjoI, pFruto, sFruto, ladoEnArriba, frutoAtras;
        PistaPose pose, desde, vista; int veces = -1; float mezcla = 99f, yaw, atento, agacha; bool armado, hayPose;

        PistaEstado propio = Pistaccio.Nuevo();
        // El del club es la mascota: su estado lo lleva Game (Game.Pistaccio.cs). Los otros, el suyo.
        public ref PistaEstado Estado { get { if (lugar == PistaLugar.Club && Game.I) return ref Game.I.Pista; return ref propio; } }
        public Bocado Come;
        [System.NonSerialized] public float viene = -9f;   // cuándo se vio por última vez algo volando hacia la boca
        Resorte golpe; bool espera; Transform labios;

        // Adentro de la boca, donde termina lo que traga: sigue al cuerpo cuando gira y se inclina.
        public Vector3 Garganta => labios && arriba ? Vector3.Lerp(labios.position, arriba.position, 0.3f) : transform.position + Vector3.up * Pistaccio.AltoBoca * transform.lossyScale.y;

        // Le entró un bocado: lo sacude, y si es tuyo lo cuenta para festejar cuando termine.
        public void Traga(int n, bool tuyo) { Comilon.Come(ref Come, n, tuyo); golpe.Golpe(Tiro.Fuerza(n) * 0.8f); }

        public Vector3 Pos => transform.position;
        public Vector3 Cabeza => transform.position + Vector3.up * AltoCabeza * transform.lossyScale.y;
        public float Giro => yaw;                    // grados que está girado desde su frente
        public PistaPose Pose => vista;              // la que se aplicó en el último cuadro (para las capturas)
        public bool Armado => armado && arriba && abajo;

        void Start() => Armar();

        public void Armar()
        {
            if (armado || !modelo) return;
            armado = true;
            var rot0 = transform.rotation;
            transform.rotation = Quaternion.identity;
            // el FBX mira hacia «Frente»: se gira para que el frente sea +Z de la raíz (igual que los peones)
            var fr = PlantField.FindDeep(modelo, "Frente");
            if (fr)
            {
                Vector3 f = fr.position - modelo.position; f.y = 0;
                if (f.sqrMagnitude > 1e-5f) modelo.RotateAround(modelo.position, Vector3.up, Vector3.SignedAngle(f, Vector3.forward, Vector3.up));
            }
            // el giro hacia el jugador y, adentro, lo que se inclina, salta y se aplasta: los pies quedan en el origen
            giro = new GameObject("Giro").transform; giro.SetParent(transform, false);
            cuerpo = new GameObject("Cuerpo").transform; cuerpo.SetParent(giro, false);
            modelo.SetParent(cuerpo, true);
            Transform F(string n) => PlantField.FindDeep(modelo, n);
            labios = F("Boca"); arriba = F("Cascara_Arriba"); abajo = F("Cascara_Abajo"); fruto = F("Fruto"); hoja = F("Hoja");
            // izquierda y derecha según dónde quedaron, no según el nombre
            void Par(string a, string b, out Transform izq, out Transform der)
            {
                Transform x = F(a), y = F(b);
                bool xIzq = !x || !y || x.position.x <= y.position.x;
                izq = xIzq ? x : y; der = xIzq ? y : x;
            }
            Par("Ojo_I", "Ojo_D", out ojoI, out ojoD); Par("Parpado_I", "Parpado_D", out parpadoI, out parpadoD); Par("Pie_I", "Pie_D", out pieI, out pieD);
            // lo de la cara cuelga de la cáscara de arriba (en el FBX ya viene así; por si el importador lo aplana)
            if (arriba)
                foreach (var t in new[] { ojoI, ojoD, parpadoI, parpadoD, hoja })
                    if (t && t.parent != arriba) t.SetParent(arriba, true);
            Quaternion Q(Transform t) => t ? t.rotation : Quaternion.identity;   // con la raíz derecha: ejes de la raíz
            qArriba = Q(arriba); qArribaInv = Quaternion.Inverse(qArriba); qAbajo = Q(abajo); qFruto = Q(fruto); qHoja = Q(hoja);
            qParpadoD = Q(parpadoD); qParpadoI = Q(parpadoI); qPieD = Q(pieD); qPieI = Q(pieI);
            if (ojoD) { pOjoD = ojoD.localPosition; sOjoD = ojoD.localScale; }
            if (ojoI) { pOjoI = ojoI.localPosition; sOjoI = ojoI.localScale; }
            if (fruto) { pFruto = fruto.localPosition; sFruto = fruto.localScale; }
            // un metro hacia la derecha del personaje, visto desde la cáscara de arriba (para correr los ojos), y lo que
            // se esconde el fruto en el susto (mascota_v3.py: 2 cm atrás y 6 mm abajo), visto desde su padre
            float esc = transform.lossyScale.y;                       // los números son del modelo: agrandado se corren más
            ladoEnArriba = arriba ? arriba.InverseTransformVector(Vector3.right * esc) : Vector3.right;
            frutoAtras = fruto && fruto.parent ? fruto.parent.InverseTransformVector(new Vector3(0, -0.006f, -0.02f) * esc) : Vector3.zero;
            foreach (var r in modelo.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            transform.rotation = rot0;
            if (senal) senal.gameObject.SetActive(false);
            if (zetas != null) foreach (var z in zetas) if (z) z.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            var g = Game.I; if (!g || !g.player || !modelo) return;
            Armar();
            if (!Armado || g.Abajo) return;          // desde la cueva o la casa no se lo ve: no gasta nada
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            ref var e = ref Estado;
            Vector3 d = g.player.transform.position - transform.position;
            var m = new PistaMundo { abajo = g.Abajo, distancia = new Vector2(d.x, d.z).magnitude };
            if (lugar == PistaLugar.Cano)
            {
                // los del caño no saludan ni se duermen: esperan, comen y festejan
                Pistaccio.Tick(ref e, new PistaMundo { distancia = 0f }, dt);
                if (e.reaccion == Reaccion.Habla || e.reaccion == Reaccion.Dormido) e.reaccion = Reaccion.Nada;
            }
            espera = Comilon.Quiere(g.PistaTuya == this, g.S.bag, m.distancia, espera);
            int listo = Comilon.Tick(ref Come, espera || Time.time - viene < 0.3f, dt);
            if (listo > 0) g.PistaccioTermino(this, listo);
            else if (Come.mastica > 0 && Come.mastica == Come.masticaDura) g.PistaccioMastica(this);
            golpe.Step(dt);
            float alJugador = Mathf.DeltaAngle(transform.eulerAngles.y, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
            bool sigue = Pistaccio.TeSigue(e, m);
            yaw = Pistaccio.Giro(yaw, alJugador, sigue, dt, Pistaccio.GiroComilon);
            atento = Mathf.MoveTowards(atento, sigue && m.distancia < Pistaccio.SeAleja ? 1f : 0f, dt * 2.5f);
            // está más alto que tus ojos: se agacha a mirarte lo que haga falta
            float baja = g.player.cameraPivot ? Pistaccio.Agacha(transform.position.y, g.player.cameraPivot.position.y, m.distancia, transform.lossyScale.y) : 0f;
            agacha = Mathf.Lerp(agacha, baja, 1f - Mathf.Exp(-4f * dt));
            var meta = Pistaccio.Pose(e, Time.time, atento, agacha);
            meta.ojoLado = Pistaccio.OjosAlCostado(yaw, alJugador, sigue);
            // al cambiar de reacción, un pase corto desde como estaba
            if (e.veces != veces) { veces = e.veces; desde = pose; mezcla = hayPose ? 0f : 99f; }
            mezcla += dt;
            float k = mezcla / Pistaccio.Mezcla;
            pose = k < 1f ? PistaPose.Lerp(desde, meta, k * k * (3 - 2 * k)) : meta;
            hayPose = true;
            var final = pose;
            // los saltos son en metros del mundo: el grande salta más; los del caño no se despegan de la repisa
            final.sube *= lugar == PistaLugar.Cano ? 0f : Mathf.Sqrt(transform.lossyScale.y);
            Comilon.Poner(ref final, Come, e.reaccion == Reaccion.Dormido);
            var gol = Tiro.Escala(golpe.x); final.alto *= gol.y; final.ancho *= gol.x;
            vista = final;
            Aplicar(final);
            Senales(e, g.player.cam ? g.player.cam.transform : null);
        }

        // Pone cada pieza donde dice la pose.
        public void Aplicar(in PistaPose p)
        {
            Armar(); if (!Armado) return;
            giro.localRotation = Quaternion.Euler(0, yaw, 0);
            cuerpo.localRotation = Peones.Giro(p.ladea, p.inclina);
            cuerpo.localPosition = Vector3.up * (p.sube / Mathf.Max(0.01f, transform.lossyScale.y));
            cuerpo.localScale = new Vector3(p.ancho, p.alto, p.ancho);
            Quaternion R = cuerpo.rotation, plano = giro.rotation;
            abajo.rotation = R * Peones.Giro(0, p.mandibula) * qAbajo;
            arriba.rotation = R * Peones.Giro(0, -p.boca) * qArriba;
            if (fruto)
            {
                fruto.rotation = R * Peones.Giro(0, p.frutoX) * qFruto;
                fruto.localScale = sFruto * p.fruto;
                fruto.localPosition = pFruto + frutoAtras * Mathf.Clamp01((1f - p.fruto) / 0.12f);
            }
            // los pies quedan apoyados aunque el cuerpo se incline: giran en los ejes del posadero
            if (pieD) pieD.rotation = plano * Peones.Giro(0, p.pieD, p.pieAbre) * qPieD;
            if (pieI) pieI.rotation = plano * Peones.Giro(0, p.pieI, -p.pieAbre) * qPieI;
            // lo que cuelga de la cáscara de arriba gira en los ejes de la raíz y después va con ella
            if (hoja) hoja.localRotation = qArribaInv * Peones.Giro(p.hojaZ, p.hojaX) * qHoja;
            if (parpadoD) parpadoD.localRotation = qArribaInv * Peones.Giro(p.ceno, p.parpado) * qParpadoD;
            if (parpadoI) parpadoI.localRotation = qArribaInv * Peones.Giro(-p.ceno, p.parpado) * qParpadoI;
            if (ojoD) { ojoD.localPosition = pOjoD + ladoEnArriba * p.ojoLado; ojoD.localScale = sOjoD * p.ojo; }
            if (ojoI) { ojoI.localPosition = pOjoI + ladoEnArriba * p.ojoLado; ojoI.localScale = sOjoI * p.ojo; }
        }

        // El «!» del susto y las «z» del sueño: de frente a la cámara, arriba de la cabeza.
        void Senales(in PistaEstado e, Transform cam)
        {
            float esc = transform.lossyScale.y;
            Vector3 alOjo = cam ? cam.position - transform.position : Vector3.back; alOjo.y = 0;
            Quaternion cara = alOjo.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(alOjo.normalized, Vector3.up) : Quaternion.identity;
            if (senal)
            {
                float s = Pistaccio.SenalSusto(e);
                bool ver = s > 0.01f;
                if (senal.gameObject.activeSelf != ver) senal.gameObject.SetActive(ver);
                if (ver)
                {
                    senal.SetPositionAndRotation(transform.position + Vector3.up * ((AltoSenal + 0.04f * s) * esc + vista.sube), cara * Quaternion.Euler(0, 0, -8f));
                    senal.localScale = Vector3.one * s;
                }
            }
            if (zetas == null) return;
            for (int i = 0; i < zetas.Length; i++)
            {
                var z = zetas[i]; if (!z) continue;
                Pistaccio.Zeta(e, i, out float sube, out float tam);
                bool ver = tam > 0.01f;
                if (z.gameObject.activeSelf != ver) z.gameObject.SetActive(ver);
                if (!ver) continue;
                // suben en diagonal, hamacándose, y crecen un poco mientras suben
                Vector3 lado = cara * Vector3.left;
                Vector3 p = transform.position + (Vector3.up * (AltoCabeza + 0.05f + 0.55f * sube) + lado * (0.16f + 0.22f * sube + 0.04f * Mathf.Sin(sube * 9f + i))) * esc;
                z.SetPositionAndRotation(p, cara * Quaternion.Euler(0, 0, 10f * Mathf.Sin(sube * 7f + i * 2f)));
                z.localScale = Vector3.one * tam;
            }
        }
    }
}
