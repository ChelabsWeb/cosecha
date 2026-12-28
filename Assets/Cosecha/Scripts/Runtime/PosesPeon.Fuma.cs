// Las poses de fumar de los empleados (Convite.cs): agarrar el porro, pitar, devolverlo; lo que se les nota con cada pegue; y
// sentarse pálido. Funciones puras, como las demás de PosesPeon.cs.
using UnityEngine;

namespace Cosecha
{
    public static partial class PosesPeon
    {
        public static readonly Vector3 Pinza = new Vector3(40, 58, 10);
        public const float LargoDedos = 0.085f;                 // de la palma a la yema, en las medidas de Curri

        // tiende: la mano estirada hacia vos; boca: en los labios; tiene: con el porro (si no, la mano espera abierta).
        // labios: dónde está la boca, desde el medio de los hombros. inhala: infla el pecho; larga: echa el humo; tose: se dobla.
        public static PosePeon Convida(float tiende, float boca, bool tiene, Vector3 labios, float inhala, float larga, float tose, float t)
        {
            float tos = Mathf.Abs(Mathf.Sin(t * 13f)) * tose;
            var p = new PosePeon
            {
                adelante = 7 * tiende - 6 * inhala + 17 * tos, giro = -9 * tiende, cabeza = 5 * tiende + 4 * inhala - 15 * larga + 14 * tos, cabezaLado = 4 * tiende,
                cabezaGiro = 30 * larga,                        // el humo, para el costado: no te lo tira en la cara
                ojos = Mathf.Max(0.55f * inhala, 0.45f * larga, 0.8f * tos), cejas = 0.7f * tiende + 0.3f * larga, boca = Mathf.Max(0.75f * larga, tos),
            };
            Vector3 dedosBoca = V(-0.66f, 0.72f, 0.1f).normalized, ejeBoca = V(-0.3f, -0.12f, 1f).normalized;
            Vector3 mano = Vector3.Lerp(V(0.2f, -0.24f, 0.3f), V(0.04f, -0.03f, 0.6f), tiende);
            // la mano entera va detrás de las yemas: así el filtro queda en los labios y no la palma
            mano = Vector3.Lerp(mano, labios - dedosBoca * LargoDedos + ejeBoca * 0.045f, boca) + V(0.05f, -0.03f, 0.06f) * Mathf.Sin(boca * Mathf.PI);
            Vector3 dedos = Vector3.Slerp(Vector3.Slerp(V(-0.6f, 0.35f, 0.7f), V(-0.2f, 0.12f, 1f), tiende), dedosBoca, boca);
            Vector3 pulgar = Vector3.Slerp(Vector3.Slerp(V(-0.3f, 1f, -0.2f), V(-0.55f, 1f, 0f), tiende), Vector3.Cross(-ejeBoca, dedosBoca), boca);
            p.R = Ir(1, mano, V(0.75f, -1f, 0.05f), dedos, pulgar, tiene ? Pinza : Vector3.Lerp(Suelta, Agarra, 0.5f));
            // al toser, el puño de la otra mano adelante de la boca
            if (tose > 0.01f)
            {
                p.L = Ir(-1, V(-0.02f, labios.y - 0.05f, labios.z + 0.1f), V(0.9f, -0.7f, 0.1f), V(-0.8f, 0.5f, 0.2f), V(0f, 0.6f, -0.8f), Puno);
                p.L.usa = tose;
            }
            return p;
        }

        // Lo que se le nota arriba de lo que esté haciendo. k: cuánto pegue tiene (Colocon.Cuanto); quieto: no camina ni trabaja.
        public static void ConPegue(ref PosePeon p, int efecto, float k, float t, bool quieto)
        {
            if (k <= 0 || efecto < 0) return;
            float o = 0.42f, sonrie = 0.25f;
            switch (efecto)
            {
                case 0:                                         // se hamaca, contento
                    p.lado += 4f * k * Mathf.Sin(t * 1.6f); p.cabezaLado += 7f * k * Mathf.Sin(t * 1.6f + 0.6f); break;
                case 1:                                         // no puede parar quieto: ojos como platos
                    o = 0; sonrie = 0.6f; p.cejas = Mathf.Max(p.cejas, k);
                    p.cabeza += 2.2f * k * Mathf.Sin(t * 29f); p.cabezaGiro += 7f * k * Mathf.Sin(t * 6.3f); p.adelante += 6f * k; break;
                case 2:                                         // mira los colores
                    o = 0.2f; sonrie = 0.5f; p.cejas = Mathf.Max(p.cejas, 0.6f * k);
                    p.cabeza -= (quieto ? 14f : 6f) * k; p.cabezaGiro += 24f * k * Mathf.Sin(t * 0.8f); p.cabezaLado += 9f * k * Mathf.Sin(t * 0.55f); break;
                case 3:                                         // la garganta: cabeza gacha
                    p.cabeza += 6f * k; o = 0.5f; sonrie = 0; break;
                case 4:                                         // a la antigua: encorvado
                    p.adelante += 13f * k; p.cabeza += 2f * k; o = 0.55f; sonrie = 0; p.cadera += V(0, -0.03f * k, 0); break;
                default:                                        // baila
                    {
                        float c = Mathf.Sin(t * 7.2f), r = Mathf.Abs(Mathf.Cos(t * 7.2f));
                        p.cadera += V(0.055f * c, -0.035f * r, 0) * k; p.lado -= 7f * c * k; p.cabezaLado += 11f * c * k; p.giro += 7f * Mathf.Sin(t * 3.6f) * k; sonrie = 0.6f;
                        if (!quieto) break;
                        for (int l = -1; l <= 1; l += 2)        // parado, también con los brazos
                        {
                            var a = Ir(l, V(0.36f, 0.06f + 0.16f * c * l, 0.26f), V(1f, -0.6f, 0f), V(-0.1f, 1f, 0.25f), V(-0.8f, 0f, -0.5f), Suelta);
                            a.usa = S(k);
                            if (l < 0) p.L = a; else p.R = a;
                        }
                        break;
                    }
            }
            p.ojos = Mathf.Max(p.ojos, o * k); p.boca = Mathf.Max(p.boca, sonrie * k);
        }

        // Pálido: se deja caer en el pasto, la cabeza entre las rodillas, y se levanta despacio. dura: hasta que está de pie.
        public static PosePeon Palido(float t, float dura)
        {
            float a = S(t / 0.7f) * (1 - S((t - dura + 0.8f) / 0.8f)), m = Mathf.Sin(t * 1.3f);
            var p = new PosePeon
            {
                pies = 1, cadera = V(0, -0.86f * a, -0.12f * a), pieL = V(-0.09f, 0, 0.36f * a), pieR = V(0.09f, 0, 0.4f * a), puntaL = 6 * a, puntaR = 4 * a,
                adelante = 30 * a + 6 * Mathf.Sin(a * Mathf.PI), lado = 3 * m * a, cabeza = (24 + 4 * m) * a, cabezaLado = 6 * m * a, ojos = 0.8f * a, cejas = 0.9f * a, boca = 0.3f * a,
            };
            for (int l = -1; l <= 1; l += 2)                    // los brazos cruzados sobre las rodillas
            {
                var b = Ir(l, V(0.1f, -0.3f, 0.36f), V(1f, 0.1f, -0.1f), V(-0.8f, -0.25f, 0.5f), V(0f, 1f, 0.3f), Suelta);
                b.usa = a;
                if (l < 0) p.L = b; else p.R = b;
            }
            return p;
        }
    }
}
