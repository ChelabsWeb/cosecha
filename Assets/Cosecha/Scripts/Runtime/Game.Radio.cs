// La radio del mostrador dentro del juego (Radio.cs, Musica.cs, RadioVista.cs). Game.cs solo la llama desde el
// despacho de la E y de la R, y desde la N.
using UnityEngine;

namespace Cosecha
{
    public sealed partial class Game
    {
        public Transform radioSpot;   // dónde está apoyada (lo pone SceneBuilder.Radio.cs)

        public bool RadioPrendida => musica && musica.Prendida;
        public bool NearRadio => !Abajo && !Fundiendo && musica && musica.Total > 0 && radioSpot
                                 && Radio.Apuntada(player.transform.position, Mira, radioSpot.position);

        // La E frente a la radio (y la N desde cualquier lado): prendida pasa de tema; apagada, la prende donde había quedado.
        public void RadioE()
        {
            if (!musica) return;
            string r;
            if (musica.Prendida) r = musica.Siguiente(); else { musica.Prender(true); r = musica.Rotulo; }
            if (r != null) hud?.Toast(r, 3.5f);
            sfx?.Cambio();
        }

        // La R frente a la radio: la apaga o la prende.
        public void RadioR()
        {
            if (!musica) return;
            musica.Prender(!musica.Prendida);
            hud?.Toast(musica.Prendida ? musica.Rotulo ?? "Radio prendida" : Radio.Apagada, 2.5f);
            sfx?.Cambio();
        }
    }
}
