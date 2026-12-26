// El mapa alargado (ROADMAP §9, tanda G1, 26/12). Un solo mapa continuo: el pueblo en la punta sur, un camino derecho hacia
// el norte con una parcela cada tantos metros y, al final, el claro de la casa de juego.
// La zona de juego es una franja: todos los puntos a menos de PlayR del eje del camino (GroundShape.Eje). Acá está lo que
// hace falta para recorrer su contorno: el alambrado, el monte del borde y las sierras. Funciones puras.
using UnityEngine;

namespace Cosecha
{
    public static class Mapa
    {
        public const float CaminoDesde = -8.2f, CaminoHasta = 222f;   // de la explanada del club al claro del final (z)
        public const float ClaroFinal = 6f;                           // radio del claro donde va la casa de juego
        public static readonly Vector2 Final = new Vector2(0, CaminoHasta);

        static float Sur => GroundShape.PlayC.y;
        static float Largo => GroundShape.Norte.y - GroundShape.PlayC.y;

        public static float Perimetro(float r) => 2 * Largo + 2 * Mathf.PI * r;
        // Cuántas veces entra el círculo de antes en el contorno y en la superficie de ahora: para poner monte y matas con la
        // misma densidad que tenía la chacra chica.
        public static float VecesContorno => Perimetro(GroundShape.PlayR) / (2 * Mathf.PI * GroundShape.PlayR);
        public static float VecesSuperficie => 1 + 2 * Largo / (Mathf.PI * GroundShape.PlayR);

        // El punto del contorno a distancia r del eje, dada la parte de la vuelta (0..1, parejo a lo largo). Arranca al este
        // del club y va hacia el norte: costado este, punta norte, costado oeste, punta sur.
        public static Vector2 Contorno(float parte, float r)
        {
            float s = Mathf.Repeat(parte, 1f) * Perimetro(r), arco = Mathf.PI * r;
            if (s < Largo) return new Vector2(r, Sur + s);
            s -= Largo;
            if (s < arco) { float a = s / r; return new Vector2(Mathf.Cos(a) * r, Sur + Largo + Mathf.Sin(a) * r); }
            s -= arco;
            if (s < Largo) return new Vector2(-r, Sur + Largo - s);
            { float a = Mathf.PI + (s - Largo) / r; return new Vector2(Mathf.Cos(a) * r, Sur + Mathf.Sin(a) * r); }
        }

        // La inversa: en qué parte de la vuelta (0..360) queda un punto, medida sobre el borde de la zona de juego.
        public static float Vuelta(float x, float z)
        {
            float R = GroundShape.PlayR, n = Sur + Largo, s;
            if (z > n) s = Largo + Mathf.Atan2(z - n, x) * R;
            else if (z < Sur) s = 2 * Largo + Mathf.PI * R + (Mathf.Repeat(Mathf.Atan2(z - Sur, x), 2 * Mathf.PI) - Mathf.PI) * R;
            else s = x > 0 ? z - Sur : Largo + Mathf.PI * R + (n - z);
            return Mathf.Repeat(s / Perimetro(R) * 360f, 360f);
        }
    }
}
