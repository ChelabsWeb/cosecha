// Línea mascota: Pistaccio dentro del juego (Pistaccio.cs, PistaccioVista.cs). Acá se le cuenta lo que pasa:
//  · entra una carga tuya a la tolva del club (Game.cs avisa con PistaccioCarga), barrés un corral o pagás una cuota: contento;
//  · llegan las cotorras, el Gordo te apura, se vence la cuota o le tocás bocina al lado: susto;
//  · te acercás después de un rato: saluda; hace rato que no pasás o estás abajo: se duerme.
// Lo demás se mira desde acá sin tocar el código de nadie: son contadores que ya lleva el juego.
// Corre desde MovilTick (Game.Movil.cs), que ya pasa cada cuadro.
using UnityEngine;

namespace Cosecha
{
    public sealed partial class Game
    {
        public PistaccioVista pistaccio;
        public PistaEstado Pista = Pistaccio.Nuevo();

        int pistaVisitas, pistaRecargos, pistaBarridos, pistaPagadas; bool pistaApuro, pistaListo;
        float pistaRonca; Reaccion pistaPendiente; float pistaPendienteFuerza;

        // Lo que Pistaccio sabe de vos en este cuadro.
        public PistaMundo PistaMundoAhora => new PistaMundo
        {
            abajo = Abajo,
            distancia = pistaccio && player ? Flat(player.transform.position - pistaccio.Pos) : float.MaxValue,
        };

        void PistaccioTick(float dt)
        {
            if (!pistaccio) return;
            // los contadores del juego: la primera vez (y cuando bajan: partida nueva o cargada) solo se copian
            int visitas = Bandada != null ? Bandada.Visitas : 0, recargos = S.recargos, pagadas = Deuda.Pagadas(S);
            bool apuro = Deuda.ConApuro(S) && !Deuda.Vencida(S);
            if (pistaListo)
            {
                if (visitas > pistaVisitas) PistaccioPedir(Reaccion.Susto, 0.8f);
                if (recargos > pistaRecargos) PistaccioPedir(Reaccion.Susto, 1f);
                else if (apuro && !pistaApuro) PistaccioPedir(Reaccion.Susto, 0.6f);
                if (Barridos > pistaBarridos) PistaccioPedir(Reaccion.Contento, 1f);
                if (pagadas > pistaPagadas) PistaccioPedir(Reaccion.Contento, 0.9f);
            }
            pistaVisitas = visitas; pistaRecargos = recargos; pistaBarridos = Barridos; pistaPagadas = pagadas; pistaApuro = apuro; pistaListo = true;

            // lo que pidió el panel de admin arranca cuando el panel se cierra: si no, no se lo llega a ver
            if (pistaPendiente != Reaccion.Nada && !ui.Any)
            {
                Pistaccio.Forzar(ref Pista, pistaPendiente, pistaPendienteFuerza);
                PistaccioSuena(pistaPendiente, pistaPendienteFuerza);
                pistaPendiente = Reaccion.Nada;
            }

            var m = PistaMundoAhora;
            var sola = Pistaccio.Tick(ref Pista, m, dt);
            if (sola != Reaccion.Nada) PistaccioSuena(sola, Pista.fuerza);
            // dormido ronca bajito: se lo oye al acercarse
            if (Pista.reaccion == Reaccion.Dormido && !m.abajo)
            {
                pistaRonca -= dt;
                if (pistaRonca <= 0) { pistaRonca = Pistaccio.RoncaCada; sfx?.PistaRonca(Pistaccio.Volumen(m.distancia)); }
            }
            else pistaRonca = 1.4f;
        }

        // Pasó algo que le toca: si la reacción arranca, suena.
        public bool PistaccioPedir(Reaccion r, float fuerza)
        {
            if (!pistaccio || !Pistaccio.Pedir(ref Pista, r, fuerza)) return false;
            PistaccioSuena(r, Pista.fuerza);
            if (r == Reaccion.Contento && !Abajo) fx?.Burst(pistaccio.Cabeza + Vector3.up * 0.15f, 4 + Mathf.RoundToInt(8 * Pista.fuerza), Fx.LeafColors, 1.6f + 1.4f * Pista.fuerza);
            return true;
        }

        // Entraron cogollos tirados por vos a una tolva (lo llama Game.cs): si fue la del club, festeja.
        void PistaccioCarga(Vector3 boca, int n)
        {
            if (!pistaccio || Flat(boca - HopClub) > 0.5f) return;
            if (!Pistaccio.Carga(ref Pista, n)) return;
            PistaccioSuena(Reaccion.Contento, Pista.fuerza);
            fx?.Burst(pistaccio.Cabeza + Vector3.up * 0.15f, 4 + Mathf.RoundToInt(8 * Pista.fuerza), Fx.LeafColors, 1.6f + 1.4f * Pista.fuerza);
        }

        // El timbre o la bocina (Game.Movil.cs): al lado, lo asusta.
        void PistaccioBocina()
        {
            if (!pistaccio || Abajo) return;
            if (Flat(player.transform.position - pistaccio.Pos) < Pistaccio.SustoBocina) PistaccioPedir(Reaccion.Susto, 0.7f);
        }

        public void PistaccioBocinaPrueba() => Bocina();   // las capturas tocan la bocina sin teclado

        void PistaccioSuena(Reaccion r, float fuerza)
        {
            if (!sfx || Abajo) return;
            float vol = Pistaccio.Volumen(PistaMundoAhora.distancia);
            switch (r)
            {
                case Reaccion.Habla: sfx.PistaHabla(vol, Pista.despierta); break;
                case Reaccion.Contento: sfx.PistaContento(vol, fuerza); break;
                case Reaccion.Susto: sfx.PistaSusto(vol); break;
            }
        }

        // El panel de admin: un botón por reacción. Arranca al cerrar el panel (está al lado de la tolva del club).
        public void AdminPistaccio(Reaccion r)
        {
            if (!pistaccio) return;
            pistaPendiente = r; pistaPendienteFuerza = r == Reaccion.Contento ? 1f : 0.7f;
            hud?.Toast(Abajo ? "Pistaccio está arriba, en el cartel de la tolva del club: subí y miralo." : "Cerrá el panel y miralo: está en el cartel de la tolva.", 3.5f);
        }

        // Para las capturas: la reacción ya, sin esperar a que se cierre nada.
        public void PistaccioForzar(Reaccion r, float fuerza = 0.7f)
        {
            Pistaccio.Forzar(ref Pista, r, fuerza);
            PistaccioSuena(r, fuerza);
        }
    }
}
