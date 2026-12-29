// Cosecha · el paisaje de la chacra (línea chacra, vuelta 2, 25/12/26). Funciones puras: las usan el armado de la escena
// (SceneBuilder.Paisaje.cs), el terreno (GroundShape) y los tests.
// Qué hay acá: dónde van los hitos (molino y tanque australiano, tajamar, monte de eucaliptos, volcán), los datos por vértice que lee el shader del suelo (Cosecha/Suelo), las manchas del pasto y los
// charcos del camino después del riego.
// Coordenadas: x al este, z al norte (el club queda al sur, la tolva del fondo al norte).
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public static class Paisaje
    {
        // ---------- hitos: pocos y bien puestos, uno por rumbo, para orientarse ----------
        // Ángulos desde la punta del club (GroundShape.PlayC): 0 = este, 90 = norte. El sol de la tarde está al noreste (54°).
        public const float RumboMolino = 12f, RumboTajamar = 160f, RumboMonte = 132f, RumboCerro = 101f;
        public static readonly Vector2 Molino = Polar(RumboMolino, 40.5f);        // al este, pasando el alambrado (ahí la loma casi no sube)
        public static readonly Vector2 Tanque = Polar(RumboMolino + 8.5f, 43f);   // el tanque australiano, al lado del molino
        public static readonly Vector2 Tajamar = Polar(RumboTajamar, 52f);        // al oeste, a unos metros del alambrado
        public static readonly Vector2 Monte = Polar(RumboMonte, 85f);            // eucaliptos en la ladera del noroeste
        public static readonly Vector2 Cerro = GroundShape.Norte + (Polar(RumboCerro, 105f) - GroundShape.PlayC);   // el volcán: al fondo, apenas a la izquierda del camino
        public const float TajamarRadio = 7.5f;        // el espejo de agua (más o menos: la orilla es irregular)
        public const float TajamarOrilla = 5.5f;       // de la orilla al terreno de siempre
        public const float TajamarHondo = 0.9f;        // lo que baja el fondo en el medio
        public const float TajamarAgua = 0.12f;        // el agua queda esto por debajo de la orilla
        public const float CerroAlto = 52f, CerroAncho = 62f, CerroBoca = 0.15f;   // lo que sube el volcán sobre la isla, su radio y qué parte es la boca
        public const float ClaroGrados = 13f;          // a cada lado del rumbo del molino y del tajamar no va monte: se tienen que ver

        // 0 hasta 'desde', 1 desde 'hasta', con entrada y salida suaves (el smoothstep de los shaders; el de Mathf es otra cosa).
        public static float Escalon(float desde, float hasta, float x)
        {
            float t = Mathf.Clamp01((x - desde) / (hasta - desde));
            return t * t * (3f - 2f * t);
        }

        public static Vector2 Polar(float grados, float r)
        {
            float a = grados * Mathf.Deg2Rad;
            return GroundShape.PlayC + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }

        // El rumbo (en grados, 0..360) de un punto visto desde el centro de la zona de juego.
        public static float Rumbo(float x, float z) =>
            Mathf.Repeat(Mathf.Atan2(z - GroundShape.PlayC.y, x - GroundShape.PlayC.x) * Mathf.Rad2Deg, 360f);

        // ¿Este rumbo queda despejado para que se vea un hito cercano? (el monte del borde deja el claro)
        public static bool EnClaro(float grados) =>
            Mathf.Abs(Mathf.DeltaAngle(grados, RumboMolino)) < ClaroGrados || Mathf.Abs(Mathf.DeltaAngle(grados, RumboTajamar)) < ClaroGrados;

        // ¿En este rumbo el monte del borde deja un hueco? Los árboles del alambrado quedan en grupos con aire entre medio.
        // grados: por dónde va la vuelta al borde (Mapa.Vuelta).
        public static bool Aire(float grados)
        {
            float a = grados * Mathf.Deg2Rad;
            return GroundShape.Noise(Mathf.Cos(a) * 6f + 7.3f, Mathf.Sin(a) * 6f - 3.1f) < AireCorte;
        }
        public const float AireCorte = 0.36f;

        // El volcán: un cono con quebradas que bajan hasta el pie y una boca hundida arriba. Lejos de la zona de juego: ahí
        // vale 0. Devuelve lo que suma a la altura del terreno.
        public static float AlturaCerro(float x, float z)
        {
            float dx = x - Cerro.x, dz = z - Cerro.y, d2 = dx * dx + dz * dz;
            if (d2 >= CerroAncho * CerroAncho) return 0;
            float d = Mathf.Sqrt(d2) / CerroAncho, a = d2 > 1e-4f ? Mathf.Atan2(dz, dx) : 0, s = Mathf.Sin(a), c = Mathf.Cos(a);
            float labio = 0.93f + 0.07f * GroundShape.Noise(c * 1.7f + 4, s * 1.7f + 9);                 // el borde de la boca no es parejo
            if (d < CerroBoca) return CerroAlto * Mathf.Lerp(0.84f, labio, Escalon(0.35f, 1f, d / CerroBoca));
            float t = (d - CerroBoca) / (1 - CerroBoca), cono = Mathf.Pow(1 - t, 1.35f) * Mathf.Lerp(labio, 1, Mathf.Clamp01(t * 5));
            return CerroAlto * cono * (1 - 0.34f * Quebrada(c, s, t) * Escalon(0f, 0.3f, t));
        }
        // Cuán hundida está la quebrada (0 en el filo, 1 en el fondo): surcos que bajan y se abren.
        static float Quebrada(float c, float s, float t)
        {
            float n = GroundShape.Noise(c * 4.6f + 30 + t * 0.5f, s * 4.6f - 11);
            return 1 - Mathf.Abs(2 * n - 1);
        }
        // 0..1: la piedra volcánica, de la boca para abajo hasta donde empieza el verde.
        public static float RocaCerro(float x, float z)
        {
            float a = AlturaCerro(x, z) / CerroAlto;
            return a <= 0 ? 0 : Escalon(0.5f, 0.72f, a + 0.22f * (GroundShape.Fbm(x * 0.13f + 5, z * 0.13f - 3, 3) - 0.44f));
        }

        // El tajamar: una hoya al pie de las sierras, con el fondo más bajo en el medio y la orilla irregular.
        public static bool CercaDelTajamar(float x, float z)
        {
            float dx = x - Tajamar.x, dz = z - Tajamar.y, f = TajamarRadio * 1.18f + TajamarOrilla;
            return dx * dx + dz * dz < f * f;
        }
        // El radio del espejo en esa dirección (grados): entre 0,82 y 1,18 del radio.
        public static float RadioTajamar(float grados)
        {
            float a = grados * Mathf.Deg2Rad;
            return TajamarRadio * (0.82f + 0.36f * GroundShape.Noise(Mathf.Cos(a) * 1.3f + 4.2f, Mathf.Sin(a) * 1.3f + 9.1f));
        }
        // El punto de la orilla más cercano a la chacra: su altura es el nivel del tajamar.
        public static Vector2 TajamarOrillaCerca => Tajamar + (GroundShape.PlayC - Tajamar).normalized * TajamarRadio;

        // Recibe la altura del terreno sin tajamar (h) y el nivel de la orilla, y devuelve la altura con la hoya.
        public static float AlturaTajamar(float x, float z, float h, float nivel)
        {
            float dx = x - Tajamar.x, dz = z - Tajamar.y, d = Mathf.Sqrt(dx * dx + dz * dz);
            float R = RadioTajamar(Mathf.Atan2(dz, dx) * Mathf.Rad2Deg), fuera = R + TajamarOrilla;
            if (d >= fuera) return h;
            float k = 1f - Escalon(R, fuera, d);                 // 1 adentro del espejo, 0 en el terreno de siempre
            float t = Mathf.Clamp01(d / R);
            float hoya = nivel - TajamarHondo * (1f - t * t);
            return Mathf.Lerp(h, hoya, k);
        }

        // ¿Hay agua ahí? (con margen: metros de más hacia afuera)
        public static bool EnElAgua(float x, float z, float margen = 0)
        {
            float dx = x - Tajamar.x, dz = z - Tajamar.y;
            float R = RadioTajamar(Mathf.Atan2(dz, dx) * Mathf.Rad2Deg) * Mathf.Sqrt(1f - TajamarAgua / TajamarHondo) + margen;
            return dx * dx + dz * dz < R * R;
        }

        // La niebla y hasta dónde dibuja la cámara. Con el camino largo, de una punta al volcán de la otra hay 330 m.
        public const float NieblaDesde = 55f, NieblaHasta = 460f, Horizonte = 560f;

        // ---------- datos del suelo para el shader ----------
        // La grilla de plantas del corral más cercano: x = columna (0..PorFila-1 en las plantas), y = surco. Es continua
        // adentro del corral y un poco más allá, que es donde el shader la usa.
        public static Vector2 Grilla(float x, float z)
        {
            int mejor = 0; float md = float.MaxValue;
            for (int c = 0; c < Razas.Count; c++)
            {
                var q = Corrales.CentroDe(c); float d = (q.x - x) * (q.x - x) + (q.y - z) * (q.y - z);
                if (d < md) { md = d; mejor = c; }
            }
            var p0 = Corrales.Planta(mejor, 0);
            return new Vector2((x - p0.x) / Corrales.Paso, (z - p0.y) / Corrales.Paso);
        }

        // El eje del camino principal a la altura z (la curva suave al salir del club).
        public static float EjeCamino(float z) => 1.2f * Mathf.Sin(z * 0.35f) * Mathf.Clamp01(-z / 4f);

        // x = metros al eje del camino principal, y = cuánto se marcan las huellas (1 entre el club y el claro del final,
        // se apaga en las puntas y en la explanada del club).
        public static Vector2 Huella(float x, float z)
        {
            float d = x - EjeCamino(z);
            float k = Mathf.Clamp01((z + 5.2f) / 1.5f) * Mathf.Clamp01((Mapa.CaminoHasta - Mapa.ClaroFinal - z) / 1.5f);
            return new Vector2(d, k);
        }

        // ---------- pasto ----------
        // Las baldosas de pasto que quedan a menos del alcance del eje de la zona de juego: esquinas (x, z) de cada una.
        public static List<Vector2> BaldosasPasto(float lado, float alcance)
        {
            var l = new List<Vector2>();
            Vector2 c = GroundShape.PlayC;
            int n = Mathf.CeilToInt((alcance + lado) / lado), alNorte = Mathf.CeilToInt((GroundShape.Norte.y - c.y) / lado);
            for (int j = -n; j < n + alNorte; j++)
                for (int i = -n; i < n; i++)
                {
                    float x = c.x + i * lado, z = c.y + j * lado;
                    // el punto de la baldosa más cercano al eje: el del medio si el eje la cruza, si no el del borde que le da
                    float px = Mathf.Clamp(c.x, x, x + lado), pz = z + lado < c.y ? z + lado : z > GroundShape.Norte.y ? z : Mathf.Clamp(c.y, z, z + lado);
                    if (GroundShape.Radio(px, pz) <= alcance) l.Add(new Vector2(x, z));
                }
            return l;
        }

        // Manchas del pasto, 0..1 cada una: seco (pajizo, corto y ralo) y lozano (verde hondo, alto y tupido).
        public static float Seco(float x, float z) => Escalon(0.55f, 0.72f, GroundShape.Fbm(x * 0.11f + 31, z * 0.11f - 8, 3) + 0.06f * GroundShape.Noise(x * 0.9f, z * 0.9f));
        public static float Lozano(float x, float z) => Escalon(0.52f, 0.66f, GroundShape.Fbm(x * 0.09f - 14, z * 0.09f + 26, 3)) * (1 - Seco(x, z));

        // Grupos de flores (0..1): pocos y salteados. tipo: 0 amarillas, 1 blancas.
        public static float Flores(float x, float z, int tipo) =>
            Escalon(0.62f, 0.70f, GroundShape.Fbm(x * 0.16f + 50 + tipo * 23, z * 0.16f - 37 - tipo * 11, 3));
        // Manchones de trébol (0..1): bajo, parejo y verde hondo.
        public static float Trebol(float x, float z) =>
            Escalon(0.60f, 0.68f, GroundShape.Fbm(x * 0.2f - 60, z * 0.2f + 44, 3)) * (1 - Seco(x, z));

        static readonly Color Pajizo = new Color32(0xb0, 0xa4, 0x52, 255), VerdeHondo = new Color32(0x3c, 0x86, 0x36, 255), VerdeTrebol = new Color32(0x3a, 0x8c, 0x48, 255);
        static readonly Color Barro = new Color32(0x6e, 0x54, 0x38, 255), FondoAgua = new Color32(0x3a, 0x4a, 0x3c, 255), Piedra = new Color32(0x9a, 0x74, 0x5e, 255), PiedraOscura = new Color32(0x5e, 0x4c, 0x4c, 255);
        static readonly Color ArenaSeca = new Color32(0xcf, 0xb4, 0x82, 255), ArenaMojada = new Color32(0x9c, 0x7c, 0x55, 255);

        // El color del suelo donde no es tierra de corral ni camino: el pasto con sus manchas, el barro de la orilla del
        // tajamar, la arena de la costa y la piedra del volcán. Es el color de cada vértice del terreno y el de la base de cada mata.
        public static Color ColorPasto(float x, float z)
        {
            Color c = GroundShape.GrassColor(x, z);
            c = Color.Lerp(c, Pajizo, Seco(x, z) * 0.5f);
            c = Color.Lerp(c, VerdeHondo, Lozano(x, z) * 0.42f);
            c = Color.Lerp(c, VerdeTrebol, Trebol(x, z) * 0.4f);
            float roca = RocaCerro(x, z);
            if (roca > 0)
            {
                // coladas: franjas según la altura
                float franja = GroundShape.Noise(AlturaCerro(x, z) * 0.55f, 3.3f + 0.03f * (x + z));
                c = Color.Lerp(c, Color.Lerp(PiedraOscura, Piedra, franja), roca * 0.85f);
            }
            float arena = Isla.Arena(x, z);
            if (arena > 0)
            {
                float d = Isla.Tierra(x, z), grano = 0.95f + 0.1f * GroundShape.Noise(x * 0.5f, z * 0.5f);
                c = Color.Lerp(c, Color.Lerp(ArenaMojada, ArenaSeca, Escalon(0.4f, 2.6f, d)) * grano, arena);
            }
            if (CercaDelTajamar(x, z))
            {
                float dx = x - Tajamar.x, dz = z - Tajamar.y, d = Mathf.Sqrt(dx * dx + dz * dz), R = RadioTajamar(Mathf.Atan2(dz, dx) * Mathf.Rad2Deg);
                c = Color.Lerp(c, Barro, 1 - Escalon(R * 0.98f, R + 1.6f, d));
                c = Color.Lerp(c, FondoAgua, 1 - Escalon(R * 0.6f, R * 0.95f, d));
            }
            c.a = 1;
            return c;
        }

        // Cuánto más alto crece el pasto pegado a una valla, del lado de afuera (ahí no pisa nadie): 0..1.
        public static float JuntoAValla(float x, float z)
        {
            float mejor = 0;
            for (int c = 0; c < Razas.Count; c++)
            {
                var r = Corrales.Valla(c);
                float dx = Mathf.Max(r.xMin - x, x - r.xMax, 0), dz = Mathf.Max(r.yMin - z, z - r.yMax, 0);
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d <= 0) continue;                                        // adentro del corral no hay pasto
                mejor = Mathf.Max(mejor, 1 - Mathf.Clamp01((d - 0.05f) / 0.75f));
            }
            return mejor;
        }

        // ---------- charcos del camino ----------
        // Después de regar (o con el aspersor andando) quedan charcos chicos en las huellas, frente al corral. Suben
        // rápido, se secan despacio.
        public const int CharcosPorCorral = 3;
        public const float CharcoSube = 6f, CharcoSeca = 55f;      // segundos de 0 a 1 y de 1 a 0
        public const float CharcoConAspersor = 0.55f;              // el aspersor solo los mantiene a medias
        public const float CharcoParte = 0.2f;                     // con esta parte del corral mojada, el charco está lleno

        // A cuánto tiende el charco de un corral (0..1) según cuántas plantas tiene mojadas y si tiene aspersor.
        public static float CharcoMeta(int mojadas, int plantas, bool aspersor)
        {
            if (plantas <= 0) return 0;
            float m = Mathf.Clamp01(mojadas / (plantas * CharcoParte));
            return Mathf.Max(m, aspersor ? CharcoConAspersor : 0);
        }

        public static float CharcoPaso(float nivel, float meta, float dt) =>
            Mathf.MoveTowards(nivel, meta, Mathf.Max(0, dt) / (meta > nivel ? CharcoSube : CharcoSeca));

        // Dónde va el charco i del corral c: en la huella del lado de ese corral, repartidos a lo largo de la valla.
        public static Vector2 Charco(int c, int i)
        {
            var r = Corrales.Valla(c);
            float z = Mathf.Lerp(r.yMin + 1.4f, r.yMax - 1.4f, (i + 0.5f) / CharcosPorCorral) + 0.9f * (GroundShape.Noise(c * 3.7f + i, i * 1.9f) - 0.5f);
            float lado = -Corrales.HaciaCamino(c);                           // el corral del oeste moja la huella del oeste
            return new Vector2(EjeCamino(z) + lado * HuellaEje, z);
        }
        public const float HuellaEje = 0.62f, HuellaAncho = 0.17f;           // metros del eje del camino a cada huella y su ancho (el shader usa los mismos)
    }
}
