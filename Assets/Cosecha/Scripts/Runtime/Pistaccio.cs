// Pistaccio, la mascota, dentro del mundo (línea mascota, vuelta 2). Primera entrada: fijo en un posadero al lado de
// la tolva del club (una tablita en la punta del cartel «Vendé acá»), vivo y con cuatro reacciones. Seguirte y guiarte
// vienen después.
// Funciones puras: qué reacción toca (prioridades, que no repita, cuándo se duerme y cuándo saluda) y la pose de cada
// pieza del modelo (Pistaccio.fbx, mascota_v3.py) en cada momento. La vista (PistaccioVista.cs) solo aplica la pose;
// Game.Pistaccio.cs le cuenta lo que pasa en el juego.
//  · Habla: un saludo corto cuando te acercás después de un rato (el globo con frases lo hace la línea hud).
//  · Contento: cuando tirás una carga a la tolva del club (más grande cuanto más grande la carga), con un corral
//    barrido y cuando pagás una cuota.
//  · Susto: cuando llegan las cotorras, cuando el Gordo te apura o se vence la cuota, y si le tocás bocina al lado.
//  · Dormido: cuando hace rato que no pasás o estás abajo (cueva, casa). Se despierta al acercarte, o del susto.
// Los ángulos son los de las láminas del agente de arte, en la convención de Peones.Giro (x = eje «derecha»).
using UnityEngine;

namespace Cosecha
{
    public enum Reaccion { Nada, Habla, Contento, Susto, Dormido }

    // Lo que sabe del jugador este cuadro.
    public struct PistaMundo
    {
        public float distancia;     // metros en el plano hasta el jugador
        public bool abajo;          // el jugador no está en la chacra (cueva, casa, montacargas)
    }

    public struct PistaEstado
    {
        public Reaccion reaccion;   // lo que hace ahora (Nada = quieto, pero vivo)
        public float t;             // segundos que lleva en eso
        public float dura;          // lo que dura (dormido no termina solo)
        public float fuerza;        // 0..1: qué tan grande es
        public float lejos;         // segundos seguidos sin tenerte cerca
        public float carga;         // cogollos que entraron a la tolva hace poco (se van olvidando)
        public float desdeHabla, desdeContento, desdeSusto;   // segundos desde que empezó la última de cada una
        public bool cerca;          // te tenía cerca el cuadro anterior
        public bool despierta;      // esta reacción arrancó dormido: abre los ojos de a poco
        public int veces;           // reacciones empezadas (la vista se entera de un cambio mirando esto)
    }

    // La pose: un número por cada cosa que se mueve. Grados, salvo donde dice.
    public struct PistaPose
    {
        public float boca;          // cuánto abre la cáscara de arriba (negativo la cierra del todo)
        public float mandibula;     // cuánto baja la de abajo
        public float parpado;       // 0 escondido · 50 a 62 entornado · 118 dormido · -165 ojos de contento
        public float ceno;          // rodar de los párpados: positivo pena, negativo ceño
        public float ojo;           // escala de los ojos (1 normal, 1,25 susto)
        public float ojoLado;       // metros que corren los ojos hacia su derecha (mirar de costado)
        public float hojaX, hojaZ;  // la hoja: adelante/atrás y al costado
        public float frutoX;        // la lengua: negativo la levanta
        public float fruto;         // su escala (en el susto se esconde)
        public float pieD, pieI;    // cada pie: negativo adelante
        public float pieAbre;       // las puntas hacia afuera
        public float inclina;       // todo el cuerpo: positivo hacia adelante
        public float ladea;         // y hacia el costado
        public float sube;          // metros que salta
        public float ancho, alto;   // estirarse y aplastarse (1 = normal)

        public static PistaPose Lerp(in PistaPose a, in PistaPose b, float k) => new PistaPose
        {
            boca = Mathf.Lerp(a.boca, b.boca, k), mandibula = Mathf.Lerp(a.mandibula, b.mandibula, k),
            parpado = Mathf.Lerp(a.parpado, b.parpado, k), ceno = Mathf.Lerp(a.ceno, b.ceno, k),
            ojo = Mathf.Lerp(a.ojo, b.ojo, k), ojoLado = Mathf.Lerp(a.ojoLado, b.ojoLado, k),
            hojaX = Mathf.Lerp(a.hojaX, b.hojaX, k), hojaZ = Mathf.Lerp(a.hojaZ, b.hojaZ, k),
            frutoX = Mathf.Lerp(a.frutoX, b.frutoX, k), fruto = Mathf.Lerp(a.fruto, b.fruto, k),
            pieD = Mathf.Lerp(a.pieD, b.pieD, k), pieI = Mathf.Lerp(a.pieI, b.pieI, k), pieAbre = Mathf.Lerp(a.pieAbre, b.pieAbre, k),
            inclina = Mathf.Lerp(a.inclina, b.inclina, k), ladea = Mathf.Lerp(a.ladea, b.ladea, k), sube = Mathf.Lerp(a.sube, b.sube, k),
            ancho = Mathf.Lerp(a.ancho, b.ancho, k), alto = Mathf.Lerp(a.alto, b.alto, k),
        };
    }

    public static class Pistaccio
    {
        // ---------- dónde está ----------
        // El posadero: una tablita en la punta del poste del cartel «Vendé acá», que sale hacia la tolva. Se lo ve desde el
        // camino, desde el mostrador y mientras tirás la carga, y no queda en el paso de los tiros. (En el borde de la
        // tolva lo tapaban el cartel, desde el camino, y la campana del caño cuando lo comprás. Y más afuera del poste que
        // esto no: al lado tiene la punta del toldo.)
        public const float PosteLado = 0.93f, PosteFrente = 0.58f;   // el poste del cartel desde la boca de la tolva (club.py): hacia el camino y hacia el campo
        public const float PosteAlto = 0.46f;       // la punta del poste, arriba de la boca de la tolva (1,86 m del piso)
        public const float PosaLado = -0.30f, PosaFrente = 0.14f;    // del poste a donde se para: hacia la tolva y un poco al frente
        public const float TablaAlto = 0.03f;       // el grosor de la tablita: los pies van arriba
        public const float AltoOjos = 0.27f;        // de los pies a los ojos (metros del modelo)
        public const float Frente = 14f;            // grados: en reposo mira al campo, girado esto hacia el camino
        public const float Escala = 1f;             // el modelo mide 0,57 m con la hoja: le llega a la rodilla al rasta

        // La punta del poste del cartel, dada la boca de la tolva (HopperMouth). La tolva está a un costado del camino
        // (que corre por x = 0) y el cartel, de su lado del camino.
        public static Vector3 Poste(Vector3 bocaTolva) =>
            new Vector3(bocaTolva.x + AlCamino(bocaTolva) * PosteLado, bocaTolva.y + PosteAlto, bocaTolva.z + PosteFrente);
        // Los pies.
        public static Vector3 Lugar(Vector3 bocaTolva)
        {
            Vector3 p = Poste(bocaTolva);
            return new Vector3(p.x + AlCamino(bocaTolva) * PosaLado, p.y + TablaAlto, p.z + PosaFrente);
        }
        public static float AlCamino(Vector3 bocaTolva) => bocaTolva.x < 0 ? 1f : -1f;

        // ---------- cuándo reacciona ----------
        public const float Cerca = 5f;              // metros: más cerca que esto te tiene al lado
        public const float SeAleja = 6.5f;          // y recién más lejos que esto dejás de estarlo (para que no titile)
        public const float Atento = 9f;             // desde acá ya te sigue con el cuerpo
        public const float SaludaTras = 20f;        // segundos lejos para que te salude de nuevo al volver
        public const float DuermeTras = 45f;        // segundos sin que pases cerca para que se duerma
        public const float DuermeAbajo = 8f;        // con vos abajo (cueva, casa) se duerme enseguida
        public const float Desvelo = 12f;           // segundos que queda despierto si algo lo despertó y vos seguís lejos
        public const float NoRepite = 2f;           // la misma reacción no arranca dos veces en menos de esto
        public const float OlvidaCarga = 3.5f;      // segundos en que se le va «la cuenta» de lo que entró a la tolva
        public const float CargaGrande = 500f;      // un fardo: el festejo más grande
        public const float FuerzaMin = 0.25f;       // el festejo por un cogollo suelto
        public const float SustoBocina = 6f;        // metros: la bocina del cuatri (o el timbre) más cerca que esto lo asusta

        public const float DuraHabla = 1.5f, DuraContento = 1.1f, DuraContentoMas = 1.5f, DuraSusto = 1.9f;

        public static PistaEstado Nuevo() => new PistaEstado
        {
            desdeHabla = 99f, desdeContento = 99f, desdeSusto = 99f, lejos = SaludaTras,   // la primera vez que pasás, saluda
        };

        public static int Prioridad(Reaccion r)
        {
            switch (r)
            {
                case Reaccion.Susto: return 3;
                case Reaccion.Contento: return 2;
                case Reaccion.Habla: return 1;
                case Reaccion.Dormido: return 0;
                default: return -1;
            }
        }

        public static float Dura(Reaccion r, float fuerza)
        {
            switch (r)
            {
                case Reaccion.Habla: return DuraHabla;
                case Reaccion.Contento: return DuraContento + DuraContentoMas * Mathf.Clamp01(fuerza);
                case Reaccion.Susto: return DuraSusto;
                case Reaccion.Dormido: return float.PositiveInfinity;
                default: return 0f;
            }
        }

        // ¿Está en medio de una reacción? (dormido cuenta: es lo que hace hasta que algo lo despierte)
        public static bool Ocupado(in PistaEstado e) => e.reaccion != Reaccion.Nada && e.t < e.dura;

        static float Desde(in PistaEstado e, Reaccion r) =>
            r == Reaccion.Habla ? e.desdeHabla : r == Reaccion.Contento ? e.desdeContento : r == Reaccion.Susto ? e.desdeSusto : 99f;

        // Algo pasó en el juego y le tocaría reaccionar. Devuelve si la reacción arrancó.
        //  · Una más importante corta a la que estaba; una menos importante espera (se pierde).
        //  · La misma no arranca de nuevo antes de NoRepite; si llega una más fuerte mientras tanto, crece la que está.
        //  · Dormido, cualquiera lo despierta.
        public static bool Pedir(ref PistaEstado e, Reaccion r, float fuerza)
        {
            if (r == Reaccion.Nada || r == Reaccion.Dormido) return false;
            fuerza = Mathf.Clamp01(fuerza);
            bool ocupado = Ocupado(e);
            if (ocupado && e.reaccion == r && fuerza > e.fuerza)
            {
                // la misma, más grande: no vuelve a empezar, se agranda y dura lo que dura la nueva
                e.fuerza = fuerza; e.dura = Mathf.Max(e.dura, Mathf.Min(e.t + Dura(r, fuerza) * 0.6f, Dura(r, fuerza) * 1.5f));
            }
            if (Desde(e, r) < NoRepite) return false;
            if (ocupado && Prioridad(r) < Prioridad(e.reaccion)) return false;
            Empezar(ref e, r, fuerza);
            return true;
        }

        // Para el panel de admin y las capturas: arranca la que sea, sin mirar prioridades ni esperas.
        public static void Forzar(ref PistaEstado e, Reaccion r, float fuerza = 0.7f)
        {
            if (r == Reaccion.Nada) { e.reaccion = Reaccion.Nada; e.t = 0; e.dura = 0; e.despierta = false; e.veces++; return; }
            Empezar(ref e, r, Mathf.Clamp01(fuerza));
            if (r == Reaccion.Dormido) e.lejos = Mathf.Max(e.lejos, DuermeTras);
        }

        static void Empezar(ref PistaEstado e, Reaccion r, float fuerza)
        {
            e.despierta = e.reaccion == Reaccion.Dormido && r != Reaccion.Dormido;
            if (e.despierta) e.lejos = Mathf.Min(e.lejos, DuermeTras - Desvelo);   // lo despertaron: tarda en volver a dormirse
            e.reaccion = r; e.t = 0; e.fuerza = fuerza; e.dura = Dura(r, fuerza); e.veces++;
            if (r == Reaccion.Habla) e.desdeHabla = 0;
            else if (r == Reaccion.Contento) e.desdeContento = 0;
            else if (r == Reaccion.Susto) e.desdeSusto = 0;
        }

        // Qué tan grande es el festejo por «n» cogollos entrados hace poco: de un cogollo suelto a un fardo.
        public static float FuerzaCarga(float n)
        {
            if (n <= 1f) return FuerzaMin;
            return Mathf.Clamp(FuerzaMin + (1f - FuerzaMin) * Mathf.Log(n) / Mathf.Log(CargaGrande), FuerzaMin, 1f);
        }

        // Entraron «n» cogollos tuyos a la tolva del club. Lo que entra seguido se suma: una tanda de bultos chicos
        // termina en un festejo grande, no en veinte chiquitos. Devuelve si arrancó un festejo.
        public static bool Carga(ref PistaEstado e, int n)
        {
            if (n <= 0) return false;
            e.carga += n;
            return Pedir(ref e, Reaccion.Contento, FuerzaCarga(e.carga));
        }

        // Cada cuadro. Devuelve la reacción que arrancó sola en este cuadro (el saludo, dormirse) o Nada.
        public static Reaccion Tick(ref PistaEstado e, in PistaMundo m, float dt)
        {
            if (dt <= 0) return Reaccion.Nada;
            e.t += dt; e.desdeHabla += dt; e.desdeContento += dt; e.desdeSusto += dt;
            e.carga *= Mathf.Exp(-dt / OlvidaCarga); if (e.carga < 0.05f) e.carga = 0;
            bool cerca = !m.abajo && m.distancia < (e.cerca ? SeAleja : Cerca);
            bool llego = cerca && !e.cerca;
            float lejos = e.lejos;
            e.lejos = cerca ? 0f : e.lejos + dt;
            e.cerca = cerca;

            if (e.reaccion != Reaccion.Nada && e.reaccion != Reaccion.Dormido && e.t >= e.dura)
            {
                e.reaccion = Reaccion.Nada; e.t = 0; e.dura = 0; e.despierta = false;
            }
            if (e.reaccion == Reaccion.Dormido)
            {
                // se despierta cuando llegás: abre los ojos y te saluda. (Si se durmió con vos al lado —el botón del
                // admin—, sigue durmiendo hasta que te vayas y vuelvas, o hasta que algo lo asuste.)
                if (!llego) return Reaccion.Nada;
                Empezar(ref e, Reaccion.Habla, 0.6f);
                return Reaccion.Habla;
            }
            if (e.reaccion != Reaccion.Nada) return Reaccion.Nada;
            if (llego && lejos >= SaludaTras && Pedir(ref e, Reaccion.Habla, 0.5f)) return Reaccion.Habla;
            if (!cerca && (e.lejos >= DuermeTras || (m.abajo && e.lejos >= DuermeAbajo)))
            {
                Empezar(ref e, Reaccion.Dormido, 0f);
                return Reaccion.Dormido;
            }
            return Reaccion.Nada;
        }

        // ---------- hacia dónde mira ----------
        public const float GiroMax = 78f;           // grados que gira el cuerpo a cada lado desde su frente
        public const float GiroRitmo = 5f;          // 1/s
        public const float OjoCorre = 0.006f;       // metros que corren los ojos cuando el cuerpo no llega (mascota_v3.py)
        public const float OjoDesde = 35f;          // grados de sobra para que los ojos lleguen al tope

        // El giro del cuerpo (grados desde su frente): te sigue si te tiene a la vista; dormido o solo, vuelve al frente.
        public static float Giro(float actual, float alJugador, bool teSigue, float dt)
        {
            float meta = teSigue ? Mathf.Clamp(Mathf.DeltaAngle(0f, alJugador), -GiroMax, GiroMax) : 0f;
            return Mathf.Lerp(actual, meta, 1f - Mathf.Exp(-GiroRitmo * Mathf.Max(0f, dt)));
        }

        // Lo que corren los ojos (metros hacia su derecha) cuando estás más al costado de lo que gira el cuerpo.
        public static float OjosAlCostado(float giro, float alJugador, bool teSigue)
        {
            if (!teSigue) return 0f;
            float falta = Mathf.DeltaAngle(giro, alJugador);
            return Mathf.Clamp(falta / OjoDesde, -1f, 1f) * OjoCorre;
        }

        // Está parado más alto que tus ojos: cuando te tiene cerca se agacha a mirarte (grados hacia adelante), lo que
        // hace falta para apuntarte la cara y no más que AgachaMax. Así no se le ve solo la panza.
        public const float AgachaMax = 24f;
        public static float Agacha(float piesY, float ojosJugadorY, float distancia)
        {
            float baja = piesY + AltoOjos * Escala - ojosJugadorY;
            if (baja <= 0f) return 0f;
            return Mathf.Min(AgachaMax, Mathf.Atan2(baja, Mathf.Max(0.3f, distancia)) * Mathf.Rad2Deg);
        }

        // ¿Te sigue con el cuerpo? Arriba, a la vista y sin estar dormido.
        public static bool TeSigue(in PistaEstado e, in PistaMundo m) => !m.abajo && m.distancia < Atento && e.reaccion != Reaccion.Dormido;

        // ---------- el parpadeo ----------
        public const float CadaParpadeo = 3.6f, DuraParpadeo = 0.16f;

        // 0 = ojos abiertos, 1 = cerrados. Un parpadeo por ciclo, en un momento distinto cada vez.
        public static float Parpadeo(float reloj)
        {
            if (reloj < 0) return 0f;
            float ciclo = Mathf.Floor(reloj / CadaParpadeo), en = reloj - ciclo * CadaParpadeo;
            float azar = Mathf.Abs(Mathf.Sin(ciclo * 12.9898f + 4.1f) * 43758.5453f); azar -= Mathf.Floor(azar);
            float cuando = 0.2f + azar * (CadaParpadeo - 0.4f - DuraParpadeo);
            float x = (en - cuando) / DuraParpadeo;
            return x <= 0f || x >= 1f ? 0f : Mathf.Sin(x * Mathf.PI);
        }

        // ---------- la pose ----------
        public const float BocaCerrada = -3.5f;     // la cáscara de arriba viene 3,5° abierta: así queda la rendija del labio
        public const float BocaTope = 40f;          // más que esto se desarma
        public const float BocaHabla = 15f, BocaContento = 18f, BocaSusto = 27f;
        // El párpado de contento de la lámina es -165, mirado de arriba. Acá se lo mira de abajo: con -150 tapaba el ojo entero
        // y quedaba sin cara. Con -115 asoma medio ojo oscuro arriba del párpado: los ojos achinados.
        public const float ParpadoDormido = 118f, ParpadoContento = -115f, ParpadoAsoma = 20f;   // hasta 20 no se ve
        public const float Silabas = 4.2f;          // las veces por segundo que abre la boca hablando
        // Con la boca abierta los ojos (que van en la cáscara de arriba) miran al cielo. Parado a la altura de tus ojos
        // se le perdía la cara: lo que abre la boca se reparte, y el cuerpo se inclina hacia adelante esta parte.
        public const float Compensa = 0.45f;
        public const float CompensaContento = 0.6f; // festejando un poco más: los ojos achinados se leen de frente
        public const float InclinaTope = 36f;       // entre agacharse y abrir la boca, nunca más que esto
        public const float MandibulaTope = 5f;      // los pies no siguen a la cáscara de abajo: más que esto se despegan
        public const float SaltoBase = 0.05f, SaltoMas = 0.14f;   // metros del salto de contento: el chico y lo que suma la fuerza
        public const float Mezcla = 0.16f;          // segundos del pase entre una reacción y la otra (lo aplica la vista)
        public const float Despereza = 0.7f;        // segundos que tarda en abrir los ojos al despertarse

        static float Suave(float k) { k = Mathf.Clamp01(k); return k * k * (3 - 2 * k); }

        // La pose de este instante. reloj = segundos de juego (lo que se mueve siempre); atento = 0..1, te tiene cerca;
        // agacha = grados que se inclina a mirarte cuando está atento (Agacha).
        public static PistaPose Pose(in PistaEstado e, float reloj, float atento, float agacha = 0f)
        {
            atento = Mathf.Clamp01(atento);
            // vivo aunque no pase nada: respira, balancea la hoja, cambia el peso de pata
            float aire = Mathf.Sin(reloj * 2.3f);
            var p = new PistaPose
            {
                ojo = 1f, fruto = 1f,
                alto = 1f + 0.014f * aire, ancho = 1f - 0.007f * aire,
                boca = 0.6f * aire,
                hojaZ = 7f * Mathf.Sin(reloj * 1.3f) + 2.5f * Mathf.Sin(reloj * 3.1f + 1f), hojaX = -3f + 2f * Mathf.Sin(reloj * 0.9f),
                ladea = 1.4f * Mathf.Sin(reloj * 0.7f),
                inclina = (4f + Mathf.Clamp(agacha, 0f, AgachaMax)) * atento,
            };
            float parpadeo = Parpadeo(reloj);
            float k = Suave(e.t / 0.18f);                                   // la entrada de la reacción
            float abierta = -1f;                                            // la boca que cuenta para inclinarse (si no, la de la pose)
            switch (e.reaccion)
            {
                case Reaccion.Habla:
                {
                    // abre y cierra la boca por sílabas, con la lengua asomando; se apaga al final
                    float sale = 1f - Suave((e.t - (e.dura - 0.25f)) / 0.25f);
                    float silaba = 0.5f - 0.5f * Mathf.Cos(e.t * Silabas * 2f * Mathf.PI);
                    float abre = (0.25f + 0.75f * silaba) * sale;
                    p.boca = BocaHabla * abre; p.frutoX = -4f * abre; p.hojaZ += -8f * sale;
                    p.sube = 0.012f * silaba * sale; p.inclina += 2f * sale;
                    abierta = BocaHabla * 0.55f * sale;                     // parejo: que no cabecee con cada sílaba
                    break;
                }
                case Reaccion.Contento:
                {
                    // salta en el lugar: más alto y más veces cuanto más grande la carga; ojos achinados y la hoja a los lados
                    float f = e.fuerza, sale = 1f - Suave((e.t - (e.dura - 0.3f)) / 0.3f);
                    float cada = 0.42f - 0.08f * f;                         // segundos por salto
                    float fase = e.t / cada, salto = Mathf.Abs(Mathf.Sin(fase * Mathf.PI));
                    p.sube = (SaltoBase + SaltoMas * f) * salto * sale;
                    float piso = 1f - salto;                                // cerca del piso se aplasta, en el aire se estira
                    p.alto = 1f + (0.10f * salto - 0.08f * piso * piso) * sale; p.ancho = 1f - (0.05f * salto - 0.05f * piso * piso) * sale;
                    p.boca = (BocaContento + 5f * f) * k * sale; p.frutoX = -5f * k * sale;
                    abierta = p.boca * CompensaContento / Compensa;
                    p.parpado = ParpadoContento * k * sale;
                    p.hojaX = -8f; p.hojaZ = -10f + (14f + 10f * f) * Mathf.Sin(e.t * 15f) * sale;
                    float pata = Mathf.Sin(fase * Mathf.PI * 2f);
                    p.pieD = 24f * pata * sale; p.pieI = -20f * pata * sale;
                    p.ladea = 5f * Mathf.Sin(fase * Mathf.PI) * sale;
                    parpadeo = 0f;
                    break;
                }
                case Reaccion.Susto:
                {
                    // pega un saltito, abre la boca y los ojos, la hoja se le para de punta; después tiembla y se le pasa
                    float sale = 1f - Suave((e.t - (e.dura - 0.4f)) / 0.4f);
                    float golpe = Mathf.Exp(-e.t * 6f);                     // el sobresalto del principio
                    float brinco = e.t < 0.32f ? Mathf.Sin(e.t / 0.32f * Mathf.PI) : 0f;
                    p.sube = 0.09f * brinco;
                    p.alto = 1f + 0.10f * golpe; p.ancho = 1f - 0.05f * golpe;
                    p.boca = Mathf.Lerp(BocaSusto * 0.8f, BocaSusto, golpe) * k * sale; p.mandibula = 3f * k * sale;
                    p.ojo = 1f + 0.25f * k * sale;
                    p.hojaX = Mathf.Lerp(p.hojaX, 28f, k * sale); p.hojaZ = Mathf.Lerp(p.hojaZ, 0f, k * sale) + 6f * Mathf.Sin(e.t * 38f) * sale;
                    p.fruto = 1f - 0.12f * k * sale;
                    p.pieD = p.pieI = -8f * k * sale; p.pieAbre = 16f * k * sale;
                    p.inclina += -9f * golpe;                               // se echa para atrás y vuelve
                    p.ladea = 2.2f * Mathf.Sin(e.t * 34f) * sale;           // tiembla
                    parpadeo = 0f;
                    break;
                }
                case Reaccion.Dormido:
                {
                    // boca cerrada, párpados bajos, la hoja caída, un poco aplastado; respira lento y hondo
                    float hondo = Mathf.Sin(reloj * 1.15f);
                    float d = Suave(e.t / 1.2f);
                    p.boca = Mathf.Lerp(p.boca, BocaCerrada, d);
                    p.hojaZ = Mathf.Lerp(p.hojaZ, 74f + 2f * hondo, d); p.hojaX = Mathf.Lerp(p.hojaX, 10f, d);
                    p.ladea = Mathf.Lerp(p.ladea, 4f, d);
                    p.ancho = Mathf.Lerp(p.ancho, 1.03f - 0.012f * hondo, d); p.alto = Mathf.Lerp(p.alto, 0.95f + 0.025f * hondo, d);
                    p.inclina = Mathf.Lerp(p.inclina, 3f, d);
                    p.parpado = Mathf.Lerp(ParpadoAsoma, ParpadoDormido, d);
                    parpadeo = 0f;
                    break;
                }
            }
            // recién despierto: los párpados suben de a poco aunque ya esté hablando o asustado
            if (e.despierta && e.reaccion != Reaccion.Dormido && e.reaccion != Reaccion.Contento)
            {
                float abre = Suave(e.t / (e.reaccion == Reaccion.Susto ? 0.12f : Despereza));
                if (abre < 1f) { p.parpado = Mathf.Lerp(ParpadoDormido, ParpadoAsoma, abre); parpadeo = 0f; }
            }
            if (parpadeo > 0f) p.parpado = Mathf.Lerp(ParpadoAsoma, ParpadoDormido, parpadeo);
            // la boca abierta se reparte: la mandíbula baja un poco y el cuerpo se inclina, así los ojos no miran al cielo
            p.boca = Mathf.Min(p.boca, BocaTope);
            if (abierta < 0f) abierta = p.boca;
            if (abierta > 0f) p.inclina += abierta * Compensa;
            p.inclina = Mathf.Min(p.inclina, InclinaTope);
            if (p.boca > 0f) p.mandibula = Mathf.Min(MandibulaTope, p.mandibula + p.boca * 0.12f);
            return p;
        }

        // ---------- las señales (sin letras de interfaz: son cosas del mundo) ----------
        public const float SenalDura = 1.1f;        // el «!» del susto
        public const int Zetas = 3;
        public const float ZetaCada = 2.4f;         // segundos que tarda cada «z» en subir y perderse

        // El tamaño del «!» (0 = no se ve): salta de golpe, rebota y se achica.
        public static float SenalSusto(in PistaEstado e)
        {
            if (e.reaccion != Reaccion.Susto || e.t >= SenalDura) return 0f;
            float entra = Mathf.Clamp01(e.t / 0.09f), rebote = 1f + 0.35f * Mathf.Exp(-e.t * 9f) * Mathf.Cos(e.t * 30f);
            float sale = 1f - Suave((e.t - (SenalDura - 0.25f)) / 0.25f);
            return entra * rebote * sale;
        }

        // La «z» número i mientras duerme: cuánto subió (0..1) y su tamaño (0 = no se ve). Salen de a una, escalonadas.
        public static void Zeta(in PistaEstado e, int i, out float sube, out float escala)
        {
            sube = 0f; escala = 0f;
            if (e.reaccion != Reaccion.Dormido || i < 0 || i >= Zetas) return;
            float t = e.t - 1.2f - i * ZetaCada / Zetas;                    // arrancan cuando ya cerró los ojos
            if (t < 0f) return;
            sube = Mathf.Repeat(t, ZetaCada) / ZetaCada;
            escala = Mathf.Sin(sube * Mathf.PI) * (0.6f + 0.4f * sube);
        }

        // ---------- el sonido ----------
        public const float SeOyeHasta = 22f;        // metros: más lejos no se lo oye
        public const float RoncaCada = 5.4f;        // segundos entre ronquidos (un ciclo de la respiración honda)

        public static float Volumen(float distancia) => Mathf.Clamp01(1f - Mathf.Max(0f, distancia) / SeOyeHasta);

        // ---------- textos del panel de admin ----------
        public static string Nombre(Reaccion r)
        {
            switch (r)
            {
                case Reaccion.Habla: return "Habla";
                case Reaccion.Contento: return "Contento";
                case Reaccion.Susto: return "Susto";
                case Reaccion.Dormido: return "Dormido";
                default: return "Quieto";
            }
        }

        public static string Estado(in PistaEstado e)
        {
            switch (e.reaccion)
            {
                case Reaccion.Habla: return "Está saludando.";
                case Reaccion.Contento: return "Está festejando.";
                case Reaccion.Susto: return "Está asustado.";
                case Reaccion.Dormido: return "Está dormido: acercate y se despierta.";
                default: return e.cerca ? "Te está mirando." : "Está tranquilo, en su posadero.";
            }
        }
    }
}
