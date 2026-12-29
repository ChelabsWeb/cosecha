// Movimiento en primera persona. Mismos números que el prototipo web: velocidad 4·1,1^zapatillas,
// suavizado exp(-12·dt), salto 6 m/s, gravedad 20, balanceo de cámara con el paso.
// Arriba de la bici o del cuatriciclo (Vehiculos.cs) las mismas teclas manejan: no camina de costado, dobla.
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cosecha
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        public Transform cameraPivot;          // hijo a 1,65 m
        public Camera cam;
        public float eyeHeight = 1.65f;
        public float sensitivity = 1f;
        public float baseFov = 70f;

        [HideInInspector] public float yaw, pitch = -0.18f;
        [HideInInspector] public Vector3 velocity;
        [HideInInspector] public float bob, shake, fovKick;
        [HideInInspector] public float fovExtra, roll;   // el pegue (Pegue.cs): no cambian el control
        [HideInInspector] public bool inputBlocked;
        // La vista de arriba del blackjack (Tab): 0 = los ojos, 1 = la cámara en arribaPos mirando con arribaRot.
        [HideInInspector] public float arriba; [HideInInspector] public Vector3 arribaPos; [HideInInspector] public Quaternion arribaRot = Quaternion.identity;
        [HideInInspector] public float arribaFov;            // el campo de visión de esa cámara (0: el de siempre)
        [HideInInspector] public bool resorte;               // Zapatillas con resorte: Espacio salta la valla (Salto.cs)
        // Montado en el montacargas (Cueva.cs): los pies siguen ese punto de la plataforma y solo se mira alrededor.
        [HideInInspector] public Transform montura; [HideInInspector] public Vector3 monturaLocal;
        public event System.Action Despega, Aterriza;        // para el sonido y el comentario del Gordo
        // Arriba de la bici o del cuatriciclo (Vehiculos.cs): la marcha la lee la vista del vehículo.
        [HideInInspector] public Vehiculo vehiculo; [HideInInspector] public Marcha marcha;
        public event System.Action<Traba> Trabado;           // el vehículo no deja pasar: el juego lo avisa
        [HideInInspector] public bool forzarSalto;           // y saltan
        [HideInInspector] public Vector2 forzarPaso;         // las capturas caminan y manejan sin teclado: (costado, adelante)
        float asiento, atras, radioPie = -1;                 // cuánto bajan y se atrasan los ojos sentado, suavizado · el radio de a pie
        public bool Rodando => vehiculo != Vehiculo.Ninguno && !montura;
        // La tercera persona (Tercera.cs): el juego dice si vale; la cámara sale de los ojos y va detrás del hombro.
        [HideInInspector] public bool tercera;
        public bool embarcado => montura && Game.I && Game.I.EnBote;   // en el bote la cámara va a la distancia de los vehículos
        [HideInInspector] public bool remolca;      // vas en el cuatri con el acoplado: la cámara se aleja
        float paseVista, largoCam, brazoRodando, brazoAcoplado, brazoFajo; Transform mira; [System.NonSerialized] public bool apuntaFajo;   // Game.Billetazo.cs
        float fondoCam;                             // lo que quedó libre del tramo de atrás (Tercera.Fondo)
        public float PaseVista => paseVista;        // 0 = primera persona, 1 = tercera
        public float LargoCamara => largoCam;       // a cuánto quedó la cámara de los ojos
        // Desde dónde y hacia dónde apunta todo lo que usa la cruz del centro. En primera persona es la cámara.
        public Transform Mira => paseVista > 0 && mira ? mira : cam.transform;

        CharacterController cc;
        float vy;
        bool grounded = true;
        // salto de valla en curso
        bool saltando; float saltoT, desdeCaida = 99f, cima; Vector3 saltoDesde, saltoHasta, saltoDir;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            yaw = transform.eulerAngles.y * Mathf.Deg2Rad;
            transform.rotation = Quaternion.identity;
        }

        public bool LookEnabled => Cursor.lockState == CursorLockMode.Locked && !inputBlocked;

        public void Tick(float dt, float speed)
        {
            var kb = Keyboard.current; var mouse = Mouse.current;
            float f = 0, s = 0;
            if (!inputBlocked && kb != null)
            {
                f = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1 : 0) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1 : 0);
                s = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
                if (kb.leftArrowKey.isPressed) yaw -= dt * 2.2f;
                if (kb.rightArrowKey.isPressed) yaw += dt * 2.2f;
            }
            if (LookEnabled && mouse != null)
            {
                Vector2 d = mouse.delta.ReadValue();
                float k = 0.0022f * sensitivity * Ajustes.Sens(Opciones.Actual.sensibilidad);   // línea hud: Opciones → Controles
                yaw += d.x * k;
                pitch = Mathf.Clamp(pitch + Ajustes.MirarY(d.y, Opciones.Actual.invertirY) * k, -1.45f, 1.45f);
            }
            if (!inputBlocked && forzarPaso != Vector2.zero) { s = forzarPaso.x; f = forzarPaso.y; }
            float l = Mathf.Sqrt(f * f + s * s); if (l > 1) { f /= l; s /= l; }
            float sy = Mathf.Sin(yaw), cy = Mathf.Cos(yaw);
            desdeCaida += dt;
            bool rodando = Rodando; var manejo = Vehiculos.Perfil(vehiculo);
            if (rodando)
            {
                var v2 = Vehiculos.Manejar(ref marcha, manejo, new Vector2(sy * f + cy * s, cy * f - sy * s), speed * manejo.Vel, dt);
                velocity = new Vector3(v2.x, 0, v2.y);
            }
            else
            {
                Vector3 target = new Vector3(sy * f + cy * s, 0, cy * f - sy * s) * speed * Salto.Envion(desdeCaida);
                velocity = Vector3.Lerp(velocity, target, 1 - Mathf.Exp(-12 * dt));
            }

            Vector3 antes = transform.position; bool movio = false;
            if (montura)
            {
                velocity = Vector3.zero; vy = -1f; grounded = true; saltando = false;
                cc.enabled = false; transform.position = montura.TransformPoint(monturaLocal); cc.enabled = true;
            }
            else if (saltando) TickSalto(dt);
            else
            {
                bool quiereSaltar = forzarSalto || (!inputBlocked && kb != null && kb.spaceKey.wasPressedThisFrame); forzarSalto = false;
                if (!rodando && quiereSaltar && grounded && !IntentaSalto(new Vector3(sy, 0, cy))) { vy = 6; grounded = false; }
                vy -= 20 * dt;
                antes = transform.position; movio = true;
                var flags = cc.Move(new Vector3(velocity.x, vy, velocity.z) * dt);
                if ((flags & CollisionFlags.Below) != 0 || cc.isGrounded) { if (vy < 0) vy = -1f; grounded = true; }
                else grounded = false;
            }
            // nunca salir del campo
            var p = transform.position;
            if (!saltando && !montura && Isla.Afuera(new Vector2(p.x, p.z), out var q, 0, rodando) > 0)
            {
                Vector2 vn = (new Vector2(p.x, p.z) - q).normalized;
                p.x = q.x; p.z = q.y;
                cc.enabled = false; transform.position = p; cc.enabled = true;
                Vector2 vv = new Vector2(velocity.x, velocity.z);
                float out_ = Vector2.Dot(vv, vn); if (out_ > 0) { vv -= vn * out_; velocity.x = vv.x; velocity.z = vv.y; }   // se desliza por el borde
            }
            // rodando: recién acá, con el borde del campo ya contado, se mide lo que de verdad avanzó
            if (rodando && movio) Rodar(antes, dt);

            float hs = new Vector2(velocity.x, velocity.z).magnitude;
            if (grounded && hs > 0.5f && !rodando) bob += dt * hs * 2.4f;
            shake *= Mathf.Exp(-9 * dt);
            fovKick = Mathf.Max(0, fovKick - dt * 3.5f);

            // sentado los ojos bajan un poco; rodando no hay paso: un traqueteo corto que crece con la velocidad
            asiento = Mathf.Lerp(asiento, rodando ? manejo.Ojo - Vehiculos.Perfil(Vehiculo.Ninguno).Ojo : 0, 1 - Mathf.Exp(-10 * dt));
            float bobY = rodando ? Mathf.Sin(marcha.rodado * 7f) * 0.006f * Mathf.Min(1, hs / 6) : Mathf.Sin(bob) * 0.04f * Mathf.Min(1, hs / 4);
            bobY *= 1 - Tercera.Curva(paseVista);    // en tercera persona el paso se ve en el cuerpo, no en la cámara
            atras = Mathf.Lerp(atras, rodando ? manejo.OjoAtras : 0, 1 - Mathf.Exp(-10 * dt));
            cameraPivot.localPosition = new Vector3(-Mathf.Sin(marcha.rumbo) * atras, eyeHeight + asiento + bobY, -Mathf.Cos(marcha.rumbo) * atras);
            bool quieto = Opciones.Actual.menosMovimiento;   // línea hud: Opciones → Accesibilidad (sin sacudones ni vaivén del pegue)
            Vector3 sh = shake > 0.001f && !quieto ? new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0) * shake * 0.6f : Vector3.zero;
            cameraPivot.localRotation = Quaternion.Euler(-pitch * Mathf.Rad2Deg + sh.x, yaw * Mathf.Rad2Deg + sh.y, Ajustes.Movimiento(roll, quieto) - (rodando ? marcha.inclina * InclinaCamara : 0));
            if (arriba > 0.0001f)
            {
                float k = arriba * arriba * (3 - 2 * arriba);
                cameraPivot.SetPositionAndRotation(Vector3.Lerp(cameraPivot.position, arribaPos, k), Quaternion.Slerp(cameraPivot.rotation, arribaRot, k));
            }
            if (cam) cam.fieldOfView = baseFov + (Ajustes.Fov(Opciones.Actual.fov) - Ajustes.FovBase) + Ajustes.Movimiento(fovKick * 6f + fovExtra, quieto);
            if (cam && arribaFov > 0) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, arribaFov, arriba * arriba * (3 - 2 * arriba));
            CamaraTercera(dt, rodando || embarcado);
        }

        // La cámara de la tercera persona: sale por el brazo (Tercera.Brazo) desde los ojos y se acerca si algo la tapa.
        void CamaraTercera(float dt, bool rodando)
        {
            if (!cam) return;
            paseVista = Tercera.Pase(paseVista, tercera && arriba <= 0.0001f, dt);
            var ct = cam.transform;
            if (paseVista <= 0)
            {
                if (largoCam != 0) { ct.localPosition = Vector3.zero; largoCam = 0; fondoCam = 0; }
                return;
            }
            brazoRodando = Mathf.Lerp(brazoRodando, rodando ? 1 : 0, 1 - Mathf.Exp(-Tercera.Reacomoda * dt));
            brazoAcoplado = Mathf.Lerp(brazoAcoplado, rodando && remolca ? 1 : 0, 1 - Mathf.Exp(-Tercera.Reacomoda * dt));
            brazoFajo = Mathf.Lerp(brazoFajo, apuntaFajo && !rodando ? 1 : 0, 1 - Mathf.Exp(-Tercera.Reacomoda * dt));
            Vector3 brazo = (Vector3.Lerp(Tercera.Brazo(false), Tercera.Brazo(true), brazoRodando) + Tercera.PorAcoplado * brazoAcoplado + Tercera.PorFajo * brazoFajo) * Tercera.Curva(paseVista);
            Vector3 ojo = cameraPivot.position;
            if (brazo.sqrMagnitude < 1e-8f) { ct.localPosition = Vector3.zero; largoCam = 0; fondoCam = 0; return; }
            // En dos tramos (Tercera.Costado y Tercera.Fondo): primero al hombro y después para atrás. Las esferas arrancan
            // adentro o al lado del propio jugador, así que a él no lo cuentan.
            Vector3 costado = cameraPivot.rotation * Tercera.Costado(brazo); float lc = costado.magnitude, libreC = lc;
            if (lc > 1e-4f)
            {
                bool tapa = Physics.SphereCast(ojo, Tercera.Radio, costado / lc, out var hc, lc, ~0, QueryTriggerInteraction.Ignore);
                libreC = Tercera.LibreCostado(lc, tapa, hc.distance);
            }
            Vector3 hombro = ojo + cameraPivot.rotation * Tercera.Camara(brazo, libreC, 0f), dir = -cameraPivot.forward;
            float fondo = Tercera.Fondo(brazo);
            bool choco = Physics.SphereCast(hombro, Tercera.Radio, dir, out var hit, fondo, ~0, QueryTriggerInteraction.Ignore);
            fondoCam = Tercera.Seguir(fondoCam, Tercera.Libre(fondo, choco, hit.distance), dt);
            ct.position = hombro + dir * fondoCam;
            largoCam = Vector3.Distance(ct.position, ojo);
            if (!mira) { mira = new GameObject("Mira").transform; mira.SetParent(transform, false); }
            mira.SetPositionAndRotation(Tercera.Mira(ct.position, ct.forward, ojo), ct.rotation);
        }

        public const float InclinaCamara = 0.35f;   // de lo que se acuesta el vehículo, cuánto se acuesta la vista

        // Después de moverse rodando: lo que chocó le saca el envión, y el que no entra a los corrales queda en la tranquera.
        void Rodar(Vector3 antes, float dt)
        {
            var p = transform.position;
            float real = new Vector2(p.x - antes.x, p.z - antes.z).magnitude / Mathf.Max(dt, 1e-5f);
            marcha.rapidez = Vehiculos.Choque(marcha.rapidez, real);
            var q = Vehiculos.FueraDeCorral(vehiculo, new Vector2(p.x, p.z), out bool freno);
            if (!freno) return;
            cc.enabled = false; transform.position = new Vector3(q.x, p.y, q.y); cc.enabled = true;
            marcha.rapidez *= 0.5f;
            Trabado?.Invoke(Traba.Corral);
        }

        // Te subís: quieto, con el rumbo que tenía estacionado. Bajarte te deja parado donde estés.
        // El cuatri es más ancho que vos: mientras vas arriba, el choque se ensancha para que no atraviese los postes.
        public void Subir(Vehiculo v, float rumbo)
        {
            vehiculo = v; marcha = Vehiculos.Arranque(rumbo); velocity = Vector3.zero; saltando = false;
            if (radioPie < 0) radioPie = cc.radius;
            cc.radius = Mathf.Max(radioPie, Vehiculos.Perfil(v).Ancho * AnchoChoque);
        }
        public void Bajar()
        {
            vehiculo = Vehiculo.Ninguno; marcha.rapidez = 0; velocity = Vector3.zero;
            if (radioPie > 0) cc.radius = radioPie;
        }
        public const float AnchoChoque = 0.46f;     // del ancho del vehículo, el radio con el que choca

        // Busca una valla de corral adelante; si se puede, arranca el salto en arco.
        bool IntentaSalto(Vector3 frente)
        {
            if (!resorte) return false;
            var pies = transform.position;
            var origen = pies + Vector3.up * 0.6f;
            if (!Physics.Raycast(origen, frente, out var hit, Salto.Alcance + cc.radius, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (!(hit.collider is BoxCollider box) || hit.collider.name != "Choque" || !hit.collider.GetComponentInParent<CorralesVista>()) return false;
            var b = hit.collider.bounds;
            float altoValla = b.max.y - pies.y;
            if (!Salto.Puede(true, grounded, hit.distance - cc.radius, altoValla, frente, hit.point - origen)) return false;
            var destino = Salto.Destino(hit.point, -hit.normal, box.size.x * box.transform.lossyScale.x);
            // piso del otro lado y lugar libre para caer
            if (!Physics.Raycast(destino + Vector3.up * 3f, Vector3.down, out var piso, 6f, ~0, QueryTriggerInteraction.Ignore)) return false;
            destino.y = piso.point.y + 0.02f;
            Vector3 c0 = destino + Vector3.up * (cc.radius + 0.05f), c1 = destino + Vector3.up * (cc.height - cc.radius);
            if (Physics.CheckCapsule(c0, c1, cc.radius * 0.9f, ~0, QueryTriggerInteraction.Ignore)) return false;
            saltando = true; saltoT = 0; saltoDesde = pies; saltoHasta = destino; cima = b.max.y + Salto.Margen;
            saltoDir = destino - pies; saltoDir.y = 0; saltoDir.Normalize();
            cc.enabled = false; grounded = false; fovKick = 0.6f;
            Despega?.Invoke();
            return true;
        }

        void TickSalto(float dt)
        {
            saltoT += dt / Salto.Duracion;
            transform.position = Salto.Arco(saltoDesde, saltoHasta, cima, saltoT);
            if (saltoT < 1) return;
            saltando = false; cc.enabled = true; grounded = true; vy = -1f;
            desdeCaida = 0; shake = 0.12f;
            float v = Mathf.Max(new Vector2(velocity.x, velocity.z).magnitude, 3.5f);
            velocity = saltoDir * v * Salto.EnvionMult;
            Aterriza?.Invoke();
        }

        public bool Saltando => saltando;
        // para las pruebas automáticas: lo mismo que apretar Espacio
        public bool ProbarSalto() => grounded && !saltando && IntentaSalto(new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)));

        public float HorizontalSpeed => new Vector2(velocity.x, velocity.z).magnitude;
        public bool Grounded => grounded;

        public void Teleport(Vector3 pos, float yawRad, float pitchRad)
        {
            saltando = false;
            cc.enabled = false; transform.position = pos; cc.enabled = true;
            yaw = yawRad; pitch = pitchRad; velocity = Vector3.zero; marcha.rapidez = 0;
        }
    }
}
