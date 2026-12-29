// Línea movil: la tercera persona dentro del juego (Tercera.cs, CuerpoVista.cs, la cámara en PlayerController).
// Game.cs solo cambia de dónde sale la mira (player.Mira en vez de la cámara) y lee EnTercera para la cámara de la mano;
// el resto entra por MovilTick (Game.Movil.cs), que ya corre cada cuadro.
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cosecha
{
    public sealed partial class Game
    {
        public CuerpoVista cuerpo;

        // La vista de este cuadro: la opción la pide y hay lugares que fuerzan la primera (Tercera.Forzada).
        public bool EnTercera => player && player.tercera;
        // Qué hace con las manos, para el cuerpo.
        public Gesto GestoActual { get; private set; }
        float tiraT;

        // La V (y el botón del admin): cambia la opción, la guarda y avisa. Si acá se fuerza la primera, dice por qué.
        public void CambiarVista()
        {
            bool quiere = !Opciones.Actual.tercera;
            SetTercera(quiere);
            string motivo = quiere ? Tercera.Motivo(EnCasa, Sentado, Montado, Durmiendo) : null;
            hud?.Toast(motivo ?? Tercera.Aviso(quiere), 3.5f);
            sfx?.Cambio();
        }

        public void SetTercera(bool on) { Opciones.Actual.tercera = on; AplicarOpciones(); TerceraAplicar(); }

        // En primera persona y arriba de un vehículo se ve el cuerpo (los brazos al manubrio, las piernas), no la mano suelta;
        // en el cuatri, la mano vuelve mientras usás la aspiradora.
        public bool ManosAlManubrio => player && !player.tercera && (Rodando || EnBote) && GestoActual == Gesto.Nada && fumada == null;

        // Deja de acuerdo al jugador, la cámara de la mano y la boca de la herramienta con la vista que vale ahora.
        void TerceraAplicar()
        {
            if (!player) return;
            bool vale = Tercera.Activa(Opciones.Actual.tercera, EnCasa, Sentado || MirandoLocal, Montado, Durmiendo);
            player.tercera = vale;
            if (camMano) { bool ver = !Sentado && !Paused && !MirandoLocal && !vale && !ManosAlManubrio; if (camMano.enabled != ver) camMano.enabled = ver; }
            if (viewModel) viewModel.bocaTercera = vale && cuerpo ? cuerpo.Boca : null;
        }

        void TerceraTick(float dt)
        {
            var kb = Keyboard.current; var mouse = Mouse.current;
            if (kb != null && kb.vKey.wasPressedThisFrame && !ui.Any) CambiarVista();
            TerceraAplicar();
            bool tira = !ui.Any && Saco == Extra.Nada && S.bag > 0 && ManosVacias && !EnCasa
                        && (forzarTiro || (mouse != null && mouse.rightButton.isPressed) || (kb != null && kb.qKey.isPressed));
            tiraT = tira ? 0.35f : tiraT - dt;
            GestoActual = Tercera.GestoDe(sucking && !full && ManosLibres, tiraT > 0, ConManguera, ConGomera, Tool);
            if (ConFajo) GestoActual = Gesto.Fajo;
        }
    }
}
