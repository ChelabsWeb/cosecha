// El pasto lejano no se dibuja: en el mapa largo hay varias veces más que antes y a esta distancia ya se confunde con el
// color del suelo, que es el mismo. Va en su propia capa y la cámara la corta por distancia.
using UnityEngine;

namespace Cosecha
{
    [RequireComponent(typeof(Camera))]
    public sealed class Lejania : MonoBehaviour
    {
        public const int CapaPasto = 20;
        public const float Pasto = 75f;

        void OnEnable()
        {
            var cam = GetComponent<Camera>();
            var d = new float[32]; d[CapaPasto] = Pasto;
            cam.layerCullDistances = d; cam.layerCullSpherical = true;
        }
    }
}
