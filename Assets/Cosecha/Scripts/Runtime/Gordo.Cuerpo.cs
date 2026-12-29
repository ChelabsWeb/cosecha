// El cuerpo del Gordo: Gordo.fbx es una sola piel con huesos (gordo.py). Respira, se hamaca y te sigue con la cabeza; las
// manos quedan plantadas en el mostrador mientras el cuerpo se mueve (Miembro.cs). Al hablar gesticula con la derecha
// (GestosGordo.cs): si golpea la mesa, le rebota la panza. Cada tanto, callado, toma mate.
using UnityEngine;

namespace Cosecha
{
    public sealed partial class Gordo
    {
        Transform pecho, barriga, bigote, hombroR, hombroL, bombilla;
        Miembro manoR, manoL;
        Quaternion cuerpoRest, pechoRest, headRest, cejaLRest, cejaRRest, bigoteRest, hombroRRest, hombroLRest, manoRRest, manoLRest;
        Vector3 manoRPos, manoLPos, codoR, codoL, bombillaOff, barrigaRest;
        Vector3 mouthScale, eyesScale, headScale = Vector3.one, cejaLPos, cejaRPos;
        Vector3 fwd, up = Vector3.up, right;
        float blinkT = 2.5f, blink, talk, fist, angry;
        float gestoT; GestoGordo gesto; bool gesticula;
        float mateT = -1, mateEn = 6f;          // el sorbo (segundos, o -1) y cuánto falta para el próximo
        float panza, panzaV, ladeo;
        bool armado;
        public const float AlzaBrujo = 0.075f;

        // De sus ejes al mundo.
        Vector3 Mundo(Vector3 v) => right * v.x + up * v.y + fwd * v.z;

        // Se mide una vez, como viene el modelo: apoyado en el mostrador.
        void ArmarCuerpo()
        {
            armado = true; ArmarCorrida();
            fwd = frente ? Vector3.ProjectOnPlane(frente.position - transform.position, up).normalized : transform.forward;
            right = Vector3.Cross(up, fwd);
            Transform F(string n) => PlantField.FindDeep(transform, n);
            pecho = F("Pecho"); barriga = F("Barriga"); bigote = F("Bigote"); bombilla = F("Bombilla");
            hombroR = F("HombroR"); hombroL = F("HombroL");
            cuerpoRest = cuerpo.rotation; pechoRest = pecho.localRotation; headRest = cabeza.rotation; headScale = cabeza.localScale;
            hombroRRest = hombroR.localRotation; hombroLRest = hombroL.localRotation; barrigaRest = barriga.localPosition; bigoteRest = bigote.localRotation;
            mouthScale = boca.localScale; eyesScale = ojos.localScale;
            cejaLRest = cejaL.localRotation; cejaLPos = cejaL.localPosition; cejaRRest = cejaR.localRotation; cejaRPos = cejaR.localPosition;
            Miembro Brazo(string l, float lado, Vector3 pulgar) { Transform m = F("Mano" + l); return new Miembro(F("Brazo" + l), F("Ante" + l), m, m.position + fwd * 0.1f, lado, false, Vector3.zero, pulgar); }
            manoR = Brazo("R", 1, -right); manoL = Brazo("L", -1, up);
            manoRPos = manoR.punta.position; manoRRest = manoR.punta.rotation; manoLPos = manoL.punta.position; manoLRest = manoL.punta.rotation;
            // la mesa del primo es más alta que el mostrador: ahí apoya más arriba, si no las manos quedan hundidas en el paño
            Vector3 alza = up * (puesto == Puesto.Brujo ? AlzaBrujo : 0); manoRPos += alza; manoLPos += alza;
            Vector3 Codo(Miembro m) => (m.inf.position - (m.sup.position + m.punta.position) * 0.5f).normalized;
            codoR = Codo(manoR); codoL = Codo(manoL);
            bombillaOff = Quaternion.Inverse(manoLRest) * (bombilla.position - manoL.punta.position);
            mateEn = GestosGordo.Espera((float)rnd.NextDouble()) * 0.6f;
        }

        void EmpezarGesto(string categoria) { gesto = GestosGordo.De(categoria, rnd.Next(1000)); gestoT = 0; gesticula = true; }

        void Animate(float dt, float t)
        {
            if (!armado) return;
            float k = 1 - Mathf.Exp(-dt * 10f);
            bool hablando = line != null;
            talk = Mathf.Lerp(talk, Revealing ? 1 : 0, k);
            angry = Mathf.Lerp(angry, hablando ? 1 : 0.35f, 1 - Mathf.Exp(-dt * 5f));
            if (hablando && !gesticula) EmpezarGesto(categoria);
            if (!hablando) gesticula = false;
            float gestoAntes = gestoT; gestoT += dt;
            bool conMano = hablando && lineT < lineDur - 0.6f;
            fist = Mathf.MoveTowards(fist, conMano ? 1 : 0, dt / 0.28f);
            float usa = fist * fist * (3 - 2 * fist);

            // el mate: solo callado. Si le toca hablar, lo baja
            if (mateT < 0) { mateEn -= dt; if (mateEn <= 0 && !hablando && queued == null) mateT = 0; }
            else
            {
                if (hablando && mateT < GestosGordo.Lleva + GestosGordo.Chupa) mateT = Mathf.Max(GestosGordo.Lleva + GestosGordo.Chupa, GestosGordo.Sorbo - mateT * (GestosGordo.Sorbo - GestosGordo.Lleva - GestosGordo.Chupa) / GestosGordo.Lleva);
                mateT += dt;
                if (mateT >= GestosGordo.Sorbo) { mateT = -1; mateEn = GestosGordo.Espera((float)rnd.NextDouble()); }
            }
            float sorbo = GestosGordo.Mate(mateT);
            // el fajo en la cara (Gordo.Corre.cs)
            cachT += dt; float cach = cachT > 3f ? 0 : Mathf.Clamp01(cachT / 0.05f) * Mathf.Exp(-3.4f * cachT), tiembla = 0.9f * rabia * Mathf.Sin(t * 43f);

            // ---------- hacia dónde está el jugador ----------
            Vector3 target = g ? g.player.cam.transform.position : transform.position + fwd * 3 + up * 1.6f;
            Vector3 d = (target - cabeza.position).normalized, flat = Vector3.ProjectOnPlane(d, up).normalized;
            float yaw = Mathf.Clamp(Vector3.SignedAngle(fwd, flat, up), -55, 55), alto = Mathf.Asin(Mathf.Clamp(Vector3.Dot(d, up), -1, 1)) * Mathf.Rad2Deg;

            // ---------- el torso: respira, se hamaca, gira un poco hacia vos y se tira para adelante cuando grita ----------
            float breath = Mathf.Sin(t * 1.7f);
            ladeo = Mathf.Lerp(ladeo, yaw * 0.2f, 1 - Mathf.Exp(-dt * 2.5f));
            float adelante = 5f * usa * (gesto == GestoGordo.Revolea ? -0.6f : 1f) - 4f * sorbo + 0.8f * breath - 13f * cach + tiembla;
            cuerpo.rotation = Quaternion.AngleAxis(ladeo * 0.4f, up) * Quaternion.AngleAxis(1.3f * Mathf.Sin(t * 0.6f), fwd) * Quaternion.AngleAxis(adelante * 0.5f, right) * cuerpoRest;
            pecho.localRotation = pechoRest;
            pecho.rotation = Quaternion.AngleAxis(ladeo * 0.6f, up) * Quaternion.AngleAxis(adelante * 0.5f, right) * pecho.rotation;
            pecho.localScale = Vector3.one * (1 + 0.008f * breath);
            // los hombros suben al respirar hondo y al decir «¿y a mí qué?»
            float sube = 2f * breath + (gesto == GestoGordo.Revolea ? 9f * usa : 0);
            hombroR.localRotation = hombroRRest; hombroL.localRotation = hombroLRest;
            hombroR.rotation = Quaternion.AngleAxis(sube, fwd) * hombroR.rotation; hombroL.rotation = Quaternion.AngleAxis(-sube, fwd) * hombroL.rotation;

            // la panza: un resorte flojo. La sacuden los golpes en la mesa y la risa
            if (gesticula && gesto == GestoGordo.Golpe && fist > 0.5f && GestosGordo.Pega(gestoAntes, gestoT)) panzaV += 0.75f;
            Paso.Resorte(ref panza, ref panzaV, talk * 0.006f * Mathf.Sin(t * 11f), 190f, 7f, dt);
            panza = Mathf.Clamp(panza, -0.05f, 0.05f);
            barriga.localPosition = barrigaRest;
            barriga.position += up * panza + fwd * (0.006f * breath - 0.4f * Mathf.Abs(panza));

            // ---------- la cabeza ----------
            float pitch = Mathf.Clamp(alto, -20, 25) + talk * Mathf.Sin(t * 9f) * 3f;
            pitch += 34f * cach; yaw += 14f * cach + tiembla * 1.6f;
            yaw = Mathf.Lerp(yaw, 0, sorbo); pitch = Mathf.Lerp(pitch, 4, sorbo);
            Vector3 look = Quaternion.AngleAxis(yaw, up) * Quaternion.AngleAxis(-pitch, right) * fwd;
            float cabecea = talk * Mathf.Sin(t * 4.3f) * 3f;
            var want = Quaternion.AngleAxis(cabecea, fwd) * Quaternion.FromToRotation(fwd, look) * headRest;
            cabeza.rotation = Quaternion.Slerp(cabeza.rotation, want, 1 - Mathf.Exp(-dt * (4f + 6f * sorbo + 30f * cach)));
            // Abuelo Sigma: el Gordo se ve cabezón (Pegue.Cabezon)
            cabeza.localScale = headScale * (1 + (g && g.pegue ? g.pegue.Cabezon : 0));

            CaraTick(dt, t, Mathf.Max(0.55f * sorbo, 0.9f * Mathf.Clamp01(cach * 2.2f)), Mathf.Max(talk * (0.5f + 0.5f * Mathf.Abs(Mathf.Sin(t * 17f) * Mathf.Sin(t * 6.3f + 1))), 0.7f * cach), sorbo);
            Manos(usa, sorbo, d, t);
            Descongelar(dt);
        }

        // Parpadeo (cierra: cuánto los tiene entrecerrados), la boca (abre 0..1), el bigote que la acompaña y las cejas.
        void CaraTick(float dt, float t, float cierra, float open, float sorbo = 0)
        {
            blinkT -= dt;
            if (blinkT <= 0) { blink = 0.16f; blinkT = 2.2f + (float)rnd.NextDouble() * 3.5f; }
            blink = Mathf.Max(0, blink - dt);
            float ojo = Mathf.Min(blink > 0 ? Mathf.Lerp(1f, 0.12f, Mathf.Sin(blink / 0.16f * Mathf.PI)) : 1f, 1 - cierra);
            ojos.localScale = new Vector3(eyesScale.x, eyesScale.y * ojo, eyesScale.z);
            boca.localScale = new Vector3(mouthScale.x * (1 + 0.15f * open), mouthScale.y * (1 + 1.6f * open), mouthScale.z * (1 + 0.2f * open));
            bigote.localRotation = bigoteRest;
            Quaternion h = cabeza.rotation * Quaternion.Inverse(headRest);
            bigote.rotation = Quaternion.AngleAxis(talk * Mathf.Sin(t * 15f) * 4f, h * fwd) * Quaternion.AngleAxis(-7f * open - 6f * sorbo, giroQ * right) * bigote.rotation;
            Brow(cejaL, cejaLRest, cejaLPos);
            Brow(cejaR, cejaRRest, cejaRPos);
        }

        // Las manos descansan donde estaban apoyadas. La derecha gesticula; la izquierda lleva el mate a la boca.
        void Manos(float usa, float sorbo, Vector3 jugador, float t)
        {
            manoR.Leer(); manoL.Leer();
            Vector3 pr = manoRPos; Quaternion qr = manoRRest; float gira = 0;
            // tamborilea con los nudillos cada tanto
            float tam = Mathf.Repeat(t, 11f); if (tam < 1.1f) pr += up * (0.02f * Mathf.Abs(Mathf.Sin(tam / 1.1f * Mathf.PI * 4)));
            if (usa > 0)
            {
                var m = GestosGordo.Mano(gesto, gestoT, talk, new Vector3(Vector3.Dot(jugador, right), Vector3.Dot(jugador, up), Vector3.Dot(jugador, fwd)));
                if (m.apoyada) pr += Mundo(m.pos) * usa;
                else
                {
                    // sube por un arco, sin atravesar el mostrador
                    pr = Vector3.Lerp(manoRPos, manoR.sup.position + Mundo(m.pos), usa) + up * (0.08f * Mathf.Sin(usa * Mathf.PI));
                    qr = Quaternion.Slerp(manoRRest, manoR.Punta(Mundo(m.dir), Mundo(m.pulgar)), usa); gira = 0.35f * usa;
                }
            }
            manoR.Alcanzar(pr, Vector3.Slerp(codoR, (right * 0.7f - up * 0.7f).normalized, usa), qr, 1, gira);

            Vector3 pl = manoLPos; Quaternion ql = manoLRest;
            if (sorbo > 0)
            {
                // la punta de la bombilla a la boca, con el mate volcado hacia él
                Quaternion h = cabeza.rotation * Quaternion.Inverse(headRest);
                Quaternion q = Quaternion.AngleAxis(-GestosGordo.Inclina, h * right) * manoLRest;
                Vector3 labios = boca.position + h * (fwd * 0.03f);
                ql = Quaternion.Slerp(manoLRest, q, sorbo);
                pl = Vector3.Lerp(manoLPos, labios - q * bombillaOff, sorbo) + fwd * (0.07f * Mathf.Sin(sorbo * Mathf.PI));
            }
            manoL.Alcanzar(pl, Vector3.Slerp(codoL, (-right * 0.8f - up * 0.6f).normalized, sorbo), ql, 1, 0);
        }

        // Para las capturas: que tome mate ya, o que arranque un gesto.
        public void MateYa() { mateT = 0; }
        public void GestoYa(GestoGordo x) { gesto = x; gestoT = 0; gesticula = true; }
        public void Callar() { line = queued = null; mateT = -1; mateEn = 30f; gap = 30f; nextLine = playT + 60f; }

        // Cejas: fruncidas, más al hablar.
        void Brow(Transform b, Quaternion rest, Vector3 pos)
        {
            // lado del ceño: la punta de adentro baja
            Quaternion h = cabeza.rotation * Quaternion.Inverse(headRest);
            Vector3 headUp = h * up, side = Vector3.ProjectOnPlane(b.parent.TransformPoint(pos) - cabeza.position, headUp), outDir = h * right * Mathf.Sign(Vector3.Dot(side, h * right));
            Vector3 to = Vector3.RotateTowards(outDir, headUp, angry * 14f * Mathf.Deg2Rad, 0);
            b.rotation = Quaternion.FromToRotation(outDir, to) * (b.parent.rotation * rest);
            b.localPosition = pos + b.parent.InverseTransformDirection(-headUp) * (0.008f * angry);
        }
    }
}
