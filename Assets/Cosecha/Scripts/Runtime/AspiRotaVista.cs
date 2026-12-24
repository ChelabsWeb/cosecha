// El banco de la aspiradora rota en la escena (AspiRota.cs): la aspiradora acostada, la boquilla suelta y el cartel.
// Al arreglarla, la aspiradora y la boquilla vuelan a la cámara achicándose y aparece la de la mano.
using UnityEngine;

namespace Cosecha
{
    public sealed class AspiRotaVista : MonoBehaviour
    {
        public GameObject aspi, boquilla, cartel;
        float vuelo = -1;
        Vector3 aPos, bPos, aEsc, bEsc;
        Quaternion aRot, bRot;

        public const float Vuelo = 0.38f;

        void Awake()
        {
            if (aspi) { aPos = aspi.transform.position; aRot = aspi.transform.rotation; aEsc = aspi.transform.localScale; }
            if (boquilla) { bPos = boquilla.transform.position; bRot = boquilla.transform.rotation; bEsc = boquilla.transform.localScale; }
        }

        public void Sync(GameState s, bool animar)
        {
            bool rota = AspiRota.Rota(s);
            if (cartel) cartel.SetActive(rota);
            if (rota || !animar) { vuelo = -1; Poner(rota); return; }
            vuelo = 0;   // la aspiradora sigue a la vista hasta llegar a la mano
        }

        void Poner(bool visible)
        {
            if (aspi) { aspi.SetActive(visible); aspi.transform.SetPositionAndRotation(aPos, aRot); aspi.transform.localScale = aEsc; }
            if (boquilla) { boquilla.SetActive(visible); boquilla.transform.SetPositionAndRotation(bPos, bRot); boquilla.transform.localScale = bEsc; }
        }

        void Update()
        {
            if (vuelo < 0) return;
            var cam = Camera.main;
            vuelo += Time.deltaTime;
            float t = Mathf.Clamp01(vuelo / Vuelo);
            if (!cam || t >= 1) { vuelo = -1; Poner(false); return; }
            // a la altura de la mano derecha, un poco adelante de la cámara
            Vector3 mano = cam.transform.TransformPoint(new Vector3(0.25f, -0.3f, 0.5f));
            float e = t * t * (3 - 2 * t);
            float arco = Mathf.Sin(t * Mathf.PI) * 0.5f;
            float k = Mathf.Lerp(1, 0.25f, e);
            if (aspi)
            {
                aspi.transform.position = Vector3.Lerp(aPos, mano, e) + Vector3.up * arco;
                aspi.transform.rotation = Quaternion.Slerp(aRot, cam.transform.rotation, e);
                aspi.transform.localScale = aEsc * k;
            }
            if (boquilla)
            {
                boquilla.transform.position = Vector3.Lerp(bPos, mano, e) + Vector3.up * arco * 1.3f;
                boquilla.transform.localScale = bEsc * k;
            }
        }
    }
}
