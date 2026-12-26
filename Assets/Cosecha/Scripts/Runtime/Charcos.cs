// Cosecha · charcos del camino (línea chacra, vuelta 2). Charquitos en las huellas, frente a cada corral: aparecen cuando
// regás (o con el aspersor andando) y se secan solos. Es solo para la vista; las cuentas están en Paisaje.cs.
using UnityEngine;

namespace Cosecha
{
    public sealed class Charcos : MonoBehaviour
    {
        public Game game;
        public Transform[] charcos;     // Paisaje.CharcosPorCorral por corral, en orden
        public Vector3[] tam;           // la escala de cada uno cuando está lleno
        float[] nivel, meta;
        float cuenta;

        void Awake() { nivel = new float[Razas.Count]; meta = new float[Razas.Count]; }

        // Para las capturas: los deja a ese nivel ya mismo.
        public void Poner(float n)
        {
            if (nivel == null) Awake();
            for (int c = 0; c < nivel.Length; c++) nivel[c] = Mathf.Clamp01(n);
            Aplicar();
        }
        public float Nivel(int c) => nivel != null && c >= 0 && c < nivel.Length ? nivel[c] : 0;

        void Update()
        {
            if (!game || game.S == null || !game.field) return;
            cuenta -= Time.deltaTime;
            if (cuenta <= 0)
            {
                cuenta = 0.3f;
                var mojadas = new int[Razas.Count]; var plantas = new int[Razas.Count];
                foreach (var p in game.field.plants)
                {
                    if (p.maceta >= 0 || p.raza < 0 || p.raza >= Razas.Count) continue;
                    plantas[p.raza]++; if (p.moja > 0) mojadas[p.raza]++;
                }
                for (int c = 0; c < Razas.Count; c++) meta[c] = Paisaje.CharcoMeta(mojadas[c], plantas[c], Riego.ConAspersor(game.S, c));
            }
            bool cambio = false;
            for (int c = 0; c < Razas.Count; c++)
            {
                float n = Paisaje.CharcoPaso(nivel[c], meta[c], Time.deltaTime);
                if (n != nivel[c]) { nivel[c] = n; cambio = true; }
            }
            if (cambio) Aplicar();
        }

        void Aplicar()
        {
            if (charcos == null) return;
            for (int k = 0; k < charcos.Length; k++)
            {
                var t = charcos[k]; if (!t) continue;
                int c = k / Paisaje.CharcosPorCorral, i = k % Paisaje.CharcosPorCorral;
                // no aparecen todos juntos: el primero enseguida, los otros a medida que hay más agua
                float s = Paisaje.Escalon(0.04f + 0.2f * i, 0.5f + 0.2f * i, nivel[c]);
                bool on = s > 0.02f;
                if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
                if (on) t.localScale = new Vector3(tam[k].x * Mathf.Lerp(0.45f, 1f, s), 1, tam[k].z * s);
            }
        }
    }
}
