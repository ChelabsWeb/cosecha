// El Gordo afuera del mostrador: lo que hace Corrida.cs, dibujado. El clip de caminar, trotar o correr (Gordo.fbx trae los suyos),
// y arriba lo propio: la panza que rebota, el mate que no suelta ni volando, el manotazo cuando te tiene cerca, el puño en alto,
// las manos en las rodillas cuando no da más, y la cara cada vez más colorada.
using UnityEngine;

namespace Cosecha
{
    public sealed partial class Gordo
    {
        [Tooltip("Los clips que trae Gordo.fbx. Solo los usa el del mostrador, cuando sale a correrte.")]
        public AnimationClip[] clips;

        public static readonly string[] ClipsDeCorrer = { "Quieto", "Camina", "Trota", "Corre", "Aire", "Cae" };
        public static readonly string[] HuesosDePiernas = { "Cadera", "PiernaL", "PantL", "PieL", "PuntaL", "PiernaR", "PantR", "PieR", "PuntaR" };
        public const float Zancada = 0.92f / 0.79f;        // Paso.cs está medido con las piernas del rasta: él, más corto, da más pasos (gordo.py, «PISADA»)
        const float Flota = 0.026f;                        // lo que los clips lo dejan arriba del piso

        // Lo que se ve de afuera.
        public bool Suelto { get; private set; }
        public Vector3 CaraPos => (ojos ? ojos.position : transform.position + up * 1.85f) - Frente * 0.1f;
        public Vector3 Frente => giroQ * fwd;
        public Vector3 Orejas(int lado) => CaraPos + giroQ * right * (0.27f * lado) + up * 0.02f;
        public Transform Cabeza => cabeza;
        public Vector3 ManoDerecha => manoR != null ? manoR.punta.position : transform.position + up;

        Quaternion giroQ = Quaternion.identity;             // cuánto está girado respecto de cómo atiende
        Transform[] huesos; Vector3[] hPos, hEsc; Quaternion[] hRot, dRot; Vector3[] dPos; float mezcla = 1, mezclaDura = 0.2f;
        Vector3 pos0; Quaternion rot0; Animador anim; Renderer piernas, piel; int pielIdx = -1, piernasIdx = -1;
        float faseP, reloj, manotazo, punoAlto, agotado, agarrando, caeT = 9, rabia, rabiaPuesta = -1, cachT = 9, busca, aireK;
        MaterialPropertyBlock mpb; static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color Rojo = new Color(0.93f, 0.33f, 0.24f);

        void ArmarCorrida()
        {
            pos0 = transform.position; rot0 = transform.rotation;
            var l = new System.Collections.Generic.List<Transform>(transform.GetComponentsInChildren<Transform>(true)); l.Remove(transform);
            huesos = l.ToArray(); int n = huesos.Length;
            hPos = new Vector3[n]; hRot = new Quaternion[n]; hEsc = new Vector3[n]; dPos = new Vector3[n]; dRot = new Quaternion[n];
            for (int i = 0; i < n; i++) { hPos[i] = huesos[i].localPosition; hRot[i] = huesos[i].localRotation; hEsc[i] = huesos[i].localScale; }
            foreach (var s in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (s.name == "GordoPiernas") { piernas = s; s.enabled = false; } else piel = s;
                var b = s.localBounds; b.Expand(1.4f); s.localBounds = b;          // corriendo o acostado se sale de la caja de reposo
            }
            int Piel(Renderer r) { if (r) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) if (ms[i] && ms[i].name.StartsWith("M_GordoSkin")) return i; } return -1; }
            pielIdx = Piel(piel); piernasIdx = Piel(piernas);
            var an = GetComponent<Animator>(); if (an) an.enabled = false;
        }

        // Guarda cómo está para salir de ahí de a poco.
        void Congelar(float dura) { for (int i = 0; i < huesos.Length; i++) { dPos[i] = huesos[i].localPosition; dRot[i] = huesos[i].localRotation; } mezcla = 0; mezclaDura = dura; }
        void Descongelar(float dt)
        {
            if (mezcla >= 1) return;
            mezcla = Mathf.Min(1, mezcla + dt / mezclaDura); float k = Paso.Pase(mezcla);
            for (int i = 0; i < huesos.Length; i++) { huesos[i].localPosition = Vector3.Lerp(dPos[i], huesos[i].localPosition, k); huesos[i].localRotation = Quaternion.Slerp(dRot[i], huesos[i].localRotation, k); }
        }
        void Reposar() { for (int i = 0; i < huesos.Length; i++) { huesos[i].localPosition = hPos[i]; huesos[i].localRotation = hRot[i]; huesos[i].localScale = hEsc[i]; } }

        // ---------- lo que le pide el juego ----------
        // Le dio en la cara: la cabeza para atrás, los ojos cerrados y el mate a la mitad.
        public void Cachetazo() { cachT = 0; mateT = -1; mateEn = 25f; line = queued = null; panzaV += 0.5f; }

        void Salir()
        {
            if (Suelto) return;
            Suelto = true; Congelar(0.16f); mateT = -1; faseP = 0; caeT = 9; manotazo = punoAlto = agotado = agarrando = busca = 0;
            if (piernas) piernas.enabled = true;
            var an = GetComponent<Animator>(); if (!an) an = gameObject.AddComponent<Animator>();
            an.enabled = true;
            if (clips != null && clips.Length > 0) anim = new Animador(an, clips);
        }

        void Entrar()
        {
            if (!Suelto) return;
            Suelto = false; anim?.Soltar(); anim = null;
            var an = GetComponent<Animator>(); if (an) an.enabled = false;
            transform.SetPositionAndRotation(pos0, rot0); giroQ = Quaternion.identity;
            Congelar(0.35f); Reposar();
            if (piernas) piernas.enabled = false;
            mateEn = 3f; fist = talk = 0; gap = 6f;
        }

        void OnDestroy() => anim?.Soltar();

        // Después de que el juego movió la corrida.
        void LateUpdate()
        {
            if (!armado || puesto != Puesto.Mostrador || !g) return;
            var c = g.Corrida; bool afuera = c != null && c.EnLaCalle;
            if (afuera && !Suelto) Salir(); else if (!afuera && Suelto) Entrar();
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Colorear(c, dt);
            if (Suelto) Correr(c, dt);
        }

        void Colorear(Corrida c, float dt)
        {
            float meta = c == null || !c.Activa || c.fase == Corrida.Fase.Entra ? 0 : c.fase == Corrida.Fase.Golpe ? 0.1f : c.fase == Corrida.Fase.Vuelve ? 0.3f : c.fase == Corrida.Fase.Bufa ? 0.95f : 0.72f;
            rabia = Mathf.MoveTowards(rabia, meta, dt * (meta > rabia ? 0.75f : 0.35f));
            if (!piel || pielIdx < 0 || Mathf.Abs(rabia - rabiaPuesta) < 0.004f) return;
            rabiaPuesta = rabia; mpb ??= new MaterialPropertyBlock(); mpb.Clear();
            var m = piel.sharedMaterials[pielIdx];
            mpb.SetColor(BaseColorId, Color.Lerp(m.GetColor(BaseColorId), m.GetColor(BaseColorId) * Rojo, 0.62f * rabia));
            piel.SetPropertyBlock(rabia > 0.001f ? mpb : null, pielIdx);
            if (piernasIdx >= 0) piernas.SetPropertyBlock(rabia > 0.001f ? mpb : null, piernasIdx);
        }

        static void Girar(Transform t, Vector3 eje, float grados) { if (grados != 0) t.rotation = Quaternion.AngleAxis(grados, eje) * t.rotation; }

        void Correr(Corrida c, float dt)
        {
            reloj += dt; float t = Time.time;
            var f = c.fase; float rap = c.Valla || f == Corrida.Fase.Salto || f == Corrida.Fase.Entra ? 0 : c.v.magnitude;
            // ---------- dónde está ----------
            giroQ = Quaternion.AngleAxis(Vector3.SignedAngle(fwd, new Vector3(Mathf.Sin(c.yaw), 0, Mathf.Cos(c.yaw)), up), up);
            Vector3 F = giroQ * fwd, D = giroQ * right;
            float piso = Mathf.Lerp(GroundShape.Height(c.p.x, c.p.y), pos0.y, f == Corrida.Fase.Salto || f == Corrida.Fase.Entra ? 1 : 0);
            transform.SetPositionAndRotation(new Vector3(c.p.x, piso + c.alto - Flota, c.p.y), Quaternion.AngleAxis(c.cabeceo, D) * giroQ * rot0);
            // ---------- el clip ----------
            Reposar();
            bool enAire = c.Valla || (f == Corrida.Fase.Salto && c.alto > 0.05f) || (f == Corrida.Fase.Entra && c.alto > 0.05f);
            aireK = Mathf.MoveTowards(aireK, enAire ? 1 : 0, dt / 0.12f);
            float vp = rap * Zancada; faseP = Paso.Avanza(faseP, vp, dt); caeT += dt;
            float cae = Paso.Cae(caeT, vp);
            if (anim != null)
            {
                var m = Paso.Mezcla(vp); float k = (1 - aireK) * (1 - cae);
                anim.Limpiar();
                anim.Poner("Quieto", m.quieto * k, reloj); anim.Poner("Camina", m.camina * k, faseP * anim.Largo("Camina"));
                anim.Poner("Trota", m.trota * k, (faseP + Paso.FaseTrota) * anim.Largo("Trota")); anim.Poner("Corre", m.corre * k, (faseP + Paso.FaseCorre) * anim.Largo("Corre"));
                anim.Poner("Aire", aireK, reloj); anim.Poner("Cae", cae * (1 - aireK), Paso.CaeDesde + caeT, false);
                anim.Evaluar();
            }
            // ---------- qué está haciendo con el cuerpo ----------
            Vector3 yo = g.player.cam.transform.position; Vector3 hacia = yo - cabeza.position; float dist = new Vector2(hacia.x, hacia.z).magnitude;
            bool acostado = c.cabeceo > 30;
            float Va(float v, float meta, float s) => Mathf.MoveTowards(v, meta, dt / s);
            agotado = Va(agotado, f == Corrida.Fase.Bufa ? 1 : f == Corrida.Fase.Vuelve && c.cansado ? 0.35f : 0, 0.35f);
            agarrando = Va(agarrando, f == Corrida.Fase.Agarra ? 1 : 0, 0.18f);
            manotazo = Va(manotazo, f == Corrida.Fase.Corre && c.ve && dist < 3.4f && !c.Valla ? 1 : 0, 0.22f);
            punoAlto = Va(punoAlto, f == Corrida.Fase.Corre && line != null && manotazo <= 0 && !c.Valla ? 1 : 0, 0.25f);
            busca = Va(busca, f == Corrida.Fase.Busca && rap < 0.5f ? 1 : 0, 0.3f);
            float jadea = Mathf.Sin(reloj * 8.5f);
            float ag = Paso.Pase(agotado), mano = Paso.Pase(manotazo);
            float adelante = 46f * ag + 2.5f * jadea * ag + 9f * mano - 6f * agarrando;
            Girar(cuerpo, D, adelante * 0.62f); Girar(pecho, D, adelante * 0.38f);
            Girar(cuerpo, up, busca * 22f * Mathf.Sin(reloj * 1.5f));
            pecho.localScale = Vector3.one * (1 + (0.02f * ag + 0.008f) * jadea);
            // la panza rebota con cada paso y con cada golpe contra el piso
            float salta = Mathf.Clamp01(vp / 5f) * (1 - aireK);
            Paso.Resorte(ref panza, ref panzaV, 0.03f * salta * Mathf.Cos(faseP * 4 * Mathf.PI) + 0.012f * ag * jadea, 210f, 8f, dt);
            panza = Mathf.Clamp(panza, -0.06f, 0.06f); barriga.position += transform.up * panza;
            // ---------- la cabeza te sigue; agotado, cuelga ----------
            Vector3 mira = c.ve || f == Corrida.Fase.Agarra || f == Corrida.Fase.Salto ? hacia : new Vector3(c.Meta.x, cabeza.position.y, c.Meta.y) - cabeza.position;
            if (busca > 0) mira = Quaternion.AngleAxis(48f * busca * Mathf.Sin(reloj * 2.1f), up) * F;
            if (f == Corrida.Fase.Vuelve) mira = F;
            float my = Mathf.Clamp(Vector3.SignedAngle(F, Vector3.ProjectOnPlane(mira, up), up), -65, 65), mp = Mathf.Clamp(Mathf.Atan2(mira.y, new Vector2(mira.x, mira.z).magnitude) * Mathf.Rad2Deg, -25, 30);
            mp = Mathf.Lerp(mp, -22f + 5f * jadea, ag) + 3f * talk * Mathf.Sin(t * 9f);
            Vector3 look = Quaternion.AngleAxis(my, up) * Quaternion.AngleAxis(-mp, D) * F;
            cabeza.rotation = Quaternion.FromToRotation(F, look) * giroQ * headRest;
            cabeza.localScale = headScale * (1 + (g.pegue ? g.pegue.Cabezon : 0));
            // ---------- los brazos ----------
            manoR.Leer(); manoL.Leer();
            // el mate: siempre derecho, adelante del pecho. Acostado lo lleva bien al frente
            Vector3 mateEnMano = manoL.sup.position + (acostado ? F * 0.5f + up * 0.06f - D * 0.05f : F * 0.34f - up * (0.24f - 0.05f * jadea * ag) - D * 0.06f);
            manoL.Alcanzar(mateEnMano, (-D * 0.8f - up * 0.7f).normalized, giroQ * manoLRest, acostado ? 1 : 0.92f, 0);
            Vector3 hR = manoR.sup.position;
            if (acostado) manoR.Alcanzar(hR + F * 0.52f + up * 0.04f, (D - up * 0.2f).normalized, manoR.Punta(F, -D), 1, 0.3f);
            else if (agarrando > 0)
            {
                // te tiene del cuello de la remera: el puño entra al cuadro por abajo, entre su cara y vos
                Vector3 donde = yo + Vector3.down * 0.2f - F * 0.4f + D * 0.17f + (up * Mathf.Sin(reloj * 23f) + D * Mathf.Sin(reloj * 17f)) * 0.018f;
                manoR.Alcanzar(donde, (D * 0.7f - up).normalized, manoR.Punta((F * 0.8f + up * 0.35f).normalized, (-D * 0.8f + up * 0.4f).normalized), Paso.Pase(agarrando), 0.35f);
            }
            else if (ag > 0) { var rod = PlantField.FindDeep(transform, "PantR"); if (rod) manoR.Alcanzar(rod.position + F * 0.12f + up * 0.05f, (D - F * 0.3f).normalized, manoR.Punta((F * 0.5f - up * 0.6f).normalized, -D), ag, 0.3f); }
            else if (manotazo > 0)
            {
                Vector3 d = (yo + Vector3.down * 0.25f - hR).normalized; float zarpa = 0.06f * Mathf.Sin(reloj * 13f);
                manoR.Alcanzar(hR + d * (0.56f + zarpa) + D * zarpa, (D * 0.8f - up * 0.6f).normalized, manoR.Punta(d, -D), mano, 0.35f);
            }
            else if (punoAlto > 0) manoR.Alcanzar(hR + up * (0.36f + 0.06f * Mathf.Sin(reloj * 15f)) + F * 0.22f + D * 0.1f, (D - up * 0.3f).normalized, manoR.Punta((up + F * 0.25f).normalized, -D), Paso.Pase(punoAlto), 0.35f);
            else if (busca > 0) manoR.Alcanzar(CaraPos + up * (0.21f + 0.012f * Mathf.Sin(reloj * 19f)) + D * 0.16f + F * 0.02f, (D + up * 0.2f).normalized, manoR.Punta((up * 0.5f - D * 0.8f).normalized, -F), Paso.Pase(busca), 0.3f);
            // ---------- la cara ----------
            talk = Mathf.Lerp(talk, Revealing ? 1 : 0, 1 - Mathf.Exp(-dt * 10f)); angry = Mathf.Lerp(angry, ag > 0.5f ? 0.2f : 1f, 1 - Mathf.Exp(-dt * 5f));
            CaraTick(dt, t, 0.35f * ag, Mathf.Max(talk * (0.5f + 0.5f * Mathf.Abs(Mathf.Sin(t * 17f) * Mathf.Sin(t * 6.3f + 1))), 0.55f * ag * (0.6f + 0.4f * jadea), 0.35f * mano));
            Descongelar(dt);
        }

        // Tocó el piso después de una valla o del panzazo.
        public void Aterriza() { caeT = 0; panzaV -= 0.9f; }
    }
}
