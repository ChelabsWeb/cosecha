// El pistaccio del fondo (Tolvas.cs): duerme en su cajón hasta que lo despertás con E. Desde ahí come como el del club.
// Se sigue llamando TolvaFondo en el código, igual que la clave guardada en las partidas.
using UnityEngine;

namespace Cosecha
{
    public sealed class TolvaFondo : MonoBehaviour
    {
        public PistaccioVista vista;
        public Transform boca;
        bool despierto, listo;

        public Vector3 Boca => boca ? boca.position : transform.position + Vector3.up * 1.4f;

        // animar: lo acabás de despertar (pega el salto). Si no, queda como dice la partida.
        public void Sync(GameState s, bool animar)
        {
            bool ok = Tolvas.Arreglada(s);
            if (!vista || (listo && ok == despierto)) return;
            listo = true; despierto = ok;
            ref var e = ref vista.Estado;
            if (!ok) { e = Pistaccio.Nuevo(); Pistaccio.Forzar(ref e, Reaccion.Dormido); e.t = 9f; }
            else if (animar) Pistaccio.Forzar(ref e, Reaccion.Susto, 1f);
            else e = Pistaccio.Nuevo();
        }
    }
}
