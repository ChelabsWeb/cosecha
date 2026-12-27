// Las metas de cogollos en el juego (Metas.cs): mira si llegaste, paga el premio, avisa y le pasa el festejo al cartel de la
// plaza (MetasVista.cs). Si se cruzan varias juntas (una venta enorme), se pagan todas y se avisa una sola vez.
using UnityEngine;

namespace Cosecha
{
    public sealed partial class Game
    {
        public MetasVista metas;   // el cartel de la plaza (SceneBuilder.Metas.cs)

        void MetasTick()
        {
            if (!Metas.Llego(S)) return;
            int ultima = -1; float total = 0;
            for (int i = Metas.Cumplir(S, out float p); i >= 0; i = Metas.Cumplir(S, out p)) { ultima = i; total += p; }
            hud?.Toast(Metas.Aviso(ultima, total), 6);
            hud?.MetaPulso();
            sfx?.Meta();
            if (metas)
            {
                metas.Festejar(ultima);
                if (!Abajo) fx?.Burst(metas.Punta, 40, Fx.GoldColors, 5f);
            }
            S.Save();
        }

        // Admin: lo vendido queda justo en la próxima meta. El premio llega al cerrar el panel, jugando.
        public void AdminMeta() { if (Admin.Meta(S)) { S.Save(); hud?.RefreshAdmin(); } }
    }
}
