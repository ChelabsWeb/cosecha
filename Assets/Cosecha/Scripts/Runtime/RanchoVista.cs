// El rancho de la cueva en escena (CAPITULO2 tanda 5, Rancho.cs): dónde está la cama, dónde te despertás, el
// pizarrón con el pedido escrito en tiza y la bombita de adentro. Lo arma SceneBuilder.BuildRancho con Rancho.fbx
// (rancho.py), parado en el RanchoSpot del rincón de la cueva.
using UnityEngine;

namespace Cosecha
{
    public sealed class RanchoVista : MonoBehaviour
    {
        public Transform cama;          // parado acá (al costado de la cama) se duerme
        public Transform despertar;     // acá aparecés a la mañana, mirando hacia afuera
        public Transform pizarron;      // parado frente al pizarrón se lee el pedido
        public TextMesh tiza;           // el pedido escrito en el pizarrón
        public Light luz;               // la bombita de adentro
        public Light luzGaleria;        // el farol de la galería: alumbra el pizarrón y se ve de lejos
        public Renderer bombita;
        public float luzBase = 1.6f, galeriaBase = 1.9f;

        public float tizaBase = 0.011f;                 // tamaño de letra con el que se escribe
        public float tizaAncho = 0.52f, tizaAlto = 0.42f; // lo que entra en la pizarra (m)

        string escrito;

        // Reescribe el pizarrón solo cuando cambia lo que dice, achicando la letra si no entra.
        public void Escribir(string texto)
        {
            if (!tiza || texto == escrito) return;
            escrito = texto;
            var t = tiza.transform; var rot = t.rotation;
            t.rotation = Quaternion.identity;                  // se mide derecho: el AABB del mundo es el tamaño real
            tiza.characterSize = tizaBase;
            // la fuente es dinámica: si le faltaban letras, el atlas se rehace y el material tiene que ver el nuevo
            if (tiza.font)
            {
                tiza.font.RequestCharactersInTexture(texto, tiza.fontSize);
                var mr = tiza.GetComponent<Renderer>();
                if (mr && mr.sharedMaterial) mr.sharedMaterial.mainTexture = tiza.font.material.mainTexture;
            }
            tiza.text = texto;
            var b = tiza.GetComponent<Renderer>().bounds;
            float k = Mathf.Min(1f, tizaAncho / Mathf.Max(1e-4f, b.size.x), tizaAlto / Mathf.Max(1e-4f, b.size.y));
            tiza.characterSize = tizaBase * k;
            t.rotation = rot;
        }

        // La bombita: prendida solo con la cueva a la vista (k = cuánto manda la cueva sobre la luz), y titila apenas.
        public void Luz(float k)
        {
            bool on = k > 0.5f;
            if (luz)
            {
                if (luz.enabled != on) luz.enabled = on;
                if (on) luz.intensity = luzBase * (0.94f + 0.06f * Mathf.PerlinNoise(Time.time * 2.2f, 3.7f));
            }
            if (luzGaleria)
            {
                if (luzGaleria.enabled != on) luzGaleria.enabled = on;
                if (on) luzGaleria.intensity = galeriaBase * (0.92f + 0.08f * Mathf.PerlinNoise(Time.time * 3.1f, 8.2f));
            }
        }
    }
}
