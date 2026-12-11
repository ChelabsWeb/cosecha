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

        CharacterController cc;
        float vy;
        bool grounded = true;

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
            Vector3 target = new Vector3(sy * f + cy * s, 0, cy * f - sy * s) * speed;
            velocity = Vector3.Lerp(velocity, target, 1 - Mathf.Exp(-12 * dt));

            if (!inputBlocked && kb != null && kb.spaceKey.wasPressedThisFrame && grounded) { vy = 6; grounded = false; }
            vy -= 20 * dt;
            var flags = cc.Move(new Vector3(velocity.x, vy, velocity.z) * dt);
            if ((flags & CollisionFlags.Below) != 0 || cc.isGrounded) { if (vy < 0) vy = -1f; grounded = true; }
            else grounded = false;
            // nunca salir del campo
            var p = transform.position;
            Vector2 off = new Vector2(p.x, p.z) - GroundShape.PlayC;
            float lim = GroundShape.PlayR - 1.5f;
            if (off.sqrMagnitude > lim * lim)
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
            if (cam) cam.fieldOfView = baseFov + fovKick * 6f + fovExtra;
        }

        public float HorizontalSpeed => new Vector2(velocity.x, velocity.z).magnitude;
        public bool Grounded => grounded;

        public void Teleport(Vector3 pos, float yawRad, float pitchRad)
        {
            cc.enabled = false; transform.position = pos; cc.enabled = true;
            yaw = yawRad; pitch = pitchRad; velocity = Vector3.zero;
        }
    }
}
