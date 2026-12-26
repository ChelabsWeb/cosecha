// Línea cueva (vuelta 2): lo que viste las dos galerías y no cambia el juego. Acá van las cuentas sin escena:
// por dónde se camina (la tierra pisada del piso), dónde está mojado y cómo se tiñe el piso con eso.
// Las medidas son en metros desde el eje del pozo (x a la derecha, z hacia el campo), las mismas de cueva.py.
// SceneBuilder.Decorado.cs pone las piezas del kit y repinta el piso con estas cuentas.
using UnityEngine;

namespace Cosecha
{
    public static class CuevaAdorno
    {
        public static readonly Vector2 Salon = new Vector2(7.5f, 21f);      // la columna del medio de las macetas
        public static readonly Vector2 SalaHongos = new Vector2(8f, 18f);   // el medio de la galería de hongos
        public const float RondaAdentro = 3.6f;    // la vuelta que se camina entre la columna y los grupos de macetas

        // Los charcos nuevos de la galería de macetas: x, z y tamaño. Fuera de la vía y de los pasillos.
        public static readonly Vector3[] CharcosMacetas =
        {
            new Vector3(9.0f, 35.7f, 1.8f), new Vector3(11.7f, 34.9f, 1.1f),     // el rincón de la gotera grande
            new Vector3(17.4f, 29.3f, 1.2f), new Vector3(-4.6f, 17.7f, 1.2f), new Vector3(16.3f, 6.9f, 1.0f),
            new Vector3(-7.6f, 26.6f, 1.1f),
        };
        // Los dos que se suman en la galería de hongos, cerca de la parada (los otros cuatro ya venían, y brillan).
        public static readonly Vector3[] CharcosHongos = { new Vector3(-4.2f, 7.6f, 1.3f), new Vector3(5.2f, 5.9f, 1.0f) };

        // Las colonias de murciélagos: x, z y cuántos. Las de las macetas: sobre el pasillo de entrada, sobre la vía
        // del fondo (pasa la vagoneta por debajo) y en el rincón del sudeste. Las de los hongos: entrando y al fondo.
        public static readonly Vector3[] ColoniasMacetas = { new Vector3(7.5f, 12.6f, 6), new Vector3(10.4f, 31.6f, 5), new Vector3(-3.3f, 34.2f, 4) };
        public static readonly Vector3[] ColoniasHongos = { new Vector3(3.6f, 8.4f, 5), new Vector3(11.5f, 29.4f, 5) };

        // ---------- el piso ----------
        // De 1 (en el medio del sendero) a 0 (a un ancho de distancia).
        public static float Pisado(float distancia, float ancho) => 1 - Escalon(ancho * 0.45f, ancho, Mathf.Abs(distancia));
        // De 1 (en el charco) a 0 (a dos radios y medio).
        public static float Mojado(float distancia, float radio) => 1 - Escalon(radio * 0.8f, radio * 2.5f, Mathf.Abs(distancia));
        // 0 antes de a, 1 después de b y suave en el medio (Mathf.SmoothStep es otra cosa: interpola entre dos valores).
        static float Escalon(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / Mathf.Max(1e-6f, b - a)); return t * t * (3 - 2 * t); }

        public static float AlTramo(float x, float z, Vector2 a, Vector2 b)
        {
            float abx = b.x - a.x, abz = b.y - a.y, l2 = abx * abx + abz * abz;
            float t = l2 > 1e-8f ? Mathf.Clamp01(((x - a.x) * abx + (z - a.y) * abz) / l2) : 0;
            float dx = a.x + abx * t - x, dz = a.y + abz * t - z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // Los senderos de las macetas: el paso de la parada, de la boca a la ronda, la vuelta a la columna, los
        // seis pasillos entre grupos y el caminito al rancho.
        static readonly Vector2 Boca = new Vector2(0.3f, 9.8f);
        public static float PisadoMacetas(float x, float z)
        {
            float k = Pisado(AlTramo(x, z, new Vector2(0.2f, 1.5f), Boca), 1.5f);
            k = Mathf.Max(k, Pisado(AlTramo(x, z, Boca, new Vector2(7.5f, 12.4f)), 1.3f));
            float dx = x - Salon.x, dz = z - Salon.y, r = Mathf.Sqrt(dx * dx + dz * dz);
            k = Mathf.Max(k, Pisado(r - RondaAdentro, 1.1f));
            if (r > RondaAdentro && r < 9.4f)
            {
                // los pasillos entre grupos caen a 30°, 90°, 150°... de la columna
                float a = Mathf.Atan2(dz, dx) * Mathf.Rad2Deg, al = Mathf.Abs(Mathf.DeltaAngle(a, Mathf.Round((a - 30f) / 60f) * 60f + 30f));
                k = Mathf.Max(k, Pisado(r * Mathf.Sin(al * Mathf.Deg2Rad), 1.0f));
            }
            k = Mathf.Max(k, Pisado(AlTramo(x, z, new Vector2(13.6f, 24.5f), new Vector2(17.6f, 24f)), 1.2f));
            return k;
        }

        // Los de los hongos: de la parada al pasillo del medio, el pasillo entre las dos filas de canteros y los
        // dos que las cruzan.
        public static float PisadoHongos(float x, float z)
        {
            float k = Pisado(AlTramo(x, z, new Vector2(0f, 3f), new Vector2(3.25f, 10.6f)), 1.5f);
            k = Mathf.Max(k, Pisado(AlTramo(x, z, new Vector2(-5.6f, 18f), new Vector2(21.6f, 18f)), 1.3f));
            k = Mathf.Max(k, Pisado(AlTramo(x, z, new Vector2(3.25f, 10.6f), new Vector2(3.25f, 25.2f)), 1.1f));
            k = Mathf.Max(k, Pisado(AlTramo(x, z, new Vector2(12.75f, 11f), new Vector2(12.75f, 25.2f)), 1.1f));
            return k;
        }

        public static float MojadoEn(float x, float z, Vector3[] charcos)
        {
            float k = 0;
            if (charcos != null) foreach (var c in charcos) k = Mathf.Max(k, Mojado(Mathf.Sqrt((x - c.x) * (x - c.x) + (z - c.y) * (z - c.y)), 0.75f * c.z));
            return k;
        }

        // El color del piso en un punto: mancha (-1 a 1) le cambia el tono de a zonas grandes, lo pisado queda más
        // oscuro y apagado, y lo mojado, más oscuro todavía y tirando a frío.
        public static readonly Color TintePisado = new Color(0.70f, 0.68f, 0.67f), TinteMojado = new Color(0.40f, 0.47f, 0.56f);
        public const float Mancha = 0.18f;
        // Abajo del todo el piso es casi negro y oscurecerlo no se ve: ahí lo pisado aclara y lo mojado toma el
        // verde azulado de los charcos que brillan.
        public static readonly Color TintePisadoHongos = new Color(1.7f, 1.6f, 1.45f), TinteMojadoHongos = new Color(0.8f, 1.55f, 1.5f);
        public static Color Tinte(Color c, float pisado, float mojado, float mancha) => Tinte(c, pisado, mojado, mancha, TintePisado, TinteMojado);
        public static Color Tinte(Color c, float pisado, float mojado, float mancha, Color TintePisado, Color TinteMojado)
        {
            float m = 1 + Mancha * Mathf.Clamp(mancha, -1, 1);
            var o = new Color(c.r * m, c.g * m, c.b * m, c.a);
            pisado = Mathf.Clamp01(pisado); mojado = Mathf.Clamp01(mojado);
            o = new Color(o.r * Mathf.Lerp(1, TintePisado.r, pisado), o.g * Mathf.Lerp(1, TintePisado.g, pisado), o.b * Mathf.Lerp(1, TintePisado.b, pisado), o.a);
            o = new Color(o.r * Mathf.Lerp(1, TinteMojado.r, mojado), o.g * Mathf.Lerp(1, TinteMojado.g, mojado), o.b * Mathf.Lerp(1, TinteMojado.b, mojado), o.a);
            return new Color(Mathf.Clamp01(o.r), Mathf.Clamp01(o.g), Mathf.Clamp01(o.b), o.a);
        }
    }
}
