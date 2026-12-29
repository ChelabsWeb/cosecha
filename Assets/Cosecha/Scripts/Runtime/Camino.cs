// Por dónde se camina en el pueblo sin atravesar los locales: el camino más corto que dobla en las esquinas de las cajas
// (Pueblo.Cajas). Lo usa el Gordo cuando sale a correrte (Corrida.cs). Función pura, en planta (x, z).
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public sealed class Camino
    {
        public const float Aire = 0.12f;            // cuánto más allá del margen quedan las esquinas por las que dobla
        readonly Rect[] cajas; readonly bool[] alta; readonly float margen;
        readonly List<Vector2> esquinas = new List<Vector2>(); readonly float[,] entre;
        float[] cuesta; bool[] hecho;

        // altas: las que tapan la vista (un mostrador no). Null: todas.
        public Camino(IReadOnlyList<Rect> cajas, float margen, IReadOnlyList<bool> altas = null)
        {
            this.margen = margen; this.cajas = new Rect[cajas.Count]; alta = new bool[cajas.Count];
            for (int i = 0; i < cajas.Count; i++) { this.cajas[i] = cajas[i]; alta[i] = altas == null || altas[i]; }
            foreach (var r in this.cajas)
            {
                float m = margen + Aire;
                foreach (var p in new[] { new Vector2(r.xMin - m, r.yMin - m), new Vector2(r.xMax + m, r.yMin - m), new Vector2(r.xMax + m, r.yMax + m), new Vector2(r.xMin - m, r.yMax + m) })
                    if (Adentro(p) < 0 && GroundShape.Radio(p.x, p.y) < GroundShape.PlayLim) esquinas.Add(p);
            }
            int n = esquinas.Count; entre = new float[n, n]; cuesta = new float[n]; hecho = new bool[n];
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) entre[i, j] = i != j && Libre(esquinas[i], esquinas[j]) ? Vector2.Distance(esquinas[i], esquinas[j]) : float.PositiveInfinity;
        }

        // Las del pueblo: el club, los locales, el cartel de las metas, el cajón de Pistaccio y el pistaccio del camino.
        public static Camino DelPueblo(float margen)
        {
            var r = new List<Rect>(); var a = new List<bool>();
            foreach (var b in Pueblo.Cajas()) { r.Add(new Rect(b.min.x, b.min.z, b.size.x, b.size.z)); a.Add(b.max.y > 1.6f); }
            r.Add(new Rect(-5.3f, -8.7f, 1.8f, 1.8f)); a.Add(true);
            r.Add(new Rect(Tolvas.Fondo.x - 0.9f, Tolvas.Fondo.y - 0.9f, 1.8f, 1.8f)); a.Add(true);
            return new Camino(r, margen, a);
        }

        // La caja (agrandada) que tiene el punto adentro, o -1.
        int Adentro(Vector2 p)
        {
            for (int i = 0; i < cajas.Length; i++) { var r = cajas[i]; if (p.x > r.xMin - margen && p.x < r.xMax + margen && p.y > r.yMin - margen && p.y < r.yMax + margen) return i; }
            return -1;
        }

        public bool Libre(Vector2 a, Vector2 b) { foreach (var r in cajas) if (Pueblo.Corta(r, margen, a, b)) return false; return true; }
        // ¿Se ven? Solo tapan las altas, sin margen.
        public bool SeVen(Vector2 a, Vector2 b) { for (int i = 0; i < cajas.Length; i++) if (alta[i] && Pueblo.Corta(cajas[i], 0, a, b)) return false; return true; }

        // Lo saca de adentro de una caja por la cara más cercana (dos vueltas: hay cajas pegadas).
        public Vector2 Sacar(Vector2 p)
        {
            for (int k = 0; k < 4; k++)
            {
                int i = Adentro(p); if (i < 0) return p;
                var r = cajas[i]; float m = margen + 0.001f;
                float x0 = p.x - (r.xMin - m), x1 = r.xMax + m - p.x, y0 = p.y - (r.yMin - m), y1 = r.yMax + m - p.y, min = Mathf.Min(Mathf.Min(x0, x1), Mathf.Min(y0, y1));
                // si por ahí cae en otra caja, prueba la que sigue
                Vector2 mejor = p; float d = float.PositiveInfinity;
                foreach (var (q, c) in new[] { (new Vector2(r.xMin - m, p.y), x0), (new Vector2(r.xMax + m, p.y), x1), (new Vector2(p.x, r.yMin - m), y0), (new Vector2(p.x, r.yMax + m), y1) })
                { float costo = c + (Adentro(q) >= 0 ? 100 : 0); if (costo < d) { d = costo; mejor = q; } }
                p = mejor;
            }
            return p;
        }

        // Hacia dónde ir ahora para llegar de «de» a «a»: la meta misma si el paso está libre, o la primera esquina del camino.
        public Vector2 Siguiente(Vector2 de, Vector2 a)
        {
            if (Adentro(de) >= 0) return Sacar(de);
            a = Sacar(a);
            if (Libre(de, a)) return a;
            int n = esquinas.Count, primera = -1; float mejor = float.PositiveInfinity;
            // desde la meta hacia atrás: así, al terminar, cada esquina sabe cuánto le falta
            for (int i = 0; i < n; i++) { hecho[i] = false; cuesta[i] = Libre(esquinas[i], a) ? Vector2.Distance(esquinas[i], a) : float.PositiveInfinity; }
            for (int v = 0; v < n; v++)
            {
                int u = -1; for (int i = 0; i < n; i++) if (!hecho[i] && !float.IsInfinity(cuesta[i]) && (u < 0 || cuesta[i] < cuesta[u])) u = i;
                if (u < 0) break;
                hecho[u] = true;
                for (int i = 0; i < n; i++) if (cuesta[u] + entre[u, i] < cuesta[i]) cuesta[i] = cuesta[u] + entre[u, i];
            }
            for (int i = 0; i < n; i++)
            {
                if (float.IsInfinity(cuesta[i])) continue;
                float d = Vector2.Distance(de, esquinas[i]);
                if (d < 0.15f || d + cuesta[i] >= mejor || !Libre(de, esquinas[i])) continue;      // en la que ya está parado, sigue
                mejor = d + cuesta[i]; primera = i;
            }
            return primera >= 0 ? esquinas[primera] : a;
        }
    }
}
