// Cosecha · bucle principal. Port fiel del update() del prototipo web: cosechar a mano / con tijeras /
// con la aspiradora, física de cogollos sueltos, succión, disparo a la tolva y venta.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cosecha
{
    public sealed class LooseBud
    {
        public Vector3 p, v, w; public Quaternion q;
        public float pull, shot, age; public bool rest, gold, grab, dead;
        public int raza;
        public int n = 1, ng;          // venta por mayor: cuántos cogollos (y dorados) lleva este tiro
        public bool arco; public int na; // es multicolor (gold también está en true); de los ng dorados del tiro, cuántos son multicolor
        public int nm; public bool moho; // de esos n, cuántos tienen moho (la cueva, Humedad.cs); moho = se ve mohoso
        public int ne, er = -1;        // tiros del jugador: de esos n, cuántos son de la raza del encargo (er) que corría al tirar
        public float valor;            // lo que paga en la tolva; 0 = se calcula al vender
        public bool curri, erra;       // lo tiró el Chef Churri (suena la red al entrar; si erra, el ladrillo al caer)
        public int peon = -1;          // índice del empleado que lo tiró, para su $/s
        public int id;                 // cambia cada vez que el pool lo reusa: el peón que lo está por patear lo reconoce
        public Vector3 acc, eje;       // remate: comba (aceleración de costado) y eje del bamboleo del bombazo
        public float radio = 0.06f;    // cuánto sobresale del piso al caer (un fardo no se entierra)
        public float bamb, vuelo, vt;  // cuánto se mueve en el aire, cuánto dura el vuelo y tiempo desde el golpe
        public Vector3 s0;             // escala original del modelo
        public Vector3 esc;            // escala con la que vuela (la del bulto, si lleva uno)
        public bool mio;               // lo tiró el jugador: sale con rebote y deja estela (Tiro.cs)
        public float trago = -1;       // ≥ 0: la tolva se lo está tragando (segundos desde que entró)
        public bool boca;              // puede entrar por la boca del caño (los tiros tuyos y lo que suelta el dron)
        public bool aco;               // va al acoplado del cuatri (Game.Acoplado.cs)
        public bool dron;              // lo lleva colgado el dron: no cae ni se aspira
        public float quieto;           // segundos que lleva quieto en el pasto (el dron espera un poco antes de ir)
        public Vector3 tp0, tboca;     // de dónde arrancó el trago y la boca que se lo traga
        public Transform t; public Renderer r; public MeshFilter mf;
    }

    public sealed partial class Game : MonoBehaviour
    {
        public static Game I { get; private set; }

        [Header("Escena")]
        public PlayerController player;
        public PlantField field;
        public ViewModel viewModel;
        public Hud hud;
        public CorralesVista corrales;
        public Fx fx;
        public Sfx sfx;
        public Musica musica;
        public Pegue pegue;
        public Cuadrilla cuadrilla;
        public HallazgoVista hallazgoVista;
        public Transform hopperMouth;
        public TolvaFondo tolvaFondo;                  // la del fondo: arranca rota (Tolvas.cs)
        public AspiRotaVista aspiRota;                 // el banco con la aspiradora rota, al costado del club (AspiRota.cs)
        public RiegoVista riego;                       // la canilla con la manguera y los aspersores de los corrales (Riego.cs)
        public CotorrasVista cotorras;                 // la bandada, las piedras de la gomera y las plumas (Cotorras.cs)
        public CanoVista cano;                         // las bocas del caño de vacío y el caño hasta la tolva del club (Cano.cs)
        public DronVista dron;                         // el dron que junta lo que quedó tirado (Dron.cs)
        public AutoGomeraVista autoGomera;             // la gomera del poste, que les tira sola a las cotorras (Cotorras.cs)
        public DeudaVista deuda;                       // el pizarrón de la deuda, con un recibo por cuota pagada (Deuda.cs)
        public CuevaVista cueva;                       // la cueva: la trampilla, el montacargas y el nivel 1 (Cueva.cs)
        public RanchoVista rancho;                     // el rancho del rincón de la cueva: la cama y el pizarrón (Rancho.cs)
        public BandadaReloj Bandada = new BandadaReloj();
        readonly int[] maduras = new int[Razas.Count];
        Gordo gordoClub;
        public CasaVista casa;                         // la casa del Gordo, con la mesa del brujo (Casa.cs)
        public int ventasFondo;                        // cobros en la del fondo en esta sesión (para las pruebas)
        [System.NonSerialized] public bool forzarTiro; // las capturas tiran sin mouse
        [System.NonSerialized] public bool forzarAspirar; // y aspiran
        [System.NonSerialized] public bool forzarRiego; // y riegan sin mouse
        [System.NonSerialized] public bool forzarGomera; // y estiran la gomera sin mouse
        public Transform shopSpot;
        public GameObject looseBudPrefab;
        public Material looseBudMaterial, looseGoldMaterial, looseMohoMaterial;
        [Tooltip("Uno por raza (Razas.Count): de cada uno se toma la malla y los materiales.")]
        public GameObject[] looseBudPrefabsRaza;
        public GameObject[] bultoPrefabs;              // por escalón de venta por mayor: [1] bolsita … [4] fardo (Economy.Bulto)

        [Header("Colisión de cogollos (cajas en mundo)")]
        public Bounds[] budBlockers = Pueblo.Cajas();   // el club, su mostrador y los locales del pueblo

        public GameState S;
        public readonly List<Plant> targets = new List<Plant>();
        public Plant candidate;
        public float prog;
        public Vector3 nozzleWorld;
        public bool sucking, full;
        public ToolKind Tool => Economy.CurrentTool(S);
        // La manguera (2) y la gomera (3) se sacan con su tecla o la rueda, y se guardan con 1 o el clic derecho:
        // mientras están afuera no se cosecha.
        public Extra Saco { get; private set; }
        public bool ConManguera => Saco == Extra.Manguera;
        public bool ConGomera => Saco == Extra.Gomera;
        public bool regando;
        public ToolKind EnMano => EnCasa ? Tool : Extras.Kind(Saco, Tool);
        public float Tension { get; private set; }             // cuánto está estirada la gomera (0..1)
        public bool GomeraCargada => gomeraCd <= 0;
        float gomeraApretado, gomeraCd;
        bool trabaDerecho; float ruedaCd;
        public readonly UiStack ui = new UiStack();
        public bool ShopOpen => ui.IsOpen(UiPanel.Mostrador);
        public bool Paused => ui.IsOpen(UiPanel.Pausa);
#pragma warning disable CS0414   // solo se usa en el navegador
        bool lockVisto;   // el mouse llegó a quedar atrapado (WebGL: si se suelta, pausa)
#pragma warning restore CS0414

        readonly List<LooseBud> loose = new List<LooseBud>();
        readonly Stack<LooseBud> pool = new Stack<LooseBud>();
        float shotCd, warnT, saleAcc, saleT, lastSale = -10;
        int sellIdx;
        bool wasSuck;
        float saveT;

        // cogollos sueltos por raza: malla y materiales (normal y dorado) que se cambian al reusar del pool
        Mesh[] razaMesh;
        Mesh[] bultoMesh; Material[][] bultoMats; float[] bultoRadio;
        Material[][] razaMats, razaMatsGold, razaMatsMoho, razaMatsArco;
        // qué raza entró al tanque, en orden (solo en memoria: lo guardado de antes cuenta como raza 0)
        readonly List<int> tank = new List<int>();
        public int TankTop => tank.Count > 0 ? tank[tank.Count - 1] : 0;
        public IReadOnlyList<int> Tank => tank;   // la raza de cada cogollo del tanque, en el orden en que entraron
        public void TankAdd(int raza, int n) { for (int i = 0; i < n; i++) tank.Add(raza); S.bag += n; }   // para las capturas automáticas

        Vector3 HopClub => hopperMouth ? hopperMouth.position : new Vector3(4.4f, 1.4f, -7.8f);
        public Vector3 HopFondo => tolvaFondo ? tolvaFondo.Boca : new Vector3(Tolvas.Fondo.x, 1.4f, Tolvas.Fondo.y);
        public Vector3 HopperPos => HopClub;   // la del club: de ahí salen los peones nuevos
        // La boca andando más cercana: la del fondo cuenta recién cuando la arreglaste.
        public Vector3 TolvaPara(Vector3 desde) => Tolvas.Cercana(S, desde, HopClub, HopFondo) == 1 ? HopFondo : HopClub;
        // Para tus tiros (y lo que suelta el dron) también cuentan las bocas del caño: la más cercana de todas. boca = corral, o -1.
        public Vector3 HopPara(Vector3 desde, out int boca)
        {
            var t = TolvaPara(desde); boca = -1;
            if (cano && Cano.Tiene(S))
            {
                var bs = cano.Bocas; int c = Cano.Cercana(S, desde, bs);
                if (c >= 0 && Flat(desde - bs[c]) < Flat(desde - t)) { boca = c; return bs[c]; }
            }
            return t;
        }
        // La tuya: además cuenta el acoplado estacionado, yendo de a pie (Game.Acoplado.cs).
        Vector3 Hop => HopEsAcoplado ? AcoBoca : HopPara(player.transform.position, out _);
        public bool HopEsCano { get { if (HopEsAcoplado) return false; HopPara(player.transform.position, out int c); return c >= 0; } }
        public Vector3 Banco { get { if (aspiRota) return aspiRota.transform.position; var l = AspiRota.Lugar(HopClub.x); return new Vector3(l.x, 0, l.y); } }

        void Awake()
        {
            I = this;
            S = GameState.Load();
            CuevaCargar();   // línea cueva: el cultivo de hongos y la carga de la jaula (Game.Hongos.cs)
            Opciones.Actual = Opciones.Load();
            RelojHallazgos = new HallazgoReloj(Random.value);
#if UNITY_WEBGL && !UNITY_EDITOR
            Application.targetFrameRate = -1;   // en el navegador manda requestAnimationFrame
#else
            Application.targetFrameRate = 120;
#endif
            PrepRazas();
            PrepBultos();
        }

        void PrepBultos()
        {
            if (bultoPrefabs == null) return;
            int n = bultoPrefabs.Length;
            bultoMesh = new Mesh[n]; bultoMats = new Material[n][]; bultoRadio = new float[n];
            for (int i = 0; i < n; i++)
            {
                var pf = bultoPrefabs[i]; if (!pf) continue;
                var mf = pf.GetComponentInChildren<MeshFilter>(); var r = pf.GetComponentInChildren<Renderer>();
                if (!mf || !r) continue;
                bultoMesh[i] = mf.sharedMesh; bultoMats[i] = r.sharedMaterials;
                var e = mf.sharedMesh.bounds.extents;
                bultoRadio[i] = (e.x + e.y + e.z) / 3f;
            }
        }

        // Le pone al tiro la forma de lo que lleva: bolsita, paquete, ladrillo o fardo. Si no hay modelo, agranda el cogollo.
        void Vestir(LooseBud b, int n, float sinModelo)
        {
            int bu = Economy.Bulto(n);
            if (bu > 0 && bultoMesh != null && bu < bultoMesh.Length && bultoMesh[bu] && b.mf && b.r && b.t)
            {
                b.mf.sharedMesh = bultoMesh[bu]; b.r.sharedMaterials = bultoMats[bu];
                b.t.localScale = b.esc = b.s0;
                b.radio = bultoRadio[bu] * 0.8f * b.s0.x;
                b.w *= 0.35f;                        // lo pesado gira menos
            }
            else if (b.t) b.t.localScale = b.esc = b.s0 * sinModelo;
        }

        void PrepRazas()
        {
            if (looseBudPrefabsRaza == null || looseBudPrefabsRaza.Length == 0) return;
            int n = looseBudPrefabsRaza.Length;
            razaMesh = new Mesh[n]; razaMats = new Material[n][]; razaMatsGold = new Material[n][]; razaMatsMoho = new Material[n][];
            for (int i = 0; i < n; i++)
            {
                var pf = looseBudPrefabsRaza[i]; if (!pf) continue;
                var mf = pf.GetComponentInChildren<MeshFilter>(); var r = pf.GetComponentInChildren<Renderer>();
                if (!mf || !r) continue;
                razaMesh[i] = mf.sharedMesh;
                razaMats[i] = r.sharedMaterials;
                razaMatsGold[i] = (Material[])r.sharedMaterials.Clone();
                if (looseGoldMaterial) razaMatsGold[i][0] = looseGoldMaterial;
                razaMatsMoho[i] = (Material[])r.sharedMaterials.Clone();
                if (looseMohoMaterial) razaMatsMoho[i][0] = looseMohoMaterial;
            }
        }

        // ---------- timba (Timba.cs) ----------
        public int TimbaDado { get; private set; }       // la cara que va a caer (0: todavía no se tiró)
        public float TimbaGira { get; private set; }     // > 0 mientras el dado gira
        float timbaApuesta;

        public bool Timbear(float apuesta)
        {
            if (TimbaGira > 0 || !Timba.Puede(S, apuesta)) return false;
            S.money -= apuesta; timbaApuesta = apuesta;
            TimbaDado = Random.Range(1, Timba.Caras + 1); TimbaGira = Timba.Rueda;
            return true;
        }

        // Para las capturas: el dado cae ya en la cara pedida.
        public void TimbaYa(int dado, float apuesta) { S.money -= apuesta; timbaApuesta = apuesta; TimbaDado = dado; TimbaGira = 0.01f; }

        void TimbaTick(float dt)
        {
            if (TimbaGira <= 0) return;
            TimbaGira -= dt;
            if (TimbaGira > 0) return;
            TimbaGira = 0;
            var j = Timba.Leer(TimbaDado);
            float v = Timba.Devuelve(TimbaDado, timbaApuesta);
            S.money += v; S.timbaNeto += v - timbaApuesta; S.timba++;
            sfx?.DadoCae(j);
            hud?.TimbaCae(j, v - timbaApuesta);
            S.Save();
        }

        // ---------- blackjack en la casa (Blackjack.cs, BlackjackVista.cs, ROADMAP §8.11) ----------
        // La lógica es pura; acá van las teclas, el ritmo del Gordo (espera a que las cartas lleguen a la mesa) y las fichas
        // que vas armando antes de repartir. La mesa en 3D lee todo de Bj.
        public Blackjack Bj { get; private set; } = new Blackjack(System.Environment.TickCount);
        public bool BjOpen => ui.IsOpen(UiPanel.Blackjack);
        public float BjArmada { get; private set; }             // las fichas que pusiste en el círculo y todavía no repartió
        public float BjUltima { get; private set; }             // la última apuesta (Espacio la repite)
        public bool BjArriba { get; private set; }              // Tab: la cámara sube y mira el paño desde arriba
        float arribaT;                                          // 0 = los ojos, 1 = la cámara de arriba (blackjack o dados)
        float bjPaso; int bjDicha = -1;
        BlackjackVista BjVista => casa ? casa.bj : null;
        // Se puede armar una apuesta nueva cuando no hay mano y el Gordo ya cobró y pagó la anterior.
        public bool BjListo => !Bj.EnMano && (Bj.Fase != FaseBJ.Fin || !BjVista || BjVista.Cobrado);
        public bool BjResultadoALaVista => Bj.Fase == FaseBJ.Fin && (!BjVista || BjVista.ResultadoALaVista);

        public bool NearSillaBJ => EnCasa && !Fundiendo && !Sentado && casa && casa.sillaBJ && Casa.Cerca(player.transform.position, casa.sillaBJ.position, Casa.AlcanceSilla);
        public bool Sentado => BrujoOpen || BjOpen;

        public void SentarseBJ()
        {
            if (!EnCasa || !casa || !casa.sillaBJ || Fundiendo) return;
            SentarBJ();
        }

        void SentarBJ()
        {
            ui.Close(UiPanel.Brujo); ui.Open(UiPanel.Blackjack); ApplyUi();
            var ojo = casa.sillaBJ.position + Vector3.up * Casa.OjoSentado;
            var foco = BjVista ? BjVista.Mundo(new Vector2(0, -0.64f), 0.06f) : casa.sillaBJ.position + casa.sillaBJ.forward * 1.2f + Vector3.up * 0.8f;
            var d = foco - ojo; float plano = new Vector2(d.x, d.z).magnitude;
            player.Teleport(casa.sillaBJ.position + Vector3.up * 0.05f, YawHacia(d), Mathf.Atan2(d.y, plano));
            LadoBJ = true;
            if (S.bj == 0 || Random.value < 0.4f) casa.Quien(true)?.DecirDe("bj_sienta", 0.2f);
            hud?.BjCambio();
        }

        public void LevantarseBJ()
        {
            if (Bj.EnMano) { hud?.Toast("Terminá la mano antes de levantarte.", 2.5f); sfx?.Thud(); return; }
            BjArmada = 0; BjArriba = false; arribaT = 0; ui.Close(UiPanel.Blackjack); ApplyUi();
        }

        public void BjVistaArriba(bool v) { if (!BjOpen) return; BjArriba = v; hud?.BjCambio(); }

        // La cámara de arriba. En el blackjack (Tab): sobre tu lado del paño, mirando hacia el Gordo, con el Gordo arriba
        // de la pantalla. En la mesa del brujo: sobre la bandeja mientras ruedan los dados y un momento más (o fija con Tab).
        void ArribaTick(float dt)
        {
            if (brujoMira > 0 && BrujoRueda <= 0) brujoMira -= dt;
            bool bj = BjOpen && BjArriba, brujo = BrujoDesdeArriba;
            arribaT = Mathf.MoveTowards(arribaT, bj || brujo ? 1 : 0, dt / 0.45f);
            player.arriba = arribaT;
            if (arribaT <= 0) return;
            if (BjOpen && BjVista)
            {
                var v = BjVista;
                player.arribaPos = v.Mundo(MesaBJ.ArribaOjo, MesaBJ.ArribaAlto);
                player.arribaRot = Quaternion.LookRotation(v.Mundo(MesaBJ.ArribaMira) - player.arribaPos, v.mesa.forward);
            }
            else if (BrujoOpen && casa && casa.bandeja) { player.arribaPos = casa.ArribaOjo; player.arribaRot = casa.ArribaRot; }
        }

        // Fichas al círculo (índice en Fichas.Valores), de a una.
        public bool BjFicha(int ficha)
        {
            if (!BjOpen || !BjListo || ficha < Fichas.PrimeraApostable || ficha >= Fichas.Valores.Length) return false;
            if (!Fichas.PuedeSumar(BjArmada, ficha, S.money))
            {
                hud?.Toast(BjArmada + Fichas.Valores[ficha] > Blackjack.Maximo ? $"La mesa llega hasta {Economy.Money(Blackjack.Maximo)}." : "No te alcanza para esa ficha.", 2.5f);
                sfx?.Thud(); return false;
            }
            BjArmada += Fichas.Valores[ficha];
            hud?.BjCambio();
            return true;
        }

        public void BjBorrar() { if (BjArmada <= 0 || !BjListo) return; BjArmada = 0; hud?.BjCambio(); }

        // Reparte con lo armado; sin fichas en el círculo, repite la última apuesta.
        public bool BjRepartir()
        {
            if (!BjOpen || !BjListo) return false;
            float a = BjArmada > 0 ? BjArmada : BjUltima;
            if (a <= 0) { hud?.Toast("Poné fichas en el círculo: teclas 1 a 5.", 2.5f); return false; }
            if (a < Blackjack.Minimo) { hud?.Toast($"La mínima es {Economy.Money(Blackjack.Minimo)}.", 2.5f); sfx?.Thud(); return false; }
            if (!Bj.PuedeRepartir(S, a)) { hud?.Toast("No te alcanza para repetir la apuesta.", 2.5f); sfx?.Thud(); BjArmada = 0; hud?.BjCambio(); return false; }
            Bj.Repartir(S, a);
            BjUltima = a; BjArmada = 0; bjPaso = 0;
            if (Bj.Mezclo) casa?.Quien(true)?.Decir("Mezclo. Zapato nuevo, suerte nueva.", 0.1f);
            BjCambio();
            return true;
        }

        public bool BjSeguro(bool si) { if (!BjOpen || !Bj.Asegurar(S, si)) return false; BjCambio(); return true; }
        public bool BjPedir() { if (!BjOpen || !Bj.Pedir()) return false; BjCambio(); return true; }
        public bool BjPlantarse() { if (!BjOpen || !Bj.Plantarse()) return false; bjPaso = 0.35f; BjCambio(); return true; }
        public bool BjDoblar() { if (!BjOpen || !Bj.Doblar(S)) return false; BjCambio(); return true; }
        public bool BjSeparar() { if (!BjOpen || !Bj.Separar(S)) return false; BjCambio(); return true; }
        public bool BjRendirse() { if (!BjOpen || !Bj.Rendirse()) return false; BjCambio(); return true; }

        void BjCambio()
        {
            if (Bj.Fase == FaseBJ.Fin) S.Save();
            hud?.BjCambio();
        }

        void BjTick(float dt)
        {
            if (BjArmada > S.money) BjArmada = 0;
            var v = BjVista;
            if (Bj.Fase == FaseBJ.Gordo)
            {
                // el Gordo juega cuando la mesa quedó quieta: una carta, una pausa, otra
                if (v && v.Ocupada) { bjPaso = Mathf.Max(bjPaso, 0.3f); return; }
                bjPaso -= dt;
                if (bjPaso > 0) return;
                bjPaso = Blackjack.PasoGordo;
                Bj.GordoPaso(S);
                BjCambio();
            }
            if (Bj.Fase == FaseBJ.Fin && bjDicha != Bj.Rondas && BjResultadoALaVista)
            {
                bjDicha = Bj.Rondas;
                sfx?.BjFin(Bj.Puesto > 0 ? Bj.Pago / Bj.Puesto : 0);
                if (Bj.Pago > Bj.Puesto && v) fx?.Burst(v.PosApuesta(0, 1) + Vector3.up * 0.05f, Bj.Resultado == ResultadoBJ.Blackjack ? 22 : 10, Fx.CoinColors, 1.6f);
                casa?.Quien(true)?.Decir(Blackjack.Frase(Bj.Resultado, Bj.Rondas), 0.15f);
                hud?.BjCambio();
            }
        }

        // Las teclas cambian según el momento: armar la apuesta, el seguro o jugar la mano.
        void BjTeclas(Keyboard kb)
        {
            if (kb.tabKey.wasPressedThisFrame) BjVistaArriba(!BjArriba);
            var dig = new[] { kb.digit1Key, kb.digit2Key, kb.digit3Key, kb.digit4Key, kb.digit5Key, kb.digit6Key };
            int d = -1; for (int i = 0; i < dig.Length; i++) if (dig[i].wasPressedThisFrame) d = i;
            if (Bj.Fase == FaseBJ.Seguro) { if (d == 0) BjSeguro(true); else if (d == 1) BjSeguro(false); return; }
            if (Bj.Fase == FaseBJ.Juega)
            {
                if (d == 0) BjPedir(); else if (d == 1) BjPlantarse(); else if (d == 2) BjDoblar(); else if (d == 3) BjSeparar(); else if (d == 4) BjRendirse();
                return;
            }
            if (!BjListo) return;
            if (d >= 0) BjFicha(Fichas.PrimeraApostable + d);
            if (kb.backspaceKey.wasPressedThisFrame || kb.deleteKey.wasPressedThisFrame) BjBorrar();
            if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) BjRepartir();
        }

        // Para las capturas: una ronda con las cartas que se pidan.
        public void BjCargar(IEnumerable<Carta> orden) => Bj.Cargar(orden);

        // ---------- la casa y la mesa del brujo (Casa.cs, CasaVista.cs, Brujo.cs) ----------
        public bool EnCasa { get; private set; }
        float fundidoT = -1; System.Action alNegro; float ojoParado = 1.65f; bool brujoSaludo, crupierSaludo;
        // De qué lado de la sala estás: del de los dados (el primo) o, pasando el arco, del blackjack (el Gordo). Habla ese.
        public bool LadoBJ { get; private set; }
        Camera camMano;                                          // la de la mano y la herramienta: sentado a la mesa no se ve
        public bool Fundiendo => fundidoT >= 0 || suenoT >= 0;
        public float Negro => Mathf.Max(fundidoT >= 0 ? Casa.Negro(fundidoT) : 0, suenoT >= 0 ? Rancho.Negro(suenoT) : 0);
        public bool BrujoOpen => ui.IsOpen(UiPanel.Brujo);
        public Modo BrujoModo { get; set; } = Modo.Normal;
        public float BrujoApuesta { get; private set; }          // la última que pusiste (Espacio la repite)
        public float BrujoRueda { get; private set; }            // > 0 mientras ruedan los dados (los segundos que llevan)
        public TiradaBrujo? BrujoUltima { get; private set; }
        public bool BrujoArriba { get; private set; }            // Tab: te quedás mirando la bandeja desde arriba
        float brujoMira;                                         // lo que la cámara se queda arriba con el resultado
        public bool BrujoDesdeArriba => Casa.DesdeArriba(BrujoOpen, BrujoArriba, BrujoRueda > 0, brujoMira);
        Modo pendModo; float pendApuesta;

        // Frente a la puerta del club, desde afuera. Con el banco de la aspiradora al lado gana el más cercano;
        // con la casa cerrada, el banco.
        public bool NearPuertaCasa
        {
            get
            {
                if (Abajo || !casa || !casa.puertaClub || Fundiendo) return false;
                var pp = player.transform.position; var pc = casa.puertaClub;
                if (!Casa.FrenteAPuerta(pp, pc.position, pc.forward)) return false;
                bool banco = AspiRota.Cerca(S, pp, Banco);
                if (banco && !Casa.Abierta(S)) return false;
                return Casa.GanaPuerta(Mira, Plano(pc.position - pp), Plano(Banco - pp), banco);
            }
        }
        public bool NearSalida => EnCasa && !Fundiendo && !Sentado && casa && casa.salida && Casa.Cerca(player.transform.position, casa.salida.position, Casa.AlcanceSalida)
                                  && Casa.Mirando(Mira, Plano(casa.salida.position - casa.salida.forward * 0.6f - player.transform.position), Casa.MiraSalida);
        public bool NearSilla => EnCasa && !Fundiendo && !Sentado && casa && casa.silla && Casa.Cerca(player.transform.position, casa.silla.position, Casa.AlcanceSilla);

        public void EntrarCasa()
        {
            if (Fundiendo || EnCasa || !casa) return;
            if (!GordoAtiende) { hud?.Toast(Billetazo.PuertaCerrada, 3); sfx?.Thud(); return; }
            if (!Casa.Abierta(S)) { hud?.Toast("La puerta está cerrada con llave. El Gordo te invita cuando hayas ganado algo.", 4); sfx?.Thud(); return; }
            Fundir(() => CambiarDeLado(true)); sfx?.Puerta();
        }

        public void SalirCasa()
        {
            if (Fundiendo || !EnCasa) return;
            if (Bj.EnMano) return;
            if (Sentado) { BjArmada = 0; ui.Close(UiPanel.Brujo); ui.Close(UiPanel.Blackjack); ApplyUi(); }
            Fundir(() => CambiarDeLado(false)); sfx?.Puerta();
        }

        // Pantalla a negro, se hace lo pedido con todo negro y vuelve la luz.
        void Fundir(System.Action enNegro) { if (Fundiendo) return; fundidoT = 0; alNegro = enNegro; }

        void FundidoTick(float dt)
        {
            if (fundidoT < 0) return;
            float antes = fundidoT; fundidoT += dt;
            if (antes < Casa.Fundido && fundidoT >= Casa.Fundido) { var a = alNegro; alNegro = null; a?.Invoke(); }
            if (fundidoT >= 2 * Casa.Fundido) fundidoT = -1;
        }

        static float YawHacia(Vector3 d) => Mathf.Atan2(d.x, d.z);

        // Con todo negro: de un lado de la puerta al otro.
        public void CambiarDeLado(bool entrar)
        {
            if (!casa) return;
            ClearTargets(); prog = 0;
            EnCasa = entrar; LadoBJ = false;
            casa.Interior(entrar);
            if (entrar)
            {
                var e = casa.entrada; var mira = casa.silla.position - e.position; mira.y = 0;
                player.Teleport(e.position + Vector3.up * 0.05f, YawHacia(mira), -0.06f);
                if (!brujoSaludo) { brujoSaludo = true; casa.Quien(false)?.DecirDe("brujo_entra", 0.5f); }
            }
            else
            {
                var pc = casa.puertaClub;
                player.Teleport(pc.position + pc.forward * 1.3f + Vector3.up * 0.05f, YawHacia(pc.forward), -0.12f);
            }
            sfx?.SetVacuum(false, 0);
            hud?.CasaCambio();
        }

        public void Sentarse()
        {
            if (!EnCasa || !casa || Fundiendo) return;
            SentarBrujo();
        }

        void SentarBrujo()
        {
            BrujoArriba = false; brujoMira = 0;
            ui.Close(UiPanel.Blackjack); ui.Open(UiPanel.Brujo); ApplyUi();
            var ojo = casa.silla.position + Vector3.up * Casa.OjoSentado;
            // mirás la bandeja con el brujo arriba: un punto entre los dos
            var foco = casa.bandeja.position + casa.bandeja.forward * 0.62f + Vector3.up * 0.2f;
            var d = foco - ojo; float plano = new Vector2(d.x, d.z).magnitude;
            player.Teleport(casa.silla.position + Vector3.up * 0.05f, YawHacia(d), Mathf.Atan2(d.y, plano));
            LadoBJ = false;
            if (S.brujo == 0 || Random.value < 0.4f) casa.Quien(false)?.DecirDe("brujo_sienta", 0.2f);
        }

        public void Levantarse() { if (BrujoRueda > 0) return; BrujoArriba = false; brujoMira = 0; arribaT = 0; ui.Close(UiPanel.Brujo); ApplyUi(); }

        public void BrujoVistaArriba(bool v) { if (!BrujoOpen) return; BrujoArriba = v; if (!v) brujoMira = 0; hud?.BrujoCambio(); }

        public void ElegirModo(Modo m) { if (BrujoRueda > 0) return; BrujoModo = m; hud?.BrujoCambio(); }

        public bool BrujoTirar(float apuesta)
        {
            if (!BrujoOpen || BrujoRueda > 0 || !Brujo.Puede(S, apuesta)) return false;
            pendModo = BrujoModo; pendApuesta = apuesta; BrujoApuesta = apuesta;
            casa?.Tirar(pendModo);                                  // dados de verdad: el número lo decide la física
            BrujoRueda = 0.0001f;
            BrujoUltima = null;
            sfx?.Tirar();
            hud?.BrujoCambio();
            return true;
        }

        // Para las capturas: la tirada ya resuelta, con los dados quietos en la bandeja.
        public void BrujoYa(Modo m, int a, int b, int gordo, float apuesta)
        {
            BrujoModo = m;
            var t = Brujo.Resolver(S, m, apuesta, a, b, gordo);
            casa?.Mostrar(m, a, b, gordo);
            BrujoUltima = t; BrujoApuesta = apuesta;
            hud?.BrujoCambio();
        }

        // Parado en la sala: te habla el que tenés del lado. La primera vez que cruzás el arco, el Gordo te recibe.
        void LadoTick()
        {
            if (!EnCasa || !casa || !casa.brujo || !casa.gordo || Sentado || Fundiendo) return;
            LadoBJ = Casa.LadoBJ(LadoBJ, player.transform.position, casa.brujo.transform.position, casa.gordo.transform.position);
            if (LadoBJ && !crupierSaludo) { crupierSaludo = true; casa.gordo.DecirDe("bj_entra", 0.3f); }
        }

        void BrujoTick(float dt)
        {
            if (BrujoRueda <= 0) return;
            BrujoRueda += dt;
            if (casa && casa.Rodando) return;
            BrujoRueda = 0; brujoMira = Casa.MiraResultado;
            // lo que quedó arriba en cada dado (sin sala, un sorteo común)
            int Cara(int i) => casa && casa.DadoNum(i) > 0 ? casa.DadoNum(i) : Random.Range(1, Brujo.Caras + 1);
            var t = Brujo.Resolver(S, pendModo, pendApuesta, Cara(0), Cara(1), Cara(2));
            BrujoUltima = t;
            sfx?.DadoCae(t.Gano ? (t.Modo == Modo.TodoONada ? Jugada.Critico : Jugada.Gana) : Jugada.Pierde);
            if (t.Gano && casa && casa.bandeja) fx?.Burst(casa.bandeja.position + Vector3.up * 0.12f, t.Modo == Modo.TodoONada ? 26 : 12, Fx.CoinColors, 2.4f);
            casa?.Quien(false)?.Decir(Brujo.Frase(t.Gano, S.brujo), 0.25f);
            hud?.BrujoCambio();
            S.Save();
        }

        // ---------- hallazgos (Hallazgos.cs, HallazgoVista.cs) ----------
        public HallazgoReloj RelojHallazgos { get; private set; }
        public Vector3 HallazgoPos { get; private set; }
        public bool NearHallazgo => !Abajo && RelojHallazgos.Actual != Hallazgo.Ninguno && Flat(player.transform.position - HallazgoPos) < Hallazgos.Alcance;
        static readonly Color[] CremaColors = { new Color32(0xa9, 0xcf, 0x68, 255), new Color32(0xc8, 0xe6, 0x8e, 255), new Color32(0x5a, 0x34, 0x20, 255) };

        void HallazgosTick(float dt)
        {
            var ev = RelojHallazgos.Tick(dt, Random.value);
            if (ev == HallazgoEvento.Aparece)
            {
                if (!PonerHallazgo(RelojHallazgos.Actual)) { RelojHallazgos.Descartar(Random.value); return; }   // sin plantas no hay dónde
                var p = HallazgoPos;
                hud?.Toast($"Apareció {(RelojHallazgos.Actual == Hallazgo.Barra ? "una barra Dubai" : "un copo de crema")} entre las plantas de {Razas.Nombres[hallazgoRaza]}.", 4.5f);
                sfx?.Justo();
            }
            else if (ev == HallazgoEvento.SeDerrite) hallazgoVista?.Ocultar();
            hallazgoVista?.Tick(dt, RelojHallazgos.Derretido, fx);
        }

        int hallazgoRaza;
        // Lo deja entre dos plantas de un corral comprado, en el piso.
        public bool PonerHallazgo(Hallazgo h)
        {
            if (field.plants.Count == 0) return false;
            var p = field.plants[Random.Range(0, field.plants.Count)];
            var mismas = new List<Vector2>();
            foreach (var q in field.plants) if (q.raza == p.raza) mismas.Add(new Vector2(q.root.position.x, q.root.position.z));
            var l = Hallazgos.Lugar(new Vector2(p.root.position.x, p.root.position.z), mismas);
            var r = new Vector3(l.x, GroundShape.Height(l.x, l.y), l.y);
            HallazgoPos = r; hallazgoRaza = p.raza;
            if (RelojHallazgos.Actual != h) RelojHallazgos.Forzar(h);
            hallazgoVista?.Mostrar(h, r);
            return true;
        }

        public void ComerHallazgo()
        {
            var h = RelojHallazgos.Comer(Random.value);
            if (h == Hallazgo.Ninguno) return;
            hallazgoVista?.Ocultar();
            fx?.Burst(HallazgoPos + Vector3.up * 0.25f, 14, CremaColors, 2.4f);
            sfx?.Gulp(0.2f); sfx?.Gold();
            hud?.Toast(h == Hallazgo.Barra ? $"Subidón Dubai: cosecha doble por {Hallazgos.DubaiDura:0} s." : $"Azúcar: corrés más rápido por {Hallazgos.AzucarDura:0} s.", 3.5f);
        }

        public void VenderHallazgo()
        {
            var h = RelojHallazgos.Actual;
            float v = RelojHallazgos.Vender(S, Random.value);
            if (v <= 0) return;
            hallazgoVista?.Ocultar();
            fx?.Burst(HallazgoPos + Vector3.up * 0.25f, 12, Fx.CoinColors, 2.6f);
            sfx?.Cash(4);
            hud?.FloatText(HallazgoPos + Vector3.up * 0.6f, "+" + Economy.Money(v), new Color(1f, 0.85f, 0.3f));
            hud?.Toast($"El Gordo te compra {(h == Hallazgo.Barra ? "la barra" : "el copo")} por {Economy.Money(v)}.", 3);
            S.Save();
        }

        // ---------- fumar (Fumar.cs, Pegue.cs) ----------
        Fumada fumada; int pegueRaza = -1; float pegueT, pegueEdad, exhala, exhalaK;
        public Fumada FumadaActual => fumada;
        public int PegueRaza => pegueT > 0 ? pegueRaza : -1;
        public float PegueRestante => pegueT;
        public float PegueIntensidad => Fumar.Intensidad(pegueEdad, pegueT);

        // Saca el último cogollo que entró al tanque: fumás lo último que cosechaste.
        int TakeLast()
        {
            if (tank.Count == 0) return 0;
            int raza = tank[tank.Count - 1]; tank.RemoveAt(tank.Count - 1);
            return raza;
        }

        // G: con el porro en la mano es una pitada; sin porro y con el pegue encima lo corta; si no, te armás uno.
        public void FumarTecla()
        {
            if (ConFajo || Agarrado) return;
            if (!Opciones.Actual.fumar) return;   // apagado en las opciones: la G no hace nada
            if (fumada != null) { if (fumada.Pitar()) sfx?.Llevar(); return; }
            if (pegueT > Fumar.Fundido) { pegueT = Fumar.Fundido; return; }
            if (!Fumar.Puede(S, out string porQue)) { hud?.Toast(porQue, 3.5f); return; }
            S.bag--; Humedad.Acotar(S);
            int raza = TakeLast();
            fumada = new Fumada(raza, S.smoked == 0);
            ClearTargets(); prog = 0;
        }

        // Clic (o F/Q) con el porro quieto en la mano: tirás la colilla y volvés a trabajar.
        public void TirarPorro() { if (fumada != null && fumada.Tirar()) sfx?.Llevar(); }

        // Para las capturas automáticas: arranca una fumada sin pedir papel ni cogollo.
        public void FumarYa(int raza, bool primera) { fumada = new Fumada(raza, primera); }
        public void PegueYa(int raza, float restante) { pegueRaza = raza; pegueT = restante; pegueEdad = restante > 0 ? Fumar.Fundido * 2 : 0; }

        void FumarTick(float dt, Vector3 camPos, Vector3 fwd, Transform cam)
        {
            if (Fumar.TocaPapel(S, NearShop)) { S.papel = 1; hud?.Toast("El Gordo te tiró un papel de armar. Apretá G para armarte uno.", 8); }
            Vector3 boca = camPos + fwd * 0.16f - cam.up * 0.09f;
            // en tercera persona fuma el cuerpo: el humo sale de su boca, para donde mira
            var cu = EnTercera && cuerpo && cuerpo.Visible ? cuerpo : null;
            if (cu) { boca = cu.BocaPos; fwd = cu.Cara; }
            if (fx) fx.grande = cu ? Fx.DeLejos : 1f;
            if (fumada != null)
            {
                var f = fumada;
                var e = f.Tick(dt);
                Vector3 tip = cu ? cu.PorroPuntaPos : viewModel && viewModel.porroPunta ? viewModel.PorroPuntaPos : camPos + fwd * 0.4f;
                if ((e & Fumada.Evento.Saca) != 0) sfx?.Llevar();
                if ((e & Fumada.Evento.Llama) != 0) sfx?.Encendedor();
                if (f.Llama && viewModel) fx?.Llama(cu ? cu.LlamaPos : viewModel.LlamaPos, dt);
                if ((e & Fumada.Evento.Prende) != 0) { sfx?.Prender(); fx?.Chispas(tip, 7); PistaConvite(); }
                if ((e & Fumada.Evento.Inhala) != 0) sfx?.Pitada();
                if (f.ConPorro && f.Encendido && f.Boca < 0.85f) fx?.Humo(tip, dt, 0.35f + 0.9f * f.Brasa);
                if ((e & Fumada.Evento.Pega) != 0) Pega(f, boca, fwd);
                if ((e & Fumada.Evento.Anillo) != 0)
                {
                    fx?.Anillo(boca + fwd * 0.06f, (fwd + Vector3.up * 0.06f).normalized, cu ? Vector3.Cross(Vector3.up, fwd).normalized : cam.right, cu ? Vector3.up : cam.up);
                    sfx?.Anillo();
                }
                if ((e & Fumada.Evento.Suelta) != 0)
                {
                    Vector3 vuela = fwd * 1.5f + (cu ? cu.transform.right : cam.right) * 0.5f + Vector3.up * 1.5f;
                    var suyo = player ? player.GetComponent<Collider>() : null;
                    if (cu) cu.SoltarColilla(vuela, Random.onUnitSphere * 14f, f.Largo, fx, suyo);
                    else viewModel?.SoltarColilla(vuela, Random.onUnitSphere * 14f, f.Largo, fx, suyo);
                    sfx?.Tirar();
                }
                e |= ConviteTick(f, e);          // Game.Convite.cs
                if ((e & Fumada.Evento.Termina) != 0) fumada = null;
            }
            if (exhala > 0) { exhala -= dt; fx?.Exhalar(boca, fwd, dt, exhalaK * Mathf.Clamp01(exhala / 0.35f)); }
            pegueT = Mathf.Max(0, pegueT - dt); pegueEdad += dt;
            int r = Razas.Efecto(PegueRaza);   // las de cueva pegan como la de arriba que les toca
            float k = PegueIntensidad;
            // Cof Cof Frutilla: la tos vuelve sola mientras dura
            if (r == 3 && fumada == null && k > 0.5f && Random.value < dt * 0.22f) Toser(0.5f, boca, fwd);
            if (pegue)
            {
                pegue.Aplicar(r, k, S.time);
                player.fovExtra = pegue.Fov - 3.5f * (fumada?.Inhalando ?? 0); player.roll = pegue.Roll;
                if (sfx) sfx.voz = 1 + pegue.VozAguda;
            }
        }

        void Toser(float fuerza, Vector3 boca, Vector3 fwd)
        {
            sfx?.Tos(fuerza);
            player.shake = Mathf.Max(player.shake, fuerza * 1.6f);
            fx?.Bocanada(boca, fwd, Mathf.RoundToInt(10 + 20 * fuerza), 0.5f + 0.5f * fuerza);
        }

        // Cada pitada pega: la primera arranca el pegue (con nota de cata la primera vez de la raza), las otras lo renuevan.
        void Pega(Fumada f, Vector3 boca, Vector3 fwd)
        {
            int n = f.pitadas;
            if (f.Tose(n)) Toser(f.primera && n == 1 ? 1f : 0.7f, boca, fwd);
            else { exhala = 0.85f; exhalaK = n == Fumada.Pitadas ? 1f : 0.7f; sfx?.Largar(); }
            if (pegueRaza != f.raza || pegueT <= 0) pegueEdad = 0;
            pegueRaza = f.raza; pegueT = Fumar.Duracion;
            if (n != 1) return;
            S.smoked++;
            if (f.primera) hud?.Toast("Cof, cof. La primera siempre pega así.", 4);
            var P = Fumar.Pegues[f.raza];
            if (Fumar.PrimeraDe(S, f.raza)) hud?.Toast($"Nota de cata · {Razas.Nombres[f.raza]}: «{P.Nota}»", 7);
            else if (!f.primera) hud?.Toast(P.Nombre, 3);
            Fumar.Probada(S, f.raza);
            S.Save();
        }

        int TakeFromTank()
        {
            if (tank.Count == 0) return 0;
            int i = Random.Range(0, tank.Count), raza = tank[i];
            tank[i] = tank[tank.Count - 1]; tank.RemoveAt(tank.Count - 1);
            return raza;
        }

        void Start()
        {
            player.Despega += () => sfx?.Resorte();
            player.Aterriza += () => { sfx?.Caida(); S.saltos++; };
            field.Sync(S, false); corrales?.Sync(S, false); cuadrilla?.Sync(this, false); tolvaFondo?.Sync(S, false); aspiRota?.Sync(S, false); riego?.Sync(S, false);
            cano?.Sync(S, false, HopClub); dron?.Sync(S, false, DronSale); deuda?.Sync(S, false); autoGomera?.Sync(S);
            cueva?.Sync(Mc, Cueva.Abierta(S), 0);
            ArmarNivel1();
            ArmarPorroEl();    // Game.Convite.cs
            ArmarCorrida();    // Game.Billetazo.cs
            hud?.Bind(this);
            ojoParado = player.eyeHeight;
            foreach (var c in player.cam.GetComponentsInChildren<Camera>(true)) if (c != player.cam) camMano = c;
            if (casa) casa.Bote += k => sfx?.DadoBote(k);
            if (casa && casa.bj) { casa.bj.CartaSale += () => sfx?.Carta(1); casa.bj.FichasCaen += n => sfx?.Ficha(n); }
            MovilStart();
            BoteStart();       // Game.Bote.cs
            SetPaused(true);
        }

        public void SetPaused(bool p) { ui.Set(UiPanel.Pausa, p); ApplyUi(); }
        // El mostrador del Gordo. Los demás locales (Pueblo.cs) usan el mismo panel con lo suyo.
        public void OpenShop(bool open) { if (open) AbrirLocal(Local.Club); else { ui.Set(UiPanel.Mostrador, false); ApplyUi(); } }
        public void AbrirLocal(Local l)
        {
            if (l == Local.Ninguno) return;
            hud?.SetTab(Tienda.Primera(l));
            ui.Set(UiPanel.Mostrador, true); ApplyUi();
        }
        public Local LocalAbierto => ShopOpen && !EnTablero && hud ? Tienda.LocalDe(hud.Tab) : Local.Ninguno;
        // Opciones se abre arriba de la pausa (o del inicio): Esc vuelve a la pausa.
        public bool OpcionesOpen => ui.IsOpen(UiPanel.Opciones);
        public void OpenOpciones(bool open) { ui.Set(UiPanel.Opciones, open); ApplyUi(); }
        public void Escape()
        {
            if (CierraLibreta()) return;
            // en mitad de una mano de blackjack no te podés levantar: Esc pausa
            if (ui.Top == UiPanel.Blackjack && Bj.EnMano) ui.Open(UiPanel.Pausa);
            else { if (ui.Top == UiPanel.Blackjack) BjArmada = 0; ui.Escape(); }
            ApplyUi();
        }
        // La pantalla de raza nueva se abre sola al comprar un corral y se cierra con Seguir, Enter, E o Esc.
        int nuevaRaza = -1;
        public bool NuevaRazaOpen => ui.IsOpen(UiPanel.NuevaRaza);
        public void ShowNuevaRaza(int c) { nuevaRaza = c; ui.Open(UiPanel.NuevaRaza); ApplyUi(); }
        public void CloseNuevaRaza() { ui.Close(UiPanel.NuevaRaza); ApplyUi(); }
        // La cuadrilla (Tab): suelta el mouse sobre el HUD para cliquear a los empleados; el juego sigue corriendo.
        public bool CuadrillaOpen => ui.IsOpen(UiPanel.Cuadrilla);
        public void ToggleCuadrilla() { ui.Toggle(UiPanel.Cuadrilla); ApplyUi(); }
        public bool MejorarEmpleado(int i)
        {
            if (!Peones.MejorarRitmo(S, i)) return false;
            sfx?.Buy(); S.Save();
            return true;
        }
        // Lo deja en un solo corral, o libre con -1.
        public bool AsignarEmpleado(int i, int corral)
        {
            if (!Peones.Asignar(S, i, corral)) return false;
            S.Save();
            return true;
        }
        // Marca o desmarca un corral de su zona (Peones.Alternar).
        public bool AlternarZona(int i, int corral)
        {
            if (!Peones.Alternar(S, i, corral)) return false;
            S.Save();
            return true;
        }

        // Un solo lugar que deja cursor, movimiento, sonido y HUD de acuerdo con los paneles abiertos.
        void ApplyUi()
        {
            Cursor.lockState = ui.Any ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = ui.Any;
            player.inputBlocked = ui.Any || Durmiendo || Agarrado;
            hud?.ShowPause(Paused);
            hud?.ShowOpciones(OpcionesOpen);
            hud?.ShowHud(ui.HudVisible);
            hud?.ShowCuadrilla(CuadrillaOpen);
            if (!ShopOpen) EnTablero = false;
            hud?.ShowShop(ShopOpen);
            hud?.ShowAdmin(AdminOpen);
            hud?.ShowNuevaRaza(NuevaRazaOpen ? nuevaRaza : -1);
            if (corrales) corrales.espera = NuevaRazaOpen;   // el portón se abre cuando ya se lo puede ver
            hud?.ShowBrujo(BrujoOpen);
            hud?.ShowBlackjack(BjOpen);
            player.eyeHeight = Sentado ? Casa.OjoSentado : ojoParado;
            if (camMano) camMano.enabled = !Sentado && !ShopOpen && !Paused && !EnTercera && !ManosAlManubrio;
            if (Paused) sfx?.SetVacuum(false, 0);
        }

        public bool NearShop => CercaDelClub && GordoAtiende;      // si salió a correrte no atiende nadie (Game.Billetazo.cs)
        // El local del pueblo con el mostrador al alcance (el club va aparte, con NearShop).
        public Local NearLocal => Abajo ? Local.Ninguno : Pueblo.Cerca(Plano(player.transform.position));
        // Corral cuyo cartel está al alcance, o -1.
        public int NearCartel
        {
            get
            {
                if (Abajo) return -1;
                var pp = player.transform.position;
                var mira = new Vector2(Mathf.Sin(player.yaw), Mathf.Cos(player.yaw));
                return Corrales.CartelMirado(new Vector2(pp.x, pp.z), mira, 2.2f);
            }
        }
        bool NearHop => !Abajo && DistTolva < 3.6f;
        public Vector3 CanillaPos => riego ? riego.CanillaPos : new Vector3(Riego.Canilla.x, 0, Riego.Canilla.y);
        public bool NearCanilla => !Abajo && Riego.CercaCanilla(S, player.transform.position, CanillaPos);
        public float DistTolva => Flat(player.transform.position - Hop);
        public bool NearTolvaRota => !Abajo && Tolvas.FrenteARota(S, player.transform.position, HopFondo);
        // Al lado del banco de la aspiradora rota; si el mostrador también queda al alcance, gana el más cercano.
        public bool NearAspiRota
        {
            get
            {
                var pp = player.transform.position; var b = Banco;
                if (Abajo || !AspiRota.Cerca(S, pp, b) || NearPuertaCasa) return false;
                return AspiRota.GanaAlMostrador(Flat(pp - b), shopSpot ? Flat(pp - shopSpot.position) : float.MaxValue, 2.6f);
            }
        }
        static float Flat(Vector3 d) => Mathf.Sqrt(d.x * d.x + d.z * d.z);
        static Vector2 Plano(Vector3 d) => new Vector2(d.x, d.z);
        Vector2 Mira => new Vector2(Mathf.Sin(player.yaw), Mathf.Cos(player.yaw));

        void Update()
        {
            var kb = Keyboard.current; var mouse = Mouse.current;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            if (EnBote && !ui.Any) { if (kb != null) BoteTeclas(kb); }   // Game.Bote.cs
            else if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame) Escape();
                if (kb.f1Key.wasPressedThisFrame) ToggleAdmin();
                if (NuevaRazaOpen && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)) CloseNuevaRaza();
                else if (kb.eKey.wasPressedThisFrame && !Paused)
                {
                    if (Agarrado || CierraLibreta()) { }
                    else if (ShopOpen) { if (EnTablero) OpenTablero(false); else OpenShop(false); }
                    else if (BrujoOpen) Levantarse();
                    else if (BjOpen) LevantarseBJ();
                    else if (TeclaECueva()) { }   // línea cueva: la vagoneta y las geodas (Game.Galeria.cs)
                    else if (Montado) { }
                    else if (ConvidarE()) { }     // pasarle el porro a un empleado (Game.Convite.cs)
                    else if (MovilE()) { }
                    else if (EnCueva) { if (NearMontacargas) SubirDeLaCueva(); else if (EnHongos) HongosE(); else if (NearTablero) OpenTablero(true); else if (NearCama) Dormir(); }
                    else if (EnCasa) { if (NearSalida) SalirCasa(); else if (NearSilla) Sentarse(); else if (NearSillaBJ) SentarseBJ(); }
                    else if (NearTrampilla) Trampilla();
                    else if (NearPuertaCasa) EntrarCasa();
                    else if (NearHallazgo) ComerHallazgo();
                    else if (NearRadio) RadioE();   // la radio del mostrador (Game.Radio.cs): gana solo si la mirás
                    else if (NearAspiRota) Buy(AspiRota.Item);
                    else if (NearCanilla) Buy(Riego.Item);
                    else if (NearShop) OpenShop(true);
                    else if (NearLocal != Local.Ninguno) AbrirLocal(NearLocal);
                    else if (NearCartel >= 0) { var k = Economy.OfertaCartel(S, NearCartel); if (k != null) Buy(k); }
                    else if (NearTolvaRota) Buy(Tolvas.Item);
                }
                if (kb.mKey.wasPressedThisFrame)
                {
                    bool callar = sfx ? !sfx.muted : !(musica && musica.muted);
                    if (sfx) sfx.muted = callar;
                    if (musica) musica.muted = callar;
                }
                if (kb.nKey.wasPressedThisFrame && musica) RadioE();
                if ((kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) && ui.Top == UiPanel.Mostrador) hud?.ComprarElegido();
                if (kb.tabKey.wasPressedThisFrame && ui.Top == UiPanel.Mostrador) hud?.NextTab(kb.shiftKey.isPressed);
                else if (kb.tabKey.wasPressedThisFrame && (ui.Top == UiPanel.Cuadrilla || (!ui.Any && cuadrilla && cuadrilla.Contratados > 0))) ToggleCuadrilla();
                if (BrujoOpen && ui.Top == UiPanel.Brujo)
                {
                    if (kb.digit1Key.wasPressedThisFrame) ElegirModo(Modo.Normal);
                    if (kb.digit2Key.wasPressedThisFrame) ElegirModo(Modo.Ventaja);
                    if (kb.digit3Key.wasPressedThisFrame) ElegirModo(Modo.Desventaja);
                    if (kb.digit4Key.wasPressedThisFrame) ElegirModo(Modo.TodoONada);
                    if (kb.spaceKey.wasPressedThisFrame && BrujoApuesta > 0) BrujoTirar(BrujoApuesta);
                    if (kb.tabKey.wasPressedThisFrame) BrujoVistaArriba(!BrujoArriba);
                }
                if (BjOpen && ui.Top == UiPanel.Blackjack) BjTeclas(kb);
                if (kb.gKey.wasPressedThisFrame && !ui.Any) FumarTecla();
                if (kb.tKey.wasPressedThisFrame && !ui.Any && !Paused) SaltearTutorial();
                if (kb.cKey.wasPressedThisFrame && !ui.Any && !Paused && !EnCueva) LlamarCuadrilla();   // C: la cuadrilla viene a tu corral (Game.Chacra.cs)
                if (kb.rKey.wasPressedThisFrame && !ui.Any && EnCueva && !Paused && NearMontacargas) MandarCarga();
                if (kb.hKey.wasPressedThisFrame && !ui.Any && !Paused) OtraParada();   // H: la otra parada del montacargas (Game.Hongos.cs)
                if (kb.rKey.wasPressedThisFrame && !ui.Any && !Abajo && !Paused)
                {
                    if (NearHallazgo) VenderHallazgo();
                    else if (NearRadio) RadioR();
                    else if (NearCartel >= 0) { var k = Riego.OfertaCartel(S, NearCartel); if (k != null && !Buy(k) && CanBuy(k, out float c, out _)) hud?.Toast($"Te faltan {Economy.Money(c - S.money)} para el aspersor.", 2.5f); }
                }
                if (!ui.Any && !Abajo && !Paused && ManosVacias && Extras.Alguna(S))
                {
                    if (kb.digit1Key.wasPressedThisFrame) Sacar(Extra.Nada);
                    else if (kb.digit2Key.wasPressedThisFrame) Sacar(Extra.Manguera);
                    else if (kb.digit3Key.wasPressedThisFrame) Sacar(Extra.Gomera);
                }
                if (fumada != null && fumada.EnLaMano && !ui.Any && (kb.fKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame)) TirarPorro();
            }
            if (Paused) { regando = false; sfx?.SetAgua(false); if (EnBote) BoteTick(dt, true); hud?.Tick(dt); return; }
#if UNITY_WEBGL && !UNITY_EDITOR
            // En el navegador, Esc suelta el mouse y no le llega al juego: si se suelta jugando, es pausa.
            if (!ui.Any)
            {
                if (Cursor.lockState == CursorLockMode.Locked) lockVisto = true;
                else if (lockVisto) { lockVisto = false; SetPaused(true); hud?.Tick(dt); return; }
            }
            else lockVisto = false;
#endif
            if (EnBote)
            {
                FundidoTick(dt);
                if (!ui.Any && Cursor.lockState != CursorLockMode.Locked && mouse != null && mouse.leftButton.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
                if (EnBote) BoteTick(dt, false);
                hud?.Tick(dt); return;
            }
            TimbaTick(dt);
            LadoTick();
            BjTick(dt);
            BrujoTick(dt);
            FundidoTick(dt);
            SuenoTick(dt);
            if (!ui.Any && Cursor.lockState != CursorLockMode.Locked && mouse != null && mouse.leftButton.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; return; }
            if (fumada != null && fumada.EnLaMano && !ui.Any && mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) TirarPorro();
            ruedaCd -= dt;
            if (!ui.Any && !Abajo && ManosVacias && Extras.Alguna(S) && mouse != null)
            {
                float rueda = mouse.scroll.ReadValue().y;
                if (ruedaCd <= 0 && Mathf.Abs(rueda) > 0.1f) { Sacar(Extras.Siguiente(S, Saco, rueda > 0)); ruedaCd = 0.25f; }
                if (Saco != Extra.Nada && mouse.rightButton.wasPressedThisFrame) { Sacar(Extra.Nada); trabaDerecho = true; }
            }
            if (trabaDerecho && (mouse == null || !mouse.rightButton.isPressed) && (kb == null || !kb.qKey.isPressed)) trabaDerecho = false;

            S.time += dt;
            player.resorte = S.Has(Salto.Item);
            HallazgosTick(dt);
            ArribaTick(dt);
            LocalTick(dt);     // Game.Tienda.cs: la cámara mira el local abierto
            CorridaTick(dt);   // Game.Billetazo.cs: el fajo en la mano y el Gordo que te corre
            CuevaTick(dt);
            HongosTick(dt);
            GaleriaTick(dt);   // línea cueva (Game.Galeria.cs)
            CuevaGuardar();    // línea cueva: el cultivo y la carga van siempre al día en la partida (Game.Hongos.cs)
            RanchoTick(); Rancho.Tick(S, dt);
            Humedad.Tick(S, dt);   // el medidor de cada grupo de macetas corre aunque estés arriba
            MovilTick(dt);
            player.Tick(dt, Economy.Speed(S.Lv("zap")) * RelojHallazgos.VelMult);
            var cam = player.Mira;
            Vector3 camPos = cam.position, fwd = cam.forward;
            var T = Tool;

            FumarTick(dt, camPos, fwd, cam);
            viewModel?.Tick(dt, this);
            nozzleWorld = viewModel && viewModel.NozzleTip ? viewModel.NozzleTip.position : cam.TransformPoint(new Vector3(0.16f, -0.3f, 0.42f));

            field.Tick(dt, S, player.transform.position, targets, candidate, pegue ? pegue.Danza : 0);
            EsporasTick(dt);
            cuadrilla?.Tick(dt);
            PorroDelPeon(dt);  // Game.Convite.cs: el porro en la mano del empleado
            CotorrasTick(dt);
            if (GordoAtiende) EncargosTick(dt);   // mientras te corre no pide nada, ni le corre el reloj a lo que pidió
            DeudaTick(dt);
            MetasTick();   // Game.Metas.cs
            cano?.Tick(dt, fx, n => { if (pistaccio) pistaccio.Traga(n, false); sfx?.CanoLlega(Flat(player.transform.position - HopClub)); });
            dron?.Tick(dt, this);
            sfx?.SetDron(dron && dron.Volando && !Abajo ? Flat(player.transform.position - dron.Pos) : -1, dron && dron.Piloto != null && dron.Piloto.Cargado);

            // ---------- cosechar ----------
            var R = Economy.GetReach(S);
            bool puedeCosechar = !ui.Any && Cosecha_ && ManosLibres && ManosVacias;
            bool tocaCosechar = Gatillo(ref gatilloCampo, mouse, kb, puedeCosechar);   // línea hud: mantener o alternar (Game.Hud.cs)
            bool apreta = puedeCosechar && (forzarAspirar || forzarRiego || forzarGomera || tocaCosechar);
            bool inputSuck = apreta && Saco == Extra.Nada;
            sucking = inputSuck;
            RiegoTick(dt, apreta && ConManguera && !EnCueva, camPos, fwd, cam);
            GomeraTick(dt, apreta && ConGomera && !EnCueva, cam);
            full = S.bag >= Economy.Capacity(S);
            warnT -= dt; candidate = null;

            if (!inputSuck && wasSuck && T != ToolKind.Mano && S.Has("justo") && targets.Count > 0 && prog >= Economy.Justo && prog < 1) DoCut(true);
            if (inputSuck && full)
            {
                ClearTargets(); prog = 0;
                if (warnT <= 0) { sfx?.Thud(); warnT = 1.2f; viewModel?.TankFlash(); hud?.Toast($"{Economy.BagName(T)} lleno. Andá a vender: tirale a Pistaccio.", 2.5f); }
            }
            else if (inputSuck)
            {
                bool invalid = targets.Count == 0;
                for (int i = 0; i < targets.Count && !invalid; i++)
                {
                    var p = targets[i];
                    if (p.g < 1 || !ReferenceEquals(p.res, "P")) invalid = true;
                    else if ((i == 0 || T == ToolKind.Aspiradora) && Bad(p, R, camPos, fwd)) invalid = true;
                }
                if (invalid) { ClearTargets(); prog = 0; PickTargets(R, camPos, fwd); }
                if (targets.Count > 0)
                {
                    prog += dt / Economy.CutTime(S);
                    foreach (var p in targets) { p.tug = Mathf.Max(p.tug, 0.25f + prog * 0.75f); p.sx = player.transform.position.x; p.sz = player.transform.position.z; }
                    if (prog >= 1) DoCut(false);
                }
                if (T == ToolKind.Aspiradora) fx?.SuckStreaks(dt, camPos, cam.rotation, R, nozzleWorld);
            }
            else
            {
                ClearTargets(); prog = 0;
                float ba = R.Cone; Plant best = null;
                foreach (var p in Cosechables)
                    if (p.g >= 1 && p.res == null) { var (a, d) = PlantAng(p, camPos, fwd); if (d < R.R && a < ba) { ba = a; best = p; } }
                candidate = best;
            }
            wasSuck = inputSuck;
            sfx?.SetVacuum(inputSuck && !full && T == ToolKind.Aspiradora, targets.Count > 0 ? prog : 0);

            // ---------- disparar ----------
            shotCd -= dt;
            bool shoot = !ui.Any && Cosecha_ && ManosVacias && Saco == Extra.Nada && !trabaDerecho && (forzarTiro || (mouse != null && mouse.rightButton.isPressed) || (kb != null && kb.qKey.isPressed));
            bool nh = EnCueva ? JaulaToma && Flat(player.transform.position - JaulaBoca) < 3.6f : NearHop;
            // al lado del pistaccio con el acoplado, el clic lo vuelca: el tanque sale solo si la boca queda a tiro
            if (shoot && S.bag > 0 && shotCd <= 0 && (nh || !PuedeVolcar && !volcado.Activo))
            {
                // venta por mayor: cada tiro lleva un paquete entero (o lo que quede en el tanque)
                // ne: los de la raza del encargo que corre (abajo, el pedido del pizarrón; los con moho no cuentan)
                int n = Mathf.Min(Economy.Junta(S), S.bag), ng = 0, na = 0, nm = 0, raza = 0, er = EnCueva ? Rancho.Raza(S) : Encargos.Raza(S), ne = 0; float valor = 0;
                for (int k = 0; k < n; k++)
                {
                    float v1 = SacarUno(out int rz, out bool g1, out bool a1, out bool m1);   // Game.Acoplado.cs
                    if (g1) ng++;
                    if (a1) na++;
                    if (m1) nm++;
                    if (rz > raza) raza = rz;
                    if (rz == er && !m1) ne++;
                    valor += v1;
                }
                bool gold = ng > 0;
                shotCd = Tiro.Proximo(shotCd, nh ? (T == ToolKind.Aspiradora ? 1 / 30f : 1 / 16f) : (T == ToolKind.Aspiradora ? 1 / 7f : 1 / 5f), dt);
                Vector3 v;
                if (nh)
                {
                    const float tt = 0.42f; var h = EnCueva ? JaulaBoca : Hop;
                    v = new Vector3((h.x - nozzleWorld.x) / tt, (h.y - 0.05f - nozzleWorld.y) / tt + 6 * tt, (h.z - nozzleWorld.z) / tt) + new Vector3(Random.Range(-0.3f, 0.3f), 0, Random.Range(-0.3f, 0.3f));
                }
                else v = fwd * (T == ToolKind.Aspiradora ? 15 : 8) + Vector3.up * 1.6f + player.velocity;
                var sb = Spawn(nozzleWorld, v, gold, 0, 0.5f, false, raza);
                sb.n = n; sb.ng = ng; sb.valor = valor; sb.mio = true; sb.boca = true; sb.ne = ne; sb.er = er; sb.aco = nh && !EnCueva && HopEsAcoplado;
                sb.na = na; if (na > 0) Arcoiris(sb);
                sb.nm = nm; if (!gold && nm * 2 > n) Mohoso(sb);   // más de la mitad con moho: el paquete se ve mohoso
                if (n > 1 && sb.t) Vestir(sb, n, 1 + 0.45f * Mathf.Log(n, 5));   // el paquete se ve más grande
                if (sb.t) sb.t.localScale = sb.esc * Tiro.Salida(0);               // asoma chico de la boquilla
                fx?.Soplido(nozzleWorld, v.normalized, 0.6f + 0.6f * Tiro.Fuerza(n));
                viewModel?.Kick(0.7f + 0.5f * Tiro.Fuerza(n)); sfx?.Shot();
            }

            // ---------- cogollos sueltos ----------
            bool jaulaToma = JaulaToma;
            Vector3 hopClub = HopClub, hopFondo = HopFondo; bool dosTolvas = Tolvas.Arreglada(S);
            Vector3 pies = player.transform.position;
            for (int i = 0; i < loose.Count; i++)
            {
                var b = loose[i];
                if (b.trago >= 0)
                {
                    // la tolva se lo traga: se achica y baja a la garganta (ya se cobró al entrar)
                    b.trago += dt;
                    b.p = Vector3.Lerp(b.tp0, b.tboca + Vector3.down * Tiro.TragoHondo, Tiro.TragoAvance(b.trago));
                    b.q = b.q * Quaternion.Euler(b.w * dt * Mathf.Rad2Deg);
                    if (b.t) { b.t.SetPositionAndRotation(b.p, b.q); b.t.localScale = b.esc * Tiro.TragoEscala(b.trago); }
                    if (Tiro.TragoListo(b.trago)) b.dead = true;
                    continue;
                }
                if (b.dron)
                {
                    // colgado del gancho: el dron lo mueve (DronVista); acá solo se dibuja
                    b.q = b.q * Quaternion.Euler(b.w * 0.15f * dt * Mathf.Rad2Deg);
                    if (b.t) b.t.SetPositionAndRotation(b.p, b.q);
                    continue;
                }
                b.quieto = b.rest ? b.quieto + dt : 0;
                b.age += dt; b.pull = Mathf.Max(0, b.pull - dt); b.shot = Mathf.Max(0, b.shot - dt);
                bool att = false;
                // lo cortado que no llegó a tiempo entra igual (Agarre.cs): ningún cogollo cortado queda en el piso
                if (Agarre.Vence(b.grab, b.age) && Entrar(b)) continue;
                if (b.shot <= 0 && (b.grab || (inputSuck && S.bag < Economy.Capacity(S))))
                {
                    Vector3 dv = b.p - nozzleWorld; float d = dv.magnitude;
                    Vector3 ap = b.p - pies;
                    float dPies = Mathf.Abs(ap.y) < 1.6f ? new Vector2(ap.x, ap.z).magnitude : 99f;
                    if (Agarre.Atrae(b.grab, inputSuck, true, d, dPies, b.grab ? 0 : Angle(b.p, camPos, fwd), R.R, R.Cone, b.pull))
                    {
                        att = true; b.rest = false;
                        dv *= -1f / Mathf.Max(d, 1e-4f);
                        b.v += dv * (55 + 20 / (d + 0.3f)) * dt;
                        b.v *= Mathf.Exp(-3.5f * dt);
                        if (d < Agarre.Boca && Entrar(b)) continue;
                    }
                }
                bool remate = b.curri && !b.erra && !b.rest;   // un tiro de un empleado que va derecho al aro
                int bocaC = -1;
                bool abajo = cueva && cueva.Abajo(b.p);
                if (b.aco && !HayAcoplado) b.aco = false;
                var hop = abajo ? JaulaBoca : b.aco ? AcoBoca : b.boca ? HopPara(b.p, out bocaC) : dosTolvas && Flat(b.p - hopFondo) < Flat(b.p - hopClub) ? hopFondo : hopClub;
                if (abajo) bocaC = -2;
                bool toma = !abajo || jaulaToma;   // abajo, la jaula agarra solo si está abajo, sin viajar y con lugar
                Vector3 antes = b.p;
                if (!att && !b.rest)
                {
                    b.v.y -= 12 * dt;
                    b.v += b.acc * dt;
                    Vector3 th = new Vector3(hop.x, hop.y - 0.5f, hop.z) - b.p; float dh = th.magnitude;
                    if (!remate && toma && dh < 2.4f && b.pull <= 0) { th.y *= 0.3f; b.v += th.normalized * 14 * dt; }
                }
                if (!b.rest)
                {
                    b.p += b.v * dt; b.q = b.q * Quaternion.Euler(b.w * dt * Mathf.Rad2Deg);
                    if (b.bamb > 0) { float t0 = b.vt; b.vt += dt; b.p += b.eje * (Peones.Bamboleo(b.vt, b.vuelo, b.bamb) - Peones.Bamboleo(t0, b.vuelo, b.bamb)); }
                }
                // viene volando hacia una boca: el pistaccio la abre
                if (!att && !b.rest && !abajo && !b.aco && Flat(b.p - hop) < Comilon.Viene && Vector3.Dot(b.v, hop - b.p) > 0) { var pv = PistaDe(hop, bocaC); if (pv) pv.viene = Time.time; }
                // el embudo de la tolva (Tiro.cs): lo tuyo (y lo que suelta el dron) que pasa por arriba de la boca cae adentro
                if (!att && !b.rest && !remate && !b.erra && !abajo && bocaC < 0 && toma && b.trago < 0 && b.pull <= 0 && Tiro.Embudo(antes, b.p, hop, out var enEmbudo))
                {
                    b.p = enEmbudo; b.v = Tiro.EmbudoVel(enEmbudo, b.v, hop); b.acc = Vector3.zero; b.bamb = 0;
                }
                // a pocos cuadros por segundo saltaba por encima de la boca: vale si pasó por ella en el cuadro
                if (att && Agarre.Entra(antes, b.p, nozzleWorld) && Entrar(b)) continue;
                // venta en la tolva (los tiros rápidos de los empleados cuentan si cruzaron la boca entre un cuadro y otro)
                if (!b.dead && toma && abajo && Flat(b.p - hop) < 0.8f && b.p.y < hop.y + 0.3f && b.p.y > hop.y - 0.7f)
                {
                    // abajo: entra a la jaula del montacargas, se cobra cuando la carga llega arriba
                    b.trago = 0; b.tp0 = b.p; b.tboca = hop; b.grab = false;
                    float val = b.valor > 0 ? b.valor : Humedad.Valor(S, b.raza, b.gold, b.moho, b.arco);
                    Carga.Cargar(S, b.n, val); jaulaToma = JaulaToma;
                    if (b.mio) PedidoEntrega(b.er, b.ne, hop);
                    else if (b.peon < 0 && !b.moho && b.nm == 0) PedidoEntrega(b.raza, b.n, hop);
                    sfx?.Chupon(Tiro.Fuerza(b.n));
                    hud?.FloatText(hop + Vector3.up * 0.6f, $"{Carga.N}/{Macetas.Cap(S)}", new Color(1f, 0.86f, 0.5f));
                    if (Carga.Lleno(S)) hud?.Toast("La jaula está llena. R para mandarla arriba.", 3);
                }
                else if (!b.dead && !abajo && (remate ? Peones.Entra(antes, b.p, hop + Vector3.down * 0.05f, 0.75f)
                                       : Flat(b.p - hop) < 0.66f && b.p.y < hop.y + 0.12f && b.p.y > hop.y - 0.7f))
                {
                    b.trago = 0; b.tp0 = b.p; b.tboca = hop; b.grab = false;
                    if (b.aco) AcopladoEntra(b); else CobrarTiro(b, hop, bocaC);   // en el acoplado se cobra recién al volcarlo
                }
                // piso
                float floor = (abajo ? cueva.PisoEn(b.p.x, b.p.z) : GroundShape.Height(b.p.x, b.p.z)) + b.radio;
                if (b.p.y < floor)
                {
                    if (b.erra) { b.erra = false; sfx?.Ladrillo(); }
                    b.acc = Vector3.zero; b.bamb = 0;
                    b.p.y = floor; if (b.v.y < 0) b.v.y *= -0.35f; b.v.x *= 0.75f; b.v.z *= 0.75f; b.w *= 0.6f;
                    if (Mathf.Abs(b.v.y) < 0.6f && new Vector2(b.v.x, b.v.z).magnitude < 0.3f) { b.rest = true; b.v = Vector3.zero; }
                }
                if (!remate && !att) CollideBud(b, antes);   // lo que viene a la mano no rebota contra el club
                // el borde del mapa (Bloqueos.Cerco): lo que se pasa de largo rebota y queda donde se puede juntar
                if (!att && !abajo && Bloqueos.Cerco(GroundShape.BudLim, antes, ref b.p, ref b.v, out float golpe))
                {
                    b.acc = Vector3.zero; b.bamb = 0; rebotesBorde++;
                    if (golpe > 2f) fx?.Burst(b.p, 4, Fx.LeafColors, 1.5f);
                }
                if (b.gold && !b.dead) fx?.Sparkle(b.p, dt);
                if (b.mio && b.trago < 0 && Tiro.ConEstela(b.age, b.rest)) fx?.Estela(b.p, b.v, dt, b.gold);
                if (b.t)
                {
                    b.t.SetPositionAndRotation(b.p, b.q);
                    if (b.mio && b.trago < 0 && b.age <= Tiro.SalidaDur + 0.05f) b.t.localScale = b.esc * Tiro.Salida(b.age);
                }
            }
            for (int i = loose.Count - 1; i >= 0; i--) if (loose[i].dead) Recycle(i);
            if (tank.Count > S.bag) tank.RemoveRange(0, tank.Count - S.bag);
            while (loose.Count > 420) Recycle(0);

            saleT = Mathf.Max(0, saleT - dt); if (saleT <= 0) saleAcc = 0;

            hud?.Tick(dt);
            saveT += dt; if (saveT > 5) { saveT = 0; S.Save(); }
        }

        void OnApplicationPause(bool p) { if (p) S?.Save(); }
        void OnApplicationQuit() { S?.Save(); }

        public void Earn(float v) { S.money += v; S.earned += v; }

        // Un tiro que entró por la boca de un pistaccio o de un caño: se lo come y se cobra.
        void CobrarTiro(LooseBud b, Vector3 hop, int bocaC)
        {
            if (bocaC >= 0) { cano.Chupar(bocaC, b.n); S.canos++; sfx?.Chupon(Tiro.Fuerza(b.n)); }
            // el pistaccio de esa boca se lo come (Comilon.cs): lo que tira va a parar adentro de la boca, esté como esté
            var pista = PistaDe(hop, bocaC);
            if (pista) { pista.Traga(b.n, !b.curri && (b.peon < 0 || b.peon == PeonDelAcoplado)); b.tboca = pista.Garganta + Vector3.up * Tiro.TragoHondo; }
            if (bocaC < 0 && hop == HopFondo && Tolvas.Arreglada(S)) ventasFondo++;
            float val = b.valor > 0 ? b.valor : Humedad.Valor(S, b.raza, b.gold, b.moho, b.arco);
            if (b.curri)
            {
                Earn(val); S.sold += b.n; S.triples++; sfx?.Red();
                if (b.peon >= 0) cuadrilla?.Cobro(b.peon, val);
                fx?.Burst(hop, 8, Fx.CoinColors, 3);
                hud?.FloatText(hop + Vector3.up * 0.7f, "+" + Economy.Money(val), new Color(1f, 0.85f, 0.3f));
            }
            else
            {
                if (b.peon < 0) { if (b.mio) EncargoEntrega(b.er, b.ne, b.n - b.ne, hop); else EncargoEntrega(b.raza, b.n, 0, hop); }
                Earn(val); S.sold += b.n; saleAcc += val; saleT = 1.6f;
                if (S.time - lastSale > 0.8f) sellIdx = 0;
                sfx?.Cash(sellIdx++); lastSale = S.time;
                fx?.Burst(hop, b.gold ? 18 : 3, b.arco ? Fx.ArcoColors : b.gold ? Fx.GoldColors : Fx.CoinColors, b.gold ? 4 : 2.5f);
                hud?.SaleFloat(hop + Vector3.up * 0.9f, saleAcc);
            }
        }

        // ---------- la cuadrilla ----------
        // Un peón cosechó una planta: queda pelada como si la hubieras cosechado vos (sin cogollos sueltos).
        public void CosechaPeon(Plant p)
        {
            if (p.gold) fx?.Burst(p.Top, 10, p.arco ? Fx.ArcoColors : Fx.GoldColors, 2.5f);
            fx?.Burst(p.Top, 5, Fx.LeafColors, 2f);
            p.g = 0; p.res = null; p.tug = 0; p.gold = false; p.arco = false; S.peon++;
            if (p.maceta < 0) BarridoTrasPeon(p.raza);   // Game.Chacra.cs: el corral puede quedar barrido con el corte de un empleado
        }

        // Un peón volcó el canasto en la tolva.
        public void VentaPeon(int quien, float val, int n, Vector3 at)
        {
            if (val <= 0) return;
            if (EnElAcoplado(at)) { AcopladoVentaPeon(quien, val, n); return; }
            Earn(val); S.sold += n;
            var pista = PistaDe(at, -1); if (pista) pista.Traga(n, false);
            if (Tolvas.Arreglada(S) && Flat(at - HopFondo) < 0.5f) ventasFondo++;
            cuadrilla?.Cobro(quien, val);
            sfx?.Cash(2);
            fx?.Burst(at, 4, Fx.CoinColors, 2.2f);
            hud?.FloatText(at + Vector3.up * 0.7f, "+" + Economy.Money(val), new Color(0.75f, 0.95f, 0.55f));
        }

        // El Chef Churri tira la cosecha de una planta a la tolva. Mientras vuela no se puede aspirar.
        public void TiroCurri(int quien, Vector3 desde, Vector3 v, float vuelo, float valor, int n, bool erra, bool alAcoplado = false)
        {
            var b = Spawn(desde, v, false, 0, vuelo + 0.3f, false, 0);
            b.aco = alAcoplado;
            b.n = Mathf.Max(1, n); b.valor = valor; b.curri = true; b.erra = erra; b.peon = quien;
            Vestir(b, b.n, 1.5f);
        }

        // Para las capturas: un cogollo (o un bulto de n) tirado en el pasto, como uno que quedó ahí.
        public void SoltarSuelto(Vector3 p, int n)
        {
            var b = Spawn(p, Vector3.zero, false, 0, 0, false, 0);
            b.n = Mathf.Max(1, n); b.valor = Economy.ValorCogollo(S, 0) * b.n;
            if (n > 1) Vestir(b, n, 1 + 0.45f * Mathf.Log(n, 5));
        }
        // Para las capturas: un tiro errado, como los de los empleados, que sale de p con velocidad v.
        public void SoltarErrado(Vector3 p, Vector3 v) { var b = Spawn(p, v, false, 0, 0, false, 0); b.erra = true; b.mio = false; }
        // Cuántos sueltos quedaron metidos adentro del club o del mostrador (no tiene que haber ninguno).
        public int SueltosAdentro
        {
            get
            {
                int k = 0;
                foreach (var b in loose)
                {
                    if (b.dead) continue;
                    foreach (var c in budBlockers) { var d = c; d.Expand(-0.1f); if (d.Contains(b.p)) { k++; break; } }
                }
                return k;
            }
        }
        public int Sueltos => loose.Count;
        // Para las pruebas del borde: cuántos rebotaron en él y cuántos quedaron más allá de donde llega el jugador.
        [System.NonSerialized] public int rebotesBorde;
        public int SueltosAfuera
        {
            get
            {
                int k = 0; float lim = GroundShape.PlayLim;
                foreach (var b in loose)
                    if (!b.dead && !(cueva && cueva.Abajo(b.p)) && GroundShape.Radio(b.p.x, b.p.z) > lim) k++;
                return k;
            }
        }
        public int SueltosQuietos { get { int k = 0; foreach (var b in loose) if (b.rest && !b.dead) k++; return k; } }
        // Para las pruebas del agarre: cogollos sueltos que todavía andan en el aire, y cuántos salieron de cortes.
        public int SueltosVolando { get { int k = 0; foreach (var b in loose) if (!b.rest && !b.dead && b.trago < 0 && !b.dron) k++; return k; } }
        public int cogollosCortados;
        public void VaciarTanque() { S.bag = 0; S.gold = 0; S.arco = 0; S.moho = 0; tank.Clear(); }
        public void LimpiarSueltos() { for (int i = loose.Count - 1; i >= 0; i--) Recycle(i); }

        // Para las capturas: un tiro de n cogollos, con su bulto, que nadie aspira por un rato.
        public void SoltarBulto(Vector3 p, Vector3 v, int n)
        {
            var b = Spawn(p, v, false, 0, 30f, false, 0);
            b.n = n; Vestir(b, n, 1 + 0.45f * Mathf.Log(Mathf.Max(n, 1), 5));
        }

        // Un empleado prepara el remate: apoya el canasto en el pasto o lo tira para arriba. Mientras, no se puede aspirar.
        public LooseBud Preparar(int quien, Vector3 desde, Vector3 v, float valor, int n)
        {
            var b = Spawn(desde, v, false, 0, 6f, false, 0);
            b.n = Mathf.Max(1, n); b.valor = valor; b.peon = quien;
            b.w *= 0.4f;
            Vestir(b, b.n, 1.6f);
            return b;
        }

        // El golpe: sale para la tolva (o afuera, si la erró). 'acc' es la comba; 'bamb', cuánto se mueve en el aire.
        public void Golpear(LooseBud b, Vector3 v, Vector3 acc, Vector3 eje, float bamb, float vuelo, bool erra, bool alAcoplado = false)
        {
            b.aco = alAcoplado;
            b.v = v; b.acc = acc; b.eje = eje; b.bamb = bamb; b.vuelo = vuelo; b.vt = 0;
            b.rest = false; b.curri = true; b.erra = erra; b.shot = vuelo + 0.3f; b.age = 0;
            b.w = new Vector3(Random.Range(-20f, 20f), Random.Range(-20f, 20f), Random.Range(-20f, 20f));
        }

        // ---------- el dron (Dron.cs, DronVista.cs) ----------
        // Sale de arriba del club cuando lo comprás.
        Vector3 DronSale => new Vector3(HopClub.x * 0.3f, Dron.Crucero, HopClub.z - 2.5f);

        // Lo que quedó tirado y nadie va a levantar: quieto un rato, lejos tuyo, que no sea el canasto que un peón está
        // por patear. El más cerca del dron, o null.
        readonly List<Vector3> dronPos = new List<Vector3>();
        readonly List<float> dronQuieto = new List<float>();
        readonly List<LooseBud> dronCand = new List<LooseBud>();
        public LooseBud DronBuscar(Vector3 desde)
        {
            dronPos.Clear(); dronQuieto.Clear(); dronCand.Clear();
            var yo = player.transform.position;
            foreach (var b in loose)
            {
                if (b.dead || b.dron || !b.rest || b.trago >= 0 || b.grab || b.shot > 0) continue;
                if (b.peon >= 0 && !b.curri) continue;               // el canasto apoyado esperando el remate
                if (b.p.y < -5f || Flat(b.p - yo) < Dron.Lejos) continue;
                dronPos.Add(b.p); dronQuieto.Add(b.quieto); dronCand.Add(b);
            }
            int i = Dron.Elegir(dronPos, dronQuieto, desde);
            return i >= 0 ? dronCand[i] : null;
        }
        public Vector3 DestinoDron(Vector3 desde) => HopPara(desde, out _);
        public void DronEngancha(LooseBud b)
        {
            if (b == null || b.dead) return;
            b.dron = true; b.rest = false; b.grab = false; b.v = Vector3.zero;
            sfx?.Enganche(dron ? Flat(player.transform.position - dron.Pos) : 0);
        }
        public void DronSuelta(LooseBud b, Vector3 vel)
        {
            if (b == null || b.dead) return;
            b.dron = false; b.rest = false; b.boca = true; b.curri = false; b.erra = false; b.peon = -1;
            b.shot = 0; b.pull = 0; b.quieto = 0; b.age = 0;
            b.v = vel * 0.3f + Vector3.down * 0.6f;
            S.dronados++;
        }

        // ---------- objetivos ----------
        static float Angle(Vector3 p, Vector3 camPos, Vector3 fwd)
        {
            Vector3 d = p - camPos; float l = d.magnitude;
            return Mathf.Acos(Mathf.Clamp(Vector3.Dot(d, fwd) / Mathf.Max(l, 1e-4f), -1, 1));
        }
        static (float a, float d) AngTo(Vector3 p, Vector3 camPos, Vector3 fwd)
        {
            Vector3 d = p - camPos; float l = d.magnitude;
            return (Mathf.Acos(Mathf.Clamp(Vector3.Dot(d, fwd) / Mathf.Max(l, 1e-4f), -1, 1)), l);
        }
        static (float a, float d) PlantAng(Plant p, Vector3 camPos, Vector3 fwd)
        {
            var top = p.Top; var a = AngTo(top, camPos, fwd);
            var b = AngTo(new Vector3(p.root.position.x, Tanque.Medio(p.root.position.y, top.y), p.root.position.z), camPos, fwd);
            return b.a < a.a ? b : a;
        }
        static bool Bad(Plant p, Reach R, Vector3 camPos, Vector3 fwd) { var (a, d) = PlantAng(p, camPos, fwd); return a > R.Cone * 1.7f || d > R.R * 1.15f; }

        void PickTargets(Reach R, Vector3 camPos, Vector3 fwd)
        {
            // línea cueva (Tanque.cs): el lugar cuenta lo cortado que viene volando, y abajo se recortan las elegidas
            // con lo que da de verdad cada planta (antes el tanque se pasaba del tope desde la vagoneta)
            var T = Tool; int lugar = LugarEnElTanque, max = R.N;
            if (lugar <= 0 || max <= 0) return;
            var c = new List<(Plant p, float a)>();
            foreach (var p in Cosechables) if (p.g >= 1 && p.res == null) { var (a, d) = PlantAng(p, camPos, fwd); if (d < R.R && a < R.Cone) c.Add((p, a)); }
            c.Sort((a, b) => a.a.CompareTo(b.a));
            bool abanico = T == ToolKind.Tijeras && S.Has(Economy.Guadana);   // la guadaña corta todo lo que entra en el abanico, como la aspiradora
            int take = T == ToolKind.Tijeras && !abanico ? 1 : max;
            for (int i = 0; i < c.Count && i < take; i++) targets.Add(c[i].p);
            if (T == ToolKind.Tijeras && !abanico && targets.Count > 0 && max > 1)
            {
                var o = targets[0]; var pp = player.transform.position;
                var near = Cosechables.FindAll(p => p != o && p.g >= 1 && p.res == null && Mathf.Sqrt((p.x - o.x) * (p.x - o.x) + (p.z - o.z) * (p.z - o.z)) < 1.75f);
                near.Sort((a, b) => Flat(a.root.position - pp).CompareTo(Flat(b.root.position - pp)));
                for (int i = 0; i < near.Count && i < max - 1; i++) targets.Add(near[i]);
            }
            rindes.Clear(); foreach (var p in targets) rindes.Add(RindeDe(p, 0));
            int entran = Tanque.Plantas(rindes, lugar);
            if (entran < targets.Count) targets.RemoveRange(entran, targets.Count - entran);
            foreach (var p in targets) p.res = "P";
        }

        // Tanque.cs: lo que da una planta al cortarla y el lugar que queda contando lo que ya viene volando.
        readonly List<int> rindes = new List<int>();
        int RindeDe(Plant p, int justo) => Tanque.Rinde(Economy.YieldP(S.Lv("rinde")), p.maceta >= 0 ? Macetas.Extra[Macetas.Luz(S, Macetas.Grupo(p.maceta))] : 0, justo, RelojHallazgos.CosechaMult);
        int CortadoEnVuelo { get { int n = 0; foreach (var b in loose) if (b.grab && !b.dead && b.trago < 0 && !b.dron) n += b.n; return n; } }
        int LugarEnElTanque => Tanque.Lugar(Economy.Capacity(S), S.bag, CortadoEnVuelo);

        void ClearTargets() { foreach (var p in targets) if (ReferenceEquals(p.res, "P")) p.res = null; targets.Clear(); }

        void PopPlant(Plant p, bool byPlayer, int extra)
        {
            // abajo, la luz suma cogollos; el Subidón Dubai, cosecha doble. La última planta da solo lo que entra (Tanque.cs)
            int y = Tanque.Recortar(RindeDe(p, extra), LugarEnElTanque);
            if (y <= 0) { if (ReferenceEquals(p.res, "P")) p.res = null; p.tug = 0; return; }   // sin lugar: queda para la próxima
            // lo cortado viene siempre a vos, también con la aspiradora (antes, con ella había que seguir apretando,
            // y el corte justo, que corta al soltar, dejaba todo en el piso)
            bool grab = true; bool aspi = Tool == ToolKind.Aspiradora; int mohosos = 0;
            cogollosCortados += y;
            // En un corte de muchas plantas cada una larga menos objetos y cada uno lleva varios cogollos (Barrido.cs):
            // el dorado sale siempre solo, y en un corte chico es un objeto por cogollo, como siempre.
            int oro = p.gold ? 1 : 0, resto = y - oro;
            int bultos = oro + Barrido.Bultos(resto, corteN, loose.Count);
            for (int i = 0; i < bultos; i++)
            {
                bool gold = p.gold && i == 0;
                int cuantos = gold ? 1 : Barrido.Parte(resto, bultos - oro, i - oro);
                int s = gold ? 0 : oro + Barrido.Desde(resto, bultos - oro, i - oro);
                Vector3 sp = p.SlotPos(s);
                Vector3 v = (nozzleWorld - sp).normalized * 3 + new Vector3(Random.Range(-0.6f, 0.6f), 2.2f, Random.Range(-0.6f, 0.6f));
                var nb = Spawn(sp, v, gold, 1.6f, 0, grab, p.raza);
                if (gold && p.arco) Arcoiris(nb);
                int conMoho = 0;
                if (!gold) for (int k = s; k < s + cuantos; k++) if ((p.moho & (1 << Mathf.Min(k, 30))) != 0) conMoho++;
                if (cuantos > 1) { nb.n = cuantos; nb.nm = conMoho; if (conMoho * 2 > cuantos) Mohoso(nb); if (nb.t) nb.t.localScale = nb.esc = nb.s0 * Barrido.Escala(cuantos); }
                else if (conMoho > 0) { nb.nm = 1; Mohoso(nb); }
                mohosos += conMoho;
            }
            if (p.gold) fx?.Burst(p.Top, 14, p.arco ? Fx.ArcoColors : Fx.GoldColors, 3);
            if (mohosos > 0)
            {
                fx?.Burst(p.Top, 6 + 2 * mohosos, Fx.MohoColors, 1.6f);
                if (!avisoMoho) { avisoMoho = true; hud?.Toast($"Cogollos con moho: valen la mitad. La humedad del grupo está alta; en el tablero hay ventiladores.", 6); }
            }
            p.g = 0; p.res = null; p.tug = 0; p.gold = false; p.arco = false; p.moho = 0; S.cuts++;
            if (byPlayer && aspi) player.fovKick = 1;
            fx?.Burst(p.Top, byPlayer && corteN <= Barrido.HojasHasta ? 12 : 6, Fx.LeafColors, 2.4f);   // en un corte grande, menos hojas por planta
        }

        void DoCut(bool justo)
        {
            var T = Tool; int n = targets.Count; var top = targets[0].Top;
            corteN = n; int antes = cogollosCortados;
            foreach (var p in targets.ToArray()) PopPlant(p, true, justo ? 1 : 0);
            corteN = 1;
            AvisoBarrido(n, cogollosCortados - antes, top); RachaCorral(targets);   // Game.Chacra.cs
            targets.Clear(); prog = 0;
            if (T == ToolKind.Tijeras) { sfx?.Snip(); viewModel?.Snip(); }
            else sfx?.Pop();
            if (justo) { sfx?.Justo(); S.jn++; hud?.FloatText(top + Vector3.up * 0.25f, "Corte justo", new Color(1f, 0.8f, 0.24f)); }
            if (T != ToolKind.Aspiradora) viewModel?.Kick(0.8f);
            player.shake = T == ToolKind.Aspiradora ? (n > 1 ? 0.6f : 0.3f) : 0.12f;
        }

        // ---------- cogollos sueltos: pool ----------
        bool avisoMoho;
        // Los cogollos con moho de las macetas largan esporas de a una (solo cerca y abajo).
        void EsporasTick(float dt)
        {
            if (!EnCueva || fx == null) return;
            var pp = player.transform.position;
            foreach (var p in field.cuevaActivas)
            {
                if (p.moho == 0 || p.g < 1 || (p.root.position - pp).sqrMagnitude > 196f) continue;
                for (int s = 0; s < p.slots.Length && s < 31; s++)
                    if ((p.moho & (1 << s)) != 0 && p.buds[s] && p.buds[s].gameObject.activeSelf && Random.value < dt * 1.4f) fx.Espora(p.slots[s].position);
            }
        }
        // Un cogollo (o paquete) con moho: se ve gris verdoso. Quien lo marca pone b.nm.
        // Lo viste de multicolor: el material del dorado con el color dando vueltas (PlantField.ArcoMaterial).
        void Arcoiris(LooseBud b)
        {
            b.arco = true;
            var m = field ? field.ArcoMaterial : null;
            if (!b.r || !m) return;
            if (razaMatsGold != null && b.raza >= 0 && b.raza < razaMatsGold.Length && razaMatsGold[b.raza] != null && b.mf && razaMesh[b.raza] && b.mf.sharedMesh == razaMesh[b.raza])
            {
                if (razaMatsArco == null) razaMatsArco = new Material[razaMatsGold.Length][];
                if (razaMatsArco[b.raza] == null) { razaMatsArco[b.raza] = (Material[])razaMatsGold[b.raza].Clone(); razaMatsArco[b.raza][0] = m; }
                b.r.sharedMaterials = razaMatsArco[b.raza];
            }
            else b.r.sharedMaterial = m;
        }

        void Mohoso(LooseBud b)
        {
            b.moho = true;
            if (!b.r) return;
            if (razaMatsMoho != null && b.raza >= 0 && b.raza < razaMatsMoho.Length && razaMatsMoho[b.raza] != null && b.mf && razaMesh[b.raza] && b.mf.sharedMesh == razaMesh[b.raza])
                b.r.sharedMaterials = razaMatsMoho[b.raza];
            else if (looseMohoMaterial) b.r.sharedMaterial = looseMohoMaterial;
        }

        LooseBud Spawn(Vector3 p, Vector3 v, bool gold, float pull, float shot, bool grab, int raza)
        {
            var b = pool.Count > 0 ? pool.Pop() : new LooseBud();
            b.n = 1; b.ng = 0; b.nm = 0; b.moho = false; b.valor = 0; b.curri = false; b.erra = false; b.peon = -1; b.ne = 0; b.er = -1; b.arco = false; b.na = 0;
            b.radio = 0.06f; b.id = ++budSerial; b.acc = Vector3.zero; b.eje = Vector3.zero; b.bamb = 0; b.vuelo = 0; b.vt = 0;
            b.p = p; b.v = v; b.q = Random.rotation; b.w = new Vector3(Random.Range(-9f, 9f), Random.Range(-9f, 9f), Random.Range(-9f, 9f));
            b.pull = pull; b.shot = shot; b.rest = false; b.age = 0; b.gold = gold; b.grab = grab; b.dead = false; b.raza = raza;
            b.mio = false; b.trago = -1; b.boca = false; b.dron = false; b.quieto = 0; b.aco = false;
            if (!b.t)
            {
                var go = looseBudPrefab ? Instantiate(looseBudPrefab, transform) : GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "CogolloSuelto";
                if (!looseBudPrefab) { go.transform.localScale = Vector3.one * 0.1f; Destroy(go.GetComponent<Collider>()); }
                b.t = go.transform; b.r = go.GetComponentInChildren<Renderer>(); b.mf = go.GetComponentInChildren<MeshFilter>();
                b.s0 = b.t.localScale;
            }
            b.t.localScale = b.esc = b.s0;
            b.t.gameObject.SetActive(true);
            if (razaMesh != null && raza < razaMesh.Length && razaMesh[raza] && b.mf && b.r)
            {
                if (b.mf.sharedMesh != razaMesh[raza]) b.mf.sharedMesh = razaMesh[raza];
                b.r.sharedMaterials = gold ? razaMatsGold[raza] : razaMats[raza];
            }
            else if (b.r && looseBudMaterial) b.r.sharedMaterial = gold && looseGoldMaterial ? looseGoldMaterial : looseBudMaterial;
            b.t.SetPositionAndRotation(b.p, b.q);
            loose.Add(b);
            return b;
        }

        int budSerial;

        // Un cogollo suelto entra al tanque (o a la mano). Lo cortado entra aunque el tanque quede pasado; uno del pasto
        // sin lugar no entra (antes se borraba sin contarse). Devuelve si entró; el que entra se recicla al final del cuadro.
        bool Entrar(LooseBud b)
        {
            if (b.dead) return true;
            bool lleno = S.bag >= Economy.Capacity(S);
            if (b.n > 1)
            {
                // un paquete que volvió al tanque: entra entero
                b.dead = true;
                S.bag += b.n; S.gold += b.ng; S.arco += b.na; S.moho += b.nm; Humedad.Acotar(S); for (int k = 0; k < b.n; k++) tank.Add(b.raza);
                viewModel?.TankFlash(); Trago();
                return true;
            }
            if (lleno && !b.grab) return false;
            b.dead = true;
            S.bag++; tank.Add(b.raza); viewModel?.TankFlash(); Trago();
            if (b.gold)
            {
                S.gold++; if (b.arco) S.arco++;
                sfx?.Gold();
                hud?.Toast(b.arco ? $"Cogollo multicolor. Sale uno cada muerte de obispo: vale {Economy.ArcoMult:0} veces más."
                                  : $"Cogollo dorado. Vale {Economy.GoldMult:0} veces más.", b.arco ? 5 : 3);
            }
            else if (b.nm > 0) { S.moho += b.nm; Humedad.Acotar(S); }
            if (b.t) b.t.gameObject.SetActive(false);
            return true;
        }

        void Recycle(int i)
        {
            var b = loose[i]; loose.RemoveAt(i);
            if (b.t) b.t.gameObject.SetActive(false);
            pool.Push(b);
        }

        // El club y el mostrador (Bloqueos.cs): lo que entra a una caja sale por la cara por la que entró.
        // De costado rebota; por arriba queda apoyado (arriba del mostrador) o rueda hacia el frente (el techo del club).
        void CollideBud(LooseBud b, Vector3 antes)
        {
            for (int k = 0; k < budBlockers.Length; k++)
            {
                var n = Bloqueos.Sacar(budBlockers, k, antes, ref b.p);
                if (n == Vector3.zero) continue;
                if (n.y > 0.5f)
                {
                    if (b.v.y < 0) b.v.y *= -0.3f;
                    b.v.x *= 0.8f; b.v.z *= 0.8f;
                    if (k == 0) b.v.z += 0.6f;
                    else if (Mathf.Abs(b.v.y) < 0.6f && new Vector2(b.v.x, b.v.z).magnitude < 0.3f) { b.rest = true; b.v = Vector3.zero; }
                }
                else
                {
                    float vn = Vector3.Dot(b.v, n);
                    if (vn < 0) b.v -= 1.4f * vn * n;
                    b.v.x *= 0.8f; b.v.z *= 0.8f;
                }
                antes = b.p;
            }
        }

        // ---------- riego (Riego.cs) ----------
        public void SacarManguera(bool sacar) => Sacar(sacar ? Extra.Manguera : Extra.Nada);

        // Saca la manguera o la gomera (o las guarda, con Nada). Lo que no tenés no se saca.
        public void Sacar(Extra e)
        {
            if (!Extras.Tiene(S, e) || Saco == e) return;
            Saco = e; gomeraApretado = 0; Tension = 0;
            ClearTargets(); prog = 0;
            sfx?.Cambio();
        }

        // Con la manguera afuera y el clic apretado: el chorro sale de la boca de la pistola y moja todo lo que agarra la mira.
        void RiegoTick(float dt, bool apreta, Vector3 camPos, Vector3 fwd, Transform cam)
        {
            regando = apreta;
            riego?.Tick(dt, fx, player.transform.position);
            sfx?.SetAgua(regando);
            if (!regando) return;
            var tip = viewModel ? viewModel.MangueraTip : null;
            Vector3 boca = tip ? tip.position : cam.TransformPoint(new Vector3(0.16f, -0.2f, 0.5f));
            Vector3 dir = (fwd + Vector3.up * 0.06f).normalized;
            var vel = player ? player.velocity : Vector3.zero;
            fx?.Chorro(boca, dir, new Vector3(vel.x, 0, vel.z), dt, 360f);
            // donde pega el chorro (el suelo o lo que haya en la mira) salpica
            if (Physics.Raycast(camPos, fwd, out var hit, Riego.Alcance, ~0, QueryTriggerInteraction.Ignore) && Random.value < dt * 25f)
                fx?.Salpicar(hit.point + Vector3.up * 0.05f, 3);
            foreach (var p in field.plants)
            {
                var pie = p.root.position + Vector3.up * 0.5f;
                if (!Riego.EnElChorro(camPos, fwd, pie)) continue;
                if (Random.value < dt * 7f) fx?.Salpicar(p.root.position + Vector3.up * Random.Range(0.3f, 0.9f), 3);
                field.Mojar(p);
            }
        }

        // ---------- la deuda y los encargos del Gordo (Deuda.cs, Encargos.cs) ----------
        void EncargosTick(float dt)
        {
            var ev = Encargos.Tick(S, dt, Abajo, Random.value);
            if (ev == EventoEncargo.Nuevo) AnunciarEncargo();
            else if (ev == EventoEncargo.Vencido)
            {
                hud?.Toast($"Se venció el encargo. El Gordo suma {Economy.Money(Encargos.Multa(S.encPremio))} a la cuota.", 5);
                GordoClub()?.DecirDe("encargo_mal", 0.2f);
                sfx?.EncargoMal();
                hud?.CuotaPulso();
            }
        }

        void AnunciarEncargo()
        {
            hud?.Toast($"Encargo del Gordo: {Encargos.Frase(S)}. Tenés 2 minutos y paga {Economy.Money(S.encPremio)} arriba de lo que valen.", 6);
            GordoClub()?.Decir(Encargos.Grito(S), 0.2f);
            sfx?.Campanita();
            hud?.EncargoPulso();
        }

        // El reloj de la cuota (Deuda.Plazo): avisa cuando queda un minuto y, vencida, suma el recargo.
        bool cuotaAviso;
        void DeudaTick(float dt)
        {
            if (Deuda.Saldada(S)) return;
            float recargo = Deuda.Tick(S, dt);
            bool apuro = Deuda.ConApuro(S);
            if (apuro && !cuotaAviso && !Deuda.Vencida(S))
            {
                hud?.Toast($"Te queda un minuto para la {Deuda.Nombre(S).ToLowerInvariant()}. Si se vence, el Gordo le suma {Economy.Money(Deuda.MontoRecargo(S))}.", 5);
                GordoClub()?.DecirDe("cuota_apuro", 0.2f);
                sfx?.Campanita();
                hud?.CuotaPulso();
            }
            cuotaAviso = apuro;
            if (recargo > 0)
            {
                hud?.Toast(S.recargos == 1 ? $"Se venció la cuota. El Gordo le suma {Economy.Money(recargo)}, y otro tanto cada 2 minutos que tardes."
                                           : $"La cuota sigue vencida. El Gordo le suma otros {Economy.Money(recargo)}.", 5);
                GordoClub()?.DecirDe("cuota_vencida", 0.2f);
                sfx?.EncargoMal();
                hud?.CuotaPulso();
                S.Save();
            }
        }

        // Entraron cogollos tirados por el jugador (o el dron) a una tolva o al caño.
        void EncargoEntrega(int raza, int n, int otros, Vector3 donde)
        {
            float premio = S.encPremio;
            if (!Encargos.Entrega(S, raza, n, otros)) return;
            hud?.Toast($"Encargo cumplido. El Gordo te paga {Economy.Money(premio)} arriba.", 4);
            hud?.FloatText(donde + Vector3.up * 1.3f, "+" + Economy.Money(premio), new Color(1f, 0.85f, 0.3f));
            fx?.Burst(donde, 22, Fx.GoldColors, 4);
            GordoClub()?.DecirDe("encargo_bien", 0.6f);
            sfx?.EncargoBien();
            hud?.EncargoPulso();
        }

        // Se pagó una cuota en el mostrador: el recibo se clava en el pizarrón y el Gordo dice lo suyo.
        void CuotaPagada()
        {
            int i = Deuda.Pagadas(S) - 1;
            deuda?.Sync(S, true);
            if (deuda) fx?.Burst(deuda.Recibo(i), 14, Fx.CoinColors, 2.5f);
            sfx?.Sello();
            if (Deuda.Saldada(S))
            {
                sfx?.NuevaRaza();
                hud?.Toast(Deuda.Texto[i], 9);
                hud?.Toast($"Saldaste la deuda en {Economy.Clock(S.time)}. La trampilla del costado del club ya no tiene candado.", 10);
                cueva?.Sync(Mc, true, 0);
                GordoClub()?.DecirDe("deuda_saldada", 1f);
            }
            else if (!pagoTirando)      // si se la tiraste en la cara, no hay nada que festejar
            {
                hud?.Toast(Deuda.Texto[i] + " El recibo queda en el pizarrón, al lado del club.", 7);
                GordoClub()?.DecirDe("cuota", 1f);
            }
        }

        // ---------- la cueva: la trampilla, el montacargas y el nivel 1 (Cueva.cs, CuevaVista.cs) ----------
        public readonly Montacargas Mc = new Montacargas(Cueva.Hondo - Cueva.Piso, Cueva.HondoHongos - Cueva.Piso);   // tres paradas (Game.Hongos.cs)
        public bool EnCueva => cueva && Cueva.Dentro(player.transform.position.y, cueva.suelo, EnCasa);
        public bool Montado => player.montura != null && !EnBote;
        // Abajo (en la casa, en la cueva o arriba del montacargas) no responde nada de la superficie.
        public bool Abajo => EnCasa || EnCueva || Montado || EnBote;   // ni en el bote (Game.Bote.cs)
        public bool NearTrampilla => cueva && !EnCasa && !EnCueva && !Montado && !Fundiendo && Cueva.Cerca(player.transform.position, Cueva.Trampilla, Cueva.AlcanceArriba);
        public bool NearMontacargas => cueva && EnCueva && !Montado && McAlAlcance && Cueva.Cerca(player.transform.position, Cueva.Trampilla, Cueva.AlcanceAbajo);
        Vector3 montaDesde; bool cuevaVista, subirAlLlegar;

        // Una sola E: si el montacargas está guardado sube, se abren las tapas, te subís y baja.
        public void Trampilla() => Trampilla(Cueva.ParadaMacetas);
        public void Trampilla(int parada)
        {
            if (!cueva || Montado || Mc.Viajando) return;
            paradaAlBajar = parada;
            if (!Cueva.Abierta(S)) { hud?.Toast("La trampilla tiene candado. La llave la tiene el Gordo: saldá la deuda.", 4); sfx?.Thud(); return; }
            if (Mc.Arriba) { Montar(true); return; }
            if (Mc.Viajar(false)) { subirAlLlegar = true; sfx?.MontacargasArranca(); }
        }

        public void SubirDeLaCueva()
        {
            if (!cueva || Montado || Mc.Viajando) return;
            if (McAca) Montar(false);
            else if (Mc.IrA(NivelJugador)) sfx?.MontacargasArranca();   // estaba en otra parada: lo llamás
        }

        // Te subís (los pies van al centro de la plataforma mientras arranca) y viajás montado.
        void Montar(bool bajar) => MontarA(bajar ? paradaAlBajar : Cueva.ParadaCampo);
        void MontarA(int parada)
        {
            if (!Mc.IrA(parada)) return;
            ClearTargets(); prog = 0;
            if (Saco != Extra.Nada) Sacar(Extra.Nada);
            player.montura = cueva.plataforma;
            montaDesde = cueva.plataforma.InverseTransformPoint(player.transform.position);
            montaDesde.y = 0.03f;
            player.monturaLocal = montaDesde;
            sfx?.MontacargasArranca();
        }

        void CuevaTick(float dt)
        {
            if (!cueva) return;
            Mc.Abrir(Cueva.Paradas(S));
            bool llega = Mc.Tick(dt);
            if (Montado) player.monturaLocal = Vector3.Lerp(montaDesde, new Vector3(0, 0.03f, 0.12f), Mathf.SmoothStep(0, 1, Mc.Acomodo));
            cueva.Sync(Mc, Cueva.Abierta(S), dt);
            if (llega)
            {
                if (!Mc.Guardado) sfx?.MontacargasLlega();
                if (Mc.Arriba && Carga.N > 0) VenderCarga();
                if (Mc.Abajo) Carga.Volvio();
                if (Montado)
                {
                    player.montura = null;
                    if (Mc.En == Cueva.ParadaMacetas && !cuevaVista) { cuevaVista = true; hud?.Toast(Macetas.AvisoLlegada(S), 6); }
                }
                else if (subirAlLlegar)
                {
                    subirAlLlegar = false;
                    if (Mc.Arriba && !EnCasa && Cueva.Cerca(player.transform.position, Cueva.Trampilla, Cueva.Guardar)) Montar(true);
                }
            }
            // arriba y sin nadie cerca: se vuelve a guardar bajo las tapas
            if (Mc.Arriba && !Montado && !subirAlLlegar && (EnCasa || !Cueva.Cerca(player.transform.position, Cueva.Trampilla, Cueva.Guardar))) Mc.Ir(Cueva.Espera);
            sfx?.SetMontacargas(Mc.Velocidad);
            cueva.Carga(Carga.N / (float)Macetas.Cap(S));
            // la jaula baja sola a la parada: si estás parado debajo, te corrés para adelante
            if (Mc.Viajando && Mc.Bajando && !Montado && EnCueva && Mc.Prof > Mc.Destino - 3.5f && Cueva.Nivel(Mc.Destino + Cueva.Piso) == NivelJugador && EnLaJaula) FueraDeLaJaula();
            if (EnCasa) return;   // la casa pone su propia luz
            float k = Cueva.Hundido(cueva.suelo - player.transform.position.y);
            cueva.Ambiente(k);
            cueva.Gotas(dt, k, sfx);
        }

        // ---------- la cueva, nivel 1: macetas, tablero y la jaula como tolva (Macetas.cs) ----------
        public readonly Carga Carga = new Carga();
        // Se puede cosechar y tirar arriba y en la cueva (no en la casa ni viajando).
        bool Cosecha_ => !EnCasa && !Montado && !EnHongos;   // en la galería de hongos se junta con la canasta (Game.Hongos.cs)
        List<Plant> Cosechables => EnCueva ? field.cuevaActivas : field.plants;
        public Vector3 JaulaBoca => cueva && cueva.plataforma ? cueva.plataforma.position + Vector3.up * 0.4f : Vector3.zero;
        // la jaula recibe: está abajo quieta, no va en un viaje de venta y tiene lugar
        public bool JaulaToma => cueva && Mc.En == Cueva.ParadaMacetas && Carga.Entra(S);
        public bool EnTablero { get; private set; }
        public bool NearTablero => EnCueva && cueva.tableroSpot && Flat(player.transform.position - cueva.tableroSpot.position) < 1.9f
                                   && Mathf.Abs(player.transform.position.y - cueva.tableroSpot.position.y) < 2.5f;

        void ArmarNivel1()
        {
            if (!cueva) return;
            field.ArmarCueva(cueva.macetas);
            field.SyncCueva(S);
            cueva.SyncLamparas(S);
            cueva.ArmarPiso();
            cueva.ArmarVentilacion();
            cueva.SyncVentilacion(S);
            // la carga apilada en la jaula: seis ladrillos (o la forma que haya) que aparecen a medida que se llena
            if (cueva.plataforma && (cueva.montones == null || cueva.montones.Length == 0))
            {
                int bu = bultoMesh != null && bultoMesh.Length > 3 && bultoMesh[3] ? 3 : bultoMesh != null && bultoMesh.Length > 0 ? bultoMesh.Length - 1 : -1;
                var m = new List<Transform>();
                for (int i = 0; i < 6 && bu >= 0 && bultoMesh[bu]; i++)
                {
                    var go = new GameObject("Carga" + i);
                    go.transform.SetParent(cueva.plataforma, false);
                    float x = (i % 3 - 1) * 0.42f, z = -0.45f + (i / 3) * 0.12f, y = 0.12f + (i / 3) * 0.22f;
                    go.transform.localPosition = new Vector3(x, y, z - (i / 3) * 0.05f);
                    go.transform.localRotation = Quaternion.Euler(0, (i * 37) % 30 - 15, 0);
                    go.transform.localScale = Vector3.one * 1.6f;
                    go.AddComponent<MeshFilter>().sharedMesh = bultoMesh[bu];
                    go.AddComponent<MeshRenderer>().sharedMaterials = bultoMats[bu];
                    go.SetActive(false);
                    m.Add(go.transform);
                }
                cueva.montones = m.ToArray();
            }
        }

        public void OpenTablero(bool open)
        {
            EnTablero = open;
            OpenShop(open);
        }

        public void ElegirRazaCueva(int grupo, int raza)
        {
            if (!Macetas.Elegir(S, grupo, raza)) return;
            field.SyncCueva(S);
            sfx?.Cambio(); S.Save();
            hud?.Toast($"Grupo {grupo + 1}: ahora crece {Razas.Nombres[raza]}. Arranca de cero.", 3);
            hud?.RefreshShop();
        }

        void Nivel1Compra(string key)
        {
            field.SyncCueva(S);
            cueva?.SyncLamparas(S);
            cueva?.SyncVentilacion(S);
            int v = Humedad.GrupoDe(key);
            if (v >= 0)
            {
                string eq = Humedad.Pct(Humedad.Equilibrio(S, v));
                hud?.Toast(Humedad.Vent(S, v) == 1 ? $"Grupo {v + 1}: ventilador andando. Con esta lámpara la humedad se queda en {eq}."
                                                   : $"Grupo {v + 1}: extractor andando. La humedad se queda en {eq}.", 5);
                return;
            }
            int g = Macetas.GrupoDe(key);
            if (g >= 0)
            {
                int l = Macetas.Luz(S, g);
                hud?.Toast(l == 1 ? $"Grupo {g + 1} prendido: crece {Razas.Nombres[Macetas.Raza(S, g)]}. La raza se cambia acá en el tablero."
                                  : $"Grupo {g + 1}: {Macetas.Luces[l]}. Rebrota más rápido y da más cogollos.", 5);
                if (Humedad.Equilibrio(S, g) > Humedad.Umbral)
                    hud?.Toast($"Con esta luz la humedad del grupo {g + 1} va a pasar el {Humedad.Pct(Humedad.Umbral)} y aparece el moho. Ventilá.", 6);
            }
            else if (Macetas.SemillaDe(key) >= 0) hud?.Toast($"{Macetas.Nombre(S, key)} abierta. Elegila en la tarjeta de cada grupo.", 5);
            else if (key == Macetas.KeyCarga) hud?.Toast($"La jaula ahora lleva {Macetas.Cap(S)} cogollos por viaje.", 4);
        }

        // R abajo, al lado de la jaula: la carga sube sola, se vende arriba y la jaula vuelve.
        public void MandarCarga()
        {
            if (!cueva || Montado || Mc.Viajando || !Mc.Abajo || !McAca) return;
            VolcarCanasta();   // línea hongos: la canasta se vuelca en la jaula
            if (Carga.N <= 0) { hud?.Toast(EnHongos ? "La canasta está vacía. Juntá hongos con el clic izquierdo apretado." : "La jaula está vacía. Tirale la cosecha con clic derecho.", 3); sfx?.Thud(); return; }
            if (EnLaJaula) { hud?.Toast("Bajate de la jaula para mandarla sola.", 2.5f); sfx?.Thud(); return; }
            if (!Carga.Mandar()) return;
            cargaDesde = Mc.En;
            if (Mc.Viajar(false)) sfx?.MontacargasArranca();
            hud?.Toast($"Arriba van {CargaTexto(Carga.N)}. La jaula vuelve sola.", 3);
        }

        // Parado donde apoya la jaula (adentro de su huella).
        bool EnLaJaula
        {
            get
            {
                if (!cueva || !cueva.plataforma) return false;
                var l = player.transform.position - cueva.plataforma.position;
                float h = Cueva.Plat / 2 + 0.25f;
                return Mathf.Abs(l.x) < h && Mathf.Abs(l.z) < h;
            }
        }

        void VenderCarga()
        {
            bool sola = Carga.Enviada;
            float v = Carga.Vender(out int n);
            if (v <= 0) return;
            string que = CargaTexto(n);
            Earn(v); S.sold += n - HongosVendidos(n);
            sfx?.Cash(2);
            if (!EnCueva) fx?.Burst(cueva.Centro + Vector3.up * 1.2f, 10, Fx.CoinColors, 3);
            hud?.Toast($"El montacargas vendió {que} arriba: +{Economy.Money(v)}", 4);
            if (sola && Mc.IrA(cargaDesde)) { }   // vuelve a bajar a buscar más, a la parada de donde salió
            S.Save();
        }

        // ---------- el rancho de la cueva: la cama y el pizarrón de pedidos (Rancho.cs, RanchoVista.cs) ----------
        float suenoT = -1;
        public bool Durmiendo => suenoT >= 0;
        public (int arriba, int abajo, int mohos) UltimaNoche { get; private set; }
        public Amanecer UltimoAmanecer { get; private set; }
        public bool NearCama => EnCueva && !Fundiendo && rancho && rancho.cama && Flat(player.transform.position - rancho.cama.position) < Rancho.AlcanceCama
                                && Mathf.Abs(player.transform.position.y - rancho.cama.position.y) < 1.5f;
        public bool NearPizarron => EnCueva && !Fundiendo && rancho && rancho.pizarron && Flat(player.transform.position - rancho.pizarron.position) < Rancho.AlcancePizarron
                                    && Mathf.Abs(player.transform.position.y - rancho.pizarron.position.y) < 1.5f;

        void RanchoTick()
        {
            if (!rancho) return;
            if (Rancho.Primero(S, Random.value)) AnunciarPedido();
            rancho.Escribir(Rancho.Tiza(S));
            if (cueva && !EnCasa) rancho.Luz(Cueva.Hundido(cueva.suelo - player.transform.position.y));
        }

        void AnunciarPedido()
        {
            hud?.Toast($"En el rancho del fondo hay un pizarrón con un pedido: {Rancho.Frase(S)}. Paga {Economy.Money(S.ranPremio)} aparte de la jaula.", 7);
            sfx?.Campanita(); hud?.PedidoPulso(); S.Save();
        }

        // E en la cama: negro, pasa la noche entera de un saque y volvés a la luz parado al lado de la cama.
        public void Dormir()
        {
            if (Fundiendo || !rancho || Montado) return;
            if (Rancho.Desvelado(S)) { hud?.Toast(Rancho.FraseDesvelo(S), 3); return; }   // línea cueva: no se duerme dos veces seguidas
            ClearTargets(); prog = 0;
            suenoT = 0; player.inputBlocked = true;
            sfx?.SetVacuum(false, 0);
            hud?.Sueno(true);
        }

        void SuenoTick(float dt)
        {
            if (suenoT < 0) return;
            float antes = suenoT; suenoT += dt;
            if (Rancho.CruzaNegro(antes, suenoT)) PasarLaNoche();
            if (suenoT < Rancho.SuenoTotal) return;
            suenoT = -1; player.inputBlocked = ui.Any;
            hud?.Sueno(false);
            var (arriba, abajo, mohos) = UltimaNoche; var a = UltimoAmanecer;
            string crecio = abajo > 0 && arriba > 0 ? $"maduraron {abajo} macetas abajo y {arriba} plantas arriba"
                          : abajo > 0 ? $"maduraron {abajo} macetas" : arriba > 0 ? $"maduraron {arriba} plantas arriba" : "no había nada por madurar";
            hud?.Toast($"Pasó una noche: {crecio}. Partida guardada.", 5);
            if (mohos > 0) hud?.Toast($"La humedad subió mientras dormías: hay {mohos} {(mohos == 1 ? "cogollo" : "cogollos")} con moho en las macetas.", 6);
            if (a.vencio) { hud?.Toast("Se borró el pedido del pizarrón: pasaron las dos noches.", 5); sfx?.EncargoMal(); }
            if (a.nuevo) { hud?.Toast($"Pedido nuevo en el pizarrón: {Rancho.Frase(S)}. Tenés {Rancho.Plazo} noches.", 6); sfx?.Campanita(); hud?.PedidoPulso(); }
        }

        // Con todo negro: crece todo, sube la humedad, el pizarrón amanece y se guarda.
        void PasarLaNoche()
        {
            UltimaNoche = field.Adelantar(S, Rancho.Noche);
            if (Hongos.Abierto(S)) Cultivo.Tick(S, Rancho.Noche);   // línea cueva: de noche también crecen los hongos
            UltimoAmanecer = Rancho.Dormir(S, Random.value);
            if (rancho.despertar) player.Teleport(rancho.despertar.position + Vector3.up * 0.05f, YawHacia(rancho.despertar.forward), -0.08f);
            rancho.Escribir(Rancho.Tiza(S));
            S.Save();
        }

        // Entraron a la jaula cogollos sanos de una raza, tirados por vos: suman al pedido del pizarrón.
        void PedidoEntrega(int raza, int n, Vector3 donde)
        {
            if (n <= 0 || !Rancho.Hay(S) || raza != Rancho.Raza(S)) return;
            float premio = S.ranPremio;
            hud?.PedidoPulso();
            if (!Rancho.Entrega(S, raza, n)) return;
            hud?.Toast($"Pedido cumplido: +{Economy.Money(premio)}. Mañana hay otro en el pizarrón.", 5);
            hud?.FloatText(donde + Vector3.up * 1.3f, "+" + Economy.Money(premio), new Color(1f, 0.85f, 0.3f));
            fx?.Burst(donde, 22, Fx.GoldColors, 4);
            sfx?.EncargoBien();
            S.Save();
        }

        // ---------- cotorras y gomera (Cotorras.cs) ----------
        Gordo GordoClub()
        {
            if (!gordoClub) foreach (var x in FindObjectsByType<Gordo>(FindObjectsSortMode.None)) if (x.puesto == Puesto.Mostrador) gordoClub = x;
            return gordoClub;
        }

        void CotorrasTick(float dt)
        {
            for (int c = 0; c < maduras.Length; c++) maduras[c] = 0;
            foreach (var p in field.plants) if (p.g >= 1 && p.res == null) maduras[p.raza]++;
            var ev = Bandada.Tick(dt, Cotorras.Activas(S) && !Abajo, maduras, Random.value);
            if (ev == EventoBandada.Llegan) CotorrasLlegan();
            else if (ev == EventoBandada.SeVan) cotorras?.SeVan(this);
            // se quedaron sin nada que comer: se van solas
            if (cotorras && cotorras.Tick(dt, this, Bandada) && Bandada.Irse(Random.value, false) == EventoBandada.SeVan) cotorras.SeVan(this);
            autoGomera?.Tick(dt, this);
        }

        void CotorrasLlegan()
        {
            cotorras?.Llegan(Bandada.Corral, this);
            string raza = Razas.Nombres[Bandada.Corral];
            bool gom = Cotorras.TieneGomera(S);
            if (AutoGomera.Tiene(S)) hud?.Toast($"Cotorras en {raza}. La gomera del poste ya las vio.", 3.5f);
            else
            hud?.Toast(gom ? $"Cotorras en {raza}. Sacá la gomera con 3 y espantalas."
                           : $"Cotorras en {raza}: se comen las plantas. Corrélas, o comprá la gomera en la ferretería.", 4.5f);
            if (Bandada.Visitas == 1 || Random.value < 0.45f) GordoClub()?.DecirDe(gom ? "cotorras_gomera" : "cotorras", 0.5f);
        }

        // Una piedra le pegó a una cotorra (pego) o cayó cerca: se va toda la bandada; la que cobró suelta una pluma.
        public void Pedrada(Vector3 donde, bool pego)
        {
            if (pego)
            {
                S.pedradas++;
                sfx?.Pedrada();
                fx?.Burst(donde, 16, Fx.PlumaColors, 3f);
                cotorras?.SoltarPluma(donde);
                hud?.FloatText(donde + Vector3.up * 0.4f, "¡Le diste!", new Color(1f, 0.85f, 0.3f));
            }
            if (Bandada.Irse(Random.value, true) != EventoBandada.SeVan) return;
            S.espantadas++;
            cotorras?.SeVan(this);
            if (pego && Random.value < 0.6f) GordoClub()?.DecirDe("pluma", 0.7f);
        }

        public void LevantarPluma(Vector3 donde)
        {
            float v = Cotorras.Precio(S);
            Earn(v); S.plumas++;
            sfx?.Pluma();
            fx?.Burst(donde, 8, Fx.CoinColors, 2f);
            hud?.FloatText(donde + Vector3.up * 0.3f, "Pluma +" + Economy.Money(v), new Color(0.6f, 0.9f, 1f));
            if (S.plumas == 1) hud?.Toast($"Una pluma de cotorra: {Economy.Money(v)}. Las que caen se levantan pasando por arriba.", 4.5f);
        }

        // Con la gomera afuera: apretado estira, al soltar tira (si estiró lo suficiente).
        void GomeraTick(float dt, bool apreta, Transform cam)
        {
            gomeraCd -= dt;
            if (!ConGomera) { gomeraApretado = 0; Tension = 0; return; }
            if (apreta && gomeraCd <= 0)
            {
                if (gomeraApretado <= 0) sfx?.Estirar();
                gomeraApretado += dt; Tension = Gomera.Tension(gomeraApretado);
            }
            else if (gomeraApretado > 0)
            {
                float t = Tension; gomeraApretado = 0; Tension = 0;
                if (Gomera.Sale(t)) TirarGomera(t, cam);
            }
        }

        public void TirarGomera(float t) => TirarGomera(t, player.Mira);

        void TirarGomera(float t, Transform cam)
        {
            var desde = cam.TransformPoint(new Vector3(0.04f, -0.05f, 0.5f));
            var v = (cam.forward + Vector3.up * 0.03f).normalized * Gomera.Velocidad(t) + player.velocity * 0.3f;
            cotorras?.Tirar(desde, v);
            viewModel?.Kick(0.25f + 0.35f * t);
            sfx?.Gomera(t);
            gomeraCd = Gomera.Recarga; S.piedras++;
        }

        // ---------- tienda ----------
        public bool CanBuy(string key, out float cost, out string blocked) => Economy.CanBuy(S, key, out cost, out blocked);

        public bool Buy(string key)
        {
            var before = Tool;
            if (!Economy.TryBuy(S, key)) return false;
            if (key.StartsWith("planta") || key.StartsWith("corral"))
            {
                field.Sync(S, true); corrales?.Sync(S, true);
                if (key.StartsWith("corral") && int.TryParse(key.Substring(6), out int c)) ShowNuevaRaza(c);
            }
            if (Economy.Tool(key) != null)
            {
                if (Tool != before) { viewModel?.SwitchTool(Tool); hud?.Toast(Tool == ToolKind.Aspiradora ? "La aspiradora anda. Clic izquierdo aspira, clic derecho le tira a Pistaccio." : "Tijeras nuevas. Mantené el clic para cortar la planta entera.", 5); }
            }
            if (key == "emp") cuadrilla?.Sync(this, true);
            if (key == Riego.Item)
            {
                riego?.Sync(S, true); Saco = Extra.Manguera;
                fx?.Burst(CanillaPos + Vector3.up * 0.9f, 12, Fx.CoinColors, 2.5f);
                hud?.Toast("Manguera. Clic izquierdo riega: la planta mojada rebrota al doble. Con 1 volvés a cosechar, con 2 la sacás.", 6);
            }
            int asp = Riego.CorralDe(key);
            if (asp >= 0)
            {
                riego?.Sync(S, true);
                fx?.Burst((riego ? riego.AspersorPos(asp) : CanillaPos) + Vector3.up * 0.7f, 14, Fx.CoinColors, 2.5f);
                hud?.Toast($"Aspersor en {Razas.Nombres[asp]}: ese corral rebrota más rápido, para siempre.", 5);
            }
            if (key == Cotorras.Gomera)
            {
                Saco = Extra.Gomera; ClearTargets(); prog = 0;
                hud?.Toast("Gomera. Mantené el clic para estirar y soltá para tirar. Con 1 volvés a cosechar, con 3 la sacás.", 6);
                GordoClub()?.DecirDe("gomera", 1.2f);
            }
            if (key == Cano.Item || key.StartsWith("corral")) cano?.Sync(S, true, HopClub);
            if (key == Cano.Item)
            {
                fx?.Burst(cano ? cano.Bocas[0] + Vector3.up * 0.4f : HopClub, 14, Fx.CoinColors, 2.5f);
                hud?.Toast("Caño de vacío. Cada corral tiene su boca al lado de la tranquera: tirale ahí y el caño lo lleva al club.", 6);
                GordoClub()?.DecirDe("cano", 1.2f);
            }
            if (key == AutoGomera.Item)
            {
                autoGomera?.Sync(S);
                if (autoGomera) fx?.Burst(autoGomera.Boca, 16, Fx.CoinColors, 3);
                hud?.Toast("Gomera automática. Está en un poste entre los corrales y les tira sola a las cotorras. Las plumas que caigan las juntás vos.", 6);
                GordoClub()?.DecirDe("autogomera", 1.2f);
            }
            if (key == Dron.Item)
            {
                dron?.Sync(S, true, DronSale);
                hud?.Toast("El dron junta lo que quede tirado en el pasto y lo lleva a la boca más cercana. Los empleados, al doble.", 6);
                GordoClub()?.DecirDe("dron", 1.2f);
            }
            if (key == AspiRota.Item)
            {
                aspiRota?.Sync(S, true);
                fx?.Burst(Banco + Vector3.up * 0.9f, 12, Fx.CoinColors, 2.5f);
            }
            if (key == Tolvas.Item)
            {
                tolvaFondo?.Sync(S, true);
                fx?.Burst(HopFondo, 16, Fx.CoinColors, 3);
                player.shake = Mathf.Max(player.shake, 0.2f);
                hud?.Toast("Se despertó. Descargá en el pistaccio que tengas más cerca; los empleados también.", 5);
            }
            if (Macetas.Es(key)) Nivel1Compra(key);
            HongosCompra(key);
            MovilCompra(key);
            if (key == Deuda.Key) CuotaPagada();
            else if (key.StartsWith("corral")) sfx?.NuevaRaza(); else sfx?.Buy();
            S.Save();
            hud?.RefreshShop();
            return true;
        }

        public void ResetGame()
        {
            BoteReset();
            if (EnCasa) { ui.Close(UiPanel.Brujo); ui.Close(UiPanel.Blackjack); fundidoT = -1; alNegro = null; CambiarDeLado(false); ApplyUi(); }
            if (suenoT >= 0) { suenoT = -1; player.inputBlocked = ui.Any; hud?.Sueno(false); }
            Bj = new Blackjack(System.Environment.TickCount); BjArmada = 0; BjUltima = 0; bjDicha = -1;
            casa?.bj?.Vaciar();
            BrujoRueda = 0; BrujoUltima = null; BrujoApuesta = 0; BrujoArriba = false; brujoMira = 0; brujoSaludo = false; crupierSaludo = false;
            GameState.Wipe(); S = new GameState(); tank.Clear();
            foreach (var p in field.all) { p.g = 1; p.res = null; p.tug = 0; PlantField.Brotar(p, S, Random.value); }
            field.Sync(S, false); corrales?.Sync(S, false); cuadrilla?.Sync(this, false); tolvaFondo?.Sync(S, false); aspiRota?.Sync(S, false); riego?.Sync(S, false);
            Saco = Extra.Nada; regando = false; Tension = 0; gomeraApretado = 0; gomeraCd = 0;
            Bandada = new BandadaReloj(); cotorras?.Vaciar();
            cano?.Vaciar(); cano?.Sync(S, false, HopClub); dron?.Sync(S, false, DronSale); deuda?.Sync(S, false); autoGomera?.Sync(S);
            MovilSync(true);
            if (cueva)
            {
                bool abajo = EnCueva || Montado;
                player.montura = null; subirAlLlegar = false; Mc.Reset(); cueva.Sync(Mc, false, 0);
                Carga.Reset(); cueva.Carga(0); field.SyncCueva(S); cueva.SyncLamparas(S); cueva.SyncVentilacion(S);
                foreach (var p in field.cueva) p.moho = 0;
                if (abajo) player.Teleport(cueva.Centro + new Vector3(0, 0.05f, Cueva.Lado), 0, -0.1f);
            }
            HongosReset(); CorridaReset();
            for (int i = loose.Count - 1; i >= 0; i--) Recycle(i);
            targets.Clear(); prog = 0; fumada = null; pegueT = 0; pegueEdad = 0; pegueRaza = -1; exhala = 0; cuadrilla?.CortarPegues();
            RelojHallazgos = new HallazgoReloj(Random.value); hallazgoVista?.Ocultar();
            viewModel?.SwitchTool(Tool);
            hud?.RefreshShop();
            BoteDeNuevo();
        }

        // ---------- admin (Admin.cs, HudAdmin.cs): el panel de pruebas, con F1 o el atajo de la pausa ----------
        public bool AdminOpen => ui.IsOpen(UiPanel.Admin);
        public void OpenAdmin(bool open) { ui.Set(UiPanel.Admin, open); ApplyUi(); }
        // Desde el juego, la pausa o el inicio (UiStack.ToggleAdmin): con otro menú abierto no hace nada.
        public void ToggleAdmin() { if (ui.ToggleAdmin()) ApplyUi(); }

        // Una compra de verdad (con sus avisos, su sonido y su tarjeta), pero sin cobrarla.
        public bool AdminComprar(string key)
        {
            if (!Admin.Puede(S, key, out float costo)) return false;
            float antes = S.money;
            S.money = Mathf.Max(antes, costo);
            bool ok = Buy(key);
            S.money = antes; S.Save();
            hud?.RefreshShop(); hud?.RefreshAdmin();
            return ok;
        }

        public void AdminPlata(float v) { Admin.Plata(S, v); AdminSync(); }
        public void AdminAlMaximo(string key) { if (Admin.AlMaximo(S, key) > 0) AdminSync(); }
        public void AdminSaldar() { if (Admin.Saldar(S) > 0) AdminSync(); }
        public void AdminLlenar() { if (Admin.LlenarCorrales(S) > 0) AdminSync(); }
        public void AdminCasa() { if (Admin.AbrirCasa(S)) AdminSync(); }
        public void AdminTodo() { if (Admin.Todo(S) > 0) AdminSync(); }
        public void AdminTodoElJuego() { if (Admin.TodoElJuego(S) > 0) AdminSync(); }
        public void AdminHallazgo(Hallazgo h) => PonerHallazgo(h);
        public void AdminRitmo() { if (Admin.RitmoAlMaximo(S) > 0) AdminSync(); }
        public void AdminPapel()
        {
            if (!Admin.Papel(S)) return;
            hud?.Toast("Tenés papel de armar. Apretá G para armarte uno.", 6);
            AdminSync();
        }

        // Lo que en la partida llega con el tiempo, ya: el encargo del Gordo, el pedido del pizarrón y la humedad.
        public void AdminEncargo() { if (Admin.Encargo(S, Random.value)) { AnunciarEncargo(); S.Save(); hud?.RefreshAdmin(); } }
        public void AdminPedido() { if (Admin.Pedido(S, Random.value)) { AnunciarPedido(); hud?.RefreshAdmin(); } }
        public void AdminHumedad() { if (Admin.Humedecer(S) > 0) { S.Save(); hud?.RefreshAdmin(); } }

        public void AdminMadurar()
        {
            foreach (var p in field.plants) p.g = 1;
            foreach (var p in field.cuevaActivas) p.g = 1;
        }

        // Deja la cuota en curso a «resta» segundos de vencer (0: se vence ya).
        public void AdminPlazo(float resta)
        {
            if (Deuda.Saldada(S)) return;
            S.cuotaT = Mathf.Max(S.cuotaT, Deuda.Plazo[Deuda.Pagadas(S)] - Mathf.Max(0, resta));
            hud?.RefreshAdmin();
        }

        // Que bajen las cotorras ya (para probar la gomera y la gomera automática).
        public void AdminCotorras() { Bandada.Llamar(); }

        // Todas las plantas maduras, con el cogollo de arriba dorado o multicolor.
        public void AdminEspecial(bool arco)
        {
            AdminMadurar();
            foreach (var p in field.plants) { p.gold = true; p.arco = arco; }
        }

        // Llena lo que llevás encima con la mejor raza abierta.
        public void AdminTanque()
        {
            int raza = 0; for (int c = 0; c < Razas.Count; c++) if (S.Plantas(c) > 0) raza = c;
            int n = Economy.Capacity(S) - S.bag;
            if (n > 0) TankAdd(raza, n);
        }

        // Después de un cambio en bloque: el mundo vuelve a leer la partida, como al cargarla.
        void AdminSync()
        {
            field.Sync(S, false); corrales?.Sync(S, false); cuadrilla?.Sync(this, false); tolvaFondo?.Sync(S, false); aspiRota?.Sync(S, false); riego?.Sync(S, false);
            cano?.Sync(S, false, HopClub); dron?.Sync(S, false, DronSale); deuda?.Sync(S, false); autoGomera?.Sync(S);
            if (cueva) { cueva.Sync(Mc, Cueva.Abierta(S), 0); field.SyncCueva(S); cueva.SyncLamparas(S); cueva.SyncVentilacion(S); }
            HongosSync();
            MovilSync(false);
            viewModel?.SwitchTool(Tool);
            S.Save();
            hud?.RefreshShop(); hud?.RefreshAdmin();
        }

        // ---------- opciones (Opciones.cs) ----------
        public void SetFumar(bool on) { Opciones.Actual.fumar = on; AplicarOpciones(); }
        public void SetTimba(bool on) { Opciones.Actual.timba = on; AplicarOpciones(); }

        // Los primeros pasos (Tutorial.cs): T los saltea y desde Opciones se vuelven a prender. Va con la partida.
        public void SaltearTutorial()
        {
            if (!Tutorial.Saltear(S)) return;
            S.Save();
            hud?.Toast("Salteaste los primeros pasos. Se prenden de nuevo en Opciones.", 4.5f);
            hud?.RefreshOpciones();
        }

        public void SetTutorial(bool on)
        {
            if (on) Tutorial.Volver(S); else Tutorial.Saltear(S);
            S.Save();
            hud?.RefreshOpciones();
        }

        // Apagar fumar corta el porro y el pegue en el acto; apagar la timba saca la pestaña. Después guarda.
        void AplicarOpciones()
        {
            if (!Opciones.Actual.fumar) cuadrilla?.CortarPegues();
            if (!Opciones.Actual.fumar && (fumada != null || pegueT > 0))
            {
                fumada = null; pegueT = 0; pegueEdad = 0; pegueRaza = -1; exhala = 0;
                viewModel?.SwitchTool(Tool);
            }
            Opciones.Actual.Save();
            hud?.RefreshShop();
            hud?.RefreshOpciones();
        }
    }
}
