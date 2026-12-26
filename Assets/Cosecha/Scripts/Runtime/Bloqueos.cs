// Lo que frena a los cogollos sueltos: el club y el mostrador (Game.budBlockers) y el borde del mapa. Funciones puras.
// 24/12: un tiro errado de un empleado se metía abajo del mostrador y quedaba ahí, sin verse ni poder aspirarlo.
// Ahora lo que entra a una caja sale por la cara por la que entró, y los tiros errados caen en pasto libre.
// 24/12 (noche): lo que se pasaba de la tolva del fondo cruzaba el borde invisible que frena al jugador y no se
// podía juntar. Ahora el borde también frena a los cogollos: rebotan y quedan del lado de adentro (Cerco).
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public static class Bloqueos
    {
        public const float Piel = 0.02f;   // cuánto queda separado de la cara al sacarlo
        public const float ReboteCerco = 0.45f;   // con cuánto de lo que traía hacia afuera vuelve del borde del mapa

        // ¿El punto del piso queda adentro del borde del mapa, con un margen?
        public static bool EnCerco(Vector2 p, float margen)
        {
            float r = GroundShape.BudLim - margen;
            return r > 0 && GroundShape.Radio(p.x, p.y) < r;
        }

        // Trae un punto al lado de adentro del borde del mapa, con un margen y sin tocarle la altura: la pluma de una
        // cotorra golpeada en vuelo del otro lado tiene que caer donde se puede ir a levantar.
        public static Vector3 AlCerco(Vector3 p, float margen)
        {
            Vector2 c = GroundShape.Eje(new Vector2(p.x, p.z)); float r = Mathf.Max(0, GroundShape.BudLim - margen);
            float dx = p.x - c.x, dz = p.z - c.y, d2 = dx * dx + dz * dz;
            if (d2 <= r * r) return p;
            float k = r / Mathf.Sqrt(d2);
            return new Vector3(c.x + dx * k, p.y, c.y + dz * k);
        }

        // El borde del mapa es una pared sin techo, a «radio» metros del eje del camino. Lo que la cruza en el paso antes→p queda contra el borde
        // y se le da vuelta lo que traía hacia afuera (golpe, en m/s). De costado y para arriba sigue igual.
        // Lo que ya estaba afuera (parado contra el tope la boquilla asoma del otro lado) no se mueve de donde está:
        // si se iba se da vuelta ahí mismo y si venía volviendo sigue. Así nada salta de un cuadro al otro.
        // Devuelve true si pegó.
        public static bool Cerco(float radio, Vector3 antes, ref Vector3 p, ref Vector3 v, out float golpe)
        {
            golpe = 0;
            Vector2 centro = GroundShape.Eje(new Vector2(p.x, p.z));
            float dx = p.x - centro.x, dz = p.z - centro.y, d2 = dx * dx + dz * dz;
            if (d2 <= radio * radio) return false;
            float d = Mathf.Sqrt(d2), nx = dx / d, nz = dz / d;
            bool cruzo = GroundShape.Radio(antes.x, antes.z) <= radio;
            if (cruzo) { float r = radio - Piel; p.x = centro.x + nx * r; p.z = centro.y + nz * r; }
            float vn = v.x * nx + v.z * nz;
            if (vn > 0)
            {
                golpe = vn;
                v.x -= (1 + ReboteCerco) * vn * nx; v.z -= (1 + ReboteCerco) * vn * nz;
            }
            return cruzo || golpe > 0;
        }

        // ¿El punto del piso queda afuera de todas las cajas, con un margen alrededor?
        public static bool Libre(Vector2 p, IReadOnlyList<Bounds> cajas, float margen)
        {
            if (cajas == null) return true;
            for (int i = 0; i < cajas.Count; i++)
            {
                var c = cajas[i];
                if (p.x > c.min.x - margen && p.x < c.max.x + margen && p.y > c.min.z - margen && p.y < c.max.z + margen) return false;
            }
            return true;
        }

        static bool Adentro(Bounds c, Vector3 p) =>
            p.x > c.min.x && p.x < c.max.x && p.y > c.min.y && p.y < c.max.y && p.z > c.min.z && p.z < c.max.z;

        // Si p está adentro de la caja k, lo saca y devuelve la normal de la cara por la que sale (cero si no estaba).
        // Viniendo de afuera sale por donde entró (de costado o por arriba). Si ya estaba adentro, por la cara de
        // costado más cercana que no lo deje adentro de otra caja.
        public static Vector3 Sacar(IReadOnlyList<Bounds> cajas, int k, Vector3 antes, ref Vector3 p)
        {
            var c = cajas[k];
            if (!Adentro(c, p)) return Vector3.zero;
            if (!Adentro(c, antes))
            {
                // por qué cara entró el tramo antes→p: la última de las tres que cruzó
                Vector3 d = p - antes; float tEntra = -1; int eje = -1;
                for (int i = 0; i < 3; i++)
                {
                    if (Mathf.Abs(d[i]) < 1e-7f) continue;
                    float cara = d[i] > 0 ? c.min[i] : c.max[i];
                    float t = (cara - antes[i]) / d[i];
                    if (t >= 0 && t <= 1 && t > tEntra) { tEntra = t; eje = i; }
                }
                // por abajo no se entra: el piso está más arriba que la base de las cajas
                if (eje >= 0 && !(eje == 1 && d.y > 0))
                {
                    Vector3 n = Vector3.zero; n[eje] = d[eje] > 0 ? -1 : 1;
                    p = antes + d * tEntra + n * Piel;
                    return n;
                }
            }
            // ya estaba adentro: la cara de costado más cercana que quede libre
            Vector3 mejorN = Vector3.zero, mejorP = p; float cerca = float.MaxValue;
            for (int i = 0; i < 3; i += 2)
                for (int s = -1; s <= 1; s += 2)
                {
                    float cara = s < 0 ? c.min[i] : c.max[i];
                    float dist = Mathf.Abs(cara - p[i]);
                    Vector3 q = p; q[i] = cara + s * Piel;
                    bool libre = true;
                    for (int j = 0; j < cajas.Count; j++) if (j != k && Adentro(cajas[j], q)) libre = false;
                    if (!libre || dist >= cerca) continue;
                    cerca = dist; mejorP = q; mejorN = Vector3.zero; mejorN[i] = s;
                }
            if (mejorN == Vector3.zero) { mejorN = Vector3.up; mejorP = p; mejorP.y = c.max.y + Piel; }   // rodeado: sale por arriba
            p = mejorP;
            return mejorN;
        }
    }
}
