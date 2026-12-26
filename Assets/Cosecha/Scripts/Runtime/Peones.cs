// Cosecha · los empleados de la chacra: lógica pura (sin escena) para poder testearla.
// Cada nivel de "Empleados" contrata a uno con nombre (el primero es el Chef Churri). Caminan hasta la planta madura más conveniente,
// la cosechan, juntan una carga y la llevan a la tolva. El Chef Churri no camina a la tolva: tira de tres.
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public enum Sombrero { Boina, Paja, Gorra, Ninguno }

    // Cómo cierra cada empleado (12/12, pedido del usuario: «cada uno que haga algo en específico»).
    public enum Golpe { Triple, TiroLibre, Bombazo, Volea, Volcada, Pique, Saque }

    public readonly struct Aspecto
    {
        public readonly string Nombre, Remate; public readonly Golpe Golpe; public readonly Sombrero Sombrero; public readonly bool Bigote;
        public readonly Color Camisa, Pantalon, Gorro;
        public readonly float PasoMult;
        public readonly string Modelo;                 // su FBX en Art/Models, sin extensión (cosecha-assets/blender/plantel.py)
        public bool Curri => Golpe == Golpe.Triple;
        public Aspecto(string n, string modelo, string remate, Golpe golpe, Sombrero s, bool b, Color c, Color p, Color g, float paso = 1f)
        { Nombre = n; Modelo = modelo; Remate = remate; Golpe = golpe; Sombrero = s; Bigote = b; Camisa = c; Pantalon = p; Gorro = g; PasoMult = paso; }
    }

    public static class Peones
    {
        // 25/12 (corrales grandes): con 64 plantas por corral, cada empleado corta un manojo por parada (su planta y las
        // maduras de al lado) y el canasto lleva tres paradas, como antes: así cada uno sigue cubriendo la misma parte del corral.
        public const int Manojo = Corrales.Plantas / Economy.PlantasViejas;   // plantas por parada (4)
        public const float RadioManojo = 2.1f;          // hasta dónde llega desde donde está parado (las ocho de alrededor)
        public const int Carga = 3 * Manojo;            // plantas por viaje a la tolva
        public const float Paso = 2.4f, PasoCurri = 3.2f;
        public const float Gravedad = 12f;              // la misma que usan los cogollos sueltos en Game
        public const float Ladrillo = 0.08f;            // chance de que Curri la tire afuera
        public const float Triple = 12f, MitadDeCancha = 22f;
        public const float Amontonado = 0.35f;          // una planta pegada a otra que ya tiene un peón vale esto para elegir
        public const int RitmoMax = 5;                  // mejora por empleado (12/12)
        public const float RitmoCosecha = 0.8f, RitmoPaso = 1.08f, RitmoBase = 250f, RitmoMult = 2.2f;

        static Color H(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        // Uno por nivel de Empleados. El primero es el Chef Churri (12/12, pedido del usuario: «el que mirás y te da risa»);
        // los demás llevan el remate en el nombre. Desde el 24/12 cada uno tiene su modelo, parecido al deportista de verdad
        // (pedido del usuario); el sombrero, el bigote y los colores quedan para el peón genérico, que entra si falta el modelo.
        // Camisa es además el color de su punto en el HUD.
        public static readonly Aspecto[] Plantel =
        {
            new Aspecto("Chef Churri", "Curri", "Tira de tres desde donde esté, planta por planta. Ni mira si entró.", Golpe.Triple, Sombrero.Gorra, false, H("#1d428a"), H("#2a5bb0"), H("#f2c230")),
            new Aspecto("Leo Pepsi", "Pepsi", "Junta el canasto, lo apoya en el pasto y la mete de tiro libre, con comba.", Golpe.TiroLibre, Sombrero.Gorra, false, H("#bfe2f7"), H("#1d2230"), H("#f0ecdc")),
            new Aspecto("Diego Porlán", "Porlan", "Le pega de media distancia, con la que tenga más cerca. En el aire la pelota se mueve.", Golpe.Bombazo, Sombrero.Boina, true, H("#6db8ea"), H("#4a6a9a"), H("#d8c08a")),
            new Aspecto("Edinson Canabbani", "Canabbani", "No la deja picar: tira el canasto para arriba y le pega de volea.", Golpe.Volea, Sombrero.Paja, false, H("#6db8ea"), H("#3a5a7a"), H("#e8dcc0")),
            new Aspecto("Lebrote James", "Lebrote", "No tira de lejos: llega hasta la boca y la vuelca de volcada.", Golpe.Volcada, Sombrero.Gorra, true, H("#f5b82e"), H("#6a5a48"), H("#f2c230")),
            new Aspecto("Usain Bong", "Bong", "El más rápido de la chacra. Vuelca, hace la pose y se sienta.", Golpe.Pique, Sombrero.Paja, false, H("#1f8a4c"), H("#3a3a42"), H("#f2d24a"), paso: 1.4f),
            new Aspecto("Novak Porrovic", "Porrovic", "Saca desde el fondo de la chacra. Si no es ace, es doble falta.", Golpe.Saque, Sombrero.Ninguno, false, H("#d9814e"), H("#f2f0ea"), H("#2a3a6a")),
        };

        public static int Cuantos(GameState s) => Mathf.Min(s.Lv("emp"), Plantel.Length);
        public static Aspecto De(int i) => Plantel[((i % Plantel.Length) + Plantel.Length) % Plantel.Length];
        public static bool EsCurri(int i) => De(i).Curri;
        public static Golpe GolpeDe(int i) => De(i).Golpe;
        // Curri tira cada planta; los demás juntan el canasto.
        public static int CargaDe(int i) => EsCurri(i) ? 1 : Carga;
        static bool Contratado(GameState s, int i) => i >= 0 && i < Cuantos(s);

        // ---------- mejora de ritmo ----------
        public static int Ritmo(GameState s, int i) => s.ritmo != null && i >= 0 && i < s.ritmo.Length ? s.ritmo[i] : 0;

        // Cada nivel cuesta ×2,2; los que entran después cuestan el doble que el anterior, como su contrato.
        public static float CostoRitmo(GameState s, int i)
        {
            int l = Ritmo(s, i);
            if (l >= RitmoMax) return float.PositiveInfinity;
            return Mathf.Round(RitmoBase * Mathf.Pow(2f, Mathf.Max(0, i)) * Mathf.Pow(RitmoMult, l));
        }

        public static bool MejorarRitmo(GameState s, int i)
        {
            if (!Contratado(s, i) || Ritmo(s, i) >= RitmoMax) return false;
            float c = CostoRitmo(s, i);
            if (s.money < c) return false;
            s.money -= c; s.ritmo[i]++;
            return true;
        }

        // Segundos que tarda en cosechar una planta: el ritmo del empleado y el dron.
        public static float Cosecha(GameState s, int i) => Economy.EmpPeriod(s) * Mathf.Pow(RitmoCosecha, Ritmo(s, i));

        // Metros por segundo caminando.
        public static float PasoDe(GameState s, int i) => (EsCurri(i) ? PasoCurri : Paso) * De(i).PasoMult * Mathf.Pow(RitmoPaso, Ritmo(s, i));

        // ---------- la zona ----------
        // 23/12, pedido del usuario: «que le puedas asignar una zona al empleado». La zona son los corrales que le marcás,
        // uno o varios (un bit por corral). Sin ninguno está libre: va a la planta que más paga, en cualquier corral.
        public static int Zona(GameState s, int i) => s.zonaDe != null && i >= 0 && i < s.zonaDe.Length ? s.zonaDe[i] : 0;
        public static bool Libre(GameState s, int i) => Zona(s, i) == 0;
        public static bool Marcado(GameState s, int i, int corral) => EnZona(Zona(s, i), corral) && !Libre(s, i);
        // ¿Puede cosechar en ese corral? Libre, en todos.
        public static bool EnZona(int zona, int corral) => zona == 0 || (corral >= 0 && corral < Razas.Count && (zona & (1 << corral)) != 0);
        static bool Abierto(GameState s, int corral) => corral >= 0 && corral < Razas.Count && s.Plantas(corral) > 0;

        // Marca o desmarca un corral abierto en su zona. Al desmarcar el último queda libre.
        public static bool Alternar(GameState s, int i, int corral)
        {
            if (!Contratado(s, i) || !Abierto(s, corral)) return false;
            s.zonaDe[i] ^= 1 << corral;
            return true;
        }

        // Lo deja en un solo corral abierto, o libre con -1.
        public static bool Asignar(GameState s, int i, int corral)
        {
            if (!Contratado(s, i)) return false;
            if (corral != -1 && !Abierto(s, corral)) return false;
            s.zonaDe[i] = corral < 0 ? 0 : 1 << corral;
            return true;
        }

        // Dónde espera cuando un corral no tiene nada maduro: adentro, pegado a la tranquera.
        public static Vector2 Espera(int corral) => Corrales.Tranquera(corral) - new Vector2(Corrales.HaciaCamino(corral) * 1.1f, 0);

        // Con varios corrales en la zona, espera en el que le queda más cerca. -1 si está libre.
        public static int CorralDeEspera(int zona, Vector2 desde)
        {
            int mejor = -1; float cerca = float.MaxValue;
            if (zona == 0) return -1;
            for (int c = 0; c < Razas.Count; c++)
            {
                if ((zona & (1 << c)) == 0) continue;
                float d = (Espera(c) - desde).sqrMagnitude;
                if (d < cerca) { cerca = d; mejor = c; }
            }
            return mejor;
        }

        // El renglón de la ficha: dónde trabaja y qué hace si ahí no hay nada.
        public static string ZonaTexto(GameState s, int i)
        {
            int zona = Zona(s, i);
            var nombres = new List<string>();
            for (int c = 0; c < Razas.Count; c++) if (zona != 0 && (zona & (1 << c)) != 0) nombres.Add(Razas.Nombres[c]);
            if (nombres.Count == 0) return "Va a la planta que más paga, en cualquier corral";
            if (nombres.Count == 1) return $"Fijo en {nombres[0]}. Si no hay nada maduro, espera ahí.";
            string lista = string.Join(", ", nombres.GetRange(0, nombres.Count - 1)) + " y " + nombres[nombres.Count - 1];
            return $"Su zona: {lista}. Si no hay nada maduro, espera en el más cercano.";
        }

        // ---------- el brinco de la valla ----------
        public const float BrincoDura = 0.55f, BrincoAlto = 1.05f;
        // A qué altura del piso va a los t segundos de arrancar: sube, llega a BrincoAlto a la mitad y vuelve a cero.
        public static float Brinco(float t)
        {
            float u = t / BrincoDura;
            return u <= 0 || u >= 1 ? 0 : 4f * BrincoAlto * u * (1 - u);
        }

        // ---------- plata ----------
        public static float Hecho(GameState s, int i) => s.hecho != null && i >= 0 && i < s.hecho.Length ? s.hecho[i] : 0;
        public static void Cobrar(GameState s, int i, float v) { if (s.hecho != null && i >= 0 && i < s.hecho.Length) s.hecho[i] += v; }

        // ---------- a qué planta va ----------
        public struct Cand { public float x, z, valor; public bool lista, libre; public int corral; }

        // La planta madura y libre que más paga por metro de caminata. -1 si no hay ninguna.
        // Con zona (los bits de sus corrales) solo mira las de esos corrales; 0 = libre, las mira todas.
        public static int Elegir(IReadOnlyList<Cand> c, float px, float pz, int zona = 0)
        {
            int best = -1; float bs = 0;
            for (int i = 0; i < c.Count; i++)
            {
                if (!c[i].lista || !c[i].libre) continue;
                if (!EnZona(zona, c[i].corral)) continue;
                float dx = c[i].x - px, dz = c[i].z - pz;
                float s = c[i].valor / (3f + Mathf.Sqrt(dx * dx + dz * dz));
                if (best < 0 || s > bs) { best = i; bs = s; }
            }
            return best;
        }

        // Las otras plantas del manojo: las maduras y libres del mismo corral a menos de 'radio' de la planta i, de la más
        // cercana a la más lejana, hasta 'max'. Los índices quedan en 'salida'.
        public static void Vecinas(IReadOnlyList<Cand> c, int i, int max, float radio, List<int> salida)
        {
            salida.Clear();
            if (i < 0 || i >= c.Count || max <= 0) return;
            var dist = new List<float>();
            for (int j = 0; j < c.Count; j++)
            {
                if (j == i || !c[j].lista || !c[j].libre || c[j].corral != c[i].corral) continue;
                float dx = c[j].x - c[i].x, dz = c[j].z - c[i].z, d = dx * dx + dz * dz;
                if (d > radio * radio) continue;
                int k = dist.Count;
                while (k > 0 && dist[k - 1] > d) k--;
                if (k >= max) continue;
                dist.Insert(k, d); salida.Insert(k, j);
                if (dist.Count > max) { dist.RemoveAt(max); salida.RemoveAt(max); }
            }
        }

        // ---------- el tiro de Curri ----------
        // Tiempo de vuelo según la distancia: los tiros largos suben más y tardan más (se ven mejor).
        public static float Vuelo(float dist) => Mathf.Clamp(0.55f + dist * 0.045f, 0.7f, 1.7f);

        // Velocidad inicial para llegar de 'desde' a 'hasta' en t segundos con la gravedad del juego.
        public static Vector3 Tiro(Vector3 desde, Vector3 hasta, float t)
        {
            t = Mathf.Max(t, 0.05f);
            return new Vector3((hasta.x - desde.x) / t, (hasta.y - desde.y) / t + 0.5f * Gravedad * t, (hasta.z - desde.z) / t);
        }

        // Dónde está la pelota a los t segundos (para tests y para dibujar la estela).
        public static Vector3 Donde(Vector3 desde, Vector3 v, float t) => desde + v * t + 0.5f * Gravedad * t * t * Vector3.down;

        public static string Grito(float dist) =>
            dist >= MitadDeCancha ? "¡Desde la mitad de la cancha!" :
            dist >= Triple ? "¡De tres!" : "Bandeja";

        // Frases después del tiro. 'r' es un número al azar en [0, 1).
        static readonly string[] Festejos = { NocheNoche, "Ni toca el aro", "Splash", "Esto es pistacho de exportación", "Me la sé de memoria" };
        static readonly string[] Errados = { "Ladrillo", "La culpa es del viento", "Era un pase" };
        public static string Festejo(float r) => Festejos[Mathf.Clamp((int)(r * Festejos.Length), 0, Festejos.Length - 1)];
        // El festejo de Curri: desde la mitad de la cancha siempre manda a dormir; de más cerca, una de cada cinco.
        public const string NocheNoche = "Noche, noche";
        public static string FestejoCurri(float dist, float r) => dist >= MitadDeCancha ? NocheNoche : Festejo(r);
        public static bool Duerme(string festejo) => festejo == NocheNoche;
        public static string Errado(float r) => Errados[Mathf.Clamp((int)(r * Errados.Length), 0, Errados.Length - 1)];
        public static bool Erra(float r) => r < Ladrillo;

        // Una pose de brazos y cabeza, en grados: b = el brazo adelante (negativo) o atrás, z = al costado, t = giro del
        // brazo sobre su eje, c = el codo (negativo dobla); hA y hZ = la cabeza. Los modelos sin codo ignoran t y c.
        public struct Pose
        {
            public float bL, zL, tL, cL, bR, zR, tR, cR, hA, hZ;
            public static Pose Lerp(in Pose a, in Pose b, float k) => new Pose
            {
                bL = Mathf.Lerp(a.bL, b.bL, k), zL = Mathf.Lerp(a.zL, b.zL, k), tL = Mathf.Lerp(a.tL, b.tL, k), cL = Mathf.Lerp(a.cL, b.cL, k),
                bR = Mathf.Lerp(a.bR, b.bR, k), zR = Mathf.Lerp(a.zR, b.zR, k), tR = Mathf.Lerp(a.tR, b.tR, k), cR = Mathf.Lerp(a.cR, b.cR, k),
                hA = Mathf.Lerp(a.hA, b.hA, k), hZ = Mathf.Lerp(a.hZ, b.hZ, k),
            };
        }
        // «Noche, noche»: las palmas juntas contra el cachete izquierdo y la cabeza apoyada encima. El brazo derecho cruza
        // el pecho; el izquierdo cierra por afuera. Los ángulos se probaron en Blender (peones.py, PEON_POSE=noche).
        public static readonly Pose PoseNoche = new Pose { bR = -34, zR = -81, tR = -125, cR = -75, bL = -87, zL = 36, tL = 33, cL = -130, hZ = 22, hA = 4 };
        // El giro de una pieza sobre su pivote, en los ejes de la raíz del peón: primero sobre su eje, después adelante y al costado.
        public static Quaternion Giro(float z, float x, float t = 0) =>
            Quaternion.AngleAxis(z, Vector3.forward) * Quaternion.AngleAxis(x, Vector3.right) * Quaternion.AngleAxis(t, Vector3.up);

        // Dónde cae un tiro errado: a unos metros del aro, en una dirección al azar. Si ahí están el club o el mostrador
        // (con un margen), o si queda del otro lado del borde del mapa (la tolva del fondo está a 2,5 m), gira de a un
        // doceavo de vuelta hasta encontrar pasto libre: el cogollo queda a la vista y se puede juntar.
        public const float ErraCerca = 2.6f, ErraLejos = 3.4f, ErraMargen = 0.6f;
        public static Vector2 Errada(Vector2 aro, float rAngulo, float rDist, IReadOnlyList<Bounds> cajas)
        {
            float d = Mathf.Lerp(ErraCerca, ErraLejos, Mathf.Clamp01(rDist));
            Vector2 primero = aro;
            for (int k = 0; k < 12; k++)
            {
                float a = (rAngulo + k / 12f) * Mathf.PI * 2;
                var p = aro + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                if (k == 0) primero = p;
                if (Bloqueos.Libre(p, cajas, ErraMargen) && Bloqueos.EnCerco(p, ErraMargen)) return p;
            }
            return primero;
        }

        // ---------- el remate de cada uno ----------
        public const float CombaFuerza = 7f;             // m/s² de costado en el tiro libre de Pepsi
        public const float Jabulani = 0.55f;             // cuánto se mueve en el aire el bombazo de Porlán (m)

        // Desde cuántos metros de la tolva tira. 0 = camina hasta la tolva; ∞ = desde donde esté.
        public static float Alcance(Golpe g)
        {
            switch (g)
            {
                case Golpe.Triple: return float.PositiveInfinity;
                case Golpe.TiroLibre: return 16f;
                case Golpe.Bombazo: return 20f;
                case Golpe.Volea: return 12f;
                case Golpe.Saque: return 24f;
                default: return 0f;
            }
        }
        public static bool Tira(Golpe g) => Alcance(g) > 0;

        public static float VueloDe(Golpe g, float dist)
        {
            switch (g)
            {
                case Golpe.TiroLibre: return Mathf.Clamp(0.55f + dist * 0.04f, 0.75f, 1.5f);
                case Golpe.Bombazo: return Mathf.Clamp(0.45f + dist * 0.032f, 0.6f, 1.3f);
                case Golpe.Volea: return Mathf.Clamp(0.35f + dist * 0.026f, 0.45f, 1.0f);
                case Golpe.Saque: return Mathf.Clamp(0.3f + dist * 0.02f, 0.4f, 0.9f);
                default: return Vuelo(dist);
            }
        }

        static float ChanceErra(Golpe g)
        {
            switch (g)
            {
                case Golpe.Volcada: case Golpe.Pique: return 0f;
                case Golpe.TiroLibre: return 0.06f;
                case Golpe.Bombazo: return 0.1f;
                case Golpe.Volea: return 0.12f;
                case Golpe.Saque: return 0.08f;
                default: return Ladrillo;
            }
        }
        public static bool Erra(Golpe g, float r) => r < ChanceErra(g);

        // Aceleración de costado para la comba: perpendicular a la línea del tiro. El zurdo la abre para un lado, el diestro para el otro.
        public static Vector3 Comba(Vector3 desde, Vector3 hasta, bool zurdo)
        {
            Vector3 d = hasta - desde; d.y = 0;
            if (d.sqrMagnitude < 1e-6f) return Vector3.zero;
            Vector3 lado = Vector3.Cross(Vector3.up, d.normalized);
            return lado * (zurdo ? CombaFuerza : -CombaFuerza);
        }

        // Con una aceleración extra (la comba), la velocidad inicial que igual llega a 'hasta' en t segundos.
        public static Vector3 Tiro(Vector3 desde, Vector3 hasta, float t, Vector3 extra)
        {
            t = Mathf.Max(t, 0.05f);
            Vector3 a = Vector3.down * Gravedad + extra;
            return (hasta - desde - 0.5f * a * t * t) / t;
        }
        public static Vector3 Donde(Vector3 desde, Vector3 v, float t, Vector3 extra) => desde + v * t + 0.5f * (Vector3.down * Gravedad + extra) * t * t;

        // Corrimiento de costado del bombazo: sale y llega derecho, en el medio se mueve.
        public static float Bamboleo(float t, float vuelo, float amp)
        {
            if (t <= 0 || t >= vuelo || vuelo <= 0) return 0;
            float u = t / vuelo;
            return amp * Mathf.Sin(u * Mathf.PI * 3f) * Mathf.Sin(u * Mathf.PI);
        }

        // Si en el último cuadro el tiro pasó a menos de r del aro (para que uno rápido no lo atraviese sin contar).
        public static bool Entra(Vector3 antes, Vector3 ahora, Vector3 aro, float r)
        {
            Vector3 s = ahora - antes; float l2 = s.sqrMagnitude;
            float u = l2 < 1e-8f ? 0 : Mathf.Clamp01(Vector3.Dot(aro - antes, s) / l2);
            return (antes + s * u - aro).sqrMagnitude <= r * r;
        }

        // Lo que grita al pegarle, lo que dice si entró y lo que dice si la erró.
        static readonly Dictionary<Golpe, string[]> Gritos = new Dictionary<Golpe, string[]>
        {
            { Golpe.TiroLibre, new[] { "Tiro libre" } },
            { Golpe.Bombazo, new[] { "De media distancia" } },
            { Golpe.Volea, new[] { "De volea" } },
            { Golpe.Volcada, new[] { "Volcada" } },
            { Golpe.Pique, new[] { "9,58" } },
            { Golpe.Saque, new[] { "Saque" } },
        };
        static readonly Dictionary<Golpe, string[]> Festejos2 = new Dictionary<Golpe, string[]>
        {
            { Golpe.TiroLibre, new[] { "Al ángulo", "Por arriba de la barrera", "¿Qué mirás, bobo?", "Con la zurda" } },
            { Golpe.Bombazo, new[] { "La clavó", "Con la que tenía más cerca", "Esa pelota hace cosas raras" } },
            { Golpe.Volea, new[] { "Sin dejarla picar", "Flechazo", "Pistolero" } },
            { Golpe.Volcada, new[] { "The King", "Vuelve más fuerte", "Colgado del aro" } },
            { Golpe.Pique, new[] { "Rayo", "Récord de la chacra", "Ahora me siento" } },
            { Golpe.Saque, new[] { "Ace", "Quince a cero", "Sin respuesta", "Punto de partido" } },
        };
        static readonly Dictionary<Golpe, string[]> Errados2 = new Dictionary<Golpe, string[]>
        {
            { Golpe.TiroLibre, new[] { "En el palo", "Se le fue por arriba" } },
            { Golpe.Bombazo, new[] { "A la tribuna", "La pelota no dobla" } },
            { Golpe.Volea, new[] { "Se la comió", "Le dio con la canilla" } },
            { Golpe.Volcada, new[] { "Volcada" } },
            { Golpe.Pique, new[] { "9,58" } },
            { Golpe.Saque, new[] { "Doble falta", "Red" } },
        };
        static string De(string[] l, float r) => l[Mathf.Clamp((int)(r * l.Length), 0, l.Length - 1)];

        public static string Grito(Golpe g, float dist) => g == Golpe.Triple ? Grito(dist) : Gritos[g][0];
        public static string Festejo(Golpe g, float r) => g == Golpe.Triple ? Festejo(r) : De(Festejos2[g], r);
        public static string Errado(Golpe g, float r) => g == Golpe.Triple ? Errado(r) : De(Errados2[g], r);

        // ---------- plata ----------
        // Lo que paga en la tolva la cosecha de una planta (sin corte justo: eso es del jugador).
        public static float ValorPlanta(GameState s, int raza, bool dorada, bool arco = false) =>
            Economy.ValorCogollo(s, raza) * Economy.YieldP(s.Lv("rinde")) * Economy.MultEspecial(dorada, arco);
    }

    // Plata por segundo de un empleado: lo cobrado en los últimos 60 s. Al principio divide por 20 s como mínimo,
    // para que el primer canasto no muestre una cifra disparada.
    public sealed class Tasa
    {
        public const float Ventana = 60f, Minimo = 20f;
        readonly float desde;
        readonly Queue<(float t, float v)> cobros = new Queue<(float, float)>();
        float suma;

        public Tasa(float desde) { this.desde = desde; }

        public void Sumar(float t, float v) { cobros.Enqueue((t, v)); suma += v; }

        public float PorSegundo(float t)
        {
            while (cobros.Count > 0 && cobros.Peek().t <= t - Ventana) suma -= cobros.Dequeue().v;
            if (cobros.Count == 0) { suma = 0; return 0; }
            return suma / Mathf.Clamp(t - desde, Minimo, Ventana);
        }
    }
}
