// Línea mascota: Pistaccio dentro del juego (Pistaccio.cs, PistaccioVista.cs). Acá se le cuenta lo que pasa:
//  · termina de comer una carga tuya (Comilon.cs), barrés un corral o pagás una cuota: contento;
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

        // El pistaccio al que le tirarías ahora: ese te espera con la boca abierta.
        public PistaccioVista PistaTuya { get; private set; }

        // El dueño de una boca de depositar. boca = corral del caño, o -1.
        PistaccioVista PistaDe(Vector3 hop, int boca)
        {
            if (boca >= 0) return cano ? cano.Pista(boca) : null;
            return tolvaFondo && Tolvas.Arreglada(S) && Flat(hop - HopFondo) < 0.5f ? tolvaFondo.vista : pistaccio;
        }

        float fondoRonca = 1.4f;
        void PistaFondoTick(float dt)
        {
            var v = tolvaFondo ? tolvaFondo.vista : null; if (!v) return;
            ref var e = ref v.Estado;
            var m = new PistaMundo { abajo = Abajo, distancia = Flat(player.transform.position - v.Pos) };
            // hasta que lo despertás con E, duerme aunque te pares al lado
            if (!Tolvas.Arreglada(S)) e.t += dt;
            else { var sola = Pistaccio.Tick(ref e, m, dt); if (sola != Reaccion.Nada) PistaccioSuena(v, sola, e.fuerza); }
            if (e.reaccion != Reaccion.Dormido || m.abajo) { fondoRonca = 1.4f; return; }
            fondoRonca -= dt;
            if (fondoRonca <= 0) { fondoRonca = Pistaccio.RoncaCada; sfx?.PistaRonca(Pistaccio.Volumen(m.distancia)); }
        }

        void PistaccioTick(float dt)
        {
            if (Abajo || !player) PistaTuya = null;
            else { var h = HopPara(player.transform.position, out int c); PistaTuya = PistaDe(h, c); }
            PistaFondoTick(dt);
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
                PistaccioSuena(pistaccio, pistaPendiente, pistaPendienteFuerza);
                pistaPendiente = Reaccion.Nada;
            }

            var m = PistaMundoAhora;
            var sola = Pistaccio.Tick(ref Pista, m, dt);
            if (sola != Reaccion.Nada) PistaccioSuena(pistaccio, sola, Pista.fuerza);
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
            PistaccioSuena(pistaccio, r, Pista.fuerza);
            if (r == Reaccion.Contento && !Abajo) fx?.Burst(pistaccio.Cabeza + Vector3.up * 0.15f, 4 + Mathf.RoundToInt(8 * Pista.fuerza), Fx.LeafColors, 1.6f + 1.4f * Pista.fuerza);
            return true;
        }

        // Terminó de comer lo que le tiraste (PistaccioVista): festeja según cuánto fue.
        public void PistaccioTermino(PistaccioVista v, int n)
        {
            PistaccioMastica(v);
            ref var e = ref v.Estado;
            if (!Pistaccio.Carga(ref e, n)) return;
            PistaccioSuena(v, Reaccion.Contento, e.fuerza);
            fx?.Burst(v.Cabeza + Vector3.up * 0.15f, 4 + Mathf.RoundToInt(8 * e.fuerza), Fx.LeafColors, 1.6f + 1.4f * e.fuerza);
        }

        public void PistaccioMastica(PistaccioVista v)
        {
            if (sfx && !Abajo) sfx.PistaMastica(Pistaccio.Volumen(Flat(player.transform.position - v.Pos)), v.Come.masticaDura);
        }

        // El timbre o la bocina (Game.Movil.cs): al lado, lo asusta.
        void PistaccioBocina()
        {
            if (!pistaccio || Abajo) return;
            if (Flat(player.transform.position - pistaccio.Pos) < Pistaccio.SustoBocina) PistaccioPedir(Reaccion.Susto, 0.7f);
        }

        public void PistaccioBocinaPrueba() => Bocina();   // las capturas tocan la bocina sin teclado

        void PistaccioSuena(PistaccioVista v, Reaccion r, float fuerza)
        {
            if (!sfx || !v || Abajo) return;
            float vol = Pistaccio.Volumen(Flat(player.transform.position - v.Pos));
            switch (r)
            {
                case Reaccion.Habla: sfx.PistaHabla(vol, v.Estado.despierta); break;
                case Reaccion.Contento: sfx.PistaContento(vol, fuerza); break;
                case Reaccion.Susto: sfx.PistaSusto(vol); break;
            }
        }

        // El panel de admin: un botón por reacción. Arranca al cerrar el panel (está al lado del club).
        public void AdminPistaccio(Reaccion r)
        {
            if (!pistaccio) return;
            pistaPendiente = r; pistaPendienteFuerza = r == Reaccion.Contento ? 1f : 0.7f;
            hud?.Toast(Abajo ? "Pistaccio está arriba, al lado del club: subí y miralo." : "Cerrá el panel y miralo: está al lado del club.", 3.5f);
        }

        // Para las capturas: la reacción ya, sin esperar a que se cierre nada.
        public void PistaccioForzar(Reaccion r, float fuerza = 0.7f)
        {
            Pistaccio.Forzar(ref Pista, r, fuerza);
            PistaccioSuena(pistaccio, r, fuerza);
        }
    }
}
