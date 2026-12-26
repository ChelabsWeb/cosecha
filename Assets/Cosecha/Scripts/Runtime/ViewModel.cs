// Primera persona: brazo derecho + herramienta. Animación procedural (balanceo, retroceso, dedos, tijeras, tanque).
using System;
using UnityEngine;

namespace Cosecha
{
    [Serializable]
    public sealed class ToolPose
    {
        public Vector3 position = new Vector3(0.2f, -0.3f, 0.45f);
        public Vector3 euler;
        [Range(0, 1)] public float grip = 0.2f;   // cierre de dedos en reposo
        public Vector3 armPosition;                // brazo relativo a la raíz: la mano tiene que caer en el agarre de la herramienta
        public Vector3 armEuler;
    }

    public sealed class ViewModel : MonoBehaviour
    {
        [Header("Piezas")]
        public Transform arm;                 // raíz del ArmR (instancia del FBX)
        public Transform gripSocket;          // hijo del hueso Hand donde se cuelgan las herramientas
        public Transform scissors, vacuum;
        public Transform bladeUpper, bladeLower;
        public Transform trigger, tankFill;
        public Renderer tankFillRenderer;
        public Transform nozzleTip;
        [Header("Manguera")]
        public Transform manguera, mangueraTip, mangueraTrigger;   // Manguera.fbx: la pistola de riego (misma empuñadura que la aspiradora)
        [Header("Gomera")]
        public Transform gomera, gomeraTip, gomeraBolsa, gomeraPiedra;   // Gomera.fbx (cotorras.py)
        public Transform puntaI, puntaD, bolsaI, bolsaD;                  // donde se atan las gomas, en la horqueta y en la bolsa
        public LineRenderer gomaI, gomaD;
        public Vector3 tironMano = new Vector3(0.03f, -0.07f, 0.14f);    // a dónde llega la bolsa estirada (espacio de la cámara)
        public Vector3 gomeraApunta = new Vector3(-0.07f, 0.045f, 0.02f); // estirando, la gomera se va al centro para apuntar
        public const float AnchoGoma = 0.0075f;   // las gomas de la gomera de mano, sin estirar
        Vector3 bolsaRest, bolsaA, bolsaB; float tiron, tironV;   // bolsaA/B: las puntas de la bolsa (de su malla, local)
        [Header("Fumar")]
        public Transform porro, porroPunta;           // Porro.fbx: va en la pinza del pulgar y el índice mientras dura la fumada
        public Renderer porroBrasa;
        // Pose de "porro en la boca" (la calcula Editor/PoseSolver.Todo): el filtro va a bocaPunto (espacio cámara)
        // y la mano gira bocaEuler: brasa adelante y apenas arriba, los dedos abajo sin tapar la vista.
        public Vector3 bocaPunto = new Vector3(0f, -0.11f, 0.15f);
        public Vector3 bocaEuler = new Vector3(-51f, 25f, -21f);
        public Vector3 porroOffset = new Vector3(0f, 0f, 0f);              // ajuste fino entre los dedos (espacio de la mano)
        // Pinza: el porro se agarra con las yemas del pulgar y del índice (la calcula Editor/PoseSolver.Pinza).
        // pinzaEuler = giro extra de cada falange sobre su reposo: Thumb1..3, Index1..3. El resto de los dedos se recoge.
        public Vector3[] pinzaEuler =
        {
            new Vector3(1.64f, 25.74f, -6.03f), new Vector3(16.95f, 0f, 0f), new Vector3(355f, 0f, 0f),
            new Vector3(12.95f, 343.66f, 331.24f), new Vector3(83.5f, 0f, 0f), new Vector3(355f, 0f, 0f),
        };
        [Range(0, 1)] public float pinzaResto = 0.35f;
        public Vector3 manoPorroEuler = new Vector3(-28f, 36f, -40f);                                       // giro de la mano en reposo con el porro
        public Vector3 manoPorroOffset = new Vector3(-0.1209f, -0.0844f, -0.0294f);                                      // y cuánto se corre para que la pinza quede a la vista
        public float pinzaAtras = 0.003f;                                   // cuánto queda el filtro detrás de las yemas
        public Vector3 ocultaOffset = new Vector3(0.02f, -0.24f, -0.05f);   // mano abajo, fuera de cuadro, para cambiar
        public Vector3 ocultaEuler = new Vector3(28f, 0f, 6f);
        public Vector3 tiroOffset = new Vector3(0.01f, -0.015f, 0.05f);       // latigazo al tirar la colilla
        public Vector3 tiroEuler = new Vector3(12f, -6f, -8f);
        public Vector3 PorroPuntaPos => AlMundo(porroPunta ? porroPunta.position : transform.position);
        // encendedor (se arma en tiempo de juego, colgado de la cámara)
        Transform encendedor; Light luz;
        public Vector3 LlamaPos => AlMundo(encendedor ? encendedor.position + encendedor.up * 0.012f : transform.position);
        // para achicar el porro a medida que se fuma
        Renderer papelR; int ceniza = -1;      // la banda de ceniza de la punta también brilla (se ve aunque la brasa mire para otro lado)
        Transform papel; Vector3 papelRest, puntaRest, brasaRest, ejeRoot; float largoU; int ejePapel, ejeIdx = 1;
        public Vector3 scissorsAxis = Vector3.right;
        public float scissorsOpen = 28f;
        public Vector3 triggerAxis = Vector3.right;
        public Vector3 fingerAxis = Vector3.right;
        public float fingerMaxAngle = 80f;

        [Header("Poses por herramienta")]
        public ToolPose handPose = new ToolPose { position = Vector3.zero, grip = 0.15f };
        public ToolPose scissorsPose = new ToolPose { position = Vector3.zero, grip = 0.85f };
        public ToolPose vacuumPose = new ToolPose { position = Vector3.zero, grip = 0.9f };
        public ToolPose mangueraPose = new ToolPose { position = Vector3.zero, grip = 0.9f };
        public ToolPose gomeraPose = new ToolPose { position = Vector3.zero, grip = 0.95f };

        // En tercera persona (Tercera.cs) estas manos no se ven: los cogollos, lo aspirado y el agua van a la mano del cuerpo.
        [System.NonSerialized] public Transform bocaTercera;
        public Transform NozzleTip => bocaTercera ? bocaTercera : current == ToolKind.Aspiradora ? nozzleTip : null;
        public Transform MangueraTip => current == ToolKind.Manguera ? (bocaTercera ? bocaTercera : mangueraTip) : null;

        ToolKind current = (ToolKind)(-1);
        Transform[][] fingers;               // [dedo][falange]
        Quaternion[][] fingerRest;
        Quaternion bladeURest, bladeLRest, triggerRest, mTriggerRest;
        Vector3 tankFillRest;
        Color tankCol;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        float kick, snip, reach, tankFlash, lagX, lagY, curl, open, pinza;
        Vector3[] distalLocal, padLocal;      // por dedo: hacia la punta y hacia la yema, en el espacio de la falange distal
        float escalaMano = 1f;
        Quaternion lastCam;
        MaterialPropertyBlock mpb;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly string[] FingerNames = { "Thumb", "Index", "Middle", "Ring", "Pinky" };

        void Awake() => Init();
        Guante guante;
        void Start() { if (Application.isPlaying && arm && !guante) guante = Guante.Armar(arm, null); }

        void Init()
        {
            mpb = new MaterialPropertyBlock(); tankCol = Razas.TanqueColor(0);
            if (arm)
            {
                fingers = new Transform[5][]; fingerRest = new Quaternion[5][];
                for (int f = 0; f < 5; f++)
                {
                    fingers[f] = new Transform[3]; fingerRest[f] = new Quaternion[3];
                    for (int k = 0; k < 3; k++)
                    {
                        var t = PlantField.FindDeep(arm, FingerNames[f] + (k + 1));
                        fingers[f][k] = t; if (t) fingerRest[f][k] = t.localRotation;
                    }
                }
                MedirYemas();
            }
            if (bladeUpper) bladeURest = bladeUpper.localRotation;
            if (bladeLower) bladeLRest = bladeLower.localRotation;
            if (trigger) triggerRest = trigger.localRotation;
            if (mangueraTrigger) mTriggerRest = mangueraTrigger.localRotation;
            if (gomeraBolsa)
            {
                bolsaRest = gomeraBolsa.localPosition;
                // las gomas se atan en las dos puntas de la bolsa: el eje largo de su malla
                var mf = gomeraBolsa.GetComponent<MeshFilter>();
                if (mf && mf.sharedMesh)
                {
                    var b = mf.sharedMesh.bounds; var e = b.extents;
                    Vector3 eje = e.x >= e.y && e.x >= e.z ? new Vector3(e.x, 0, 0) : e.y >= e.z ? new Vector3(0, e.y, 0) : new Vector3(0, 0, e.z);
                    bolsaA = b.center + eje * 0.9f; bolsaB = b.center - eje * 0.9f;
                    // A queda del lado de PuntaI (en reposo: la bolsa después solo se traslada)
                    if (puntaI && (gomeraBolsa.TransformPoint(bolsaA) - puntaI.position).sqrMagnitude > (gomeraBolsa.TransformPoint(bolsaB) - puntaI.position).sqrMagnitude)
                    { var x = bolsaA; bolsaA = bolsaB; bolsaB = x; }
                }
            }
            if (tankFill) tankFillRest = tankFill.localScale;
            lastCam = transform.parent ? transform.parent.rotation : Quaternion.identity;
            if (porro && porroPunta)
            {
                papel = PlantField.FindDeep(porro, "Porro_Papel");
                puntaRest = porroPunta.localPosition; ejeRoot = puntaRest.normalized; largoU = puntaRest.magnitude * 0.096f / 0.1f;
                ejeIdx = MayorEje(ejeRoot);
                if (porroBrasa) brasaRest = porroBrasa.transform.localPosition;
                if (papel) { papelRest = papel.localScale; ejePapel = MayorEje(Quaternion.Inverse(papel.localRotation) * ejeRoot); papelR = papel.GetComponent<Renderer>(); ceniza = IndiceCeniza(papelR); }
            }
        }

        static int MayorEje(Vector3 v) { v = new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)); return v.x >= v.y && v.x >= v.z ? 0 : v.y >= v.z ? 1 : 2; }

        public void SwitchTool(ToolKind t)
        {
            current = t;
            if (scissors) scissors.gameObject.SetActive(t == ToolKind.Tijeras);
            if (vacuum) vacuum.gameObject.SetActive(t == ToolKind.Aspiradora);
            if (manguera) manguera.gameObject.SetActive(t == ToolKind.Manguera);
            if (gomera) gomera.gameObject.SetActive(t == ToolKind.Gomera);
            kick = 1f;
        }

        void PlaceArm(ToolPose pose)
        {
            if (!arm) return;
            arm.localPosition = pose.armPosition;
            arm.localRotation = Quaternion.Euler(pose.armEuler);
        }

        public void ApplyCurl(float c)
        {
            if (fingers == null) return;
            for (int f = 0; f < 5; f++)
                for (int k = 0; k < 3; k++)
                {
                    var t = fingers[f][k]; if (!t) continue;
                    float a = fingerMaxAngle * c * (f == 0 ? 0.55f : 1f) * (k == 0 ? 0.8f : 1f);
                    t.localRotation = fingerRest[f][k] * Quaternion.AngleAxis(a, fingerAxis);
                }
        }

        // Pose estática para capturas en el editor (sin Game ni Tick).
        public void PreviewPose(ToolKind t)
        {
            if (fingers == null) Init();
            SwitchTool(t);
            var pose = Pose;
            transform.localPosition = pose.position;
            transform.localRotation = Quaternion.Euler(pose.euler);
            PlaceArm(pose);
            ApplyCurl(pose.grip);
        }

        // Pose estática con el porro (capturas): boca 0 = en reposo, 1 = en los labios; -1 solo recoloca el porro.
        public void PreviewPorro(float boca)
        {
            if (fingers == null) Init();
            if (boca >= 0)
            {
                PreviewPose(ToolKind.Mano);
                ApplyCurl(0.45f); ApplyPinza(1);
                transform.localPosition = handPose.position + manoPorroOffset;
                transform.localRotation = Quaternion.Euler(handPose.euler + manoPorroEuler);
                if (boca > 0 && PorroEn(out var f, out _)) LlevarABoca(boca, f);
            }
            if (!porro || !PorroEn(out var pos, out var rot)) return;
            porro.gameObject.SetActive(true);
            porro.rotation = rot; porro.position = pos;
        }

        public void Kick(float amount = 1f) => kick = Mathf.Max(kick, amount);
        public void Snip() => snip = 1f;
        public void TankFlash() => tankFlash = 1f;

        ToolPose Pose => current == ToolKind.Aspiradora ? vacuumPose : current == ToolKind.Manguera ? mangueraPose : current == ToolKind.Gomera ? gomeraPose
            : current == ToolKind.Tijeras ? scissorsPose : handPose;

        public void Tick(float dt, Game g)
        {
            var fu = g.FumadaActual;
            var tool = fu != null && !fu.MuestraHerramienta ? ToolKind.Mano : g.EnMano;
            if (current != tool) { SwitchTool(tool); kick = 0; }   // el cambio pasa con la mano abajo: sin sacudón
            if (guante) guante.Poner(g.S.Has("guantes"));
            bool conPorro = fu != null && fu.ConPorro;
            if (porro && porro.gameObject.activeSelf != conPorro) porro.gameObject.SetActive(conPorro);
            float boca = fu?.Boca ?? 0, oculta = fu?.Oculta ?? 0, tiro = fu?.Tiro ?? 0;
            pinza = Mathf.Lerp(pinza, conPorro ? 1 : 0, 1 - Mathf.Exp(-14 * dt));
            var pl = g.player;
            var pose = Pose;
            bool working = g.sucking && g.targets.Count > 0;

            kick = Mathf.Max(0, kick - dt * 7);
            snip = Mathf.Max(0, snip - dt * 6);
            tankFlash = Mathf.Max(0, tankFlash - dt * 4);
            reach = Mathf.Lerp(reach, working && current == ToolKind.Mano ? 1 : 0, 1 - Mathf.Exp(-10 * dt));

            // inercia de la mirada
            var camRot = transform.parent ? transform.parent.rotation : Quaternion.identity;
            var delta = Quaternion.Inverse(lastCam) * camRot; lastCam = camRot;
            var de = delta.eulerAngles; float dx = Mathf.DeltaAngle(0, de.y), dy = Mathf.DeltaAngle(0, de.x);
            lagX = Mathf.Lerp(lagX, Mathf.Clamp(-dx * 0.6f, -6, 6), 1 - Mathf.Exp(-8 * dt));
            lagY = Mathf.Lerp(lagY, Mathf.Clamp(-dy * 0.6f, -6, 6), 1 - Mathf.Exp(-8 * dt));

            float hs = Mathf.Min(1, pl.HorizontalSpeed / 4f);
            float bx = Mathf.Cos(pl.bob * 0.5f) * 0.012f * hs, by = -Mathf.Abs(Mathf.Sin(pl.bob * 0.5f)) * 0.014f * hs;
            float breathe = Mathf.Sin(Time.time * 1.6f) * 0.003f;

            Vector3 pos = pose.position + new Vector3(bx + lagX * 0.002f, by + breathe + lagY * 0.002f, -kick * 0.05f);
            pos += new Vector3(-0.02f, 0.05f, 0.14f) * reach;                       // la mano se estira hacia la planta
            pos += ocultaOffset * oculta + tiroOffset * tiro + manoPorroOffset * pinza;
            Vector3 eul = pose.euler + new Vector3(-kick * 8f + lagY, lagX, lagX * 0.5f) + ocultaEuler * oculta + tiroEuler * tiro + manoPorroEuler * pinza;
            if (current == ToolKind.Aspiradora && g.sucking && !g.full)
            {
                float j = 0.0025f;
                pos += new Vector3(UnityEngine.Random.Range(-j, j), UnityEngine.Random.Range(-j, j), 0);
                eul += new Vector3(0, 0, Mathf.Sin(Time.time * 50) * 0.6f);
            }
            if (current == ToolKind.Gomera)
            {
                float k = Mathf.Max(0, tiron);
                pos += gomeraApunta * k;
                eul += new Vector3(-3f, -2f, 0) * k + new Vector3(0, 0, Mathf.Sin(Time.time * 37) * 0.25f * k * k);   // estirada del todo, tiembla
            }
            if (current == ToolKind.Manguera && g.regando)
            {
                pos += new Vector3(0, 0.004f * Mathf.Sin(Time.time * 31), -0.006f);   // el chorro empuja apenas
                eul += new Vector3(-1.5f, 0, Mathf.Sin(Time.time * 23) * 0.3f);
            }
            transform.localPosition = pos;
            transform.localRotation = Quaternion.Euler(eul);
            PlaceArm(pose);

            // dedos
            float target = conPorro ? 0.45f : fu != null && fu.estado == Fumada.Estado.Tirando ? 0.08f : pose.grip;
            if (current == ToolKind.Mano && working) target = Mathf.Lerp(0.35f, 1f, g.prog) + Mathf.Sin(Time.time * 30) * 0.03f;
            curl = Mathf.Lerp(curl, target, 1 - Mathf.Exp(-14 * dt));
            ApplyCurl(curl);
            ApplyPinza(pinza);
            if (conPorro && boca > 0.0001f && PorroEn(out var filtro, out _)) LlevarABoca(boca, filtro);

            if (conPorro) PorroTick(fu);
            EncendedorTick(fu, dt);

            // tijeras: se abren mientras apuntás, se cierran con el corte
            if (bladeUpper && bladeLower)
            {
                float wantOpen = current == ToolKind.Tijeras ? (working ? (1 - g.prog) : 0.35f) : 0;
                if (snip > 0) wantOpen = 0;
                open = Mathf.Lerp(open, wantOpen, 1 - Mathf.Exp(-(snip > 0 ? 40 : 12) * dt));
                bladeUpper.localRotation = bladeURest * Quaternion.AngleAxis(open * scissorsOpen * 0.5f, scissorsAxis);
                bladeLower.localRotation = bladeLRest * Quaternion.AngleAxis(-open * scissorsOpen * 0.5f, scissorsAxis);
            }

            // aspiradora: gatillo y tanque
            if (trigger) trigger.localRotation = triggerRest * Quaternion.AngleAxis(g.sucking ? 18f : 0f, triggerAxis);
            if (mangueraTrigger) mangueraTrigger.localRotation = mTriggerRest * Quaternion.AngleAxis(g.regando ? 18f : 0f, triggerAxis);
            GomeraTick(dt, g);
            if (tankFill)
            {
                float lvl = Mathf.Clamp01(g.S.bag / (float)Mathf.Max(1, Economy.Capacity(g.S)));
                var s = tankFillRest; s.y = Mathf.Max(0.001f, tankFillRest.y * lvl);
                tankFill.localScale = Vector3.Lerp(tankFill.localScale, s, 1 - Mathf.Exp(-10 * dt));
                if (tankFillRenderer)
                {
                    tankCol = Color.Lerp(tankCol, Razas.TanqueColor(g.TankTop), 1 - Mathf.Exp(-4 * dt));
                    tankFillRenderer.GetPropertyBlock(mpb);
                    mpb.SetColor(BaseColorId, tankCol);
                    mpb.SetColor(EmissionId, new Color(0.5f, 0.6f, 0.1f) * tankFlash + (g.full ? new Color(0.5f, 0.1f, 0.05f) * (0.5f + 0.5f * Mathf.Sin(Time.time * 8)) : Color.black));
                    tankFillRenderer.SetPropertyBlock(mpb);
                }
            }
        }

        // La gomera: la bolsa va hacia la cara mientras estirás; al soltar sale para adelante, se pasa y vuelve (un resorte).
        // Las gomas son dos líneas de la horqueta a la bolsa. La piedra se ve en la bolsa cuando está cargada.
        void GomeraTick(float dt, Game g)
        {
            if (!gomera || current != ToolKind.Gomera) { tiron = 0; tironV = 0; return; }
            Gomera.Resorte(ref tiron, ref tironV, g.Tension, dt);
            if (gomeraBolsa)
            {
                gomeraBolsa.localPosition = bolsaRest;
                Vector3 rest = gomeraBolsa.position;
                Vector3 cara = transform.parent ? transform.parent.TransformPoint(tironMano) : rest;
                gomeraBolsa.position = Vector3.LerpUnclamped(rest, cara, tiron * 0.92f);
            }
            if (gomeraPiedra) gomeraPiedra.gameObject.SetActive(g.GomeraCargada && tiron > -0.05f);
            if (gomeraBolsa && puntaI && puntaD)
            {
                // cada goma a su punta de la bolsa; estirada, la bolsa se cierra sobre la piedra
                float cierra = 1 - 0.45f * Mathf.Clamp01(tiron);
                Vector3 c = gomeraBolsa.position;
                Vector3 a = Vector3.LerpUnclamped(c, gomeraBolsa.TransformPoint(bolsaA), cierra), b = Vector3.LerpUnclamped(c, gomeraBolsa.TransformPoint(bolsaB), cierra);
                if (gomaI) { gomaI.SetPosition(0, puntaI.position); gomaI.SetPosition(1, a); }
                if (gomaD) { gomaD.SetPosition(0, puntaD.position); gomaD.SetPosition(1, b); }
            }
            float ancho = AnchoGoma * Gomera.Afina(tiron);
            if (gomaI) gomaI.widthMultiplier = ancho;
            if (gomaD) gomaD.widthMultiplier = ancho;
        }

        // El porro en la pinza de las yemas, con la brasa hacia afuera de la mano.
        void PorroTick(Fumada fu)
        {
            if (!porro || !PorroEn(out var pos, out var rot)) return;
            porro.rotation = rot; porro.position = pos;
            Acortar(fu.Largo);
            float b = fu.Encendido ? fu.Brasa : 0;
            if (porroBrasa) PintarBrasa(porroBrasa, b, mpb);
            PintarCeniza(papelR, ceniza, b, mpb);
        }

        // El filtro viaja derecho hasta la boca mientras la mano gira por el camino más corto (sin molinete).
        void LlevarABoca(float k, Vector3 filtroMundo)
        {
            Vector3 sl = Vector3.Scale(transform.localScale, transform.InverseTransformPoint(filtroMundo));   // filtro en la mano
            Quaternion qA = transform.localRotation, qB = Quaternion.Euler(Pose.euler + bocaEuler);
            Vector3 fA = transform.localPosition + qA * sl;
            Quaternion q = Quaternion.Slerp(qA, qB, k);
            Vector3 f = Vector3.Lerp(fA, bocaPunto, k);
            transform.localRotation = q; transform.localPosition = f - q * sl;
        }

        // Dónde va el porro: el filtro queda apenas detrás de la pinza que forman las yemas del pulgar y del índice,
        // y el porro sale hacia afuera de la mano (lejos de la palma), así nunca atraviesa los dedos.
        public bool PorroEn(out Vector3 pos, out Quaternion rot)
        {
            pos = default; rot = Quaternion.identity;
            if (fingers == null || !Yema(0, out var pT, out _) || !Yema(1, out var pI, out _)) return false;
            if (!manoHueso) manoHueso = PlantField.FindDeep(arm, "Hand");
            var m1 = fingers[2][0]; if (!manoHueso || !m1) return false;
            Vector3 pinzaP = (pT + pI) * 0.5f, linea = (pI - pT).normalized;
            Vector3 palma = Vector3.Lerp(manoHueso.position, m1.position, 0.6f);
            Vector3 eje = Vector3.ProjectOnPlane(pinzaP - palma, linea).normalized;
            rot = Quaternion.FromToRotation(Vector3.up, eje);                      // el FBX corre a lo largo de Y
            pos = pinzaP - eje * pinzaAtras * escalaMano + rot * porroOffset;
            return true;
        }

        // Largo de la falange distal respecto de la del medio, y radio de la yema (manos.py).
        static readonly float[] DistalRatio = { 0.78f, 0.825f, 0.795f, 0.786f, 0.879f };
        static readonly float[] YemaRadio = { 0.0118f, 0.0103f, 0.0106f, 0.0101f, 0.0091f };
        Transform manoHueso;

        // Mide, con la mano en reposo, hacia dónde apunta cada falange distal y de qué lado está la yema
        // (el lado hacia el que se mueve la punta al cerrar el dedo).
        void MedirYemas()
        {
            distalLocal = new Vector3[5]; padLocal = new Vector3[5];
            for (int f = 0; f < 5; f++)
            {
                var b2 = fingers[f][1]; var b3 = fingers[f][2]; if (!b2 || !b3) continue;
                Vector3 dir = (b3.position - b2.position).normalized;
                distalLocal[f] = b3.InverseTransformDirection(dir);
                Vector3 a = b3.position + dir * 0.02f;
                var r0 = b3.localRotation;
                b3.localRotation = r0 * Quaternion.AngleAxis(5f, fingerAxis);
                Vector3 b = b3.position + b3.TransformDirection(distalLocal[f]) * 0.02f;
                b3.localRotation = r0;
                padLocal[f] = b3.InverseTransformDirection((b - a).normalized);
            }
            if (fingers[1][1] && fingers[1][2]) escalaMano = Vector3.Distance(fingers[1][1].position, fingers[1][2].position) / 0.020f;
        }

        public Transform Dedo(int f, int j) => fingers != null ? fingers[f][j] : null;
        public float EscalaMano => escalaMano;

        // Centro de la yema del dedo f (en el mundo) y hacia dónde mira.
        public bool Yema(int f, out Vector3 pos, out Vector3 normal)
        {
            pos = normal = default;
            if (fingers == null || distalLocal == null) return false;
            var b2 = fingers[f][1]; var b3 = fingers[f][2]; if (!b2 || !b3) return false;
            float largo = Vector3.Distance(b2.position, b3.position) * DistalRatio[f];
            normal = b3.TransformDirection(padLocal[f]);
            pos = b3.position + b3.TransformDirection(distalLocal[f]) * largo * 0.68f + normal * YemaRadio[f] * escalaMano * 0.85f;
            return true;
        }

        // Lleva los dedos a la pinza (k = 0 deja lo que puso ApplyCurl, k = 1 es la pinza entera).
        public void ApplyPinza(float k)
        {
            if (fingers == null || k <= 0.0001f) return;
            for (int f = 0; f < 5; f++)
                for (int j = 0; j < 3; j++)
                {
                    var t = fingers[f][j]; if (!t) continue;
                    Quaternion meta = f < 2
                        ? fingerRest[f][j] * Quaternion.Euler(pinzaEuler != null && pinzaEuler.Length == 6 ? pinzaEuler[f * 3 + j] : Vector3.zero)
                        : fingerRest[f][j] * Quaternion.AngleAxis(fingerMaxAngle * pinzaResto * (j == 0 ? 0.8f : 1f), fingerAxis);
                    t.localRotation = Quaternion.Slerp(t.localRotation, meta, k);
                }
        }

        // La mano la dibuja otra cámara (FOV 58) encima de la principal (FOV 70 y cambia con el pegue). Para que el humo,
        // la llama o la colilla salgan justo donde se ve la brasa, se corre el punto como lo ve la cámara principal.
        Camera camMundo, camMano;
        public Vector3 AlMundo(Vector3 p)
        {
            if (!camMundo && transform.parent)
            {
                camMundo = transform.parent.GetComponent<Camera>();
                foreach (var c in transform.parent.GetComponentsInChildren<Camera>()) if (c != camMundo) camMano = c;
            }
            if (!camMundo || !camMano) return p;
            var t = camMundo.transform; Vector3 l = t.InverseTransformPoint(p);
            float k = Mathf.Tan(camMundo.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(camMano.fieldOfView * 0.5f * Mathf.Deg2Rad);
            l.x *= k; l.y *= k;
            return t.TransformPoint(l);
        }

        // Se consume desde la punta: el papel se achica hacia el filtro y la brasa lo sigue.
        void Acortar(float largo)
        {
            if (!papel || !porroPunta) return;
            var sc = papelRest; sc[ejePapel] *= largo; papel.localScale = sc;
            Vector3 corr = -ejeRoot * largoU * (1 - largo);
            porroPunta.localPosition = puntaRest + corr;
            if (porroBrasa) porroBrasa.transform.localPosition = brasaRest + corr;
        }

        // b: 0 apagada (ceniza), ~0.4 quieta, 1 chupando
        public static void PintarBrasa(Renderer r, float b, MaterialPropertyBlock mpb)
        {
            var c = b <= 0 ? new Color(0.36f, 0.33f, 0.31f) : Color.Lerp(new Color(0.62f, 0.3f, 0.2f), new Color(1f, 0.55f, 0.25f), b);
            float flick = 0.12f * Mathf.PerlinNoise(Time.time * 7f, 0.3f);
            var e = b <= 0 ? Color.black : new Color(1f, 0.29f, 0.06f) * (0.35f + 3.4f * b * b + flick);
            r.GetPropertyBlock(mpb); mpb.SetColor(BaseColorId, c); mpb.SetColor(EmissionId, e); r.SetPropertyBlock(mpb);
        }

        public static int IndiceCeniza(Renderer r)
        {
            if (!r) return -1;
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++) if (ms[i] && ms[i].name.Contains("Ceniza")) return i;
            return -1;
        }

        // la banda de ceniza: gris apagada, roja y con brillo cuando la brasa está viva
        public static void PintarCeniza(Renderer r, int idx, float b, MaterialPropertyBlock mpb)
        {
            if (!r || idx < 0) return;
            r.GetPropertyBlock(mpb, idx);
            mpb.SetColor(BaseColorId, b <= 0 ? new Color(0.56f, 0.54f, 0.52f) : Color.Lerp(new Color(0.5f, 0.3f, 0.25f), new Color(0.95f, 0.4f, 0.15f), b));
            mpb.SetColor(EmissionId, b <= 0 ? Color.black : new Color(1f, 0.25f, 0.05f) * (0.2f + 1.7f * b * b));
            r.SetPropertyBlock(mpb, idx);
        }

        // El encendedor sube desde abajo hasta quedar bajo la punta, prende y se va. Solo en juego.
        void EncendedorTick(Fumada fu, float dt)
        {
            float k = fu?.Encendedor ?? 0;
            if (k <= 0.001f) { if (encendedor && encendedor.gameObject.activeSelf) encendedor.gameObject.SetActive(false); return; }
            if (!encendedor) ArmarEncendedor();
            if (!encendedor) return;
            var cam = transform.parent;
            encendedor.gameObject.SetActive(true);
            encendedor.rotation = cam.rotation * Quaternion.Euler(0, -20, 8);
            encendedor.position = (porroPunta ? porroPunta.position : transform.position) - cam.up * (0.024f + 0.22f * (1 - k)) - cam.forward * 0.004f;
            bool llama = fu.Llama;
            luz.enabled = llama;
            // la luz va un poco atrás de la llama: tan cerca de la mano, la caída 1/d² la quemaría a blanco
            if (llama)
            {
                luz.transform.position = encendedor.position + encendedor.up * 0.012f - cam.forward * 0.13f - cam.up * 0.04f;
                luz.intensity = 0.0012f * (0.8f + 0.4f * Mathf.PerlinNoise(Time.time * 18f, 0.7f));
            }
        }

        void ArmarEncendedor()
        {
            var cam = transform.parent;
            if (!Application.isPlaying || !cam || !porroBrasa) return;
            encendedor = new GameObject("Encendedor").transform; encendedor.SetParent(cam, false);
            var mat = porroBrasa.sharedMaterial;
            Pieza(PrimitiveType.Cube, new Vector3(0, -0.026f, 0), new Vector3(0.017f, 0.05f, 0.0105f), new Color(0.86f, 0.2f, 0.16f), mat);    // cuerpo
            Pieza(PrimitiveType.Cube, new Vector3(0, 0.0045f, 0), new Vector3(0.0172f, 0.011f, 0.011f), new Color(0.74f, 0.75f, 0.78f), mat); // capuchón
            Pieza(PrimitiveType.Cylinder, new Vector3(0.002f, 0.0065f, -0.0045f), new Vector3(0.0075f, 0.003f, 0.0075f), new Color(0.3f, 0.3f, 0.32f), mat, new Vector3(0, 0, 90)); // ruedita
            luz = new GameObject("Luz").AddComponent<Light>(); luz.transform.SetParent(encendedor, false);
            luz.transform.localPosition = new Vector3(0, 0.02f, 0);
            luz.type = LightType.Point; luz.range = 0.7f; luz.color = new Color(1f, 0.62f, 0.3f); luz.shadows = LightShadows.None; luz.enabled = false;
            foreach (var t in encendedor.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = gameObject.layer;
        }

        void Pieza(PrimitiveType tipo, Vector3 pos, Vector3 escala, Color color, Material baseMat, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(tipo); Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(encendedor, false); go.transform.localPosition = pos; go.transform.localScale = escala; go.transform.localRotation = Quaternion.Euler(euler);
            var m = new Material(baseMat); m.SetColor(BaseColorId, color); m.SetColor(EmissionId, Color.black);
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }

        // Copia el porro de la mano al mundo, con física, y lo larga. Lo que queda se encarga Colilla.
        public void SoltarColilla(Vector3 vel, Vector3 giro, float largo, Fx fx, Collider ignorar)
        {
            if (!porro || !porro.gameObject.activeInHierarchy) return;
            var go = Instantiate(porro.gameObject, AlMundo(porro.position), porro.rotation);
            go.name = "Colilla";
            go.transform.localScale = porro.lossyScale;
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
            float len = largoU * largo, grosor = largoU * 0.18f;
            var bc = go.AddComponent<BoxCollider>();
            bc.center = ejeRoot * len / 2;
            var size = Vector3.one * grosor; size[ejeIdx] = len; bc.size = size;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.01f; rb.linearDamping = 0.15f; rb.angularDamping = 0.4f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.linearVelocity = vel; rb.angularVelocity = giro;
            if (ignorar) Physics.IgnoreCollision(bc, ignorar);
            var c = go.AddComponent<Colilla>();
            var br = PlantField.FindDeep(go.transform, "Porro_Brasa"); if (br) c.brasa = br.GetComponent<Renderer>();
            c.punta = PlantField.FindDeep(go.transform, "Porro_Punta"); c.fx = fx;
            var pa = PlantField.FindDeep(go.transform, "Porro_Papel"); if (pa) { c.papel = pa.GetComponent<Renderer>(); c.ceniza = IndiceCeniza(c.papel); }
        }
    }
}
