// El pizarrón de la deuda (Deuda.cs), al costado del club: 8 lugares dibujados en tiza y un recibo clavado por cada
// cuota pagada. El recibo nuevo entra de golpe, como un chinchetazo, y se bambolea colgado de la chinche.
using UnityEngine;

namespace Cosecha
{
    public sealed class DeudaVista : MonoBehaviour
    {
        public Transform[] recibos;     // uno por cuota, en el orden de los lugares; arrancan apagados
        public Transform frente;        // la normal de la cara del pizarrón (para el bamboleo)
        float[] edad;
        Quaternion[] reposo;
        const float Dura = 1.4f;

        void Awake()
        {
            int n = recibos != null ? recibos.Length : 0;
            edad = new float[n]; reposo = new Quaternion[n];
            for (int i = 0; i < n; i++) { edad[i] = Dura; if (recibos[i]) reposo[i] = recibos[i].localRotation; }
        }

        public Vector3 Recibo(int i) =>
            recibos != null && i >= 0 && i < recibos.Length && recibos[i] ? recibos[i].position + Vector3.down * 0.13f : transform.position + Vector3.up * 1.2f;

        public void Sync(GameState s, bool animar)
        {
            if (recibos == null) return;
            if (edad == null || edad.Length != recibos.Length) Awake();
            int pagadas = Deuda.Pagadas(s);
            for (int i = 0; i < recibos.Length; i++)
            {
                if (!recibos[i]) continue;
                bool on = i < pagadas, era = recibos[i].gameObject.activeSelf;
                recibos[i].gameObject.SetActive(on);
                if (on && !era && animar) edad[i] = 0;
                if (!on || !animar) { edad[i] = Dura; Poner(i, 1, 0); }
            }
        }

        void Update()
        {
            if (recibos == null || edad == null) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < recibos.Length; i++)
            {
                if (edad[i] >= Dura || !recibos[i]) continue;
                edad[i] = Mathf.Min(Dura, edad[i] + dt);
                float t = edad[i];
                // entra grande y se asienta (0,18 s), después se bambolea colgado de la chinche
                float esc = t < 0.18f ? Mathf.Lerp(1.5f, 1f, Mathf.SmoothStep(0, 1, t / 0.18f)) : 1f;
                float ang = 14f * Mathf.Exp(-3.2f * t) * Mathf.Sin(t * 13f);
                Poner(i, esc, ang);
            }
        }

        void Poner(int i, float esc, float ang)
        {
            var r = recibos[i];
            r.localScale = Vector3.one * esc;
            Vector3 eje = frente ? r.parent.InverseTransformDirection(frente.forward) : Vector3.forward;
            r.localRotation = Quaternion.AngleAxis(ang, eje) * reposo[i];
        }
    }
}
