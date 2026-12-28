// Cómo se mueve un empleado: de lo que está haciendo (la fase, Cuadrilla.cs) sale la pose (PosesPeon.cs), se suaviza de una a la
// otra y la dibuja su cuerpo (CuerpoPeon.cs) arriba del clip de quieto, caminar o trotar.
using UnityEngine;

namespace Cosecha
{
    public sealed partial class Peon
    {
        CuerpoPeon cuerpo; Vector3 posModelo;
        PosePeon pose; Vector3 posAntes;
        float rapidez, aire, cruza, mirando, ocioso;

        void ArmarCuerpo(Transform m, AnimationClip[] clips)
        {
            // el FBX mira hacia «Frente»: se gira para que el frente sea +Z de la raíz
            var fr = PlantField.FindDeep(m, "Frente");
            if (fr)
            {
                Vector3 f = fr.position - m.position; f.y = 0;
                m.RotateAround(m.position, Vector3.up, Vector3.SignedAngle(f, transform.forward, Vector3.up));
            }
            posModelo = m.localPosition;
            cuerpo = new CuerpoPeon(transform, m, clips, Rnd);
            canasto = cuerpo.Canasto;
            foreach (var r in m.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            posAntes = transform.position;
        }

        public CuerpoPeon Cuerpo => cuerpo;
        // De dónde sale el tiro de Curri: de la mano, si se lo está viendo (si no, el esqueleto no se mueve).
        Vector3 SaleDeLaMano => cuerpo != null && cuerpo.Visible ? cuerpo.ManoR + transform.forward * 0.12f + Vector3.up * 0.1f : transform.position + Vector3.up * 2.1f + transform.forward * 0.25f;

        PosePeon Quiere(out bool pies)
        {
            pies = false;
            if (hopT >= 0) return PosesPeon.Brinco();
            bool lleva = carga > 0 && !EsCurri;
            switch (fase)
            {
                case Fase.Cosecha: return PosesPeon.Cosecha(faseT);
                case Fase.Vuelca: return PosesPeon.Vuelca(faseT);
                case Fase.Tira: pies = true; return PosesPeon.Tira(faseT);
                case Fase.Festeja:
                    if (EsCurri) return Durmiendo ? PosesPeon.Noche(faseT) : PosesPeon.Festeja(Golpe, faseT);
                    // los demás miran volar la pelota y recién ahí festejan, o se agarran la cabeza
                    float t = faseT - (distTiro > 0 ? Peones.VueloDe(Golpe, distTiro) * 0.7f : 0);
                    return t < 0 ? new PosePeon { cabeza = -10, cejas = 0.5f } : erro ? PosesPeon.Lamenta(t) : PosesPeon.Festeja(Golpe, t);
                case Fase.Prepara:
                    pies = true;
                    return Golpe == Golpe.Volea ? PosesPeon.Volea(faseT) : Golpe == Golpe.Saque ? PosesPeon.Saque(faseT) : PosesPeon.Patea(faseT - Golpea, Golpe == Golpe.TiroLibre, Golpe == Golpe.Bombazo ? 1.35f : 1f);
                case Fase.Volcada: pies = true; return PosesPeon.Volcada(faseT);
                case Fase.Pose: return PosesPeon.Rayo(faseT);
                case Fase.Sienta: return PosesPeon.Sienta(faseT);
                case Fase.Convida: return PoseConvite();       // Peon.Fuma.cs
                case Fase.Palida: return PosesPeon.Palido(faseT, faseT + Colocon.palida);
                default: return lleva ? PosesPeon.Lleva(cuerpo.Fase) : default;
            }
        }

        void Animar(float dt)
        {
            if (cuerpo == null || dt <= 0) return;
            Vector3 d = transform.position - posAntes; d.y = 0; posAntes = transform.position;
            rapidez = Mathf.Lerp(rapidez, camino ? Mathf.Min(d.magnitude / dt, 9f) : 0, 1 - Mathf.Exp(-12f * dt));
            aire = Mathf.MoveTowards(aire, hopT >= 0 ? 1 : 0, dt / 0.12f);
            var meta = Quiere(out bool latigazo);
            Notar(ref meta);
            pose = PosePeon.Lerp(pose, meta, 1 - Mathf.Exp(-(latigazo ? 32f : 15f) * dt), 1 - Mathf.Exp(-(latigazo ? 45f : 12f) * dt));
            // sin nada que hacer: cruza los brazos y, si pasás cerca, te mira
            bool libre = fase == Fase.Quieto && rapidez < 0.2f && carga == 0;
            ocioso = libre ? ocioso + dt : 0;
            cruza = Mathf.MoveTowards(cruza, ocioso > 2.5f ? 1 : 0, dt / 0.5f);
            var pl = Game.I ? Game.I.player : null;
            Vector3 ojos = pl && pl.cam ? pl.cam.transform.position : transform.position + transform.forward * 5 + Vector3.up * 1.6f;
            Vector3 hacia = ojos - transform.position; hacia.y = 0;
            bool mira = libre && hacia.sqrMagnitude < 36f && Vector3.Angle(hacia, transform.forward) < 100f;
            mirando = Mathf.MoveTowards(mirando, mira ? 1 : 0, dt / 0.6f);
            cuerpo.modelo.localPosition = posModelo + Vector3.up * alto;
            cuerpo.Empunar(Golpe == Golpe.Saque && (fase == Fase.Prepara || fase == Fase.Festeja));
            if (cuerpo.Visible) cuerpo.Mover(pose, rapidez, aire, cruza, ojos, Paso.Pase(mirando), fase == Fase.Cosecha || (fase == Fase.Convida && (llego || loTiene)) || fase == Fase.Palida, dt);
            if (cuerpo.Visible) cuerpo.Palidez(Mathf.MoveTowards(cuerpo.palidez, Colocon.Palido || (fase == Fase.Convida && Colocon.palida > 0) ? 1 : 0, dt / 1.5f));
        }
    }
}
