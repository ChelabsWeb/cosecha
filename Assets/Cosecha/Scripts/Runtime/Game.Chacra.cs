// Cosecha · lo que suma la línea «chacra» al juego (25/12/26): cosechar de a muchas.
using UnityEngine;

namespace Cosecha
{
    public sealed partial class Game
    {
        int corteN = 1;          // de cuántas plantas es el corte que se está haciendo (para Barrido.Bultos)
        float ultimoTrago;

        // El sonido de un cogollo entrando al tanque: con decenas por corte, como mucho uno cada Barrido.EntreTragos.
        void Trago()
        {
            if (Time.unscaledTime - ultimoTrago < Barrido.EntreTragos) return;
            ultimoTrago = Time.unscaledTime;
            sfx?.Gulp((float)S.bag / Economy.Capacity(S));
        }

        // Un corte de varias plantas: el «+N» de lo que cayó, flotando sobre la primera.
        void AvisoBarrido(int plantas, int cogollos, Vector3 donde)
        {
            if (!Barrido.Avisa(plantas) || cogollos <= 0) return;
            hud?.FloatText(donde + Vector3.up * 0.45f, "+" + Economy.Num(cogollos, 0), new Color(1f, 0.965f, 0.886f));
        }
    }
}
