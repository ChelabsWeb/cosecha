// Línea hongos (25/12): el cultivo a la vista. Los canteros (y las pilas de troncos de la Oreja de Gordo) que se van
// armando, los 288 hongos que crecen de cero a su tamaño, los raros (el gigante es más grande; el dorado, de oro), el
// vuelo de cada hongo a la canasta cuando lo juntás, la canasta en la mano y los cartelitos de cada zona.
// Lo arma SceneBuilder.BuildCultivo con Hongo_<clave>.fbx, Cantero.fbx, Tronco_Hongos.fbx y Canasta.fbx (hongos.py).
using UnityEngine;

namespace Cosecha
{
    public sealed partial class HongosVista
    {
        [Header("El cultivo (Hongos.cs)")]
        public GameObject[] canteros;                    // 24: [especie * 4 + cantero], con sus 12 hongos adentro
        public Transform[] hongo;                        // 288, en el orden del Cultivo
        public Renderer[] hongoRend;
        public Material oro;                             // el del hongo dorado
        public TextMesh[] carteles;                      // uno por zona
        public Transform canasta;                        // la de la mano (hija de la cámara)
        public Transform[] colmo;                        // lo que asoma de la canasta cuando se va llenando

        public const float VueloDura = 0.24f, PopDura = 0.3f, GiganteEscala = 1.75f, DoradoEscala = 1.3f;

        // dónde está cada hongo (x, z), para el abanico
        public Vector2[] Lugares { get; private set; }
        public bool Armado => Lugares != null;

        Vector3[] pos0, esc0; Quaternion[] rot0;
        float[] vuelo, gVisto, pop; int[] tipoVisto;
        Material[][] normales; Material[][] dorados;
        Vector3 canasta0; Quaternion canastaRot0; float canastaGolpe, canastaVer;
        int colmoVisto = -1;

        // Se llama una vez al arrancar: toma dónde quedó cada hongo en la escena.
        public void Armar()
        {
            if (hongo == null || hongo.Length != Hongos.Total) return;
            int n = Hongos.Total;
            Lugares = new Vector2[n]; pos0 = new Vector3[n]; esc0 = new Vector3[n]; rot0 = new Quaternion[n];
            vuelo = new float[n]; gVisto = new float[n]; pop = new float[n]; tipoVisto = new int[n];
            normales = new Material[Hongos.Especies][]; dorados = new Material[Hongos.Especies][];
            for (int i = 0; i < n; i++)
            {
                gVisto[i] = -1; tipoVisto[i] = Hongos.Normal;
                var t = hongo[i]; if (!t) continue;
                pos0[i] = t.position; rot0[i] = t.rotation; esc0[i] = t.localScale;
                Lugares[i] = new Vector2(pos0[i].x, pos0[i].z);
                int e = Cultivo.Especie(i);
                if (normales[e] == null && hongoRend != null && hongoRend[i])
                {
                    normales[e] = hongoRend[i].sharedMaterials;
                    dorados[e] = new Material[normales[e].Length];
                    // el dorado cambia solo el sombrero (M_Hongo_<clave>; el de la Gota es M_Glow_Azul entero): el pie queda como es
                    for (int m = 0; m < dorados[e].Length; m++)
                    {
                        string nm = normales[e][m] ? normales[e][m].name : "";
                        bool sombrero = nm.StartsWith("M_Hongo_") || (e == 1 && nm.StartsWith("M_Glow_Azul")) || dorados[e].Length == 1;
                        dorados[e][m] = oro && sombrero ? oro : normales[e][m];
                    }
                }
            }
            if (canasta) { canasta0 = canasta.localPosition; canastaRot0 = canasta.localRotation; canasta.gameObject.SetActive(false); }
        }

        // Los canteros armados se ven; los demás, no. Los cartelitos dicen qué hay (o qué falta) en cada zona.
        public void SyncCanteros(GameState s)
        {
            if (canteros != null)
                for (int i = 0; i < canteros.Length; i++)
                {
                    bool on = i % Hongos.CanterosMax < Hongos.Canteros(s, i / Hongos.CanterosMax);
                    if (canteros[i] && canteros[i].activeSelf != on) canteros[i].SetActive(on);
                }
            if (carteles != null)
                for (int e = 0; e < carteles.Length && e < Hongos.Especies; e++)
                {
                    if (!carteles[e]) continue;
                    bool abierta = Hongos.Desbloqueada(s, e);
                    carteles[e].text = abierta ? Hongos.Nombres[e] : Hongos.Nombres[e] + "\nse arma en el tablero";
                    carteles[e].color = abierta ? new Color(0.93f, 0.94f, 0.88f) : new Color(0.55f, 0.62f, 0.6f);
                }
            if (gVisto != null) for (int i = 0; i < gVisto.Length; i++) gVisto[i] = -1;   // que se vuelvan a pintar
        }

        // Lo juntaste: sale volando a la canasta.
        public void Juntado(int i)
        {
            if (vuelo == null || i < 0 || i >= vuelo.Length) return;
            vuelo[i] = VueloDura; canastaGolpe = 1;
        }
        public Vector3 Lugar(int i) => pos0 != null && i >= 0 && i < pos0.Length ? pos0[i] : transform.position;

        // Cada hongo a su tamaño. «boca» es a dónde vuelan los juntados (la canasta, en el mundo).
        public void Pintar(Cultivo c, GameState s, float dt, Vector3 boca)
        {
            if (!Armado) return;
            for (int e = 0; e < Hongos.Especies; e++)
            {
                int n = Hongos.Plantados(s, e), i0 = e * Hongos.PorEspecie;
                for (int k = 0; k < n; k++)
                {
                    int i = i0 + k; var t = hongo[i]; if (!t) continue;
                    if (vuelo[i] > 0)
                    {
                        vuelo[i] -= dt;
                        if (vuelo[i] > 0)
                        {
                            float u = 1 - vuelo[i] / VueloDura;
                            t.position = Vector3.Lerp(pos0[i], boca, u * u) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * 0.45f);
                            t.localScale = esc0[i] * (Escala(tipoVisto[i]) * Mathf.Lerp(1f, 0.25f, u));
                            continue;
                        }
                        t.position = pos0[i]; gVisto[i] = -1;
                    }
                    float g = c.g[i]; int tipo = c.raro[i];
                    if (tipo != tipoVisto[i])
                    {
                        tipoVisto[i] = tipo; gVisto[i] = -1;
                        if (hongoRend[i] && normales[e] != null) hongoRend[i].sharedMaterials = tipo == Hongos.Dorado ? dorados[e] : normales[e];
                    }
                    if (g >= 1f && gVisto[i] >= 0 && gVisto[i] < 1f) pop[i] = PopDura;   // recién maduró: un saltito
                    if (pop[i] > 0)
                    {
                        pop[i] -= dt;
                        float u = 1 - Mathf.Max(0, pop[i]) / PopDura;
                        t.localScale = esc0[i] * (Escala(tipo) * (1 + 0.28f * Mathf.Sin(u * Mathf.PI)));
                        gVisto[i] = g;
                        continue;
                    }
                    if (g == gVisto[i]) continue;
                    gVisto[i] = g;
                    // de un botón a su tamaño: crece rápido al principio y se asienta
                    float k01 = 0.08f + 0.92f * Mathf.Sin(Mathf.Clamp01(g) * Mathf.PI * 0.5f);
                    t.localScale = esc0[i] * (Escala(tipo) * (g >= 1f ? 1f : k01 * 0.92f));
                }
            }
        }

        static float Escala(int tipo) => tipo == Hongos.Gigante ? GiganteEscala : tipo == Hongos.Dorado ? DoradoEscala : 1f;

        // La canasta en la mano: aparece en la galería, se hamaca al caminar y da un golpecito con cada hongo que entra.
        public void Canasta(bool ver, float llena, float paso, float dt)
        {
            if (!canasta) return;
            canastaVer = Mathf.MoveTowards(canastaVer, ver ? 1 : 0, dt * 5f);
            bool on = canastaVer > 0.01f;
            if (canasta.gameObject.activeSelf != on) canasta.gameObject.SetActive(on);
            if (!on) return;
            canastaGolpe = Mathf.MoveTowards(canastaGolpe, 0, dt * 7f);
            float t = Time.time;
            var p = canasta0 + new Vector3(Mathf.Sin(t * 5.2f) * 0.012f * paso, -(1 - canastaVer) * 0.45f - canastaGolpe * 0.03f + Mathf.Abs(Mathf.Sin(t * 5.2f)) * 0.014f * paso, 0);
            canasta.localPosition = p;
            canasta.localRotation = canastaRot0 * Quaternion.Euler(Mathf.Sin(t * 2.6f) * 2.2f * paso + canastaGolpe * 5f, 0, Mathf.Sin(t * 5.2f) * 2.5f * paso);
            if (colmo == null) return;
            int n = llena <= 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt(llena * colmo.Length), 1, colmo.Length);
            if (n == colmoVisto) return;
            colmoVisto = n;
            for (int i = 0; i < colmo.Length; i++) if (colmo[i] && colmo[i].gameObject.activeSelf != i < n) colmo[i].gameObject.SetActive(i < n);
        }
    }
}
