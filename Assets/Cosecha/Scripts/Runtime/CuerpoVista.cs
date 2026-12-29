// El cuerpo del jugador: el rasta de Rasta.fbx, una sola piel con esqueleto (rasta.py). Se lo ve en tercera persona y, en
// primera, arriba de un vehículo (los brazos al manubrio y las piernas, sin la cabeza).
// Cada cuadro, en este orden:
//   1) el clip: quieto, caminar, trotar, correr, saltar, caer o sentado, mezclados según lo que hace (Paso.cs, Animador.cs);
//   2) dónde va: en los pies del jugador, o con la cadera en el asiento; subirse y bajarse es un pase entre los dos;
//   3) arriba del clip, lo que necesita llegar a un lugar justo (Miembro.cs): las manos al manubrio, los pies a los pedales,
//      la herramienta a la mira. Y la mirada, los dedos, las rastas, los párpados. Fumar está en CuerpoVista.Fumar.cs.
// Corre después de VehiculosVista (que acomoda el vehículo) para no ir un cuadro atrás.
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    [DefaultExecutionOrder(100)]
    public sealed partial class CuerpoVista : MonoBehaviour
    {
        [Tooltip("La instancia de Rasta.fbx, con su Animator.")]
        public Transform modelo;
        [Tooltip("Los clips que trae Rasta.fbx: Quieto, Camina, Trota, Corre, Salta, Aire, Cae y Sentado.")]
        public AnimationClip[] clips;
        [Tooltip("La aspiradora que lleva en la mano derecha (instancia de Aspiradora.fbx). Opcional.")]
        public Transform aspiradora;
        [Tooltip("La pistola de la manguera, en la mano derecha (instancia de Manguera.fbx). Opcional.")]
        public Transform manguera;
        [Tooltip("La gomera, en la mano izquierda (instancia de Gomera.fbx), y sus dos gomas. Opcional.")]
        public Transform gomera;
        public LineRenderer gomaI, gomaD;
        [Tooltip("El porro, entre los dedos de la derecha (instancia de Porro.fbx). Opcional.")]
        public Transform porro;
        [Tooltip("El fajo de billetes, en el puño derecho (instancia de Fajo.fbx). Opcional.")]
        public Transform fajo;
        public Vector3 ManoPos => mano ? mano.position : transform.position + Vector3.up * 1.4f;

        public const float Suela = 0.03f;       // la suela apoya esto arriba del centro del pedal (vehiculos.py)
        public const float Tobillo = 0.085f, PieAdelante = 0.1f;     // de la suela al tobillo, y del tobillo a donde pisa el pedal
        public const float CajonFondo = 0.07f, CajonLado = 0.1f, CajonVuelco = 0.35f;   // dónde apoya la boquilla en el cajón y cuánto se recuesta

        // En primera persona, arriba de un vehículo, el cuello va acá respecto de la cámara. Y los brazos se estiran hasta esto.
        static readonly Vector3 CuelloDesdeLosOjos = new Vector3(0, -0.25f, -0.13f);
        public const float EstiraMax = 1.6f;

        // Dedos: índice, los otros tres y pulgar (grados por falange).
        static readonly Vector3 Sueltos = new Vector3(14, 18, 6), Puno = new Vector3(62, 66, 30), Pinza = new Vector3(40, 58, 10);

        Transform cadera, torso, pecho, cuello, cabeza, bocaCara, labios, soplo, parpI, parpD;
        Transform mano, boca, manoI, bocaManguera;      // el puño derecho (z = hacia donde apunta la herramienta), su boca y el puño izquierdo
        Transform gomBolsa, gomPiedra, gomPuntaI, gomPuntaD;
        Quaternion gomBase = Quaternion.identity; Vector3 gomBolsaRest; float tiron, tironV;
        Miembro brazoI, brazoD, piernaI, piernaD;
        Dedos dedosI, dedosD;
        readonly List<Colgante> rastas = new List<Colgante>();
        Transform[] huesos; Quaternion[] reposo;
        Quaternion qPieI, qPieD, qCabeza = Quaternion.identity;      // los pies planos y la cabeza derecha, con el cuerpo mirando a +Z
        Vector3 agarreI, agarreD;                       // del hueso de la mano al hueco del puño
        Vector3 aspPos; Quaternion aspRot, aspBase = Quaternion.identity; float aspLargo = 0.45f; bool aspEjes;
        Animador anim;
        float yaw, fase, rapidez, aire, enAire, caida = 99, caidaPeso, sentado, usaI, usaD;
        Postura pose; bool armado, visible, hayPose;
        // el pase de subirse y bajarse, y el cuerpo sobre el vehículo
        Vehiculo antes; float pase = 1, dura = 1; Vector3 desdePos, desdePieI, desdePieD; Quaternion desdeRot = Quaternion.identity; bool cruzaD;
        float acel, rapidezAntes, ladeo, rebote, reboteV, altoAntes;

        // De dónde salen los cogollos y adónde llega lo aspirado en tercera persona: la punta de lo que lleva en la mano.
        public Transform Boca { get { Armar(); return bocaManguera && manguera && manguera.gameObject.activeSelf ? bocaManguera : boca; } }
        public bool Visible => visible;
        public float Yaw => yaw;
        // Hacia dónde mira la cara.
        Quaternion Mirada => cabeza ? cabeza.rotation * Quaternion.Inverse(qCabeza) : transform.rotation;

        // ------------------------------------------------------------------ armar
        // Todo se mide una vez, con el modelo en reposo (brazos abiertos en A) y mirando a +Z.
        public void Armar()
        {
            if (armado || !modelo) return;
            armado = true;
            var rot0 = transform.rotation; var pos0 = transform.position;
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Transform F(string n) => PlantField.FindDeep(modelo, n);
            // el FBX mira hacia «Frente»: se gira para que el frente sea +Z de la raíz
            var fr = F("Frente");
            if (fr)
            {
                Vector3 f = fr.position - modelo.position; f.y = 0;
                if (f.sqrMagnitude > 1e-5f) modelo.RotateAround(modelo.position, Vector3.up, Vector3.SignedAngle(f, Vector3.forward, Vector3.up));
            }
            cadera = F("Cadera"); torso = F("Torso"); pecho = F("Pecho"); cuello = F("Cuello"); cabeza = F("Cabeza");
            bocaCara = F("Boca"); labios = F("Labios"); soplo = F("Soplo"); parpI = F("ParpadoL"); parpD = F("ParpadoR");
            huesos = F("Raiz").GetComponentsInChildren<Transform>(true);
            reposo = new Quaternion[huesos.Length];
            for (int i = 0; i < huesos.Length; i++) reposo[i] = huesos[i].localRotation;
            qCabeza = cabeza.rotation;

            Miembro Brazo(string l, float lado) => new Miembro(F("Brazo" + l), F("Ante" + l), F("Mano" + l), F("Dedos1" + l).position, lado, false, Vector3.forward, Vector3.forward);
            Miembro Pierna(string l, float lado) => new Miembro(F("Pierna" + l), F("Pant" + l), F("Pie" + l), F("Punta" + l).position, lado, true, Vector3.forward, Vector3.up);
            brazoI = Brazo("L", -1); brazoD = Brazo("R", 1); piernaI = Pierna("L", -1); piernaD = Pierna("R", 1);
            Quaternion Plano(Miembro m) => Quaternion.FromToRotation(m.inf.position - m.sup.position, Vector3.down) * m.punta.rotation;
            qPieI = Plano(piernaI); qPieD = Plano(piernaD);
            dedosI = new Dedos(F, "L", -1, Vector3.forward); dedosD = new Dedos(F, "R", 1, Vector3.forward);
            Transform gI = F("AgarreL"), gD = F("AgarreR");
            agarreI = Quaternion.Inverse(brazoI.punta.rotation) * (gI.position - brazoI.punta.position);
            agarreD = Quaternion.Inverse(brazoD.punta.rotation) * (gD.position - brazoD.punta.position);
            for (int i = 0; F("Rasta" + i + "A"); i++)
            {
                Transform a = F("Rasta" + i + "A"), b = F("Rasta" + i + "B");
                rastas.Add(new Colgante(a, b, b.position + (b.position - a.position).normalized * 0.09f));
            }

            // el puño derecho: z a lo largo de la mano, y hacia el pulgar
            Vector3 dMano = (brazoD.punta.position - brazoD.inf.position).normalized;
            mano = new GameObject("Mano").transform; mano.SetPositionAndRotation(gD.position, Quaternion.LookRotation(dMano, Vector3.forward)); mano.SetParent(brazoD.punta, true);
            boca = new GameObject("BocaHerramienta").transform; boca.position = mano.position + dMano * 0.16f; boca.SetParent(mano, true);
            manoI = new GameObject("ManoI").transform; manoI.position = gI.position; manoI.SetParent(brazoI.punta, true);
            if (aspiradora)
            {
                var punta = PlantField.FindDeep(aspiradora, "NozzleTip");
                if (Empunar(aspiradora, punta, out aspBase))
                {
                    boca.position = punta.position; aspLargo = Mathf.Max(0.2f, Vector3.Distance(mano.position, punta.position)); aspEjes = true;
                }
                aspPos = aspiradora.localPosition; aspRot = aspiradora.localRotation;
            }
            if (manguera)
            {
                // la pistola de la manguera va en la mano igual que la aspiradora (tienen la misma empuñadura)
                var punta = PlantField.FindDeep(manguera, "MangueraTip");
                Empunar(manguera, punta, out _);
                bocaManguera = new GameObject("BocaManguera").transform; bocaManguera.SetParent(mano, false);
                bocaManguera.position = punta ? punta.position : boca.position;
                manguera.gameObject.SetActive(false);
            }
            if (gomera) ArmarGomera();
            ArmarPorro();
            // el fajo: cruzado en el puño, asomando para arriba
            if (fajo) { fajo.SetParent(mano, false); fajo.localPosition = new Vector3(0, 0.035f, 0.02f); fajo.localRotation = Quaternion.Euler(0, 0, 90) * Quaternion.Euler(12, 0, 0); fajo.gameObject.SetActive(false); }
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            if (gomaI) gomaI.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (gomaD) gomaD.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // la caja con la que Unity decide si se dibuja: holgada, porque sentado o saltando se sale de la de reposo
            foreach (var s in modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { var c = s.localBounds; c.Expand(1.2f); s.localBounds = c; }
            var an = modelo.GetComponent<Animator>(); if (!an) an = modelo.gameObject.AddComponent<Animator>();
            if (clips != null && clips.Length > 0) anim = new Animador(an, clips);
            transform.SetPositionAndRotation(pos0, rot0); yaw = rot0.eulerAngles.y * Mathf.Deg2Rad;
            visible = true; Ver(false);
        }

        // Pone en la mano derecha algo con empuñadura y punta: apunta a lo largo de la mano, con el lomo hacia el pulgar. Sus
        // ejes se leen de dónde le queda la punta. giro: de «mirando a la punta» a cómo viene el modelo.
        bool Empunar(Transform h, Transform punta, out Quaternion giro)
        {
            h.SetParent(mano, true); giro = Quaternion.identity;
            if (punta)
            {
                Vector3 Mayor(Vector3 v) { Vector3 a = new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)); return a.x >= a.y && a.x >= a.z ? new Vector3(Mathf.Sign(v.x), 0, 0) : a.y >= a.z ? new Vector3(0, Mathf.Sign(v.y), 0) : new Vector3(0, 0, Mathf.Sign(v.z)); }
                Vector3 l = h.InverseTransformPoint(punta.position);
                Vector3 largo = Mayor(l), resto = l - Vector3.Scale(l, new Vector3(Mathf.Abs(largo.x), Mathf.Abs(largo.y), Mathf.Abs(largo.z)));
                Vector3 lomo = resto.sqrMagnitude > 1e-10f ? Mayor(resto) : new Vector3(largo.y, largo.z, largo.x);
                var ahora = Quaternion.LookRotation(h.TransformDirection(largo), h.TransformDirection(lomo));
                giro = Quaternion.Inverse(ahora) * h.rotation;
                h.rotation = mano.rotation * giro;
            }
            h.position = mano.position;
            return punta;
        }

        // La gomera: «arriba» va del mango a la horqueta y «adelante» hacia donde sale la piedra. Cada cuadro se la para en el
        // puño izquierdo, de frente a la mira.
        void ArmarGomera()
        {
            Transform G(string n) => PlantField.FindDeep(gomera, n);
            gomBolsa = G("Bolsa"); gomPiedra = G("Piedra"); gomPuntaI = G("PuntaI"); gomPuntaD = G("PuntaD");
            var tip = G("GomeraTip");
            if (gomPiedra && gomBolsa) gomPiedra.SetParent(gomBolsa, true);
            gomera.SetParent(transform, true);
            Vector3 medio = gomPuntaI && gomPuntaD ? (gomPuntaI.position + gomPuntaD.position) * 0.5f : gomera.position + gomera.up * 0.1f;
            Vector3 arriba = (medio - gomera.position).normalized, adelante = tip ? tip.position - medio : gomera.forward;
            adelante -= arriba * Vector3.Dot(adelante, arriba);
            if (arriba.sqrMagnitude > 0.5f && adelante.sqrMagnitude > 1e-8f) gomBase = Quaternion.Inverse(Quaternion.LookRotation(adelante.normalized, arriba)) * gomera.rotation;
            if (gomBolsa) gomBolsaRest = gomBolsa.localPosition;
            gomera.gameObject.SetActive(false);
        }

        void Ver(bool si)
        {
            if (visible == si) return;
            visible = si;
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = si;
        }

        void Start() => Armar();
        void OnDestroy() => anim?.Soltar();

        // ------------------------------------------------------------------ cada cuadro
        void LateUpdate()
        {
            var g = Game.I; if (!g || !g.player || !modelo) return;
            Armar();
            var pl = g.player;
            bool primera = !pl.tercera && pl.PaseVista <= 0;
            if (primera && !pl.Rodando && !g.EnBote) { Ver(false); hayPose = false; return; }
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            // en el bote va sentado como en el cuatri: las dos manos al manubrio y los pies apoyados
            bool navega = g.EnBote && g.bote && pl.montura;
            var v = navega ? Vehiculo.Cuatri : pl.Rodando ? pl.vehiculo : Vehiculo.Ninguno;
            var vv = navega ? g.bote.puesto : v != Vehiculo.Ninguno && g.vehiculos ? g.vehiculos.De(v) : null;
            if (!vv || !vv.asiento) { vv = null; v = Vehiculo.Ninguno; }
            Vector3 vel = pl.velocity; var plano = new Vector2(vel.x, vel.z); float hs = plano.magnitude;
            Vector3 mf = pl.Mira.forward;
            float miraYaw = Mathf.Atan2(mf.x, mf.z);
            var gesto = g.GestoActual; var fu = g.FumadaActual;
            bool nuevo = !hayPose;
            if (nuevo) { yaw = Tercera.YawAlEntrar(miraYaw, vv, pl.marcha.rumbo); foreach (var r in rastas) r.Soltar(); }
            yaw = Tercera.Yaw(yaw, miraYaw, plano, gesto != Gesto.Nada, vv, pl.marcha.rumbo, dt);

            var e = new EstadoCuerpo
            {
                paso = fase * 2 * Mathf.PI, rapidez = hs, enElAire = !vv && !pl.Grounded, vehiculo = v, gesto = gesto,
                mira = Mathf.Asin(Mathf.Clamp(mf.y, -1f, 1f)), miraYaw = Mathf.DeltaAngle(yaw * Mathf.Rad2Deg, miraYaw * Mathf.Rad2Deg) * Mathf.Deg2Rad,
                tension = g.ConFajo ? g.FajoAhora.Brazo : g.Tension, reloj = Time.time,
                lleva = !vv && fu == null && !g.ConFajo && ((aspiradora && g.Tool == ToolKind.Aspiradora && g.Saco == Extra.Nada) || g.ConManguera),
            };
            var meta = Tercera.Pose(e);
            pose = nuevo ? meta : Mezclar(pose, meta, 1 - Mathf.Exp(-14f * dt));
            hayPose = true;

            // subirse o bajarse: desde donde estaba el cuerpo hasta donde le toca
            if (nuevo) { pase = 1; antes = v; sentado = vv ? 1 : 0; }
            else if (v != antes)
            {
                antes = v; pase = 0; dura = vv ? Paso.Sube : Paso.Baja;
                desdePos = transform.position; desdeRot = transform.rotation; desdePieI = piernaI.punta.position; desdePieD = piernaD.punta.position;
                cruzaD = Paso.CruzaDerecha(vv ? vv.transform.InverseTransformPoint(desdePos).x : transform.InverseTransformPoint(pl.transform.position).x);
            }
            pase = Mathf.MoveTowards(pase, 1, dt / dura);
            float ps = Paso.Pase(pase);
            sentado = vv ? Mathf.Max(sentado, ps) : Mathf.Min(sentado, 1 - ps);

            Clips(e, dt);
            Ubicar(pl, vv, ps, dt);
            Tronco(vv, fu, g.PegueIntensidad);
            if (primera && pl.cam) transform.position += pl.cam.transform.position + transform.rotation * CuelloDesdeLosOjos - cuello.position;
            Estirar(brazoI, primera && vv ? vv.punoI : null, agarreI); Estirar(brazoD, primera && vv ? vv.punoD : null, agarreD);
            brazoI.Leer(); brazoD.Leer(); piernaI.Leer(); piernaD.Leer();
            Piernas(vv, ps);
            Brazos(g, vv, ps, gesto, fu, dt);
            Herramientas(g, vv, fu, mf, dt);
            CaraYPelo(fu, g.PegueIntensidad, dt);

            // en primera persona, arriba del vehículo, la cámara está donde la cabeza: no se dibuja. Y si la derecha la muestra la
            // mano de siempre (aspirando en el cuatri, fumando), tampoco ese brazo.
            cabeza.localScale = primera ? Vector3.zero : Vector3.one;
            if (primera && !g.ManosAlManubrio) brazoD.sup.localScale = Vector3.zero;
            Ver(primera || Tercera.SeVe(pl.PaseVista, pl.LargoCamara));
        }

        static void Estirar(Miembro m, Transform puno, Vector3 agarre)
        {
            float falta = puno ? (Vector3.Distance(m.sup.position, puno.position) - agarre.magnitude * 0.6f) / ((m.lSup + m.lInf) * 0.96f) : 1;
            m.Estirar(Mathf.Clamp(falta, 1f, EstiraMax));
        }

        // Qué clips y cuánto pesa cada uno.
        void Clips(in EstadoCuerpo e, float dt)
        {
            for (int i = 0; i < huesos.Length; i++) huesos[i].localRotation = reposo[i];
            if (anim == null) return;
            bool aPie = e.vehiculo == Vehiculo.Ninguno;
            rapidez = Mathf.Lerp(rapidez, aPie ? e.rapidez : 0, 1 - Mathf.Exp(-12f * dt));
            fase = Paso.Avanza(fase, rapidez, dt);
            if (e.enElAire) enAire += dt;
            else { if (enAire > Paso.AireMinimo) { caida = 0; caidaPeso = rapidez; } enAire = 0; }
            caida += dt;
            aire = Mathf.MoveTowards(aire, enAire > 0.06f ? 1 : 0, dt / 0.12f);
            float cae = aPie ? Paso.Cae(caida, caidaPeso) : 0;
            anim.Limpiar();
            var m = Paso.Mezcla(rapidez); float k = (1 - sentado) * (1 - aire) * (1 - cae);
            anim.Poner("Quieto", m.quieto * k, Time.time);
            anim.Poner("Camina", m.camina * k, fase * anim.Largo("Camina"));
            anim.Poner("Trota", m.trota * k, (fase + Paso.FaseTrota) * anim.Largo("Trota"));
            anim.Poner("Corre", m.corre * k, (fase + Paso.FaseCorre) * anim.Largo("Corre"));
            float salta = Paso.SaltaDesde + enAire, sigue = Mathf.Clamp01((salta - anim.Largo("Salta") + 0.2f) / 0.2f);
            anim.Poner("Salta", aire * (1 - sentado) * (1 - sigue), salta, false);
            anim.Poner("Aire", aire * (1 - sentado) * sigue, salta);
            anim.Poner("Cae", cae * (1 - aire) * (1 - sentado), Paso.CaeDesde + caida, false);
            anim.Poner("Sentado", sentado, Time.time);
            anim.Evaluar();
        }

        // Dónde va el cuerpo: en los pies del jugador, o con la cadera en el asiento (y acostándose con el vehículo).
        void Ubicar(PlayerController pl, VehiculoVista vv, float ps, float dt)
        {
            Quaternion rot; Vector3 pos;
            if (vv)
            {
                rot = vv.cuerpo ? vv.cuerpo.rotation : vv.transform.rotation;
                // el asiento sacude al que va arriba: un resorte que sigue la altura del vehículo, más el traqueteo del camino
                float alto = vv.asiento.position.y, golpe = pase < 1 ? 0 : Mathf.Clamp((alto - altoAntes) / Mathf.Max(dt, 1e-3f), -3f, 3f); altoAntes = alto;
                float v = Mathf.Abs(pl.marcha.rapidez), camino = (Mathf.PerlinNoise(Time.time * 6.3f, 0.4f) - 0.5f) * 0.05f * Mathf.Clamp01(v / 6f);
                Paso.Resorte(ref rebote, ref reboteV, camino - golpe * 0.012f, 160f, 14f, dt);
                rebote = Mathf.Clamp(rebote, -0.05f, 0.07f);
                float a = (pl.marcha.rapidez - rapidezAntes) / Mathf.Max(dt, 1e-3f); rapidezAntes = pl.marcha.rapidez;
                acel = Mathf.Lerp(acel, Mathf.Clamp(a, -14f, 14f), 1 - Mathf.Exp(-6f * dt));
                ladeo = Mathf.Lerp(ladeo, pl.marcha.manillar / Vehiculos.ManillarMax * Mathf.Clamp01(v / 3f), 1 - Mathf.Exp(-7f * dt));
                // en la bici la cadera se hamaca con cada pedaleo
                float ham = antes == Vehiculo.Bici ? Mathf.Sin(vv.Pedal) * Mathf.Clamp01(v / 2f) * 0.022f : 0;
                transform.SetPositionAndRotation(Vector3.zero, rot);
                pos = vv.asiento.position + rot * new Vector3(ham, Mathf.Max(0, rebote), 0) - cadera.position;
            }
            else
            {
                rot = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0); pos = pl.transform.position;
                acel = ladeo = rebote = reboteV = rapidezAntes = 0;
            }
            if (pase < 1)
            {
                pos = Vector3.Lerp(desdePos, pos, ps) + Vector3.up * Paso.Arco(ps, Paso.Brinco);
                rot = Quaternion.Slerp(desdeRot, rot, ps);
            }
            transform.SetPositionAndRotation(pos, rot);
        }

        static void Girar(Transform t, Vector3 eje, float grados) { if (grados != 0) t.rotation = Quaternion.AngleAxis(grados, eje) * t.rotation; }

        // El torso se inclina hacia el manubrio, va para atrás al acelerar y para adelante al frenar, y se mete en la curva.
        // La cabeza mira a donde mirás: un poco con el pecho, el resto entre el cuello y la cabeza.
        void Tronco(VehiculoVista vv, Fumada fu, float pegue)
        {
            Vector3 der = transform.right, fr = transform.forward;
            float adelante = pose.torso, lado = 0;
            if (vv)
            {
                // en la bici empujás vos; en el cuatri te lleva
                float empuje = acel < 0 ? -acel * 0.8f : antes == Vehiculo.Bici ? acel * 1.3f : -acel * 0.9f;
                adelante = sentado * (adelante + Mathf.Clamp(empuje, -9f, 12f)); lado = sentado * ladeo * (antes == Vehiculo.Bici ? 6f : 15f);
            }
            float asiente = Cabeceo(fu, pegue, ref lado, ref adelante);
            Girar(torso, der, adelante * 0.6f); Girar(pecho, der, adelante * 0.4f);
            Girar(torso, fr, -lado * 0.6f); Girar(pecho, fr, -lado * 0.4f);
            float py = pose.cabezaYaw, pp = pose.cabeza + asiente;
            Girar(pecho, Vector3.up, py * 0.2f);
            Girar(cuello, Vector3.up, py * 0.3f); Girar(cuello, fr, lado * 0.4f);
            Girar(cabeza, Vector3.up, py * 0.5f); Girar(cabeza, fr, lado * 0.4f);
            Vector3 d2 = Quaternion.AngleAxis(py, Vector3.up) * der;
            Girar(cuello, d2, pp * 0.35f); Girar(cabeza, d2, pp * 0.65f);
        }

        // Los pies a los pedales o a los estribos. Al subirse y al bajarse, una pierna pasa por arriba del asiento.
        void Piernas(VehiculoVista vv, float ps)
        {
            Quaternion rot = transform.rotation;
            void Pierna(Miembro m, Transform pedal, Quaternion plano, Vector3 desde, bool cruza)
            {
                Vector3 pie = m.punta.position; Quaternion q = m.punta.rotation; float k = 0;
                if (vv && pedal)
                {
                    k = 1;
                    q = rot * Quaternion.Euler(antes == Vehiculo.Bici ? 8 : -4, m.lado * 7, 0) * plano;
                    pie = pedal.position + rot * new Vector3(0, Suela + Tobillo, -PieAdelante);
                }
                if (pase < 1) { pie = Vector3.Lerp(desde, pie, ps) + Vector3.up * Paso.Arco(ps, cruza ? Paso.PiernaPorArriba : Paso.PiernaApoyo); k = 1; }
                m.Alcanzar(pie, rot * new Vector3(m.lado * (antes == Vehiculo.Cuatri ? 0.45f : 0.12f), 0.4f, 1f), q, k, 0);
            }
            Pierna(piernaI, vv ? vv.pedalI : null, qPieI, desdePieI, !cruzaD);
            Pierna(piernaD, vv ? vv.pedalD : null, qPieD, desdePieD, cruzaD);
        }

        void Brazos(Game g, VehiculoVista vv, float ps, Gesto gesto, Fumada fu, float dt)
        {
            float r = 1 - Mathf.Exp(-14f * dt);
            // los ejes del torso, ya inclinado
            Vector3 arribaT = (pecho.position - cadera.position).normalized;
            Quaternion t = Quaternion.LookRotation(Vector3.Cross(transform.right, arribaT), arribaT);
            FumaTick(fu, dt);
            // lo que pide la postura (herramientas), sobre el braceo del clip. Apunta a la mira: va con los ejes del cuerpo
            usaI = Mathf.Lerp(usaI, pose.usaL, r); usaD = Mathf.Lerp(usaD, pose.usaR, r);
            Quaternion c = transform.rotation; Vector3 bis = transform.right;
            if (usaI > 0.01f) brazoI.Apuntar(c * pose.brazoL, c * Tercera.Tramo(pose.brazoL, pose.codoL), bis, usaI);
            if (usaD > 0.01f) brazoD.Apuntar(c * pose.brazoR, c * Tercera.Tramo(pose.brazoR, pose.codoR), bis, usaD);
            Vector3 cierraI = g.ConGomera ? Puno : Sueltos, cierraD = pose.usaR > 0 ? Puno : Sueltos;

            if (pose.alManillar && vv && vv.punoI && vv.punoD)
            {
                Vector3 barra = (vv.punoD.position - vv.punoI.position).normalized, arriba = vv.transform.up, al = Vector3.Cross(barra, arriba).normalized;
                void AlPuno(Miembro m, Transform puno, Vector3 agarre)
                {
                    Quaternion q = m.Punta((al - arriba * 0.45f).normalized, barra * -m.lado);
                    m.Alcanzar(puno.position - q * agarre, t * new Vector3(m.lado * 0.8f, -0.8f, -0.5f), q, ps);
                }
                AlPuno(brazoI, vv.punoI, agarreI); cierraI = Puno;
                if (!pose.derechaOcupada && fuma <= 0) { AlPuno(brazoD, vv.punoD, agarreD); cierraD = Puno; }
            }
            // con una herramienta larga, la izquierda la sostiene por debajo, donde esté
            else if (!vv && usaI > 0.05f && (gesto == Gesto.Aspira || gesto == Gesto.Tira || gesto == Gesto.Riega))
            {
                Quaternion q = brazoI.Punta(mano.right * -0.8f + mano.forward * 0.45f, mano.forward + mano.right * 0.4f);
                Vector3 donde = mano.position + mano.forward * (gesto == Gesto.Riega ? 0.1f : 0.2f) - mano.up * 0.05f;
                brazoI.Alcanzar(donde - q * agarreI, t * new Vector3(-0.6f, -1f, -0.2f), q, usaI); cierraI = Puno * 0.6f;
            }
            dedosI.Cerrar(cierraI, r);
            if (fuma <= 0) dedosD.Cerrar(cierraD, r);
            Fumando(fu, t, r);
        }

        void Herramientas(Game g, VehiculoVista vv, Fumada fu, Vector3 mf, float dt)
        {
            bool libre = fu == null && fuma <= 0 && !g.ConFajo;
            if (fajo) { bool ver = g.ConFajo && g.FajoAhora.EnLaMano; if (fajo.gameObject.activeSelf != ver) fajo.gameObject.SetActive(ver); }
            if (aspiradora)
            {
                bool lleva = libre && g.Tool == ToolKind.Aspiradora && g.Saco == Extra.Nada;
                // con la mano en el puño no la puede llevar: viaja parada en el cajón (sin cajón, no se dibuja)
                bool guardada = lleva && pose.alManillar && vv && vv.punoD && !pose.derechaOcupada;
                Transform cajon = guardada && aspEjes ? vv.carga : null;
                bool ver = lleva && (!guardada || cajon);
                if (aspiradora.gameObject.activeSelf != ver) aspiradora.gameObject.SetActive(ver);
                if (ver && cajon)
                {
                    Transform r = vv.transform;
                    Vector3 hacia = (-r.up + r.right * CajonVuelco).normalized;
                    Vector3 punta = cajon.position - r.up * CajonFondo + r.right * CajonLado;
                    aspiradora.SetPositionAndRotation(punta - hacia * aspLargo, Quaternion.LookRotation(hacia, r.forward) * aspBase);
                }
                else if (ver) aspiradora.SetLocalPositionAndRotation(aspPos, aspRot);
            }
            // la pistola de la manguera en la derecha (el gesto de regar ya apunta el antebrazo a la mira)
            if (manguera) { bool ver = libre && g.ConManguera && !vv; if (manguera.gameObject.activeSelf != ver) manguera.gameObject.SetActive(ver); }
            if (!gomera) return;
            bool con = libre && g.ConGomera && !vv;
            if (gomera.gameObject.activeSelf != con) gomera.gameObject.SetActive(con);
            if (!con) { tiron = 0; tironV = 0; return; }
            // la horqueta parada en el puño izquierdo, de frente a la mira; la bolsa va hacia la mano derecha mientras
            // estirás y sale para adelante al soltar (el mismo resorte que en primera persona)
            Vector3 arriba = Vector3.up - mf * mf.y;
            if (arriba.sqrMagnitude < 1e-4f) arriba = transform.up;
            gomera.SetPositionAndRotation(manoI.position, Quaternion.LookRotation(mf, arriba.normalized) * gomBase);
            Gomera.Resorte(ref tiron, ref tironV, g.Tension, dt);
            Vector3 enBolsa = gomera.position;
            if (gomBolsa)
            {
                gomBolsa.localPosition = gomBolsaRest;
                gomBolsa.position = Vector3.LerpUnclamped(gomBolsa.position, mano.position, tiron * 0.92f);
                enBolsa = gomBolsa.position;
            }
            if (gomPiedra) { bool hay = g.GomeraCargada && tiron > -0.05f; if (gomPiedra.gameObject.activeSelf != hay) gomPiedra.gameObject.SetActive(hay); }
            float ancho = ViewModel.AnchoGoma * Gomera.Afina(tiron);
            if (gomaI && gomPuntaI) { gomaI.SetPosition(0, gomPuntaI.position); gomaI.SetPosition(1, enBolsa); gomaI.widthMultiplier = ancho; }
            if (gomaD && gomPuntaD) { gomaD.SetPosition(0, gomPuntaD.position); gomaD.SetPosition(1, enBolsa); gomaD.widthMultiplier = ancho; }
        }

        static Postura Mezclar(in Postura a, in Postura b, float k) => new Postura
        {
            brazoL = Vector3.Slerp(a.brazoL, b.brazoL, k), brazoR = Vector3.Slerp(a.brazoR, b.brazoR, k),
            codoL = Mathf.Lerp(a.codoL, b.codoL, k), codoR = Mathf.Lerp(a.codoR, b.codoR, k),
            usaL = b.usaL, usaR = b.usaR, torso = Mathf.Lerp(a.torso, b.torso, k),
            cabeza = Mathf.Lerp(a.cabeza, b.cabeza, k), cabezaYaw = Mathf.Lerp(a.cabezaYaw, b.cabezaYaw, k),
            alManillar = b.alManillar, alPedal = b.alPedal, derechaOcupada = b.derechaOcupada,
        };
    }
}
