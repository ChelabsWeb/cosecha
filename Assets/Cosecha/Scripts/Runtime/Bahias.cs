// Los lugares para dejar los vehículos (ROADMAP §9, tanda G4, 26/12): uno por parcela, cruzando el camino frente a la entrada
// del corral. Aparecen cuando abrís el corral. Parado ahí, con E traés la bici o el cuatri, estén donde estén. El primer corral
// no tiene: enfrente está la plaza, con el estacionamiento del taller (Vehiculos.Lugar). Funciones puras.
using UnityEngine;

namespace Cosecha
{
    public static class Bahias
    {
        public const int Primera = 1, Cuantas = Corrales.Cuantos - Primera;   // del segundo corral en adelante
        public const float Ancho = 2.9f, Largo = 8.4f;                          // la entrada de tierra, a lo largo del camino
        public const float Aire = 0.35f;                                        // del borde del camino a la tierra

        static readonly Rect[] Plantas = Armar();
        static Rect[] Armar()
        {
            var r = new Rect[Cuantas];
            for (int i = 0; i < Cuantas; i++) r[i] = new Rect(CentroDe(i + Primera) - new Vector2(Ancho, Largo) / 2, new Vector2(Ancho, Largo));
            return r;
        }
        static Vector2 CentroDe(int c) => new Vector2(Lado(c) * (Corrales.MedioCamino + Aire + Ancho / 2), Corrales.Tranquera(c).y);

        // De qué lado del camino queda: el que no tiene al corral (1 = este).
        public static float Lado(int c) => Corrales.HaciaCamino(c);
        public static bool Hay(int c) => c >= Primera && c < Corrales.Cuantos;
        public static Rect Planta(int c) => Plantas[c - Primera];
        public static Vector2 Centro(int c) => Plantas[c - Primera].center;
        public static bool Abierta(GameState s, int c) => Hay(c) && s != null && s.Plantas(c) > 0;

        // El cuatri queda apuntando al pistaccio más cercano: subís y salís derecho a volcar.
        public static bool AlNorte(int c)
        {
            float z = Centro(c).y;
            return Mathf.Abs(Tolvas.Fondo.y - z) < Mathf.Abs(Corrales.Tolva.y - z) && Tolvas.Fondo.y > z;
        }
        public static float Rumbo(int c) => AlNorte(c) ? 0 : Mathf.PI;
        // Adelante la bici y atrás el cuatri, con lugar para el acoplado.
        public static Vector2 Lugar(int c, Vehiculo v) => Centro(c) + new Vector2(0, (AlNorte(c) ? 1 : -1) * (v == Vehiculo.Cuatri ? 0.7f : 2.95f));

        // Tierra pisada (0..1) y qué ocupan, para el terreno, el pasto y las plantas del monte.
        public static float Tierra(float x, float z)
        {
            float w = 0;
            if (Mathf.Abs(x) > Corrales.MedioCamino + Aire + Ancho + 1) return 0;   // lo llama el terreno en cada punto
            foreach (var r in Plantas)
            {
                if (z < r.yMin - 1 || z > r.yMax + 1) continue;
                // hasta el camino no hay pasto en el medio: la entrada llega hasta él
                float x0 = r.center.x > 0 ? 0 : r.xMin, x1 = r.center.x > 0 ? r.xMax : 0;
                float dx = Mathf.Max(x0 - x, x - x1, 0), dz = Mathf.Max(r.yMin - z, z - r.yMax, 0);
                w = Mathf.Max(w, 1 - Mathf.Clamp01(Mathf.Sqrt(dx * dx + dz * dz) / 0.8f));
            }
            return w;
        }
        public static bool Ocupa(Vector2 p, float margen)
        {
            foreach (var r in Plantas) if (p.x > r.xMin - margen && p.x < r.xMax + margen && p.y > r.yMin - margen && p.y < r.yMax + margen) return true;
            return false;
        }
    }
}
