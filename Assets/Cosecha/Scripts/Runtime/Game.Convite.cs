// Pasarle el porro a un empleado (Convite.cs): a quién se lo podés ofrecer, la E, los sonidos y el humo del pase, el porro en su
// mano y lo que se avisa. El pase corre en la fumada (Fumar.cs); lo que hace el empleado, en Peon.Fuma.cs.
using UnityEngine;

namespace Cosecha
{
    public sealed partial class Game
    {
        Peon convidado; Porro puchoEl; Transform porroEl; Vector3 desdeAca;

        // El empleado que tenés adelante, con el porro quieto en la mano y a pie. Null si no hay.
        public Peon ParaConvidar
        {
            get
            {
                if (fumada == null || !fumada.EnLaMano || Abajo || Rodando || !cuadrilla || !player) return null;
                return cuadrilla.ParaConvidar(player.transform.position, player.Mira.forward);
            }
        }

        public string ConvidadoNombre => convidado ? convidado.Nombre : "";

        // La E: con el porro en la mano y un empleado adelante, se lo pasás.
        public bool ConvidarE()
        {
            var p = ParaConvidar;
            if (!p || !fumada.Convidar()) return false;
            convidado = p; p.Invitar(fumada);
            return true;
        }

        // Prendiste uno, tenés empleados y nunca convidaste: que sepas que se puede.
        void PistaConvite() { if (S.convidadas == 0 && cuadrilla && cuadrilla.Contratados > 0 && !Abajo) hud?.Toast(Convite.Pista, 7); }

        Fumada.Evento ConviteTick(Fumada f, Fumada.Evento e)
        {
            if (f.estado == Fumada.Estado.Convidando)
            {
                float lejos = convidado ? Flat(player.transform.position - convidado.transform.position) : float.MaxValue;
                if (f.Ofreciendo && (!convidado || f.espera > Convite.Paciencia || lejos > Convite.SeVa + 1f)) f.Arrepentirse();
                else if (f.LoTieneEl && f.t >= Fumada.ChupaEl && lejos > Convite.SeVa) e |= f.SeLoQuedo();
            }
            if (!convidado) return e;
            if ((e & Fumada.Evento.Pasa) != 0) { sfx?.Llevar(); desdeAca = MiPorro; }
            if ((e & Fumada.Evento.InhalaEl) != 0) sfx?.Pitada();
            if ((e & Fumada.Evento.PegaEl) != 0) PegaEl(f, convidado);
            if ((e & Fumada.Evento.Vuelve) != 0) sfx?.Llevar();
            if ((e & Fumada.Evento.SeLoQueda) != 0)
            {
                convidado.SeLoQueda();
                if (f.Quedan > 0) hud?.Toast($"Te fuiste y {convidado.Nombre} se lo quedó.", 3.5f);
            }
            return e;
        }

        void PegaEl(Fumada f, Peon p)
        {
            bool tose = Razas.Efecto(f.raza) == 3, sento = p.Pego(f.raza, tose);
            if (tose) TosDe(p, 0.7f); else sfx?.Largar();
            S.convidadas++;
            hud?.Toast(sento ? Convite.PonePalido(p.Nombre) : Convite.Pego(p.Nombre, f.raza, p.Colocon.nivel), sento ? 4 : 6);
            S.Save();
        }

        // Un empleado tose: más bajo cuanto más lejos.
        public void TosDe(Peon p, float fuerza)
        {
            float cerca = Mathf.Clamp01(1 - (Flat(player.transform.position - p.transform.position) - 3f) / 22f);
            if (cerca > 0.02f) sfx?.Tos(fuerza * cerca);
            if (p.Cuerpo == null || !p.Cuerpo.Visible || !fx) return;
            float antes = fx.grande; fx.grande = Fx.DeLejos;
            fx.Bocanada(p.Cuerpo.Boca, p.Cuerpo.Mirada * Vector3.forward, Mathf.RoundToInt(8 + 16 * fuerza), 0.5f + 0.4f * fuerza);
            fx.grande = antes;
        }

        // Dónde está el porro en tu mano (o donde estaría).
        Vector3 MiPorro => EnTercera && cuerpo && cuerpo.Visible ? cuerpo.PorroPuntaPos
            : viewModel && viewModel.porroPunta ? viewModel.PorroPuntaPos : player.Mira.position + player.Mira.forward * 0.45f - player.Mira.up * 0.15f;

        void ArmarPorroEl()
        {
            if (porroEl || !cuerpo || !cuerpo.porro) return;
            porroEl = Instantiate(cuerpo.porro.gameObject).transform; porroEl.name = "Porro del empleado";
            porroEl.SetParent(transform, false); porroEl.localScale = Vector3.one; porroEl.localScale = Vector3.Scale(cuerpo.porro.lossyScale, new Vector3(1 / transform.lossyScale.x, 1 / transform.lossyScale.y, 1 / transform.lossyScale.z));
            var br = PlantField.FindDeep(porroEl, "Porro_Brasa");
            puchoEl = new Porro(porroEl, PlantField.FindDeep(porroEl, "Porro_Punta"), br ? br.GetComponent<Renderer>() : null);
            foreach (var r in porroEl.GetComponentsInChildren<Renderer>(true)) { r.enabled = true; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
            porroEl.gameObject.SetActive(false);
        }

        // Los que tienen pegue largan una nubecita cada tanto: de lejos se ve quién fumó.
        void NubesDeLaCuadrilla(float dt)
        {
            if (!fx || !cuadrilla) return;
            float antes = fx.grande; fx.grande = Fx.DeLejos;
            foreach (var p in cuadrilla.Lista)
            {
                if (!p || p.Convidado || !p.Colocon.Colocado || p.Cuerpo == null || !p.Cuerpo.Visible) continue;
                float t = Mathf.Repeat(Time.time + p.Indice * 1.3f, 3.6f);
                if (t < 0.55f) fx.Exhalar(p.Cuerpo.Boca, p.Cuerpo.Mirada * Vector3.forward, dt, 1.1f * Mathf.Sin(t / 0.55f * Mathf.PI) * p.Colocon.Cuanto);
            }
            fx.grande = antes;
        }

        // Después de mover a la cuadrilla: el porro entre sus dedos (en los labios al pitar) y el humo.
        void PorroDelPeon(float dt)
        {
            NubesDeLaCuadrilla(dt);
            var p = convidado; if (!p) return;
            var c = p.Cuerpo; bool hay = p.TieneElPorro && c != null && c.Visible;
            if (porroEl && porroEl.gameObject.activeSelf != hay) porroEl.gameObject.SetActive(hay);
            if (c == null || !c.Visible) return;
            // mirándolo de cerca, en primera persona, el humo de lejos lo taparía entero
            float humo = EnTercera ? Fx.DeLejos : Mathf.Lerp(1.8f, Fx.DeLejos, (Flat(player.transform.position - p.transform.position) - 1.5f) / 3f);
            if (fx) fx.grande = humo;
            Vector3 mira = c.Mirada * Vector3.forward;
            if (hay && porroEl)
            {
                // a la boca llega cuando llegan los dedos, no antes: si no, viaja solo por el aire
                var f = p.Convite_; float k = p.BocaEl <= 0 ? 0 : Paso.Pase(1 - (Vector3.Distance(c.Yemas, c.Boca) - 0.07f * c.Escala) / 0.12f), escala = porroEl.lossyScale.x, largo = puchoEl.Largo * escala;
                Vector3 eje = Vector3.Slerp(p.transform.rotation * new Vector3(-0.45f, 0.25f, 0.85f), c.Mirada * new Vector3(-0.3f, -0.12f, 1f), k).normalized;
                Vector3 donde = Vector3.Lerp(c.Yemas - eje * largo * CuerpoVista.PinzaEn, c.Boca + mira * 0.005f, k);
                // sale de tu mano y vuelve a tu mano: no salta de una a la otra
                float t = f.estado == Fumada.Estado.Convidando ? f.t : 99f;
                if (t < Fumada.Toma + 0.2f) donde = Vector3.Lerp(desdeAca, donde, Paso.Pase((t - Fumada.Toma) / 0.2f));
                else if (t < 99f && f.Quedan > 0) donde = Vector3.Lerp(donde, MiPorro, Paso.Pase((t - Fumada.Devuelve + 0.16f) / 0.16f));
                porroEl.rotation = Quaternion.FromToRotation(porroEl.TransformDirection(puchoEl.Eje), eje) * porroEl.rotation;
                porroEl.position = donde;
                float brasa = f.estado == Fumada.Estado.Convidando ? f.Brasa : Fumada.BrasaQuieta;
                puchoEl.Pintar(f.Largo, brasa);
                if (k < 0.85f) fx?.Humo(puchoEl.punta.position, dt, 0.35f + 0.9f * brasa);
            }
            float sale = p.Larga;
            if (sale > 0) fx?.Exhalar(c.Boca, mira, dt, sale);
            if (fx) fx.grande = EnTercera && cuerpo && cuerpo.Visible ? Fx.DeLejos : 1f;
        }

        public void PorroVuelve(Peon p) { if (porroEl) porroEl.gameObject.SetActive(false); }

        // Se lo quedó: tira la colilla para el costado.
        public void PorroColilla(Peon p)
        {
            if (!porroEl || !porroEl.gameObject.activeSelf || p.Convite_ == null) return;
            var tr = p.transform;
            puchoEl.Largar(porroEl.position, tr.right * 1.4f + tr.forward * 0.4f + Vector3.up * 1.5f, Random.onUnitSphere * 14f, p.Convite_.Largo, fx, null);
            porroEl.gameObject.SetActive(false); sfx?.Tirar();
        }
    }
}
