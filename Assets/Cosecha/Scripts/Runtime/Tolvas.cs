// Las bocas para depositar (desde el 26/12, pistaccios; en el código se siguen llamando tolvas): la del club y la del
// camino (en el código sigue siendo «la del fondo»), que arranca dormida. Se despierta con E por $7.500 (eran $2.500 hasta el 25/12; PROVISORIO, ECONOMIA.md);
// desde ahí el jugador, los peones y Curri descargan en la que tengan más cerca. Funciones puras.
using UnityEngine;

namespace Cosecha
{
    public static class Tolvas
    {
        public const string Item = "tolva2";                         // en GameState.tools cuando está arreglada
        public const float Costo = 7500;               // economía 14/12: se compra apenas abre Abuelo Sigma (sim/economia.py)
        public static readonly Vector2 Fondo = new Vector2(3.4f, Corrales.ZHueco(3));  // 26/12: al costado del camino, entre el cuarto corral y el quinto (z = 131,9)
        public const float Alcance = 2.6f;                           // a cuántos metros de la tolva rota aparece el arreglo

        public static bool Arreglada(GameState s) => s != null && s.Has(Item);

        // La boca andando más cercana: 0 = la del club, 1 = la del fondo (solo si está arreglada).
        public static int Cercana(GameState s, Vector3 desde, Vector3 club, Vector3 fondo)
        {
            if (!Arreglada(s)) return 0;
            return Plano(desde - fondo) < Plano(desde - club) ? 1 : 0;
        }

        // Al lado de la tolva rota, con ganas de arreglarla.
        public static bool FrenteARota(GameState s, Vector3 jugador, Vector3 fondo) => !Arreglada(s) && Plano(jugador - fondo) < Alcance;

        static float Plano(Vector3 d) => Mathf.Sqrt(d.x * d.x + d.z * d.z);
    }
}
