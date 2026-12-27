// La bici y el cuatriciclo (PROGRESION.md, tanda 2). Funciones puras: las usan el jugador, el juego, el HUD y los tests.
// Se compran en el taller del pueblo y quedan estacionados a su lado, contra el camino. Con E te subís y te bajás;
// donde te bajás, ahí queda. En el estacionamiento del taller o en el de cualquier corral abierto (Bahias.cs), con E lo
// traés si quedó lejos. El acoplado del cuatri está en Acoplado.cs.
//  · Bici: viaje ×1,7. No entra a los corrales y pedaleando no cosechás (no da el equilibrio); tirar a la tolva, sí.
//  · Cuatriciclo: viaje ×2,5 y el tanque rinde ×1,5 (siempre, vayas arriba o no). Entra a los corrales por la tranquera
//    y arriba aspirás y tirás.
//  · Ninguno salta vallas, baja a la cueva ni entra a la casa. La manguera y la gomera, de a pie.
// Se maneja con las teclas de caminar: el vehículo dobla hacia donde querés ir (W y el mouse, o A/D), no camina de costado.
using UnityEngine;

namespace Cosecha
{
    public enum Vehiculo { Ninguno, Bici, Cuatri }

    // Lo que no deja hacer un vehículo: cada una tiene su aviso.
    public enum Traba { Cosechar, Corral, Extras, Saltar }

    // Cómo anda cada uno.
    public sealed class Manejo
    {
        public float Vel = 1f;                  // multiplica la velocidad de a pie
        public float Acel = 3f, Freno = 4f;     // 1/s: qué tan rápido llega a la velocidad pedida y qué tan rápido para
        public float GiroLento = 200f, GiroRapido = 110f;   // grados por segundo que dobla parado y a fondo
        public float Inclina = 0f;              // grados que se acuesta al doblar a fondo
        public float Ojo = 1.65f;               // altura de los ojos, sentado
        public float OjoAtras = 0f;             // y cuánto van detrás del centro (el asiento): así se ve el manillar
        public float Rueda = 0.3f;              // radio de la rueda: gira lo que avanza
        public float Largo = 1.7f, Ancho = 0.6f, Alto = 1f;   // el bulto, para el choque estacionado
    }

    // El estado de la marcha: lo guarda el jugador y lo lee la vista.
    public struct Marcha
    {
        public float rumbo;      // radianes, como el yaw del jugador: (sin, cos) = (x, z)
        public float rapidez;    // m/s hacia adelante
        public float giro;       // grados por segundo, suavizado (positivo = a la derecha)
        public float inclina;    // grados (positivo = se acuesta a la derecha)
        public float manillar;   // grados que está doblado el manillar
        public float rodado;     // metros andados (para las ruedas)
    }

    public static class Vehiculos
    {
        public const string Bici = "bici", Cuatri = "cuatri";

        // ---------- economía (PROGRESION.md, «Precios simulados»: provisorios) ----------
        public const float CostoBici = 2000f, CostoCuatri = 20000f;   // sim/economia.py. El cuatri salía 100.000 hasta el 26/12 y llegaba después que el caño, cuando ya no hacía falta
        public const float VelBici = 1.7f, VelCuatri = 2.5f;
        public const float TanqueCuatri = 1.5f;

        // ---------- alcance y lugares ----------
        public const float Alcance = 2.3f;        // a cuántos metros te podés subir
        public const float Lejos = 7f;            // más lejos que esto de su lugar, se puede traer desde el estacionamiento
        public const float AlcanceLugar = 2.4f;   // parado a esta distancia de su lugar vacío aparece «traer»
        public const float MargenCorral = 0.25f;  // la bici frena esto antes de la línea de la valla
        // El estacionamiento: entre el taller y el camino (hasta el 26/12 estaba al costado del club).
        public const float LugarX = 4.6f, LugarZBici = 28f, LugarZCuatri = 25.2f;

        static readonly Manejo Pie = new Manejo();
        static readonly Manejo MBici = new Manejo
        {
            Vel = VelBici, Acel = 2.6f, Freno = 3.2f, GiroLento = 230f, GiroRapido = 120f, Inclina = 20f, Ojo = 1.55f, OjoAtras = 0.24f, Rueda = 0.33f,
            Largo = 1.82f, Ancho = 0.64f, Alto = 1.14f,
        };
        static readonly Manejo MCuatri = new Manejo
        {
            Vel = VelCuatri, Acel = 2.1f, Freno = 3.6f, GiroLento = 190f, GiroRapido = 95f, Inclina = 7f, Ojo = 1.45f, OjoAtras = 0.2f, Rueda = 0.32f,
            Largo = 1.93f, Ancho = 1.29f, Alto = 1.09f,
        };

        public static Manejo Perfil(Vehiculo v) => v == Vehiculo.Bici ? MBici : v == Vehiculo.Cuatri ? MCuatri : Pie;
        public static string Key(Vehiculo v) => v == Vehiculo.Bici ? Bici : v == Vehiculo.Cuatri ? Cuatri : null;
        public static Vehiculo De(string key) => key == Bici ? Vehiculo.Bici : key == Cuatri ? Vehiculo.Cuatri : Vehiculo.Ninguno;
        public static bool Es(string key) => De(key) != Vehiculo.Ninguno;
        public static string Nombre(Vehiculo v) => v == Vehiculo.Bici ? "la bici" : v == Vehiculo.Cuatri ? "el cuatri" : "";
        public static string NombreLargo(Vehiculo v) => v == Vehiculo.Bici ? "Bicicleta" : v == Vehiculo.Cuatri ? "Cuatriciclo" : "";
        public static bool Tiene(GameState s, Vehiculo v) => s != null && v != Vehiculo.Ninguno && s.Has(Key(v));
        public static bool Alguno(GameState s) => Tiene(s, Vehiculo.Bici) || Tiene(s, Vehiculo.Cuatri);

        // Para el panel de admin: lo da sin mirar los requisitos del mostrador. Devuelve si cambió algo.
        public static bool Dar(GameState s, Vehiculo v)
        {
            if (s == null || v == Vehiculo.Ninguno || Tiene(s, v)) return false;
            s.Give(Key(v)); return true;
        }

        public static float VelMult(Vehiculo v) => Perfil(v).Vel;
        // La carga extra del cuatriciclo: con tenerlo alcanza, vayas arriba o no (así el tanque no cambia al bajarte).
        public static float TanqueMult(GameState s) => Tiene(s, Vehiculo.Cuatri) ? TanqueCuatri : 1f;

        public static string DescBici => $"Vas ×{Economy.Num(VelBici, 1)} por el camino. Queda al costado del taller: con E te subís y te bajás. A los corrales no entra";
        public static string DescCuatri => $"Vas ×{Economy.Num(VelCuatri, 1)}, entra a los corrales y aspirás sin bajarte. Carga más: el tanque rinde ×{Economy.Num(TanqueCuatri, 1)}";

        // ---------- qué se puede arriba de cada uno ----------
        public static bool EntraACorral(Vehiculo v) => v != Vehiculo.Bici;
        public static bool Cosecha(Vehiculo v) => v != Vehiculo.Bici;              // aspirar, cortar o arrancar
        public static bool Tira(Vehiculo v) => true;                               // tirar a la tolva: con una mano alcanza
        public static bool Extras(Vehiculo v) => v == Vehiculo.Ninguno;            // manguera y gomera
        public static bool Salta(Vehiculo v) => v == Vehiculo.Ninguno;             // ni el salto de valla ni el saltito
        public static bool Baja(Vehiculo v) => v == Vehiculo.Ninguno;              // la cueva y la casa: de a pie

        public static string Aviso(Vehiculo v, Traba t)
        {
            switch (t)
            {
                case Traba.Cosechar: return "Pedaleando no se cosecha: te vas al piso. Bajate de la bici con E.";
                case Traba.Corral: return "La bici no entra al corral. Dejala en la tranquera y bajate con E.";
                case Traba.Extras: return v == Vehiculo.Bici ? "La manguera y la gomera, de a pie. Bajate de la bici con E." : "La manguera y la gomera, de a pie. Bajate del cuatri con E.";
                default: return v == Vehiculo.Bici ? "Con la bici no se saltan las vallas. Bajate con E." : "Con el cuatri no se saltan las vallas: entrá por la tranquera.";
            }
        }

        // Las indicaciones de la E.
        public static string Subirte(Vehiculo v) => v == Vehiculo.Cuatri ? "Subirte al cuatri" : "Subirte a la bici";
        public static string Bajarte(Vehiculo v) => v == Vehiculo.Cuatri ? "Bajarte del cuatri" : "Bajarte de la bici";
        public static string Traer(Vehiculo v) => v == Vehiculo.Cuatri ? "Traer el cuatri" : "Traer la bici";
        // Arriba de un vehículo la E siempre es bajarte; frente a lo que se hace de a pie, la indicación dice por qué.
        public static string BajartePara(Vehiculo v, string que) => $"{Bajarte(v)} · {que}, de a pie";
        public static string Trajiste(Vehiculo v) => v == Vehiculo.Cuatri ? "Te trajeron el cuatri." : "Te trajeron la bici.";
        public static string ComoSeManeja(Vehiculo v) => v == Vehiculo.Cuatri
            ? "Cuatri: W acelera hacia donde mirás, Espacio toca bocina, E te bajás. Aspirás y tirás sin bajarte."
            : "Bici: W pedalea hacia donde mirás, Espacio toca timbre, E te bajás. Queda donde la dejes.";

        public static string Compra(Vehiculo v) => v == Vehiculo.Bici
            ? "Bici nueva. Quedó al costado del taller: subite con E."
            : "Cuatriciclo. Está al costado del taller: entra a los corrales y aspirás sin bajarte. El tanque ya rinde más.";

        // ---------- manejar ----------
        // deseo: hacia dónde querés ir en el plano (x, z), de 0 a 1 de largo. Devuelve la velocidad en el plano.
        // El vehículo no camina de costado: dobla hacia el deseo (más cerrado cuanto más despacio va) y avanza por su rumbo.
        // Doblando fuerte afloja; con el deseo a la espalda da la vuelta casi en el lugar.
        public static Vector2 Manejar(ref Marcha m, Manejo p, Vector2 deseo, float velMax, float dt)
        {
            if (dt <= 0) return Rumbo(m.rumbo) * m.rapidez;
            float fuerza = Mathf.Min(1f, deseo.magnitude);
            float meta = 0, girado = 0, pedido = 0;
            if (fuerza > 0.05f)
            {
                float quiero = Mathf.Atan2(deseo.x, deseo.y) * Mathf.Rad2Deg;
                pedido = Mathf.DeltaAngle(m.rumbo * Mathf.Rad2Deg, quiero);
                float k = velMax > 0 ? Mathf.Clamp01(m.rapidez / velMax) : 0;
                float tope = Mathf.Lerp(p.GiroLento, p.GiroRapido, k) * dt;
                girado = Mathf.Clamp(pedido, -tope, tope);
                m.rumbo = Mathf.Repeat(m.rumbo + girado * Mathf.Deg2Rad + Mathf.PI, 2 * Mathf.PI) - Mathf.PI;
                meta = velMax * fuerza * Mathf.Max(GiroMinimo, Mathf.Cos(pedido * Mathf.Deg2Rad));
            }
            m.rapidez = Mathf.Lerp(m.rapidez, meta, 1 - Mathf.Exp(-(meta > m.rapidez ? p.Acel : p.Freno) * dt));
            if (meta <= 0 && m.rapidez < 0.05f) m.rapidez = 0;
            float s = 1 - Mathf.Exp(-9f * dt);
            m.giro = Mathf.Lerp(m.giro, girado / dt, s);
            float lleno = velMax > 0 ? Mathf.Clamp01(m.rapidez / velMax) : 0;
            m.inclina = Mathf.Lerp(m.inclina, Mathf.Clamp(m.giro / p.GiroRapido, -1f, 1f) * p.Inclina * lleno, s);
            m.manillar = Mathf.Lerp(m.manillar, Mathf.Clamp(pedido, -ManillarMax, ManillarMax), 1 - Mathf.Exp(-12f * dt));
            m.rodado += m.rapidez * dt;
            return Rumbo(m.rumbo) * m.rapidez;
        }
        public const float GiroMinimo = 0.28f;    // de la velocidad pedida, lo que conserva dando la vuelta
        public const float ManillarMax = 38f;

        public static Vector2 Rumbo(float rumbo) => new Vector2(Mathf.Sin(rumbo), Mathf.Cos(rumbo));

        // Lo que chocó le saca el envión: «real» es lo que de verdad avanzó (m/s) después de paredes, vallas y el borde
        // del campo. Si avanzó bastante menos que lo que marcaba, la rapidez baja a mitad de camino; si no, queda igual.
        public const float ChoqueDesde = 0.8f;    // de la rapidez que llevaba: avanzando menos que esto, chocó
        public static float Choque(float rapidez, float real) =>
            real < rapidez * ChoqueDesde ? Mathf.Lerp(rapidez, Mathf.Max(0f, real), 0.5f) : rapidez;

        // Lo que giró una rueda (grados) después de andar esos metros.
        public static float GiroRueda(float metros, float radio) => radio > 1e-4f ? metros / radio * Mathf.Rad2Deg : 0f;

        // La marcha al subirte: quieto, mirando para donde estaba estacionado.
        public static Marcha Arranque(float rumbo) => new Marcha { rumbo = rumbo };

        // ---------- corrales ----------
        // El que no entra a los corrales (la bici) queda del lado de afuera de la tranquera. Devuelve dónde queda;
        // freno = se lo tuvo que correr.
        public static Vector2 FueraDeCorral(Vehiculo v, Vector2 ahora, out bool freno)
        {
            freno = false;
            if (EntraACorral(v)) return ahora;
            int c = Corrales.En(ahora, MargenCorral);
            if (c < 0) return ahora;
            freno = true;
            var r = Corrales.Valla(c);
            float x0 = r.xMin - MargenCorral, x1 = r.xMax + MargenCorral, z0 = r.yMin - MargenCorral, z1 = r.yMax + MargenCorral;
            float aIzq = ahora.x - x0, aDer = x1 - ahora.x, aAba = ahora.y - z0, aArr = z1 - ahora.y;
            float min = Mathf.Min(Mathf.Min(aIzq, aDer), Mathf.Min(aAba, aArr));
            if (min == aIzq) return new Vector2(x0, ahora.y);
            if (min == aDer) return new Vector2(x1, ahora.y);
            if (min == aAba) return new Vector2(ahora.x, z0);
            return new Vector2(ahora.x, z1);
        }

        // ---------- estacionamiento ----------
        public static Vector2 Lugar(Vehiculo v) => new Vector2(LugarX, v == Vehiculo.Cuatri ? LugarZCuatri : LugarZBici);
        // Estacionado mira al campo, un poco abierto hacia el camino.
        public const float LugarRumbo = -14f * Mathf.Deg2Rad;

        public static bool Cerca(Vector3 jugador, Vector3 vehiculo) => Plano(jugador - vehiculo) < Alcance && Mathf.Abs(jugador.y - vehiculo.y) < 2.5f;
        // Se puede traer: no está en su lugar y vos estás parado ahí.
        public static bool SePuedeTraer(Vector3 jugador, Vector3 vehiculo, Vector2 lugar) =>
            Vector2.Distance(new Vector2(vehiculo.x, vehiculo.z), lugar) > Lejos && Vector2.Distance(new Vector2(jugador.x, jugador.z), lugar) < AlcanceLugar;

        // De los que están al alcance y mirás (o tenés pegados), el que más de frente te queda; la distancia desempata.
        // Así, con la bici dejada al lado del mostrador, la E sigue abriendo el mostrador si mirás al Gordo.
        public const float MiraMin = 0.35f;       // coseno entre la mirada y el vehículo
        public const float Pegado = 1.0f;         // más cerca que esto no hace falta mirarlo
        public static Vehiculo Elegir(Vector3 jugador, Vector2 mira, bool hayBici, Vector3 bici, bool hayCuatri, Vector3 cuatri)
        {
            float pb = hayBici ? Puntaje(jugador, mira, bici) : float.NegativeInfinity;
            float pc = hayCuatri ? Puntaje(jugador, mira, cuatri) : float.NegativeInfinity;
            if (float.IsNegativeInfinity(pb) && float.IsNegativeInfinity(pc)) return Vehiculo.Ninguno;
            return pc > pb ? Vehiculo.Cuatri : Vehiculo.Bici;
        }
        static float Puntaje(Vector3 jugador, Vector2 mira, Vector3 v)
        {
            if (!Cerca(jugador, v)) return float.NegativeInfinity;
            var d = new Vector2(v.x - jugador.x, v.z - jugador.z); float m = d.magnitude;
            float de = m > 1e-4f && mira.sqrMagnitude > 1e-6f ? Vector2.Dot(mira.normalized, d / m) : 1f;
            if (m >= Pegado && de < MiraMin) return float.NegativeInfinity;
            return de - 0.35f * m;
        }

        // Dónde quedás parado al bajarte: a la izquierda, a la derecha o atrás (intento 0, 1, 2), el primero que esté libre.
        // Con el acoplado enganchado, en vez de atrás es adelante.
        // Siempre afuera del bulto del vehículo.
        public const int Bajadas = 3;
        public static float Costado(Vehiculo v) => Perfil(v).Ancho * 0.5f + Aire;
        public const float Aire = 0.75f;          // del costado del vehículo a tus pies
        public static Vector2 Bajada(Vehiculo v, Vector2 vehiculo, float rumbo, int intento, bool acoplado = false)
        {
            var f = Rumbo(rumbo); var der = new Vector2(f.y, -f.x);
            switch (intento)
            {
                case 0: return vehiculo - der * Costado(v);
                case 1: return vehiculo + der * Costado(v);
                default: return vehiculo - f * ((Perfil(v).Largo * 0.5f + Aire) * (acoplado ? -1 : 1));
            }
        }

        // ¿Entre el vehículo y donde quedarías parado hay una valla? Uno adentro de un corral y el otro afuera (o en otro):
        // ahí no te bajás, que sería atravesarla. Por la tranquera no se cruza bajándose: se camina.
        public static bool CruzaValla(Vector2 vehiculo, Vector2 bajada) => Corrales.En(vehiculo) != Corrales.En(bajada);

        static float Plano(Vector3 d) => Mathf.Sqrt(d.x * d.x + d.z * d.z);
    }
}
