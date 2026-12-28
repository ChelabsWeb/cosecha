// El empleado fumando con vos (Convite.cs): deja lo que hace, viene, agarra el porro, pita, lo devuelve (o se lo queda) y sigue
// trabajando con el pegue encima. El pase lo cuenta la Fumada; si te fuiste con él fumando, sigue con su propio reloj.
using UnityEngine;

namespace Cosecha
{
    public sealed partial class Peon
    {
        public readonly Colocon Colocon = new Colocon();
        Fumada convite; float convT, tiende, larga, ahoga; bool loTiene, suyo, llego;
        float tosEn = Convite.TosCada, tosiendo, contagioT; bool contagiado;

        public bool Convidado => fase == Fase.Convida;
        public bool TieneElPorro => fase == Fase.Convida && loTiene;
        public bool Tosiendo => tosiendo > 0;
        public bool Sentado => fase == Fase.Palida;
        // En la mitad de un remate no se lo corta; en el aire tampoco.
        public bool PuedeFumar => hopT < 0 && !Colocon.Palido && (fase == Fase.Quieto || fase == Fase.Va || fase == Fase.Aguarda || fase == Fase.Cosecha || fase == Fase.Vuelve || fase == Fase.Sienta);
        public float BocaEl => convite == null || !loTiene ? 0 : suyo ? 1 - Paso.Pase((convT - Fumada.ChupaEl) / (Fumada.BajaEl - Fumada.ChupaEl)) : convite.SuBoca;
        public Fumada Convite_ => convite;

        public void Invitar(Fumada f)
        {
            Liberar();
            convite = f; loTiene = suyo = llego = false; convT = 0; tiende = 0; larga = ahoga = 0;
            Cambiar(Fase.Convida);
        }

        // Pitó (Fumada.Evento.PegaEl). Devuelve si lo sentó.
        public bool Pego(int raza, bool tose)
        {
            bool sento = Colocon.Pitar(raza);
            if (tose) ahoga = 1.1f; else larga = 0.95f;
            return sento;
        }
        public void SeLoQueda() => suyo = true;

        void ConviteTick(float dt, Game g)
        {
            Vector3 vos = g.player.transform.position;
            bool sigue = convite != null && g.FumadaActual == convite && convite.estado == Fumada.Estado.Convidando;
            if (!loTiene)
            {
                if (!sigue) { SigueTrabajando(); return; }
                if (convite.LoTieneEl) { loTiene = true; convT = convite.t; }
                else
                {
                    if (Lejos(new Vector2(vos.x, vos.z), Convite.Mano + (llego ? 0.45f : 0.05f)) || hopT >= 0) { llego = false; Caminar(dt, vos, Convite.Mano); }
                    else { llego = true; Mirar(vos, dt); }
                    tiende = Mathf.MoveTowards(tiende, llego ? 1 : 0, dt / 0.35f);
                    convite.alcanza = tiende >= 1;
                    return;
                }
            }
            if (!suyo) Mirar(vos, dt);
            convT = sigue ? convite.t : convT + dt;
            if (sigue) { tiende = convite.TiendeSuMano; if (convite.t >= Fumada.Devuelve) { g.PorroVuelve(this); loTiene = false; convite = null; tiende = 0; Cambiar(Fase.Quieto); Descansa(); } return; }
            if (!suyo) { SigueTrabajando(); return; }       // apagaron fumar, o empezó otra partida
            // se lo quedó: le da el último tiempo y tira la colilla
            tiende = 0;
            if (convT >= Fumada.Devuelve + 0.35f) { g.PorroColilla(this); SigueTrabajando(); }
        }

        void SigueTrabajando() { loTiene = suyo = false; convite = null; tiende = 0; Cambiar(Fase.Quieto); Descansa(); }
        // Después de pitar se queda un rato con vos, por si se lo pasás otra vez, y vuelve a lo suyo; o al piso.
        void Descansa()
        {
            if (Colocon.Palido) { Cambiar(Fase.Palida); return; }
            esperaT = Convite.SeQueda;
        }

        // El pegue corre siempre; el de la garganta frena a toser y el que baila contagia.
        void PegueTick(float dt, Game g)
        {
            Colocon.Tick(dt);
            larga = Mathf.Max(0, larga - dt); ahoga = Mathf.Max(0, ahoga - dt); tosiendo = Mathf.Max(0, tosiendo - dt);
            if ((contagioT -= dt) <= 0) { contagioT = 0.5f; contagiado = cq.Contagiado(this); }
            if (Colocon.Efecto != 3) { tosEn = Convite.TosCada * 0.5f; return; }
            if ((fase == Fase.Va || fase == Fase.Vuelve) && hopT < 0 && (tosEn -= dt) <= 0)
            {
                tosEn = Convite.TosCada * (0.7f + 0.6f * Rnd); tosiendo = Convite.TosDura;
                g.TosDe(this, 0.35f);
            }
        }

        // Cuánto más rápido corta, por lo suyo y por el que baila al lado.
        public float Corte => Colocon.Trabajo.Corte * (contagiado ? Convite.ContagioCorte : 1f);
        public bool Contagiado => contagiado;
        // El dado de errar: «a la antigua» no erra; «va a mil», más seguido.
        float DadoErra { get { float m = Colocon.Trabajo.Erra; return m <= 0 ? 1f : Rnd / m; } }

        PosePeon PoseConvite()
        {
            if (!llego && !loTiene) return carga > 0 && !EsCurri ? PosesPeon.Lleva(cuerpo.Fase) : default;
            float inh = loTiene && !suyo && convite != null ? convite.InhalaEl : 0;
            return PosesPeon.Convida(Paso.Pase(tiende), Paso.Pase(BocaEl), loTiene, cuerpo.EnPecho(cuerpo.Boca), inh, Exhala, Mathf.Clamp01(ahoga / 0.35f), faseT);
        }
        public float Larga => Exhala;
        float Exhala => Mathf.Clamp01(larga / 0.3f) * Mathf.Clamp01((0.95f - larga) / 0.15f);

        // Arriba de cualquier pose: lo que se le nota. La tos frenada en el camino también.
        void Notar(ref PosePeon p)
        {
            float t = Time.time + Indice * 1.7f;
            bool quieto = fase == Fase.Quieto && rapidez < 0.2f && carga == 0;
            if (fase != Fase.Palida && fase != Fase.Convida)
            {
                PosesPeon.ConPegue(ref p, Colocon.Efecto, Colocon.Cuanto, t, quieto);
                if (contagiado && Colocon.Efecto != 5) PosesPeon.ConPegue(ref p, 5, 0.5f, t, false);
                if (Exhala > 0) { p.cabeza -= 13 * Exhala; p.boca = Mathf.Max(p.boca, 0.75f * Exhala); }
            }
            if (tosiendo > 0)
            {
                float k = Mathf.Clamp01(tosiendo / 0.3f), tos = Mathf.Abs(Mathf.Sin(tosiendo * 12f)) * k;
                p.adelante += 20 * tos; p.cabeza += 14 * tos; p.boca = Mathf.Max(p.boca, tos); p.ojos = Mathf.Max(p.ojos, 0.8f * k);
            }
        }
    }
}
