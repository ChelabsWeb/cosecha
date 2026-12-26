// Cosecha · el molino de viento del paisaje (línea chacra, vuelta 2): la rueda gira con el viento, con rachas.
using UnityEngine;

namespace Cosecha
{
    public sealed class Molino : MonoBehaviour
    {
        public Transform rueda;
        public Vector3 eje = Vector3.forward;   // eje de giro, en el espacio de la rueda
        public float gradosPorSegundo = 55f;

        void Update()
        {
            if (!rueda) return;
            float racha = 0.65f + 0.35f * Mathf.Sin(Time.time * 0.23f) + 0.15f * Mathf.Sin(Time.time * 0.71f + 1.3f);
            rueda.Rotate(eje, gradosPorSegundo * Mathf.Max(0.2f, racha) * Time.deltaTime, Space.Self);
        }
    }
}
