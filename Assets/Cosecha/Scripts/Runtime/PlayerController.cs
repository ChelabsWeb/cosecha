// Movimiento en primera persona. Mismos números que el prototipo web: velocidad 4·1,1^zapatillas,
// suavizado exp(-12·dt), salto 6 m/s, gravedad 20, balanceo de cámara con el paso.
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
        [HideInInspector] public bool resorte;               // Zapatillas con resorte: Espacio salta la valla (Salto.cs)
        // Montado en el montacargas (Cueva.cs): los pies siguen ese punto de la plataforma y solo se mira alrededor.
        [HideInInspector] public Transform montura; [HideInInspector] public Vector3 monturaLocal;
        public event System.Action Despega, Aterriza;        // para el sonido y el comentario del Gordo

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
                float k = 0.0022f * sensitivity;
                yaw += d.x * k;
                pitch = Mathf.Clamp(pitch + d.y * k, -1.45f, 1.45f);
            }
            float l = Mathf.Sqrt(f * f + s * s); if (l > 1) { f /= l; s /= l; }
            float sy = Mathf.Sin(yaw), cy = Mathf.Cos(yaw);
            desdeCaida += dt;
            Vector3 target = new Vector3(sy * f + cy * s, 0, cy * f - sy * s) * speed * Salto.Envion(desdeCaida);
            velocity = Vector3.Lerp(velocity, target, 1 - Mathf.Exp(-12 * dt));

            if (montura)
            {
                velocity = Vector3.zero; vy = -1f; grounded = true; saltando = false;
                cc.enabled = false; transform.position = montura.TransformPoint(monturaLocal); cc.enabled = true;
            }
            else if (saltando) TickSalto(dt);
            else
            {
                if (!inputBlocked && kb != null && kb.spaceKey.wasPressedThisFrame && grounded && !IntentaSalto(new Vector3(sy, 0, cy))) { vy = 6; grounded = false; }
                vy -= 20 * dt;
                var flags = cc.Move(new Vector3(velocity.x, vy, velocity.z) * dt);
                if ((flags & CollisionFlags.Below) != 0 || cc.isGrounded) { if (vy < 0) vy = -1f; grounded = true; }
                else grounded = false;
            }
            // nunca salir del campo
            var p = transform.position;
            Vector2 off = new Vector2(p.x, p.z) - GroundShape.PlayC;
            float lim = GroundShape.PlayLim;
            if (!saltando && !montura && off.sqrMagnitude > lim * lim)
            {
                off = off.normalized * lim;
                p.x = GroundShape.PlayC.x + off.x; p.z = GroundShape.PlayC.y + off.y;
                cc.enabled = false; transform.position = p; cc.enabled = true;
                Vector2 vn = off.normalized; Vector2 vv = new Vector2(velocity.x, velocity.z);
                float out_ = Vector2.Dot(vv, vn); if (out_ > 0) { vv -= vn * out_; velocity.x = vv.x; velocity.z = vv.y; }   // se desliza por el borde
            }

            float hs = new Vector2(velocity.x, velocity.z).magnitude;
            if (grounded && hs > 0.5f) bob += dt * hs * 2.4f;
            shake *= Mathf.Exp(-9 * dt);
            fovKick = Mathf.Max(0, fovKick - dt * 3.5f);

            float bobY = Mathf.Sin(bob) * 0.04f * Mathf.Min(1, hs / 4);
            cameraPivot.localPosition = new Vector3(0, eyeHeight + bobY, 0);
            Vector3 sh = shake > 0.001f ? new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0) * shake * 0.6f : Vector3.zero;
            cameraPivot.localRotation = Quaternion.Euler(-pitch * Mathf.Rad2Deg + sh.x, yaw * Mathf.Rad2Deg + sh.y, roll);
            if (arriba > 0.0001f)
            {
                float k = arriba * arriba * (3 - 2 * arriba);
                cameraPivot.SetPositionAndRotation(Vector3.Lerp(cameraPivot.position, arribaPos, k), Quaternion.Slerp(cameraPivot.rotation, arribaRot, k));
            }
            if (cam) cam.fieldOfView = baseFov + fovKick * 6f + fovExtra;
        }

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
            yaw = yawRad; pitch = pitchRad; velocity = Vector3.zero;
        }
    }
}
