// La vista en tercera persona (ROADMAP: rastafari + tercera persona). Con V se cambia y queda guardado en Opciones.
// Funciones puras: las usan el jugador (la cámara), el juego (cuándo vale), el cuerpo (la postura) y los tests.
//  · La cámara va detrás del hombro derecho, orbita con el mouse y se acerca si algo la tapa (pared, techo, piso).
//  · La mira sigue en el centro de la pantalla: todo apunta a lo que tapa la cruz, como en primera persona.
//  · Se fuerza la primera persona adentro de la casa del Gordo (y sentado a sus mesas), en el montacargas, fumando
//    y durmiendo: son lugares chicos o momentos que se miran de cerca.
using UnityEngine;

namespace Cosecha
{
    // Qué hace con las manos: lo decide el juego, lo dibuja el cuerpo.
    public enum Gesto { Nada, Aspira, Corta, Arranca, Tira, Riega, Gomera }

    public struct EstadoCuerpo
    {
        public float paso;          // la fase del paso (radianes): avanza con lo caminado
        public float rapidez;       // m/s en el plano
        public bool enElAire;
        public Vehiculo vehiculo;
        public float pedal;         // el ángulo del plato de la bici (radianes)
        public float manillar;      // grados que está doblado el manillar
        public Gesto gesto;
        public float mira;          // el cabeceo de la mira (radianes, positivo = arriba)
        public float miraYaw;       // hacia dónde apunta la mira respecto del cuerpo (radianes, positivo = derecha)
        public float tension;       // la gomera, 0..1
        public float reloj;         // segundos: lo que se mueve aunque esté parado (arrancar a mano)
        public bool lleva;          // de a pie lleva la aspiradora en la mano derecha
    }

    // La postura, en los ejes del cuerpo (x = derecha, y = arriba, z = adelante). Los brazos se dan como direcciones y
    // las piernas como ángulos: así no depende de cómo venga girada cada pieza del modelo.
    public struct Postura
    {
        public Vector3 brazoL, brazoR;      // hacia dónde apunta cada brazo desde el hombro
        public float codoL, codoR;          // grados (negativo dobla hacia adelante)
        public float piernaL, piernaR;      // grados: negativo adelante, positivo atrás
        public float rodillaL, rodillaR;    // grados (positivo dobla hacia atrás)
        public float abre;                  // grados que se abre cada pierna hacia su lado
        public float torso;                 // grados que se inclina adelante desde la cadera
        public float cabeza;                // grados: positivo mira abajo
        public float cabezaYaw;             // grados: positivo a la derecha
        public float sube;                  // metros que sube el cuerpo (el paso)
        public bool alManillar;             // las manos van a los puños del vehículo (la derecha, salvo que esté ocupada)
        public bool alPedal;                // los pies van a los pedales o a los estribos
        public bool derechaOcupada;         // la derecha hace el gesto aunque vaya arriba de un vehículo
    }

    public static class Tercera
    {
        // ---------- la cámara ----------
        // El brazo de la cámara en los ejes de la cabeza: al costado del hombro derecho, un poco arriba y atrás.
        public const float Hombro = 0.55f, Arriba = 0.3f, Atras = 3.1f;
        // Arriba de un vehículo se aleja y sube, para que entre entero.
        public const float HombroRodando = 0.4f, ArribaRodando = 0.6f, AtrasRodando = 4.3f;
        public const float Radio = 0.22f;       // la esfera con la que choca
        public const float Aire = 0.1f;         // se queda esto antes de lo que la tapa
        public const float Minimo = 0.2f;       // nunca más cerca del ojo que esto
        public const float MuyCerca = 0.85f;    // con la cámara más cerca que esto, el cuerpo no se dibuja (se vería por adentro)
        public const float Cambio = 0.3f;       // segundos del pase de una vista a la otra
        public const float Vuelve = 4.5f;       // 1/s: qué tan rápido se aleja de nuevo cuando se libera
        public const float Reacomoda = 5f;      // 1/s: el brazo entre de a pie y rodando

        public static Vector3 Brazo(bool rodando) =>
            rodando ? new Vector3(HombroRodando, ArribaRodando, -AtrasRodando) : new Vector3(Hombro, Arriba, -Atras);

        // Con el acoplado atrás la cámara va más lejos y más alta: si no, la caja tapa la mitad del cuadro.
        public static readonly Vector3 PorAcoplado = new Vector3(0f, 0.75f, -1.7f);

        // El brazo va en dos tramos: primero al costado y arriba de los ojos (el hombro) y después para atrás. Si algo
        // tapa, cada tramo se acorta por su lado: con una pared en la espalda la cámara queda cerca pero al costado del
        // hombro y el cuerpo se sigue viendo. (Con un solo tramo se metía en la cabeza y el cuerpo se ocultaba.)
        public static Vector3 Costado(Vector3 brazo) => new Vector3(brazo.x, brazo.y, 0f);
        public static float Fondo(Vector3 brazo) => Mathf.Max(0f, -brazo.z);
        // El tramo del costado: lo pedido o, si algo lo tapa, hasta un poco antes (puede quedar en nada).
        public static float LibreCostado(float largo, bool choco, float golpe) => !choco ? largo : Mathf.Clamp(golpe - Aire, 0f, largo);
        // Dónde queda la cámara, en los ejes de la cabeza, con lo que quedó libre de cada tramo.
        public static Vector3 Camara(Vector3 brazo, float costadoLibre, float fondoLibre)
        {
            Vector3 c = Costado(brazo); float l = c.magnitude;
            return (l > 1e-5f ? c / l * Mathf.Min(l, Mathf.Max(0f, costadoLibre)) : Vector3.zero) + Vector3.back * Mathf.Max(0f, fondoLibre);
        }

        // ¿Vale la tercera persona ahora? La opción la pide; estos lugares y momentos fuerzan la primera.
        public static bool Forzada(bool enCasa, bool sentado, bool montacargas, bool fumando, bool durmiendo) =>
            enCasa || sentado || montacargas || fumando || durmiendo;
        public static bool Activa(bool opcion, bool enCasa, bool sentado, bool montacargas, bool fumando, bool durmiendo) =>
            opcion && !Forzada(enCasa, sentado, montacargas, fumando, durmiendo);

        // Lo que dice la V cuando la primera persona está forzada.
        public static string Motivo(bool enCasa, bool sentado, bool montacargas, bool fumando, bool durmiendo)
        {
            if (sentado) return "Sentado a la mesa se mira en primera persona.";
            if (enCasa) return "Adentro de la casa se mira en primera persona. Afuera vuelve la tercera.";
            if (montacargas) return "En el montacargas se mira en primera persona.";
            if (fumando) return "Fumando se mira en primera persona. Cuando termines vuelve la tercera.";
            if (durmiendo) return "Durmiendo no hay vista que valga.";
            return null;
        }
        public static string Aviso(bool tercera) => tercera ? "Tercera persona. Con V volvés a la primera." : "Primera persona. Con V pasás a la tercera.";

        // El largo libre del brazo: lo pedido o, si algo lo tapa a «golpe» metros, un poco antes.
        public static float Libre(float largo, bool choco, float golpe) =>
            !choco ? largo : Mathf.Min(largo, Mathf.Max(Minimo, golpe - Aire));

        // Acercarse es al instante (no atraviesa nada ni un cuadro); alejarse, de a poco.
        public static float Seguir(float actual, float meta, float dt)
        {
            if (meta <= actual) return meta;
            float v = Mathf.Lerp(actual, meta, 1 - Mathf.Exp(-Vuelve * dt));
            return meta - v < 0.005f ? meta : v;
        }

        // El pase entre vistas, de 0 (primera) a 1 (tercera).
        public static float Pase(float k, bool tercera, float dt) => Mathf.MoveTowards(k, tercera ? 1f : 0f, dt / Cambio);
        public static float Curva(float k) { k = Mathf.Clamp01(k); return k * k * (3 - 2 * k); }

        // ¿Se dibuja el cuerpo? Recién cuando la cámara ya salió de la cabeza.
        public static bool SeVe(float pase, float largo) => pase > 0.5f && largo > MuyCerca;

        // La mira: el punto del rayo de la cámara que pasa al lado de los ojos. Desde ahí, hacia adelante de la cámara,
        // se mide todo (el cono de la aspiradora, el alcance, la piedra de la gomera): apunta justo a lo que tapa la cruz
        // y lo que queda entre la cámara y el jugador no cuenta. En primera persona es la cámara misma.
        public static Vector3 Mira(Vector3 camPos, Vector3 camFwd, Vector3 ojo) =>
            camPos + camFwd * Mathf.Max(0f, Vector3.Dot(ojo - camPos, camFwd));

        // ---------- el cuerpo ----------
        public const float CaminaDesde = 0.4f;     // m/s: más despacio que esto está parado
        public const float PasoPorMetro = 1.9f;    // radianes de paso por metro caminado
        public const float GiraCaminando = 10f, GiraUsando = 16f;   // 1/s

        // Hacia dónde mira el cuerpo (radianes): arriba de un vehículo, su rumbo; usando una herramienta, la mira;
        // caminando, hacia donde va; parado, se queda como estaba (así la cámara lo puede rodear).
        public static float Yaw(float actual, float miraYaw, Vector2 vel, bool usando, bool rodando, float rumbo, float dt)
        {
            if (rodando) return rumbo;
            float meta, ritmo;
            if (usando) { meta = miraYaw; ritmo = GiraUsando; }
            else if (vel.sqrMagnitude > CaminaDesde * CaminaDesde) { meta = Mathf.Atan2(vel.x, vel.y); ritmo = GiraCaminando; }
            else return actual;
            float d = Mathf.DeltaAngle(actual * Mathf.Rad2Deg, meta * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            return Mathf.Repeat(actual + d * (1 - Mathf.Exp(-ritmo * dt)) + Mathf.PI, 2 * Mathf.PI) - Mathf.PI;
        }

        // Al pasar a tercera persona (o al volver a verse el cuerpo): de espaldas a la cámara, mirando lo que mirás; arriba
        // de un vehículo, su rumbo. Sin esto el cuerpo aparecía mirando para donde había quedado la última vez.
        public static float YawAlEntrar(float miraYaw, bool rodando, float rumbo) => rodando ? rumbo : miraYaw;

        // Una dirección en los ejes del cuerpo a partir de dos ángulos: «adelante» (0 = colgando, 90 = horizontal al
        // frente, 180 = al cielo) y «afuera» (grados hacia el lado del brazo; lado = -1 izquierda, +1 derecha).
        public static Vector3 Dir(float adelante, float afuera, float lado)
        {
            float a = adelante * Mathf.Deg2Rad, o = afuera * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(o) * lado, -Mathf.Cos(a) * Mathf.Cos(o), Mathf.Sin(a) * Mathf.Cos(o)).normalized;
        }

        // El segundo tramo de un brazo o una pierna: el primero, doblado «grados» en la articulación (el codo dobla con
        // negativos, hacia adelante; la rodilla con positivos, hacia atrás).
        public static Vector3 Tramo(Vector3 primero, float grados) => Quaternion.AngleAxis(grados, Vector3.right) * primero;

        // Dos huesos: dónde queda la articulación del medio (codo o rodilla) para que la punta llegue a «meta», doblando
        // hacia «hacia». Si la meta queda más lejos que el miembro estirado, queda derecho apuntándole.
        public static Vector3 Articulacion(Vector3 raiz, Vector3 meta, float l1, float l2, Vector3 hacia)
        {
            Vector3 d = meta - raiz; float dist = d.magnitude;
            if (dist < 1e-5f) return raiz + (hacia.sqrMagnitude > 1e-8f ? hacia.normalized : Vector3.forward) * l1;
            Vector3 dir = d / dist;
            float largo = Mathf.Clamp(dist, Mathf.Abs(l1 - l2) + 1e-4f, l1 + l2);
            float cos = l1 < 1e-5f ? 1f : Mathf.Clamp((l1 * l1 + largo * largo - l2 * l2) / (2 * l1 * largo), -1f, 1f);
            float sin = Mathf.Sqrt(Mathf.Max(0f, 1 - cos * cos));
            Vector3 lado = hacia - dir * Vector3.Dot(hacia, dir);
            if (lado.sqrMagnitude < 1e-8f) lado = Vector3.Cross(dir, Vector3.right);
            if (lado.sqrMagnitude < 1e-8f) lado = Vector3.Cross(dir, Vector3.up);
            return raiz + (dir * cos + lado.normalized * sin) * l1;
        }

        public const float PiernaBici = -62f, PedalBici = 14f;      // la pierna en la bici: el centro y lo que pedalea
        public const float RodillaBici = 72f, RodillaPedal = 18f;
        public const float PiernaCuatri = -78f, RodillaCuatri = 82f, AbreCuatri = 12f;
        public const float TorsoBici = 10f, TorsoCuatri = 10f;
        public const float Zancada = 32f, Braceo = 28f;             // grados de la pierna y del brazo en el extremo del paso
        public const float CodoApunta = 62f;                        // cuánto dobla el codo del brazo que lleva la herramienta
        public const float ArrancaRitmo = 9f;                       // rad/s: el vaivén de las manos arrancando
        // Con la aspiradora en la mano: el brazo un poco adelante, el codo doblado y esta parte del braceo del otro brazo.
        public const float LlevaBrazo = 10f, LlevaCodo = 36f, BraceoLleva = 0.3f, LlevaVaiven = 4f;

        // El brazo que lleva la herramienta: el codo doblado y el antebrazo siguiendo a la mira.
        static void Apuntar(ref Vector3 brazo, ref float codo, float apunta, float afuera, float lado, float dobla)
        {
            float arriba = Mathf.Max(apunta - dobla, 8f);
            brazo = Dir(arriba, afuera, lado); codo = -(apunta - arriba);
        }

        public static Postura Pose(in EstadoCuerpo e)
        {
            var p = new Postura { brazoL = Dir(0, 5, -1), brazoR = Dir(0, 5, 1), codoL = -10, codoR = -10 };
            float mira = e.mira * Mathf.Rad2Deg;
            p.cabeza = Mathf.Clamp(-mira * 0.6f, -32f, 32f);
            p.cabezaYaw = Mathf.Clamp(e.miraYaw * Mathf.Rad2Deg, -70f, 70f);
            bool rodando = e.vehiculo != Vehiculo.Ninguno;
            if (e.vehiculo == Vehiculo.Bici)
            {
                // sentado: muslos adelante, rodillas dobladas, una pierna sube mientras la otra baja
                float s = Mathf.Sin(e.pedal);
                p.piernaL = PiernaBici + s * PedalBici; p.piernaR = PiernaBici - s * PedalBici;
                p.rodillaL = RodillaBici - s * RodillaPedal; p.rodillaR = RodillaBici + s * RodillaPedal;
                p.torso = TorsoBici; p.cabeza -= TorsoBici * 0.6f; p.alManillar = true; p.alPedal = true;
                p.brazoL = Dir(52, 6, -1); p.brazoR = Dir(52, 6, 1); p.codoL = p.codoR = -22;
            }
            else if (e.vehiculo == Vehiculo.Cuatri)
            {
                p.piernaL = p.piernaR = PiernaCuatri; p.rodillaL = p.rodillaR = RodillaCuatri; p.abre = AbreCuatri;
                p.torso = TorsoCuatri; p.cabeza -= TorsoCuatri * 0.6f; p.alManillar = true; p.alPedal = true;
                p.brazoL = Dir(52, 10, -1); p.brazoR = Dir(52, 10, 1); p.codoL = p.codoR = -22;
            }
            else if (e.enElAire)
            {
                // en el aire: los brazos se abren y las piernas se recogen, una adelante y otra atrás
                p.brazoL = Dir(35, 50, -1); p.brazoR = Dir(35, 50, 1); p.codoL = p.codoR = -30;
                p.piernaL = -30; p.rodillaL = 52; p.piernaR = 14; p.rodillaR = 36; p.torso = -4;
            }
            else if (e.rapidez > CaminaDesde)
            {
                float k = Mathf.Clamp01(e.rapidez / 4f), s = Mathf.Sin(e.paso), c = Mathf.Cos(e.paso);
                p.piernaL = -s * Zancada * k; p.piernaR = s * Zancada * k;
                // la rodilla dobla en la pierna que viene avanzando
                p.rodillaL = 4 + Mathf.Max(0f, c) * 48 * k; p.rodillaR = 4 + Mathf.Max(0f, -c) * 48 * k;
                // los brazos van al revés que las piernas
                p.brazoL = Dir(-s * Braceo * k, 5, -1); p.brazoR = Dir(s * Braceo * k, 5, 1);
                p.codoL = -(18 + 12 * k) + s * 10 * k; p.codoR = -(18 + 12 * k) - s * 10 * k;
                p.sube = Mathf.Abs(c) * 0.04f * k; p.torso = 5 * k;
            }
            // Con la aspiradora en la mano el brazo derecho no bracea como el otro: la lleva con el codo doblado, casi
            // quieta, y sube y baja apenas con cada paso. (Colgando del brazo estirado era un péndulo duro.)
            if (e.lleva && !rodando && !e.enElAire)
            {
                float anda = e.rapidez > CaminaDesde ? Mathf.Clamp01(e.rapidez / 4f) : 0f;
                p.brazoR = Dir(LlevaBrazo + Mathf.Sin(e.paso) * Braceo * BraceoLleva * anda, 7, 1);
                p.codoR = -(LlevaCodo + Mathf.Cos(e.paso * 2f) * LlevaVaiven * anda);
            }
            // las manos
            float apunta = Mathf.Clamp(90 + mira, 25f, 165f);    // el antebrazo siguiendo a la mira
            switch (e.gesto)
            {
                case Gesto.Aspira:
                case Gesto.Riega:
                case Gesto.Tira:
                    // la derecha lleva la herramienta y apunta; de a pie, la izquierda la sostiene por delante
                    p.derechaOcupada = true;
                    Apuntar(ref p.brazoR, ref p.codoR, apunta, 6, 1, CodoApunta);
                    if (!rodando) { p.brazoL = Dir(Mathf.Max(apunta - 50, 8), -18, -1); p.codoL = -50; }
                    break;
                case Gesto.Corta:
                    p.derechaOcupada = true;
                    Apuntar(ref p.brazoR, ref p.codoR, apunta - 8, 4, 1, 55);
                    if (!rodando) { p.brazoL = Dir(Mathf.Max(apunta - 60, 5), -8, -1); p.codoL = -40; }
                    break;
                case Gesto.Arranca:
                    // las dos manos a la planta, alternando
                    p.derechaOcupada = true;
                    float w = Mathf.Sin(e.reloj * ArrancaRitmo) * 10;    // con el reloj: parado frente a la planta también alterna
                    Apuntar(ref p.brazoR, ref p.codoR, apunta - 6 + w, 4, 1, 45);
                    if (!rodando) { Apuntar(ref p.brazoL, ref p.codoL, apunta - 6 - w, 4, -1, 45); p.torso += 10; }
                    break;
                case Gesto.Gomera:
                    // la izquierda sostiene la horqueta estirada adelante; la derecha tira de la goma para atrás
                    p.derechaOcupada = true;
                    p.brazoL = Dir(apunta, 4, -1); p.codoL = -4;
                    p.brazoR = Dir(Mathf.Max(apunta - 25, 8), 25, 1); p.codoR = Mathf.Lerp(-70, -135, Mathf.Clamp01(e.tension));
                    break;
            }
            return p;
        }

        // El gesto que corresponde a lo que el juego está haciendo.
        public static Gesto GestoDe(bool aspira, bool tira, bool riega, bool gomera, ToolKind herramienta)
        {
            if (gomera) return Gesto.Gomera;
            if (riega) return Gesto.Riega;
            if (tira) return Gesto.Tira;
            if (!aspira) return Gesto.Nada;
            return herramienta == ToolKind.Aspiradora ? Gesto.Aspira : herramienta == ToolKind.Tijeras ? Gesto.Corta : Gesto.Arranca;
        }
    }
}
