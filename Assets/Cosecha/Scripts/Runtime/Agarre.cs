using UnityEngine;

namespace Cosecha
{
    // El agarre de los cogollos sueltos (arreglo del 23/12).
    // - Lo que cortás viene siempre a la mano o a la boquilla, con cualquier herramienta, aunque sueltes el botón
    //   (el corte justo corta justo al soltar) o mires para otro lado. Si en Plazo segundos no llegó, entra igual.
    // - Lo que está tirado viene apretando el botón y con lugar en el tanque: de lejos hay que apuntarle; a los pies
    //   (Cerca) viene aunque no lo mires.
    // - Entra si en el cuadro pasó por la boca, no solo si terminó adentro (a pocos cuadros por segundo saltaba por encima).
    public static class Agarre
    {
        public const float Boca = 0.42f;    // radio de la boca de la boquilla (o de la mano)
        public const float Plazo = 2.5f;    // s: lo cortado que no llegó entra igual
        public const float Cerca = 1.6f;    // m de los pies: viene aunque no lo mires
        public const float Cono = 1.6f;     // de lejos, cuánto más ancho que el cono de corte se agarra

        public static bool Atrae(bool cortado, bool aprieta, bool lugar, float d, float dPies, float ang, float alcance, float cono, float pull)
        {
            if (cortado) return true;
            if (!aprieta || !lugar) return false;
            if (dPies < Cerca) return true;
            return d < alcance + 1 && (pull > 0 || ang < cono * Cono);
        }

        public static bool Vence(bool cortado, float edad) => cortado && edad > Plazo;

        public static bool Entra(Vector3 antes, Vector3 ahora, Vector3 boca) => DistSegmento(antes, ahora, boca) < Boca;

        public static float DistSegmento(Vector3 a, Vector3 b, Vector3 p)
        {
            var ab = b - a; float l2 = ab.sqrMagnitude;
            if (l2 < 1e-10f) return Vector3.Distance(a, p);
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / l2);
            return Vector3.Distance(a + ab * t, p);
        }
    }
}
