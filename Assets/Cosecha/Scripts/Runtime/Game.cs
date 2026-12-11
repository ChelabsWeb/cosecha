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
        public float valor;            // lo que paga en la tolva; 0 = se calcula al vender
        public Vector3 s0;             // escala original del modelo
        public Transform t; public Renderer r; public MeshFilter mf;
    }

    public sealed class Game : MonoBehaviour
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
        public Transform hopperMouth;
        public Transform shopSpot;
        public GameObject looseBudPrefab;
        public Material looseBudMaterial, looseGoldMaterial;
        [Tooltip("Uno por raza (Razas.Count): de cada uno se toma la malla y los materiales.")]
        public GameObject[] looseBudPrefabsRaza;

        [Header("Colisión de cogollos (cajas en mundo)")]
        public Bounds[] budBlockers = { new Bounds(new Vector3(0, 1.75f, -12.4f), new Vector3(10.3f, 3.5f, 6.2f)), new Bounds(new Vector3(0, 0.54f, -8.45f), new Vector3(6.3f, 1.08f, 1.9f)) };

        public GameState S;
        public readonly List<Plant> targets = new List<Plant>();
        public Plant candidate;
        public float prog;
        public Vector3 nozzleWorld;
        public bool sucking, full;
        public ToolKind Tool => Economy.CurrentTool(S);
        public readonly UiStack ui = new UiStack();
        public bool ShopOpen => ui.IsOpen(UiPanel.Mostrador);
        public bool Paused => ui.IsOpen(UiPanel.Pausa);

        readonly List<LooseBud> loose = new List<LooseBud>();
        readonly Stack<LooseBud> pool = new Stack<LooseBud>();
        float shotCd, warnT, saleAcc, saleT, lastSale = -10;
        int sellIdx;
        bool wasSuck;
        float saveT;

        // cogollos sueltos por raza: malla y materiales (normal y dorado) que se cambian al reusar del pool
        Mesh[] razaMesh;
        Material[][] razaMats, razaMatsGold;
        // qué raza entró al tanque, en orden (solo en memoria: lo guardado de antes cuenta como raza 0)
        readonly List<int> tank = new List<int>();
        public int TankTop => tank.Count > 0 ? tank[tank.Count - 1] : 0;
        public IReadOnlyList<int> Tank => tank;   // la raza de cada cogollo del tanque, en el orden en que entraron
        public void TankAdd(int raza, int n) { for (int i = 0; i < n; i++) tank.Add(raza); S.bag += n; }   // para las capturas automáticas

        Vector3 Hop => hopperMouth ? hopperMouth.position : new Vector3(4.4f, 1.4f, -7.8f);

        void Awake()
        {
            I = this;
            S = GameState.Load();
            Application.targetFrameRate = 120;
            PrepRazas();
        }

        void PrepRazas()
        {
            if (looseBudPrefabsRaza == null || looseBudPrefabsRaza.Length == 0) return;
            int n = looseBudPrefabsRaza.Length;
            razaMesh = new Mesh[n]; razaMats = new Material[n][]; razaMatsGold = new Material[n][];
            for (int i = 0; i < n; i++)
            {
                var pf = looseBudPrefabsRaza[i]; if (!pf) continue;
                var mf = pf.GetComponentInChildren<MeshFilter>(); var r = pf.GetComponentInChildren<Renderer>();
                if (!mf || !r) continue;
                razaMesh[i] = mf.sharedMesh;
                razaMats[i] = r.sharedMaterials;
                razaMatsGold[i] = (Material[])r.sharedMaterials.Clone();
                if (looseGoldMaterial) razaMatsGold[i][0] = looseGoldMaterial;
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
            if (fumada != null) { if (fumada.Pitar()) sfx?.Llevar(); return; }
            if (pegueT > Fumar.Fundido) { pegueT = Fumar.Fundido; return; }
            if (!Fumar.Puede(S, out string porQue)) { hud?.Toast(porQue, 3.5f); return; }
            S.bag--; S.gold = Mathf.Min(S.gold, S.bag);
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
            if (fumada != null)
            {
                var f = fumada;
                var e = f.Tick(dt);
                Vector3 tip = viewModel && viewModel.porroPunta ? viewModel.PorroPuntaPos : camPos + fwd * 0.4f;
                if ((e & Fumada.Evento.Saca) != 0) sfx?.Llevar();
                if ((e & Fumada.Evento.Llama) != 0) sfx?.Encendedor();
                if (f.Llama && viewModel) fx?.Llama(viewModel.LlamaPos, dt);
                if ((e & Fumada.Evento.Prende) != 0) { sfx?.Prender(); fx?.Chispas(tip, 7); }
                if ((e & Fumada.Evento.Inhala) != 0) sfx?.Pitada();
                if (f.ConPorro && f.Encendido && f.Boca < 0.85f) fx?.Humo(tip, dt, 0.35f + 0.9f * f.Brasa);
                if ((e & Fumada.Evento.Pega) != 0) Pega(f, boca, fwd);
                if ((e & Fumada.Evento.Anillo) != 0)
                {
                    fx?.Anillo(boca + fwd * 0.06f, (fwd + Vector3.up * 0.06f).normalized, cam.right, cam.up);
                    sfx?.Anillo();
                }
                if ((e & Fumada.Evento.Suelta) != 0)
                {
                    viewModel?.SoltarColilla(fwd * 1.5f + cam.right * 0.5f + Vector3.up * 1.5f, Random.onUnitSphere * 14f, f.Largo, fx, player ? player.GetComponent<Collider>() : null);
                    sfx?.Tirar();
                }
                if ((e & Fumada.Evento.Termina) != 0) fumada = null;
            }
            if (exhala > 0) { exhala -= dt; fx?.Exhalar(boca, fwd, dt, exhalaK * Mathf.Clamp01(exhala / 0.35f)); }
            pegueT = Mathf.Max(0, pegueT - dt); pegueEdad += dt;
            int r = PegueRaza;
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
            field.Sync(S, false); corrales?.Sync(S, false);
            hud?.Bind(this);
            SetPaused(true);
        }

        public void SetPaused(bool p) { ui.Set(UiPanel.Pausa, p); ApplyUi(); }
        public void OpenShop(bool open) { ui.Set(UiPanel.Mostrador, open); ApplyUi(); }
        public void Escape() { ui.Escape(); ApplyUi(); }
        // La pantalla de raza nueva se abre sola al comprar un corral y se cierra con Seguir, Enter, E o Esc.
        int nuevaRaza = -1;
        public bool NuevaRazaOpen => ui.IsOpen(UiPanel.NuevaRaza);
        public void ShowNuevaRaza(int c) { nuevaRaza = c; ui.Open(UiPanel.NuevaRaza); ApplyUi(); }
        public void CloseNuevaRaza() { ui.Close(UiPanel.NuevaRaza); ApplyUi(); }

        // Un solo lugar que deja cursor, movimiento, sonido y HUD de acuerdo con los paneles abiertos.
        void ApplyUi()
        {
            Cursor.lockState = ui.Any ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = ui.Any;
            player.inputBlocked = ui.Any;
            hud?.ShowPause(Paused);
            hud?.ShowShop(ShopOpen);
            hud?.ShowNuevaRaza(NuevaRazaOpen ? nuevaRaza : -1);
            if (Paused) sfx?.SetVacuum(false, 0);
        }

        bool NearShop => shopSpot && Flat(player.transform.position - shopSpot.position) < 2.6f;
        // Corral cuyo cartel está al alcance, o -1.
        public int NearCartel
        {
            get
            {
                var pp = player.transform.position;
                var mira = new Vector2(Mathf.Sin(player.yaw), Mathf.Cos(player.yaw));
                return Corrales.CartelMirado(new Vector2(pp.x, pp.z), mira, 2.2f);
            }
        }
        bool NearHop => Flat(player.transform.position - Hop) < 3.6f;
        static float Flat(Vector3 d) => Mathf.Sqrt(d.x * d.x + d.z * d.z);

        void Update()
        {
            var kb = Keyboard.current; var mouse = Mouse.current;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame) Escape();
                if (NuevaRazaOpen && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)) CloseNuevaRaza();
                else if (kb.eKey.wasPressedThisFrame && !Paused)
                {
                    if (ShopOpen) OpenShop(false);
                    else if (NearShop) OpenShop(true);
                    else if (NearCartel >= 0) { var k = Economy.OfertaCartel(S, NearCartel); if (k != null) Buy(k); }
                }
                if (kb.mKey.wasPressedThisFrame)
                {
                    bool callar = sfx ? !sfx.muted : !(musica && musica.muted);
                    if (sfx) sfx.muted = callar;
                    if (musica) musica.muted = callar;
                }
                if (kb.nKey.wasPressedThisFrame && musica) { var r = musica.Siguiente(); if (r != null) hud?.Toast(r, 3.5f); }
                if (kb.tabKey.wasPressedThisFrame && ui.Top == UiPanel.Mostrador) hud?.NextTab(kb.shiftKey.isPressed);
                if (kb.gKey.wasPressedThisFrame && !ui.Any) FumarTecla();
                if (fumada != null && fumada.EnLaMano && !ui.Any && (kb.fKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame)) TirarPorro();
            }
            if (Paused) { hud?.Tick(dt); return; }
            TimbaTick(dt);
            if (!ui.Any && Cursor.lockState != CursorLockMode.Locked && mouse != null && mouse.leftButton.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; return; }
            if (fumada != null && fumada.EnLaMano && !ui.Any && mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) TirarPorro();

            S.time += dt;
            player.Tick(dt, Economy.Speed(S.Lv("zap")));
            var cam = player.cam.transform;
            Vector3 camPos = cam.position, fwd = cam.forward;
            var T = Tool;

            FumarTick(dt, camPos, fwd, cam);
            viewModel?.Tick(dt, this);
            nozzleWorld = viewModel && viewModel.NozzleTip ? viewModel.NozzleTip.position : cam.TransformPoint(new Vector3(0.16f, -0.3f, 0.42f));

            field.Tick(dt, S, player.transform.position, targets, candidate, pegue ? pegue.Danza : 0);

            // ---------- cosechar ----------
            var R = Economy.GetReach(S);
            bool inputSuck = !ShopOpen && fumada == null && ((mouse != null && mouse.leftButton.isPressed) || (kb != null && kb.fKey.isPressed));
            sucking = inputSuck;
            full = S.bag >= Economy.Capacity(S);
            warnT -= dt; candidate = null;

            if (!inputSuck && wasSuck && T != ToolKind.Mano && S.Has("justo") && targets.Count > 0 && prog >= Economy.Justo && prog < 1) DoCut(true);
            if (inputSuck && full)
            {
                ClearTargets(); prog = 0;
                if (warnT <= 0) { sfx?.Thud(); warnT = 1.2f; viewModel?.TankFlash(); hud?.Toast($"{Economy.BagName(T)} lleno. Andá a vender a la tolva.", 2.5f); }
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
                foreach (var p in field.plants)
                    if (p.g >= 1 && p.res == null) { var (a, d) = PlantAng(p, camPos, fwd); if (d < R.R && a < ba) { ba = a; best = p; } }
                candidate = best;
            }
            wasSuck = inputSuck;
            sfx?.SetVacuum(inputSuck && !full && T == ToolKind.Aspiradora, targets.Count > 0 ? prog : 0);

            // ---------- disparar ----------
            shotCd -= dt;
            bool shoot = !ShopOpen && fumada == null && ((mouse != null && mouse.rightButton.isPressed) || (kb != null && kb.qKey.isPressed));
            bool nh = NearHop;
            if (shoot && S.bag > 0 && shotCd <= 0)
            {
                // venta por mayor: cada tiro lleva un paquete entero (o lo que quede en el tanque)
                int n = Mathf.Min(Economy.Junta(S), S.bag), ng = 0, raza = 0; float valor = 0;
                for (int k = 0; k < n; k++)
                {
                    bool g1 = S.gold > 0 && Random.value < (float)S.gold / S.bag;
                    if (g1) { S.gold--; ng++; }
                    S.bag--; S.gold = Mathf.Min(S.gold, S.bag);
                    int rz = TakeFromTank(); if (rz > raza) raza = rz;
                    valor += Economy.ValorCogollo(S, rz) * (g1 ? Economy.GoldMult : 1);
                }
                bool gold = ng > 0;
                shotCd = nh ? (T == ToolKind.Aspiradora ? 1 / 30f : 1 / 16f) : (T == ToolKind.Aspiradora ? 1 / 7f : 1 / 5f);
                Vector3 v;
                if (nh)
                {
                    const float tt = 0.42f; var h = Hop;
                    v = new Vector3((h.x - nozzleWorld.x) / tt, (h.y - 0.05f - nozzleWorld.y) / tt + 6 * tt, (h.z - nozzleWorld.z) / tt) + new Vector3(Random.Range(-0.3f, 0.3f), 0, Random.Range(-0.3f, 0.3f));
                }
                else v = fwd * (T == ToolKind.Aspiradora ? 15 : 8) + Vector3.up * 1.6f + player.velocity;
                var sb = Spawn(nozzleWorld, v, gold, 0, 0.5f, false, raza);
                sb.n = n; sb.ng = ng; sb.valor = valor;
                if (n > 1 && sb.t) sb.t.localScale = sb.s0 * (1 + 0.45f * Mathf.Log(n, 5));   // el paquete se ve más grande
                viewModel?.Kick(); sfx?.Shot();
            }

            // ---------- cogollos sueltos ----------
            int room = Economy.Capacity(S) - S.bag;
            var hop = Hop;
            for (int i = 0; i < loose.Count; i++)
            {
                var b = loose[i];
                b.age += dt; b.pull = Mathf.Max(0, b.pull - dt); b.shot = Mathf.Max(0, b.shot - dt);
                bool att = false;
                if (b.grab && b.age > 3) b.grab = false;
                if (b.shot <= 0 && (b.grab || (inputSuck && room > 0)))
                {
                    Vector3 dv = b.p - nozzleWorld; float d = dv.magnitude;
                    if (b.grab || (d < R.R + 1 && (b.pull > 0 || Angle(b.p, camPos, fwd) < R.Cone * 1.6f)))
                    {
                        att = true; b.rest = false;
                        dv *= -1f / Mathf.Max(d, 1e-4f);
                        b.v += dv * (55 + 20 / (d + 0.3f)) * dt;
                        b.v *= Mathf.Exp(-3.5f * dt);
                        if (d < 0.42f)
                        {
                            b.dead = true;
                            if (b.n > 1)
                            {
                                // un paquete que volvió al tanque: entra entero
                                S.bag += b.n; S.gold += b.ng; for (int k = 0; k < b.n; k++) tank.Add(b.raza);
                                viewModel?.TankFlash(); sfx?.Gulp((float)S.bag / Economy.Capacity(S));
                            }
                            else if (S.bag < Economy.Capacity(S) || b.grab)
                            {
                                S.bag++; tank.Add(b.raza); viewModel?.TankFlash(); sfx?.Gulp((float)S.bag / Economy.Capacity(S));
                                if (b.gold) { S.gold++; sfx?.Gold(); hud?.Toast($"Cogollo dorado. En la tolva vale {Economy.GoldMult:0} veces más.", 3); }
                            }
                        }
                    }
                }
                if (!att && !b.rest)
                {
                    b.v.y -= 12 * dt;
                    Vector3 th = new Vector3(hop.x, hop.y - 0.5f, hop.z) - b.p; float dh = th.magnitude;
                    if (dh < 2.4f && b.pull <= 0) { th.y *= 0.3f; b.v += th.normalized * 14 * dt; }
                }
                if (!b.rest) { b.p += b.v * dt; b.q = b.q * Quaternion.Euler(b.w * dt * Mathf.Rad2Deg); }
                // venta en la tolva
                if (!b.dead && Flat(b.p - hop) < 0.66f && b.p.y < hop.y + 0.12f && b.p.y > 0.7f)
                {
                    b.dead = true;
                    float val = b.valor > 0 ? b.valor : Economy.ValorCogollo(S, b.raza) * (b.gold ? Economy.GoldMult : 1);
                    Earn(val); S.sold += b.n; saleAcc += val; saleT = 1.6f;
                    if (S.time - lastSale > 0.8f) sellIdx = 0;
                    sfx?.Cash(sellIdx++); lastSale = S.time;
                    fx?.Burst(hop, b.gold ? 18 : 3, b.gold ? Fx.GoldColors : Fx.CoinColors, b.gold ? 4 : 2.5f);
                    hud?.SaleFloat(hop + Vector3.up * 0.9f, saleAcc);
                }
                // piso
                float floor = GroundShape.Height(b.p.x, b.p.z) + 0.06f;
                if (b.p.y < floor)
                {
                    b.p.y = floor; if (b.v.y < 0) b.v.y *= -0.35f; b.v.x *= 0.75f; b.v.z *= 0.75f; b.w *= 0.6f;
                    if (Mathf.Abs(b.v.y) < 0.6f && new Vector2(b.v.x, b.v.z).magnitude < 0.3f) { b.rest = true; b.v = Vector3.zero; }
                }
                CollideBud(b);
                if (b.gold && !b.dead) fx?.Sparkle(b.p, dt);
                if (b.t) { b.t.SetPositionAndRotation(b.p, b.q); }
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
            var b = AngTo(new Vector3(p.root.position.x, top.y * 0.62f, p.root.position.z), camPos, fwd);
            return b.a < a.a ? b : a;
        }
        static bool Bad(Plant p, Reach R, Vector3 camPos, Vector3 fwd) { var (a, d) = PlantAng(p, camPos, fwd); return a > R.Cone * 1.7f || d > R.R * 1.15f; }

        void PickTargets(Reach R, Vector3 camPos, Vector3 fwd)
        {
            var T = Tool; int y = Economy.YieldP(S.Lv("rinde"));
            int max = Mathf.Min(R.N, Mathf.CeilToInt((Economy.Capacity(S) - S.bag) / (float)y));
            if (max <= 0) return;
            var c = new List<(Plant p, float a)>();
            foreach (var p in field.plants) if (p.g >= 1 && p.res == null) { var (a, d) = PlantAng(p, camPos, fwd); if (d < R.R && a < R.Cone) c.Add((p, a)); }
            c.Sort((a, b) => a.a.CompareTo(b.a));
            int take = T == ToolKind.Tijeras ? 1 : max;
            for (int i = 0; i < c.Count && i < take; i++) targets.Add(c[i].p);
            if (T == ToolKind.Tijeras && targets.Count > 0 && max > 1)
            {
                var o = targets[0]; var pp = player.transform.position;
                var near = field.plants.FindAll(p => p != o && p.g >= 1 && p.res == null && Mathf.Sqrt((p.x - o.x) * (p.x - o.x) + (p.z - o.z) * (p.z - o.z)) < 1.75f);
                near.Sort((a, b) => Flat(a.root.position - pp).CompareTo(Flat(b.root.position - pp)));
                for (int i = 0; i < near.Count && i < max - 1; i++) targets.Add(near[i]);
            }
            foreach (var p in targets) p.res = "P";
        }

        void ClearTargets() { foreach (var p in targets) if (ReferenceEquals(p.res, "P")) p.res = null; targets.Clear(); }

        void PopPlant(Plant p, bool byPlayer, int extra)
        {
            int y = Economy.YieldP(S.Lv("rinde")) + extra;
            bool grab = Tool != ToolKind.Aspiradora;
            for (int s = 0; s < y; s++)
            {
                Vector3 sp = p.SlotPos(s);
                bool gold = p.gold && s == 0;
                Vector3 v = (nozzleWorld - sp).normalized * 3 + new Vector3(Random.Range(-0.6f, 0.6f), 2.2f, Random.Range(-0.6f, 0.6f));
                Spawn(sp, v, gold, 1.6f, 0, grab, p.raza);
            }
            if (p.gold) fx?.Burst(p.Top, 14, Fx.GoldColors, 3);
            p.g = 0; p.res = null; p.tug = 0; p.gold = false; S.cuts++;
            if (byPlayer && !grab) player.fovKick = 1;
            fx?.Burst(p.Top, byPlayer ? 12 : 6, Fx.LeafColors, 2.4f);
        }

        void DoCut(bool justo)
        {
            var T = Tool; int n = targets.Count; var top = targets[0].Top;
            foreach (var p in targets.ToArray()) PopPlant(p, true, justo ? 1 : 0);
            targets.Clear(); prog = 0;
            if (T == ToolKind.Tijeras) { sfx?.Snip(); viewModel?.Snip(); }
            else sfx?.Pop();
            if (justo) { sfx?.Justo(); S.jn++; hud?.FloatText(top + Vector3.up * 0.25f, "Corte justo", new Color(1f, 0.8f, 0.24f)); }
            if (T != ToolKind.Aspiradora) viewModel?.Kick(0.8f);
            player.shake = T == ToolKind.Aspiradora ? (n > 1 ? 0.6f : 0.3f) : 0.12f;
        }

        // ---------- cogollos sueltos: pool ----------
        LooseBud Spawn(Vector3 p, Vector3 v, bool gold, float pull, float shot, bool grab, int raza)
        {
            var b = pool.Count > 0 ? pool.Pop() : new LooseBud();
            b.n = 1; b.ng = 0; b.valor = 0;
            b.p = p; b.v = v; b.q = Random.rotation; b.w = new Vector3(Random.Range(-9f, 9f), Random.Range(-9f, 9f), Random.Range(-9f, 9f));
            b.pull = pull; b.shot = shot; b.rest = false; b.age = 0; b.gold = gold; b.grab = grab; b.dead = false; b.raza = raza;
            if (!b.t)
            {
                var go = looseBudPrefab ? Instantiate(looseBudPrefab, transform) : GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "CogolloSuelto";
                if (!looseBudPrefab) { go.transform.localScale = Vector3.one * 0.1f; Destroy(go.GetComponent<Collider>()); }
                b.t = go.transform; b.r = go.GetComponentInChildren<Renderer>(); b.mf = go.GetComponentInChildren<MeshFilter>();
                b.s0 = b.t.localScale;
            }
            b.t.localScale = b.s0;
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

        void Recycle(int i)
        {
            var b = loose[i]; loose.RemoveAt(i);
            if (b.t) b.t.gameObject.SetActive(false);
            pool.Push(b);
        }

        void CollideBud(LooseBud b)
        {
            for (int k = 0; k < budBlockers.Length; k++)
            {
                var x = budBlockers[k];
                if (!x.Contains(b.p)) continue;
                float top = x.max.y;
                if (k > 0 && b.p.y > top - 0.18f) { b.p.y = top; if (b.v.y < 0) b.v.y *= -0.3f; b.v.x *= 0.8f; b.v.z *= 0.8f; }
                else { b.v.x *= -0.4f; b.v.z *= -0.4f; b.p += b.v * 0.02f; }
            }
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
                if (Tool != before) { viewModel?.SwitchTool(Tool); hud?.Toast(Tool == ToolKind.Aspiradora ? "La aspiradora anda. Clic izquierdo aspira, clic derecho dispara a la tolva." : "Tijeras nuevas. Mantené el clic para cortar la planta entera.", 5); }
                if (key == "campo") { S.won = true; hud?.Toast($"Fin de la demo. Tiempo de juego: {Economy.Clock(S.time)}.", 8); }
            }
            if (key.StartsWith("corral")) sfx?.NuevaRaza(); else sfx?.Buy();
            S.Save();
            hud?.RefreshShop();
            return true;
        }

        public void ResetGame()
        {
            GameState.Wipe(); S = new GameState(); tank.Clear();
            foreach (var p in field.all) { p.g = 1; p.res = null; p.tug = 0; p.gold = Random.value < Economy.GoldChance; }
            field.Sync(S, false); corrales?.Sync(S, false);
            for (int i = loose.Count - 1; i >= 0; i--) Recycle(i);
            targets.Clear(); prog = 0; fumada = null; pegueT = 0; pegueEdad = 0; pegueRaza = -1; exhala = 0;
            viewModel?.SwitchTool(Tool);
            hud?.RefreshShop();
        }
    }
}
