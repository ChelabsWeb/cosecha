// El encuadre con un local abierto (28/12): el mueble de compras ocupa la derecha de la pantalla y la cámara se corre para
// que lo que importa (el Gordo en el club, el mostrador en los demás) quede en el medio de lo que se ve a la izquierda.
// Funciones puras; la mueve Game.Tienda.cs.
using UnityEngine;

namespace Cosecha
{
    public static class CamaraLocal
    {
        public const float Fov = 50f, Tarda = 0.32f;

        // Desde dónde y hacia dónde se mira cada local, en su planta (x a su derecha, alto, z hacia adelante).
        public static Vector3 Ojo(Local l) => l == Local.Club ? new Vector3(0f, 1.62f, 2.45f) : new Vector3(0f, 1.72f, 3.25f);
        public static Vector3 Foco(Local l) => l == Local.Club ? new Vector3(0f, 1.42f, -0.75f) : new Vector3(0f, 1.45f, 0f);

        public static Vector3 Mundo(Local l, Vector3 p, float piso)
        {
            var q = Pueblo.Punto(l, p.x, p.z);
            return new Vector3(q.x, piso + p.y, q.y);
        }

        // Cuánto girar a la derecha (grados) para que el foco caiga en la fracción «x» del ancho (0 izquierda, 0,5 el medio).
        public static float Giro(float x, float aspecto, float fov = Fov) =>
            Mathf.Atan((1f - 2f * Mathf.Clamp01(x)) * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * aspecto) * Mathf.Rad2Deg;

        // libre: qué parte del ancho de la pantalla queda a la izquierda del mueble.
        public static Quaternion Mira(Vector3 ojo, Vector3 foco, float libre, float aspecto) =>
            Quaternion.AngleAxis(Giro(libre * 0.5f, aspecto), Vector3.up) * Quaternion.LookRotation(foco - ojo, Vector3.up);
    }
}
