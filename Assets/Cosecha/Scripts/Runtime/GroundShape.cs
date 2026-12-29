// Forma del terreno: función pura compartida por el editor (malla, pasto, dispersión) y el juego (piso de los cogollos).
// Coordenadas Unity: los 6 corrales van en z = +0,4..+191 a los lados del camino (ver Corrales); el club en z = -9,3..-15,5;
// del alambrado para afuera es una isla (Isla.cs): playa y mar al este y al sur, una loma al oeste y el volcán al norte.
using UnityEngine;

namespace Cosecha
{
    public static class GroundShape
    {
        public static readonly Rect Field = Corrales.Todo;                         // abarca todos los corrales
        // Zona de juego: una franja a lo largo del camino, con las puntas redondas. Afuera la cierran el monte y las sierras.
        // 26/12 (ROADMAP §9): era un círculo; ahora es ese mismo círculo estirado hacia el norte, de PlayC a Norte.
        // 25/12: con los corrales grandes el campo llega a z = 38 y la tolva del fondo a z = 40: el círculo se corre al
        // medio y crece (antes r = 26 con centro en z = 2).
        public const float PlayR = 34f;
        public static readonly Vector2 PlayC = new Vector2(0, 11.5f), Norte = new Vector2(0, 199f);
        // El punto del eje más cercano: desde ahí se mide todo lo que antes se medía desde el centro.
        public static Vector2 Eje(Vector2 p) => new Vector2(0, Mathf.Clamp(p.y, PlayC.y, Norte.y));
        // El llano de adelante (el club, la trampilla de la cueva) queda como antes de agrandar: mismo centro y mismo radio.
        static readonly Vector2 LlanoClubC = new Vector2(0, 2); const float LlanoClubR = 16f;
        public const float Sierras = PlayR + 42f;    // a esta distancia del centro las sierras llegan a su altura
        public const float PlayLim = PlayR - 1.5f;   // hasta dónde camina el jugador (PlayerController)
        public const float AlambradoAfuera = 0.7f;   // el alambrado del borde queda apenas más allá de donde frena el jugador
        public const float BudLim = PlayLim - 0.4f;  // donde rebotan los cogollos sueltos (Bloqueos.Cerco): siempre a mano

        static float Hash(float x, float y) { float h = Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f; return h - Mathf.Floor(h); }
        public static float Noise(float x, float y)
        {
            float ix = Mathf.Floor(x), iy = Mathf.Floor(y), fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float a = Hash(ix, iy), b = Hash(ix + 1, iy), c = Hash(ix, iy + 1), d = Hash(ix + 1, iy + 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }
        public static float Fbm(float x, float y, int oct = 4)
        {
            float s = 0, a = 0.5f;
            for (int i = 0; i < oct; i++) { s += a * Noise(x, y); x = x * 2.03f + 17; y = y * 2.03f + 9; a *= 0.5f; }
            return s;
        }

        // 1 en la tierra de un corral, 0 afuera, borde suave
        public static float FieldMask(float x, float z, float soft = 0.6f)
        {
            float m = 0;
            for (int c = 0; c < Razas.Count; c++)
            {
                var f = Corrales.Valla(c); const float ins = 0.35f;    // la tierra no llega hasta la valla
                float dx = Mathf.Max(f.xMin + ins - x, x - f.xMax + ins, 0), dz = Mathf.Max(f.yMin + ins - z, z - f.yMax + ins, 0);
                m = Mathf.Max(m, 1 - Mathf.Clamp01(Mathf.Sqrt(dx * dx + dz * dz) / soft));
            }
            return m;
        }

        // Camino de tierra del club al campo (y una rama hacia el galpón)
        public static float PathMask(float x, float z)
        {
            float n = Fbm(x * 0.9f, z * 0.9f, 3);
            return Mathf.Clamp01(PathRaw(x, z) * 1.25f - (n - 0.5f) * 0.6f);
        }

        // El camino sin el borde comido por el ruido (0..1): lo usa el shader del suelo, que rompe el borde por píxel.
        public static float PathRaw(float x, float z)
        {
            float w = 0;
            // del club a los corrales con una curva suave, y derecho entre los corrales
            if (z > Mapa.CaminoDesde && z < Mapa.CaminoHasta)
            {
                float cx = Paisaje.EjeCamino(z), half = z > 0 ? 0.95f : 1.1f;
                w = Mathf.Max(w, 1 - Mathf.Clamp01((Mathf.Abs(x - cx) - half) / 0.7f));
            }
            // claros de tierra: alrededor del pistaccio del camino y al final, donde va la casa de juego
            { float d = Vector2.Distance(new Vector2(x, z), Tolvas.Fondo); w = Mathf.Max(w, 1 - Mathf.Clamp01((d - 2.2f) / 0.9f)); }
            { float d = Vector2.Distance(new Vector2(x, z), Mapa.Final); w = Mathf.Max(w, 1 - Mathf.Clamp01((d - Mapa.ClaroFinal) / 1.4f)); }
            // el sendero a la caleta (Isla.cs)
            if (x < -6f && z < 0) w = Mathf.Max(w, 1 - Mathf.Clamp01((Isla.AlSendero(new Vector2(x, z)) - Isla.SenderoMedio) / 0.7f));
            // explanada frente al club
            { float dx = Mathf.Max(Mathf.Abs(x) - 6.2f, 0), dz = Mathf.Max(Mathf.Abs(z + 7.0f) - 2.4f, 0); w = Mathf.Max(w, 1 - Mathf.Clamp01(Mathf.Sqrt(dx * dx + dz * dz) / 1.4f)); }
            w = Mathf.Max(w, Pueblo.Tierra(x, z));   // la plaza y los locales
            w = Mathf.Max(w, Bahias.Tierra(x, z));   // los lugares para dejar los vehículos
            return w;
        }

        // Camellones: una loma por fila de plantas de cada corral.
        public static float Furrow(float x, float z)
        {
            int c = Corrales.En(new Vector2(x, z), 0.5f);
            if (c < 0) return 0;
            float k = (z - Corrales.Planta(c, 0).y) / Corrales.Paso;
            float f = 0.5f + 0.5f * Mathf.Cos(k * Mathf.PI * 2);
            return Mathf.Pow(f, 1.6f);
        }

        // Distancia en planta al eje de la zona de juego.
        public static float Radio(float x, float z) { float dz = z - Mathf.Clamp(z, PlayC.y, Norte.y); return Mathf.Sqrt(x * x + dz * dz); }

        // El terreno con los hitos del paisaje (Paisaje.cs): el cerro chato del fondo y la hoya del tajamar. Los dos quedan
        // afuera de la zona de juego.
        public static float Height(float x, float z)
        {
            float h = HeightBase(x, z);
            if (!Paisaje.CercaDelTajamar(x, z)) return h;
            if (float.IsNaN(nivelTajamar)) nivelTajamar = HeightBase(Paisaje.TajamarOrillaCerca.x, Paisaje.TajamarOrillaCerca.y);
            return Paisaje.AlturaTajamar(x, z, h, nivelTajamar);
        }
        static float nivelTajamar = float.NaN;
        // A qué altura queda el agua del tajamar.
        public static float AguaTajamar { get { Height(Paisaje.Tajamar.x, Paisaje.Tajamar.y); return nivelTajamar - Paisaje.TajamarAgua; } }

        static float HeightBase(float x, float z)
        {
            float r = Radio(x, z), rc = Mathf.Sqrt((x - LlanoClubC.x) * (x - LlanoClubC.x) + (z - LlanoClubC.y) * (z - LlanoClubC.y));
            float h = (Fbm(x * 0.045f + 3, z * 0.045f + 7) - 0.5f) * 1.4f;                 // ondulación suave
            float flat = Mathf.Max(Mathf.Clamp01(1 - (r - (PlayR - 10)) / 10f), Mathf.Clamp01(1 - (rc - LlanoClubR) / 10f));   // zona de juego casi plana
            h *= Mathf.Lerp(1, 0.15f, flat);
            float hills = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(PlayR - 2, Sierras, r));
            float tierra = hills > 0 ? Isla.Tierra(x, z) : float.MaxValue;                       // adentro del alambrado no llega la playa
            if (hills > 0)
            {
                h += hills * (7 + Fbm(x * 0.02f, z * 0.02f, 3) * 26) * hills * Isla.Loma(x, z) * Paisaje.Escalon(3f, 46f, tierra);   // la loma del oeste
                h += Paisaje.AlturaCerro(x, z);                                                   // el volcán
                h = Isla.Altura(h, tierra);
            }
            float fm = FieldMask(x, z);
            h = Mathf.Lerp(h, 0, fm * 0.9f);
            h += fm * 0.17f * Furrow(x, z);                                                       // camellones
            h -= PathMask(x, z) * 0.03f;
            return h;
        }

        public static Vector3 Normal(float x, float z)
        {
            const float e = 0.15f;
            float hx = Height(x + e, z) - Height(x - e, z), hz = Height(x, z + e) - Height(x, z - e);
            return new Vector3(-hx, 2 * e, -hz).normalized;
        }

        // Dónde puede crecer pasto (0..1)
        public static float GrassMask(float x, float z)
        {
            float m = 1 - FieldMask(x, z, 0.9f);
            m *= 1 - PathMask(x, z);
            m *= 1 - Isla.Arena(x, z);
            // el club y su vereda
            if (x > -6.4f && x < 6.4f && z < -6.8f && z > -16.5f) m = 0;
            if (Pueblo.Ocupa(new Vector2(x, z), 0.35f)) m = 0;
            return Mathf.Clamp01(m);
        }

        static readonly Color GrassA = new Color32(0x5a, 0x92, 0x38, 255), GrassB = new Color32(0x3e, 0x74, 0x32, 255), GrassSun = new Color32(0x8c, 0xab, 0x40, 255);
        static readonly Color DirtTop = new Color32(0x7a, 0x55, 0x33, 255), DirtLow = new Color32(0x4e, 0x34, 0x22, 255);
        static readonly Color PathC = new Color32(0xa6, 0x86, 0x58, 255), HillC = new Color32(0x5c, 0x88, 0x3a, 255);
        static readonly Color HillDark = new Color32(0x41, 0x6e, 0x35, 255), HillDry = new Color32(0x9c, 0x9a, 0x52, 255);

        public static Color GroundColor(float x, float z)
        {
            float n2 = Fbm(x * 0.9f + 40, z * 0.9f);
            Color c = GrassColor(x, z);
            float fm = FieldMask(x, z, 0.9f);
            Color dirt = Color.Lerp(DirtLow, DirtTop, Furrow(x, z)) * (0.92f + n2 * 0.16f);
            c = Color.Lerp(c, dirt, fm);
            c = Color.Lerp(c, PathC * (0.92f + n2 * 0.12f), PathMask(x, z) * (1 - fm));
            c.a = 1;
            return c;
        }

        // El pasto y las sierras, sin la tierra de los corrales ni el camino (eso lo pinta el shader del suelo).
        public static Color GrassColor(float x, float z)
        {
            float n = Fbm(x * 0.18f, z * 0.18f), n2 = Fbm(x * 0.9f + 40, z * 0.9f);
            Color c = Color.Lerp(GrassB, GrassA, Mathf.SmoothStep(0.3f, 0.7f, n));
            c = Color.Lerp(c, GrassSun, Mathf.SmoothStep(0.62f, 0.8f, Fbm(x * 0.07f + 9, z * 0.07f)) * 0.7f);
            c *= 0.94f + n2 * 0.12f;
            float r = Radio(x, z);
            float hillK = Mathf.SmoothStep(PlayR, PlayR + 39, r);
            float hn = Fbm(x * 0.035f + 21, z * 0.035f - 4, 3);
            Color hill = Color.Lerp(HillDark, HillC, Mathf.SmoothStep(0.3f, 0.55f, hn));
            hill = Color.Lerp(hill, HillDry, Mathf.SmoothStep(0.58f, 0.78f, hn) * 0.8f);
            c = Color.Lerp(c, hill, hillK * 0.75f);
            c.a = 1;
            return c;
        }
    }
}
