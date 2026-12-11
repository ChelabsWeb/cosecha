// Viento global y posición del jugador para los shaders (pasto y plantas que se corren al pasar).
using UnityEngine;

namespace Cosecha
{
    [ExecuteAlways]
    public sealed class CosechaWind : MonoBehaviour
    {
        public Vector2 direction = new Vector2(0.8f, 0.6f);
        [Range(0, 3)] public float strength = 1f;
        public Transform player;
        public float pushRadius = 0.9f;

        static readonly int WindId = Shader.PropertyToID("_CosechaWind");
        static readonly int PlayerId = Shader.PropertyToID("_CosechaPlayer");

        void Update()
        {
            var d = direction.sqrMagnitude > 0 ? direction.normalized : Vector2.right;
            float t = Application.isPlaying ? Time.time : (float)(System.DateTime.Now.TimeOfDay.TotalSeconds % 1000);
            // ráfagas lentas
            float gust = 0.75f + 0.25f * Mathf.Sin(t * 0.37f) + 0.15f * Mathf.Sin(t * 1.13f);
            Shader.SetGlobalVector(WindId, new Vector4(d.x, d.y, strength * gust, t));
            Vector3 p = player ? player.position : new Vector3(0, -100, 0);
            Shader.SetGlobalVector(PlayerId, new Vector4(p.x, p.y, p.z, pushRadius));
        }
    }
}
