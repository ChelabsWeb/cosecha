// El cuerpo del jugador en tercera persona (Tercera.cs): el rasta de Rasta.fbx. Son piezas sueltas como las de los
// peones (Cuerpo, Cabeza, BrazoL/R con AnteL/R, PiernaL/R con PantL/R) y cada una gira sobre su pivote. Acá los brazos
// y las piernas se apuntan con direcciones (Tercera.Pose), así da igual cómo venga girada cada pieza, y arriba de un
// vehículo las manos van a los puños y los pies a los pedales con dos huesos (Tercera.Articulacion).
// De a pie va parado en los pies del jugador; arriba de un vehículo, con la cadera en su asiento y acostándose con él.
// Corre después de VehiculosVista (que acomoda el vehículo) para no ir un cuadro atrás.
using UnityEngine;

namespace Cosecha
{
    [DefaultExecutionOrder(100)]
    public sealed class CuerpoVista : MonoBehaviour
    {
        [Tooltip("La instancia del FBX: Rasta.fbx (o Peon.fbx si faltara).")]
        public Transform modelo;
        [Tooltip("La aspiradora que lleva en la mano derecha (instancia de Aspiradora.fbx). Opcional.")]
        public Transform aspiradora;
        [Tooltip("La pistola de la manguera, en la mano derecha (instancia de Manguera.fbx). Opcional.")]
        public Transform manguera;
        [Tooltip("La gomera, en la mano izquierda (instancia de Gomera.fbx), y sus dos gomas. Opcional.")]
        public Transform gomera;
        public LineRenderer gomaI, gomaD;
        [Tooltip("Es el peón de relleno: se tiñe para que no se confunda con los empleados.")]
        public bool provisorio;

        public static readonly Color Camisa = new Color32(0xf2, 0xc1, 0x2e, 255), Pantalon = new Color32(0x2f, 0x8f, 0x4e, 255), Gorro = new Color32(0xd8, 0x39, 0x3b, 255);
        public const float Suela = 0.03f;       // la suela apoya esto arriba del centro del pedal (vehiculos.py)
        public const float Respira = 1.2f;      // grados que se mueve el pecho parado

        // Un brazo o una pierna: dos tramos (el segundo puede faltar) que se apuntan cada uno por su lado.
        sealed class Miembro
        {
            public Transform sup, inf, punta;       // brazo y antebrazo (o muslo y pantorrilla) y el agarre de la mano
            public Quaternion qSup, qInf;           // cómo vienen girados en reposo, con la raíz derecha
            public Vector3 dSup, dInf;              // hacia dónde apunta cada tramo en reposo (ejes del cuerpo)
            public float lSup, lInf;                // largos
            public float lado;                      // -1 izquierda, +1 derecha
        }

        Transform cadera, cuerpo, cabeza, mano, boca;
        // La manguera y la gomera (tanda 2 de la mascota): la boca de la pistola, el puño izquierdo y las piezas de la gomera.
        Transform manoI, bocaManguera, gomBolsa, gomPiedra, gomPuntaI, gomPuntaD;
        Quaternion gomBase = Quaternion.identity; Vector3 gomBolsaRest; float tiron, tironV;
        Miembro brazoI, brazoD, piernaI, piernaD;
        Quaternion qCuerpo, qCabeza;
        // La aspiradora: cómo va en la mano, y lo que hace falta para acostarla en el cajón del vehículo.
        Vector3 aspPos; Quaternion aspRot, aspBase = Quaternion.identity; float aspLargo = 0.45f; bool aspEjes;
        public const float CajonFondo = 0.07f, CajonLado = 0.1f, CajonVuelco = 0.35f;   // dónde apoya la boquilla y cuánto se recuesta
        float altoCadera = 0.92f, yaw, paso;
        Postura pose; bool armado, visible, hayPose;

        // De dónde salen los cogollos y adónde llega lo aspirado en tercera persona: la punta de lo que lleva en la mano.
        public Transform Boca { get { Armar(); return bocaManguera && manguera && manguera.gameObject.activeSelf ? bocaManguera : boca; } }
        public bool Visible => visible;
        public float Yaw => yaw;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        static float Abajo(Transform t, float porDefecto)
        {
            bool hay = false; float y = porDefecto;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { if (!hay || r.bounds.min.y < y) y = r.bounds.min.y; hay = true; }
            return y;
        }

        Miembro Medir(Transform sup, Transform inf, Transform punta, float lado, bool pierna)
        {
            if (!sup) return null;
            var m = new Miembro { sup = sup, inf = inf, punta = punta, lado = lado, qSup = sup.rotation, qInf = inf ? inf.rotation : Quaternion.identity };
            Vector3 a = sup.position;
            if (inf)
            {
                Vector3 b = inf.position;
                // la punta: el agarre de la mano o, en la pierna, la suela debajo de la rodilla
                Vector3 e = punta ? punta.position : new Vector3(b.x, Abajo(inf, b.y - 0.3f) + (pierna ? 0 : 0.06f), b.z);
                m.dSup = (b - a).normalized; m.lSup = Vector3.Distance(a, b);
                m.dInf = (e - b).normalized; m.lInf = Vector3.Distance(b, e);
            }
            else
            {
                m.dSup = m.dInf = Vector3.down; m.lSup = Mathf.Max(0.2f, a.y - Abajo(sup, a.y - 0.5f)); m.lInf = 0;
            }
            if (m.dSup.sqrMagnitude < 0.5f) m.dSup = Vector3.down;
            if (m.dInf.sqrMagnitude < 0.5f) m.dInf = Vector3.down;
            return m;
        }

        void Armar()
        {
            if (armado || !modelo) return;
            armado = true;
            var rot0 = transform.rotation;
            transform.rotation = Quaternion.identity;
            // el FBX mira hacia «Frente»: se gira para que el frente sea +Z de la raíz (igual que los peones)
            var fr = PlantField.FindDeep(modelo, "Frente");
            if (fr)
            {
                Vector3 f = fr.position - modelo.position; f.y = 0;
                if (f.sqrMagnitude > 1e-5f) modelo.RotateAround(modelo.position, Vector3.up, Vector3.SignedAngle(f, Vector3.forward, Vector3.up));
            }
            Transform F(string n) => PlantField.FindDeep(modelo, n);
            cuerpo = F("Cuerpo"); cabeza = F("Cabeza");
            // lo que va en la cabeza se mueve con ella (en el rasta ya viene en la misma malla; esto es para el peón)
            foreach (var n in new[] { "Boina", "Sombrero", "Gorra", "Bigote", "Parpados" })
            {
                var t = F(n); if (!t) continue;
                if (cabeza) t.SetParent(cabeza, true);
                t.gameObject.SetActive(provisorio && n == "Gorra");
            }
            foreach (var n in new[] { "NumeroFrente", "NumeroDorso", "Canasto", "Raqueta" }) { var t = F(n); if (t) t.gameObject.SetActive(false); }
            // izquierda y derecha según dónde quedaron, no según el nombre
            void Par(string a, string b, out Transform izq, out Transform der)
            {
                Transform x = F(a), y = F(b);
                bool xIzq = !x || !y || x.position.x <= y.position.x;
                izq = xIzq ? x : y; der = xIzq ? y : x;
            }
            Par("BrazoL", "BrazoR", out var bI, out var bD); Par("AnteL", "AnteR", out var aI, out var aD);
            Par("PiernaL", "PiernaR", out var pI, out var pD); Par("PantL", "PantR", out var tI, out var tD);
            Par("AgarreL", "AgarreR", out var gI, out var gD);
            // cada tramo cuelga del anterior; los agarres vienen sueltos en la raíz del FBX
            if (aI && bI) aI.SetParent(bI, true); if (aD && bD) aD.SetParent(bD, true);
            if (tI && pI) tI.SetParent(pI, true); if (tD && pD) tD.SetParent(pD, true);
            if (gI && (aI || bI)) gI.SetParent(aI ? aI : bI, true); if (gD && (aD || bD)) gD.SetParent(aD ? aD : bD, true);
            brazoI = Medir(bI, aI, gI, -1, false); brazoD = Medir(bD, aD, gD, 1, false);
            piernaI = Medir(pI, tI, null, -1, true); piernaD = Medir(pD, tD, null, 1, true);
            qCuerpo = cuerpo ? cuerpo.rotation : Quaternion.identity; qCabeza = cabeza ? cabeza.rotation : Quaternion.identity;
            if (pI) altoCadera = Mathf.Max(0.3f, pI.position.y - transform.position.y);
            // la cadera: de ahí para arriba se inclina el torso sin mover las piernas
            cadera = new GameObject("Cadera").transform; cadera.SetParent(transform, false); cadera.localPosition = new Vector3(0, altoCadera, 0);
            modelo.SetParent(cadera, true);
            // la mano derecha y, un poco más allá, la boca de lo que lleva
            var tramo = aD ? aD : bD;
            mano = new GameObject("Mano").transform; boca = new GameObject("BocaHerramienta").transform;
            if (tramo)
            {
                mano.SetParent(tramo, true);
                mano.SetPositionAndRotation(gD ? gD.position : new Vector3(tramo.position.x, Abajo(tramo, tramo.position.y - 0.3f) + 0.06f, tramo.position.z), Quaternion.identity);
            }
            else { mano.SetParent(cadera, false); mano.localPosition = new Vector3(0.3f, -0.1f, 0.1f); }
            boca.SetParent(mano, false); boca.localPosition = new Vector3(0, -0.16f, 0);
            if (aspiradora)
            {
                // En reposo (el brazo colgando) la aspiradora apunta para abajo, a lo largo del antebrazo, con el lomo hacia
                // adelante: al doblar el codo queda derecha y apuntando al frente. Sus ejes se leen de dónde está la boquilla.
                var punta = PlantField.FindDeep(aspiradora, "NozzleTip");
                aspiradora.SetParent(mano, true);
                if (punta)
                {
                    Vector3 l = aspiradora.InverseTransformPoint(punta.position);
                    Vector3 Mayor(Vector3 v) { Vector3 a = new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)); return a.x >= a.y && a.x >= a.z ? new Vector3(Mathf.Sign(v.x), 0, 0) : a.y >= a.z ? new Vector3(0, Mathf.Sign(v.y), 0) : new Vector3(0, 0, Mathf.Sign(v.z)); }
                    Vector3 largo = Mayor(l), lomo = Mayor(l - Vector3.Scale(l, new Vector3(Mathf.Abs(largo.x), Mathf.Abs(largo.y), Mathf.Abs(largo.z))));
                    var ahora = Quaternion.LookRotation(aspiradora.TransformDirection(largo), aspiradora.TransformDirection(lomo));
                    aspiradora.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward) * Quaternion.Inverse(ahora) * aspiradora.rotation;
                    aspiradora.position = mano.position;
                    boca.position = punta.position;
                    aspBase = Quaternion.Inverse(Quaternion.LookRotation(Vector3.down, Vector3.forward)) * aspiradora.rotation;
                    aspLargo = Mathf.Max(0.2f, Vector3.Distance(mano.position, punta.position)); aspEjes = true;
                }
                else aspiradora.position = mano.position;
                aspPos = aspiradora.localPosition; aspRot = aspiradora.localRotation;
            }
            if (manguera)
            {
                // la pistola de la manguera va en la mano igual que la aspiradora (tienen la misma empuñadura)
                var punta = PlantField.FindDeep(manguera, "MangueraTip");
                Empunar(manguera, mano, punta);
                bocaManguera = new GameObject("BocaManguera").transform; bocaManguera.SetParent(mano, false);
                bocaManguera.position = punta ? punta.position : boca.position;
                manguera.gameObject.SetActive(false);
            }
            if (gomera)
            {
                // el puño izquierdo, y los ejes de la gomera: «arriba» va del mango a la horqueta y «adelante» hacia donde
                // sale la piedra. Cada cuadro se la para en el puño, de frente a la mira.
                var tramoI = aI ? aI : bI;
                if (tramoI)
                {
                    manoI = new GameObject("ManoI").transform; manoI.SetParent(tramoI, true);
                    manoI.position = gI ? gI.position : new Vector3(tramoI.position.x, Abajo(tramoI, tramoI.position.y - 0.3f) + 0.06f, tramoI.position.z);
                }
                Transform G(string n) => PlantField.FindDeep(gomera, n);
                gomBolsa = G("Bolsa"); gomPiedra = G("Piedra"); gomPuntaI = G("PuntaI"); gomPuntaD = G("PuntaD");
                var tip = G("GomeraTip");
                if (gomPiedra && gomBolsa) gomPiedra.SetParent(gomBolsa, true);
                gomera.SetParent(transform, true);
                Vector3 medio = gomPuntaI && gomPuntaD ? (gomPuntaI.position + gomPuntaD.position) * 0.5f : gomera.position + gomera.up * 0.1f;
                Vector3 arriba = (medio - gomera.position).normalized, adelante = tip ? tip.position - medio : gomera.forward;
                adelante -= arriba * Vector3.Dot(adelante, arriba);
                if (arriba.sqrMagnitude > 0.5f && adelante.sqrMagnitude > 1e-8f) gomBase = Quaternion.Inverse(Quaternion.LookRotation(adelante.normalized, arriba)) * gomera.rotation;
                if (gomBolsa) gomBolsaRest = gomBolsa.localPosition;
                gomera.gameObject.SetActive(false);
            }
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            if (gomaI) gomaI.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (gomaD) gomaD.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (provisorio) Tenir();
            transform.rotation = rot0; yaw = rot0.eulerAngles.y * Mathf.Deg2Rad;
            visible = true; Ver(false);
        }

        // Acomoda en la mano derecha algo con empuñadura y punta: en reposo (el brazo colgando) apunta para abajo, a lo
        // largo del antebrazo, con el lomo hacia adelante. Sus ejes se leen de dónde le queda la punta.
        static void Empunar(Transform h, Transform mano, Transform punta)
        {
            h.SetParent(mano, true);
            if (punta)
            {
                Vector3 Mayor(Vector3 v) { Vector3 a = new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)); return a.x >= a.y && a.x >= a.z ? new Vector3(Mathf.Sign(v.x), 0, 0) : a.y >= a.z ? new Vector3(0, Mathf.Sign(v.y), 0) : new Vector3(0, 0, Mathf.Sign(v.z)); }
                Vector3 l = h.InverseTransformPoint(punta.position);
                Vector3 largo = Mayor(l), resto = l - Vector3.Scale(l, new Vector3(Mathf.Abs(largo.x), Mathf.Abs(largo.y), Mathf.Abs(largo.z)));
                Vector3 lomo = resto.sqrMagnitude > 1e-10f ? Mayor(resto) : new Vector3(largo.y, largo.z, largo.x);
                var ahora = Quaternion.LookRotation(h.TransformDirection(largo), h.TransformDirection(lomo));
                h.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward) * Quaternion.Inverse(ahora) * h.rotation;
            }
            h.position = mano.position;
        }

        void Tenir()
        {
            var mpb = new MaterialPropertyBlock();
            foreach (var r in modelo.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!mats[i]) continue;
                    string n = mats[i].name;
                    Color? c = n.StartsWith("M_PeonCamisa") ? Camisa : n.StartsWith("M_PeonPantalon") ? Pantalon : n.StartsWith("M_PeonSombrero") ? Gorro : (Color?)null;
                    if (c == null) continue;
                    r.GetPropertyBlock(mpb, i); mpb.SetColor(BaseColor, c.Value); r.SetPropertyBlock(mpb, i);
                }
            }
        }

        void Ver(bool si)
        {
            if (visible == si) return;
            visible = si;
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = si;
        }

        void Start() => Armar();

        void LateUpdate()
        {
            var g = Game.I; if (!g || !g.player || !modelo) return;
            Armar();
            var pl = g.player;
            if (!pl.tercera && pl.PaseVista <= 0) { Ver(false); hayPose = false; return; }
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            var v = pl.Rodando ? pl.vehiculo : Vehiculo.Ninguno;
            var vv = v != Vehiculo.Ninguno && g.vehiculos ? g.vehiculos.De(v) : null;
            if (vv && !vv.asiento) vv = null;
            Vector3 vel = pl.velocity; var plano = new Vector2(vel.x, vel.z); float hs = plano.magnitude;
            paso += dt * hs * Tercera.PasoPorMetro;
            var mira = pl.Mira; Vector3 mf = mira.forward;
            float miraYaw = Mathf.Atan2(mf.x, mf.z);
            var gesto = g.GestoActual;
            if (!hayPose) yaw = Tercera.YawAlEntrar(miraYaw, vv, pl.marcha.rumbo);
            yaw = Tercera.Yaw(yaw, miraYaw, plano, gesto != Gesto.Nada, vv, pl.marcha.rumbo, dt);

            var e = new EstadoCuerpo
            {
                paso = paso, rapidez = hs, enElAire = !vv && !pl.Grounded, vehiculo = vv ? v : Vehiculo.Ninguno,
                pedal = vv ? vv.Pedal : 0, manillar = pl.marcha.manillar, gesto = gesto,
                mira = Mathf.Asin(Mathf.Clamp(mf.y, -1f, 1f)), miraYaw = Mathf.DeltaAngle(yaw * Mathf.Rad2Deg, miraYaw * Mathf.Rad2Deg) * Mathf.Deg2Rad,
                tension = g.Tension, reloj = Time.time,
                lleva = aspiradora && !vv && g.Tool == ToolKind.Aspiradora && g.Saco == Extra.Nada,
            };
            var meta = Tercera.Pose(e);
            pose = hayPose ? Mezclar(pose, meta, 1 - Mathf.Exp(-14f * dt)) : meta;
            hayPose = true;

            // dónde va: con la cadera en el asiento del vehículo (y acostado con él) o parado en los pies del jugador
            Quaternion rot; Vector3 pos;
            if (vv)
            {
                rot = vv.cuerpo ? vv.cuerpo.rotation : vv.transform.rotation;
                pos = vv.asiento.position - rot * Vector3.up * altoCadera;
            }
            else { rot = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0); pos = pl.transform.position + Vector3.up * pose.sube; }
            transform.SetPositionAndRotation(pos, rot);
            float pecho = !vv && hs < Tercera.CaminaDesde ? Mathf.Sin(Time.time * 1.7f) * Respira : 0;
            cadera.localRotation = Quaternion.Euler(pose.torso + pecho, 0, 0);
            Quaternion torso = cadera.rotation;
            if (cuerpo) cuerpo.rotation = torso * qCuerpo;
            if (cabeza) cabeza.rotation = torso * Quaternion.AngleAxis(pose.cabezaYaw, Vector3.up) * Quaternion.AngleAxis(pose.cabeza, Vector3.right) * qCabeza;

            // los brazos: a los puños del vehículo si los tiene; si no, la postura
            bool manos = pose.alManillar && vv;
            if (manos && vv.punoI) Alcanzar(brazoI, torso, vv.punoI.position, torso * new Vector3(-0.5f, -1f, -0.4f));
            else Posar(brazoI, torso, pose.brazoL, pose.codoL);
            if (manos && vv.punoD && !pose.derechaOcupada) Alcanzar(brazoD, torso, vv.punoD.position, torso * new Vector3(0.5f, -1f, -0.4f));
            else Posar(brazoD, torso, pose.brazoR, pose.codoR);
            // las piernas: a los pedales o los estribos; si no, la postura
            bool pies = pose.alPedal && vv;
            if (pies && vv.pedalI) Alcanzar(piernaI, rot, vv.pedalI.position + rot * Vector3.up * Suela, rot * new Vector3(-0.25f, 0.4f, 1f));
            else Posar(piernaI, rot, Tercera.Dir(-pose.piernaL, pose.abre, -1), pose.rodillaL);
            if (pies && vv.pedalD) Alcanzar(piernaD, rot, vv.pedalD.position + rot * Vector3.up * Suela, rot * new Vector3(0.25f, 0.4f, 1f));
            else Posar(piernaD, rot, Tercera.Dir(-pose.piernaR, pose.abre, 1), pose.rodillaR);

            if (aspiradora)
            {
                bool lleva = g.Tool == ToolKind.Aspiradora && g.Saco == Extra.Nada;
                // con la mano en el puño no la puede llevar: viaja parada en el cajón (sin cajón, no se dibuja)
                bool guardada = lleva && manos && vv.punoD && !pose.derechaOcupada;
                Transform cajon = guardada && aspEjes ? vv.carga : null;
                bool ver = lleva && (!guardada || cajon);
                if (aspiradora.gameObject.activeSelf != ver) aspiradora.gameObject.SetActive(ver);
                if (ver && cajon)
                {
                    Transform r = vv.transform;
                    Vector3 hacia = (-r.up + r.right * CajonVuelco).normalized;
                    Vector3 punta = cajon.position - r.up * CajonFondo + r.right * CajonLado;
                    aspiradora.SetPositionAndRotation(punta - hacia * aspLargo, Quaternion.LookRotation(hacia, r.forward) * aspBase);
                }
                else if (ver) aspiradora.SetLocalPositionAndRotation(aspPos, aspRot);
            }
            // la pistola de la manguera en la derecha (el gesto de regar ya apunta el antebrazo a la mira)
            if (manguera) { bool ver = g.ConManguera && !vv; if (manguera.gameObject.activeSelf != ver) manguera.gameObject.SetActive(ver); }
            if (gomera)
            {
                bool ver = g.ConGomera && !vv && manoI;
                if (gomera.gameObject.activeSelf != ver) gomera.gameObject.SetActive(ver);
                if (!ver) { tiron = 0; tironV = 0; }
                else
                {
                    // la horqueta parada en el puño izquierdo, de frente a la mira; la bolsa va hacia la mano derecha mientras
                    // estirás y sale para adelante al soltar (el mismo resorte que en primera persona)
                    Vector3 arriba = Vector3.up - mf * mf.y;
                    if (arriba.sqrMagnitude < 1e-4f) arriba = torso * Vector3.up;
                    gomera.SetPositionAndRotation(manoI.position, Quaternion.LookRotation(mf, arriba.normalized) * gomBase);
                    Gomera.Resorte(ref tiron, ref tironV, g.Tension, dt);
                    Vector3 enBolsa = gomera.position;
                    if (gomBolsa)
                    {
                        gomBolsa.localPosition = gomBolsaRest;
                        gomBolsa.position = Vector3.LerpUnclamped(gomBolsa.position, mano.position, tiron * 0.92f);
                        enBolsa = gomBolsa.position;
                    }
                    if (gomPiedra) { bool hay = g.GomeraCargada && tiron > -0.05f; if (gomPiedra.gameObject.activeSelf != hay) gomPiedra.gameObject.SetActive(hay); }
                    float ancho = ViewModel.AnchoGoma * Gomera.Afina(tiron);
                    if (gomaI && gomPuntaI) { gomaI.SetPosition(0, gomPuntaI.position); gomaI.SetPosition(1, enBolsa); gomaI.widthMultiplier = ancho; }
                    if (gomaD && gomPuntaD) { gomaD.SetPosition(0, gomPuntaD.position); gomaD.SetPosition(1, enBolsa); gomaD.widthMultiplier = ancho; }
                }
            }
            Ver(Tercera.SeVe(pl.PaseVista, pl.LargoCamara));
        }

        // Los dos tramos según la postura: el primero apunta a «dir» (ejes del cuerpo) y el segundo dobla «grados».
        static void Posar(Miembro m, Quaternion eje, Vector3 dir, float grados)
        {
            if (m == null) return;
            Apuntar(m, eje, eje * dir, eje * Tercera.Tramo(dir, grados));
        }

        // Los dos tramos para que la punta llegue a «meta» (en el mundo), doblando hacia «hacia».
        static void Alcanzar(Miembro m, Quaternion eje, Vector3 meta, Vector3 hacia)
        {
            if (m == null) return;
            Vector3 a = m.sup.position;
            if (!m.inf || m.lInf < 1e-4f) { Apuntar(m, eje, (meta - a).normalized, (meta - a).normalized); return; }
            Vector3 k = Tercera.Articulacion(a, meta, m.lSup, m.lInf, hacia);
            Vector3 d2 = meta - k;
            Apuntar(m, eje, (k - a).normalized, d2.sqrMagnitude > 1e-8f ? d2.normalized : (k - a).normalized);
        }

        // Gira cada tramo desde su reposo (en los ejes «eje») hasta la dirección pedida, por el camino más corto.
        static void Apuntar(Miembro m, Quaternion eje, Vector3 dirSup, Vector3 dirInf)
        {
            if (dirSup.sqrMagnitude < 1e-8f) return;
            m.sup.rotation = Quaternion.FromToRotation(eje * m.dSup, dirSup) * eje * m.qSup;
            if (m.inf && dirInf.sqrMagnitude > 1e-8f) m.inf.rotation = Quaternion.FromToRotation(eje * m.dInf, dirInf) * eje * m.qInf;
        }

        static Postura Mezclar(in Postura a, in Postura b, float k) => new Postura
        {
            brazoL = Vector3.Slerp(a.brazoL, b.brazoL, k), brazoR = Vector3.Slerp(a.brazoR, b.brazoR, k),
            codoL = Mathf.Lerp(a.codoL, b.codoL, k), codoR = Mathf.Lerp(a.codoR, b.codoR, k),
            piernaL = Mathf.Lerp(a.piernaL, b.piernaL, k), piernaR = Mathf.Lerp(a.piernaR, b.piernaR, k),
            rodillaL = Mathf.Lerp(a.rodillaL, b.rodillaL, k), rodillaR = Mathf.Lerp(a.rodillaR, b.rodillaR, k),
            abre = Mathf.Lerp(a.abre, b.abre, k), torso = Mathf.Lerp(a.torso, b.torso, k),
            cabeza = Mathf.Lerp(a.cabeza, b.cabeza, k), cabezaYaw = Mathf.Lerp(a.cabezaYaw, b.cabezaYaw, k),
            sube = Mathf.Lerp(a.sube, b.sube, k), alManillar = b.alManillar, alPedal = b.alPedal, derechaOcupada = b.derechaOcupada,
        };
    }
}
