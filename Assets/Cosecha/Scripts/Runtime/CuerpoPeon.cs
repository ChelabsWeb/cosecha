// El cuerpo de un empleado: una sola piel con esqueleto (plantel.py), como el del jugador. Cada cuadro, en este orden:
//   1) el clip: quieto, brazos cruzados, caminar, trotar o en el aire, mezclados según lo rápido que va (Paso.cs, Animador.cs);
//   2) arriba, la pose de lo que está haciendo (PosesPeon.cs): cadera, torso y cabeza, los pies y las manos a su lugar;
//   3) lo suelto: dedos, párpados, cejas, boca, la melena y el canasto, que va entre las dos manos.
// Lo arma y lo mueve Peon (Cuadrilla.cs, Peon.Cuerpo.cs).
using UnityEngine;

namespace Cosecha
{
    public sealed class CuerpoPeon
    {
        // Los huesos que tiene que traer cada modelo.
        public static readonly string[] Huesos =
        {
            "Raiz", "Cadera", "Torso", "Pecho", "Cuello", "Cabeza", "Frente", "Cejas", "Labios", "ParpadoL", "ParpadoR",
            "HombroL", "BrazoL", "GiroL", "AnteL", "ManoL", "PalmaL", "AgarreL", "PiernaL", "PantL", "PieL", "PuntaL",
            "HombroR", "BrazoR", "GiroR", "AnteR", "ManoR", "PalmaR", "AgarreR", "PiernaR", "PantR", "PieR", "PuntaR",
        };
        public static readonly string[] Clips = { "Quieto", "Camina", "Trota", "Corre", "Espera", "Aire" };

        public const float Abre = 46f;                      // grados que tiene abiertos los brazos en reposo (ABRE_BRAZO, plantel.py)
        const float CaderaCurri = 1.02f, CaderaRasta = 0.92f;    // a qué altura están: PosesPeon se escribe para la primera, Paso.cs para la segunda
        const float HombroSube = 24f;                       // grados que sube el hombro con el brazo bien arriba

        // Un brazo: sus tres huesos, el de la torsión, el hombro y cómo cuelga.
        sealed class Brazo
        {
            public Miembro m; public Dedos dedos; public Transform hombro, giro, palma;
            public Quaternion cuelgaS, cuelgaI, cuelgaM;    // los giros con el brazo colgando, en los ejes del torso
            public Quaternion enHombro, giroRest; public Vector3 dirHombro;     // en reposo, vistos desde el hombro
            public Vector3 aPalma;                          // de la muñeca a la palma, en los ejes de la mano
        }

        public readonly Transform raiz, modelo;
        public Transform Canasto { get; private set; }
        readonly Transform cadera, torso, pecho, cuello, cabeza, cejas, labios, parpL, parpR;
        readonly Transform[] huesos; readonly Quaternion[] reposo; readonly Vector3 caderaRest, cejasRest;
        readonly Quaternion pechoInv, cabezaInv;
        readonly Brazo L, R;
        readonly Miembro piernaL, piernaR; readonly Quaternion planoL, planoR; readonly Vector3 pisaL, pisaR;
        readonly Colgante melena;
        readonly Animador anim;
        readonly Renderer piel;
        readonly float escala, azar;
        Quaternion canastoRest;
        readonly Transform raqueta; Vector3 raqManoP, raqEspaldaP; Quaternion raqManoQ, raqEspaldaQ; bool enLaMano;
        Vector3 piso; float enPiso;                         // dónde dejó el canasto mientras cosecha
        float fase, reloj;

        public float Fase => fase;
        public bool Visible => !piel || piel.isVisible;
        public Vector3 ManoL => L.palma.position;
        public Vector3 ManoR => R.palma.position;
        public Vector3 Boca => labios.position;
        public float Escala => escala;
        // Entre las yemas del índice y el pulgar de la derecha: ahí va el porro.
        public Vector3 Yemas => (indice.TransformPoint(yemaI) + pulgar.TransformPoint(yemaP)) * 0.5f;
        readonly Transform indice, pulgar; readonly Vector3 yemaI, yemaP;
        // Un lugar del mundo visto desde el medio de los hombros, como lo escriben las poses (PoseBrazo.mano).
        public Vector3 EnPecho(Vector3 mundo) => Quaternion.Inverse(pecho.rotation * pechoInv) * (mundo - (L.m.sup.position + R.m.sup.position) * 0.5f) / escala;

        // Blanco como un papel (Convite.Palida): solo la piel, y solo mientras le dura.
        public float palidez { get; private set; }
        MaterialPropertyBlock mpb; static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); static readonly Color Papel = new Color(0.84f, 0.92f, 0.78f);
        public void Palidez(float k)
        {
            if (k == palidez || !piel) return;
            palidez = k; mpb ??= new MaterialPropertyBlock();
            var ms = piel.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                if (!ms[i] || !ms[i].name.Contains("Piel") || !ms[i].HasProperty(BaseColorId)) continue;
                mpb.Clear(); mpb.SetColor(BaseColorId, Color.Lerp(ms[i].GetColor(BaseColorId), Papel, 0.62f * k));
                piel.SetPropertyBlock(k > 0 ? mpb : null, i);
            }
        }
        // Hacia dónde mira la cara.
        public Quaternion Mirada => cabeza.rotation * cabezaInv;

        // Se arma con el modelo en reposo (brazos abiertos en A) y ya girado para que mire a donde mira la raíz.
        public CuerpoPeon(Transform raiz, Transform modelo, AnimationClip[] clips, float azar)
        {
            this.raiz = raiz; this.modelo = modelo; this.azar = azar; reloj = azar * 10;
            Transform F(string n) => PlantField.FindDeep(modelo, n);
            Quaternion inv = Quaternion.Inverse(raiz.rotation);
            Quaternion DeRaiz(Transform t) => inv * t.rotation;
            cadera = F("Cadera"); torso = F("Torso"); pecho = F("Pecho"); cuello = F("Cuello"); cabeza = F("Cabeza");
            cejas = F("Cejas"); labios = F("Labios"); parpL = F("ParpadoL"); parpR = F("ParpadoR");
            huesos = F("Raiz").GetComponentsInChildren<Transform>(true); reposo = new Quaternion[huesos.Length];
            for (int i = 0; i < huesos.Length; i++) reposo[i] = huesos[i].localRotation;
            caderaRest = cadera.localPosition; cejasRest = cejas.localPosition;
            pechoInv = Quaternion.Inverse(DeRaiz(pecho)); cabezaInv = Quaternion.Inverse(DeRaiz(cabeza));
            escala = (cadera.position.y - raiz.position.y) / CaderaCurri;
            Vector3 fr = raiz.forward, up = raiz.up;

            Brazo Un(string l, float lado)
            {
                var b = new Brazo { hombro = F("Hombro" + l), giro = F("Giro" + l), palma = F("Palma" + l) };
                b.m = new Miembro(F("Brazo" + l), F("Ante" + l), F("Mano" + l), F("Dedos1" + l).position, lado, false, fr, fr);
                b.dedos = new Dedos(F, l, lado, fr);
                Quaternion baja = Quaternion.AngleAxis(-lado * Abre, Vector3.forward);
                b.cuelgaS = baja * DeRaiz(b.m.sup); b.cuelgaI = baja * DeRaiz(b.m.inf); b.cuelgaM = baja * DeRaiz(b.m.punta);
                Quaternion h = Quaternion.Inverse(b.hombro.rotation);
                b.enHombro = h * b.m.sup.rotation; b.dirHombro = h * (b.m.inf.position - b.m.sup.position).normalized; b.giroRest = b.giro.localRotation;
                b.aPalma = Quaternion.Inverse(b.m.punta.rotation) * (b.palma.position - b.m.punta.position);
                return b;
            }
            L = Un("L", -1); R = Un("R", 1);
            Miembro Pierna(string l, float lado) => new Miembro(F("Pierna" + l), F("Pant" + l), F("Pie" + l), F("Punta" + l).position, lado, true, fr, up);
            piernaL = Pierna("L", -1); piernaR = Pierna("R", 1);
            // el pie plano y dónde pisa: el tobillo, con la pierna derecha para abajo
            Quaternion Plano(Miembro m) => inv * Quaternion.FromToRotation(m.punta.position - m.sup.position, -up) * m.punta.rotation;
            Vector3 Pisa(Miembro m) { Vector3 a = inv * (m.sup.position - raiz.position); return new Vector3(a.x * 1.12f, a.y - Vector3.Distance(m.punta.position, m.sup.position), a.z); }
            planoL = Plano(piernaL); planoR = Plano(piernaR); pisaL = Pisa(piernaL); pisaR = Pisa(piernaR);
            Vector3 Yema(string dedo, out Transform hueso)
            {
                Transform a = F(dedo + "1R"), b = F(dedo + "2R"); hueso = b;
                return b.InverseTransformPoint(b.position + (b.position - a.position) * 0.95f);
            }
            yemaI = Yema("Indice", out indice); yemaP = Yema("Pulgar", out pulgar);
            Transform pa = F("PeloA"), pb = F("PeloB");
            if (pa && pb) melena = new Colgante(pa, pb, pb.position + (pb.position - pa.position).normalized * 0.09f);

            Canasto = F("Canasto");
            if (Canasto) { canastoRest = DeRaiz(Canasto); Canasto.SetParent(modelo, true); Canasto.gameObject.SetActive(false); }
            raqueta = F("Raqueta");
            if (raqueta) MedirRaqueta(inv);
            Parpados(0);
            foreach (var s in modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                piel = s;
                var c = s.localBounds; c.Expand(1.2f); s.localBounds = c;       // sentado o saltando se sale de la caja de reposo
            }
            if (clips == null || clips.Length == 0) return;
            var an = modelo.GetComponent<Animator>(); if (!an) an = modelo.gameObject.AddComponent<Animator>();
            anim = new Animador(an, clips);
        }

        public void Soltar() => anim?.Soltar();

        // rapidez en m/s; aire y cruza 0..1 (en el brinco, con los brazos cruzados); mira: a quién sigue con la cabeza, y cuánto.
        // apoyado: el canasto está en el piso, al lado.
        public void Mover(in PosePeon p, float rapidez, float aire, float cruza, Vector3 mira, float cuanto, bool apoyado, float dt)
        {
            reloj += dt;
            Clip(rapidez, aire, cruza, dt);
            Quaternion rot = raiz.rotation;
            // ---------- cadera, torso y cabeza ----------
            float respira = Mathf.Sin(reloj * 2.1f);
            cadera.position += rot * (p.cadera * escala);
            Vector3 der = rot * Vector3.right, fr = rot * Vector3.forward;
            Girar(torso, der, p.adelante * 0.5f + 0.5f * respira); Girar(pecho, der, p.adelante * 0.5f);
            Girar(torso, fr, -p.lado * 0.5f); Girar(pecho, fr, -p.lado * 0.5f);
            Girar(torso, Vector3.up, p.giro * 0.4f); Girar(pecho, Vector3.up, p.giro * 0.6f);
            float py = p.cabezaGiro, pp = p.cabeza;
            if (cuanto > 0)
            {
                Vector3 d = Quaternion.Inverse(rot) * (mira - cabeza.position);
                float a = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -60, 60), b = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -25, 25);
                py += a * cuanto; pp += b * cuanto;
            }
            Girar(cuello, Vector3.up, py * 0.4f); Girar(cabeza, Vector3.up, py * 0.6f);
            Vector3 d2 = Quaternion.AngleAxis(py, Vector3.up) * der;
            // la cabeza va derecha aunque el torso se incline: compensa la mitad
            float niv = -0.5f * p.adelante;
            Girar(cuello, d2, (pp + niv) * 0.35f); Girar(cabeza, d2, (pp + niv) * 0.65f);
            Girar(cuello, fr, p.cabezaLado * 0.3f); Girar(cabeza, fr, p.cabezaLado * 0.7f);

            // ---------- pies ----------
            if (p.pies > 0.001f)
            {
                piernaL.Leer(); piernaR.Leer();
                Pie(piernaL, rot, planoL, pisaL, p.pieL, p.puntaL, p.pies); Pie(piernaR, rot, planoR, pisaR, p.pieR, p.puntaR, p.pies);
            }
            // ---------- brazos ----------
            Quaternion t = pecho.rotation * pechoInv;
            Hombro(L, p.L, t); Hombro(R, p.R, t);
            Vector3 medio = (L.m.sup.position + R.m.sup.position) * 0.5f;
            Aplicar(L, p.L, t, medio); Aplicar(R, p.R, t, medio);
            float kd = 1 - Mathf.Exp(-20f * dt);
            L.dedos.Cerrar(Vector3.Lerp(PosesPeon.Suelta, p.L.cierra, p.L.usa), kd); R.dedos.Cerrar(Vector3.Lerp(enLaMano ? PosesPeon.Puno : PosesPeon.Suelta, p.R.cierra, p.R.usa), kd);
            // ---------- cara, pelo y canasto ----------
            Parpados(Mathf.Max(p.ojos, Paso.Parpadeo(reloj + azar * 7f)));
            cejas.localPosition = cejasRest; cejas.position += cabeza.rotation * cabezaInv * Vector3.up * (0.014f * escala * p.cejas);
            labios.localScale = new Vector3(1 + 0.08f * p.boca, 1 + 0.7f * p.boca, 1);
            melena?.Mover(Mathf.Max(dt, 1e-4f));
            if (Canasto && Canasto.gameObject.activeSelf)
            {
                Vector3 manos = (ManoL + ManoR) * 0.5f + rot * new Vector3(0, 0.02f, 0) * escala;
                enPiso = Mathf.MoveTowards(enPiso, apoyado ? 1 : 0, dt / 0.22f);
                if (enPiso <= 0) piso = raiz.position + rot * new Vector3(-0.5f, 0.1f, 0.12f) * escala;
                float s = Paso.Pase(enPiso);
                Canasto.SetPositionAndRotation(Vector3.Lerp(manos, piso, s), rot * Quaternion.AngleAxis(p.vuelco * (1 - s), Vector3.right) * canastoRest);
            }
            else enPiso = 0;
        }

        // La raqueta: en la mano para sacar y festejar; en la espalda, con el mango asomando por el hombro, cuando las usa para
        // cosechar o llevar el canasto.
        const float MangoAdelante = 50f;                    // cuánto sale el mango hacia adelante con el brazo colgando (raqueta, plantel.py)
        void MedirRaqueta(Quaternion inv)
        {
            Quaternion abre = Quaternion.AngleAxis(Abre, Vector3.forward), q0 = inv * raqueta.rotation;
            Vector3 largo = abre * (Quaternion.AngleAxis(-MangoAdelante, Vector3.right) * Vector3.down), cara = abre * Vector3.right;
            Quaternion espalda = Quaternion.LookRotation(new Vector3(-0.42f, -1f, -0.06f), Vector3.back) * Quaternion.Inverse(Quaternion.LookRotation(largo, cara)) * q0;
            Vector3 medio = (L.m.sup.position + R.m.sup.position) * 0.5f;
            raqManoP = R.m.punta.InverseTransformPoint(raqueta.position); raqManoQ = Quaternion.Inverse(R.m.punta.rotation) * raqueta.rotation;
            raqEspaldaP = pecho.InverseTransformPoint(medio + raiz.rotation * new Vector3(0.13f, 0.1f, -0.17f) * escala);
            raqEspaldaQ = Quaternion.Inverse(pecho.rotation) * raiz.rotation * espalda;
            enLaMano = true; Empunar(false);
        }
        public void Empunar(bool si)
        {
            if (!raqueta || enLaMano == si) return;
            enLaMano = si;
            raqueta.SetParent(si ? R.m.punta : pecho, false);
            raqueta.localPosition = si ? raqManoP : raqEspaldaP; raqueta.localRotation = si ? raqManoQ : raqEspaldaQ;
        }

        void Clip(float rapidez, float aire, float cruza, float dt)
        {
            for (int i = 0; i < huesos.Length; i++) huesos[i].localRotation = reposo[i];
            cadera.localPosition = caderaRest;
            if (anim == null) return;
            // Paso.cs está medido con las piernas del rasta: al que las tiene más largas, el mismo paso le rinde más
            float v = rapidez * CaderaRasta / (CaderaCurri * escala);
            fase = Paso.Avanza(fase, v, dt);
            var m = Paso.Mezcla(v); float k = 1 - aire;
            anim.Limpiar();
            anim.Poner("Quieto", m.quieto * k * (1 - cruza), reloj); anim.Poner("Espera", m.quieto * k * cruza, reloj);
            anim.Poner("Camina", m.camina * k, fase * anim.Largo("Camina"));
            anim.Poner("Trota", m.trota * k, (fase + Paso.FaseTrota) * anim.Largo("Trota"));
            anim.Poner("Corre", m.corre * k, (fase + Paso.FaseCorre) * anim.Largo("Corre"));
            anim.Poner("Aire", aire, reloj);
            anim.Evaluar();
        }

        static void Girar(Transform t, Vector3 eje, float grados) { if (grados != 0) t.rotation = Quaternion.AngleAxis(grados, eje) * t.rotation; }

        void Pie(Miembro m, Quaternion rot, Quaternion plano, Vector3 pisa, Vector3 donde, float punta, float k)
        {
            Vector3 meta = modelo.position + rot * (pisa + donde * escala);
            m.Alcanzar(meta, rot * new Vector3(m.lado * 0.16f, 0.25f, 1f), rot * Quaternion.Euler(-punta, m.lado * 7f, 0) * plano, k, 0);
        }

        // Con el brazo arriba, el hombro sube: sin eso la axila se estira.
        static void Hombro(Brazo b, in PoseBrazo p, Quaternion t)
        {
            if (p.usa <= 0.001f) return;
            float alto = Mathf.Lerp((Peones.Giro(p.z, p.b) * Vector3.down).y, p.mano.y / 0.55f, p.ik);
            Girar(b.hombro, t * Vector3.forward, b.m.lado * HombroSube * Mathf.Clamp01(alto) * p.usa);
        }

        void Aplicar(Brazo b, in PoseBrazo p, Quaternion t, Vector3 medio)
        {
            var m = b.m;
            if (p.usa > 0.001f)
            {
                m.Leer();
                Quaternion s0 = m.sup.rotation, i0 = m.inf.rotation, p0 = m.punta.rotation;
                Quaternion s = Quaternion.identity, i = s, q = s;
                if (p.ik < 0.999f)
                {
                    Quaternion g = t * Peones.Giro(p.z, p.b, p.t), a = g * Peones.Giro(0, p.c);
                    s = g * b.cuelgaS; i = a * b.cuelgaI; q = a * b.cuelgaM;
                }
                if (p.ik > 0.001f)
                {
                    Vector3 dedos = t * p.dedos, pulgar = t * p.pulgar;
                    if (p.quiebre != 0) { Vector3 eje = Vector3.Cross(dedos, pulgar).normalized; var w = Quaternion.AngleAxis(p.quiebre, eje); dedos = w * dedos; pulgar = w * pulgar; }
                    Quaternion mano = m.Punta(dedos, pulgar);
                    m.Alcanzar(medio + t * (p.mano * escala) - mano * b.aPalma, t * p.codo, mano, 1);
                    if (p.ik < 0.999f) { s = Quaternion.Slerp(s, m.sup.rotation, p.ik); i = Quaternion.Slerp(i, m.inf.rotation, p.ik); q = Quaternion.Slerp(q, m.punta.rotation, p.ik); }
                    else { s = m.sup.rotation; i = m.inf.rotation; q = m.punta.rotation; }
                }
                m.sup.rotation = Quaternion.Slerp(s0, s, p.usa); m.inf.rotation = Quaternion.Slerp(i0, i, p.usa); m.punta.rotation = Quaternion.Slerp(p0, q, p.usa);
            }
            Torsion(b);
        }

        // Lo que el brazo gira sobre su propio eje se reparte entre el hombro y el codo: todo junto en el hombro lo retuerce.
        static void Torsion(Brazo b)
        {
            var m = b.m;
            Quaternion todo = m.sup.rotation, i = m.inf.rotation, h = b.hombro.rotation;
            Quaternion sin = Quaternion.FromToRotation(h * b.dirHombro, (m.inf.position - m.sup.position).normalized) * h * b.enHombro;
            m.sup.rotation = Quaternion.Slerp(sin, todo, 0.3f);
            b.giro.rotation = Quaternion.Slerp(sin, todo, 0.75f) * b.giroRest;
            m.inf.rotation = i;                                 // la mano cuelga del antebrazo: queda donde estaba
        }

        void Parpados(float k)
        {
            var e = k < 0.03f ? Vector3.zero : new Vector3(1, Mathf.Clamp01(k), 1);
            parpL.localScale = e; parpR.localScale = e;
        }

        // Los brazos y la cabeza en una pose de ángulos, desde el reposo y sin suavizar (para los tests).
        public void Posar(in Peones.Pose p)
        {
            for (int i = 0; i < huesos.Length; i++) huesos[i].localRotation = reposo[i];
            Quaternion rot = raiz.rotation, t = pecho.rotation * pechoInv; Vector3 medio = (L.m.sup.position + R.m.sup.position) * 0.5f;
            Aplicar(L, new PoseBrazo { usa = 1, b = p.bL, z = p.zL, t = p.tL, c = p.cL }, t, medio);
            Aplicar(R, new PoseBrazo { usa = 1, b = p.bR, z = p.zR, t = p.tR, c = p.cR }, t, medio);
            cabeza.rotation = rot * Peones.Giro(p.hZ, p.hA) * Quaternion.Inverse(rot) * cabeza.rotation;
        }
    }
}
