// Hallazgos (ROADMAP §6c, aprobado el 11/12/26): el copo de crema y la barra Dubai aparecen entre las
// plantas de los corrales comprados. Se comen por un power up o se venden al toque.
// Lógica pura (sin MonoBehaviour) para testearla en EditMode; la escena la pone HallazgoVista.
using UnityEngine;

namespace Cosecha
{
    public enum Hallazgo { Ninguno, Copo, Barra }
    public enum HallazgoEvento { Nada, Aparece, SeDerrite }

    public static class Hallazgos
    {
        public const float EsperaMin = 120f, EsperaMax = 180f;   // aparece uno cada 2 a 3 min
        public const float Dura = 60f;                           // si no lo agarrás, se derrite
        public const float DerriteDesde = 45f;                   // los últimos 15 s se va achicando
        public const float ProbBarra = 0.2f;                     // copo 80 %, barra 20 %
        public const float AzucarVel = 1.4f, AzucarDura = 30f;   // comer el copo
        public const int DubaiCosecha = 2; public const float DubaiDura = 20f;   // comer la barra
        public const float PrecioCopo = 15f, PrecioBarra = 40f;  // en pistachos de la mejor raza
        public const float Alcance = 1.9f;                       // metros para agarrarlo

        public const string Azucar = "Azúcar", Subidon = "Subidón Dubai";

        public static float Espera(float r01) => Mathf.Lerp(EsperaMin, EsperaMax, Mathf.Clamp01(r01));
        public static Hallazgo Tipo(float r01) => r01 < ProbBarra ? Hallazgo.Barra : Hallazgo.Copo;
        public static float Derretido(float edad) => Mathf.Clamp01((edad - DerriteDesde) / (Dura - DerriteDesde));

        public static int MejorRaza(GameState s)
        {
            for (int c = Razas.Count - 1; c > 0; c--) if (s.Plantas(c) > 0) return c;
            return 0;
        }

        // Valor del pistacho de la mejor raza con el Tostadero encima; la venta por mayor no cuenta.
        public static float Precio(GameState s, Hallazgo h)
        {
            if (h == Hallazgo.Ninguno) return 0;
            float base_ = h == Hallazgo.Barra ? PrecioBarra : PrecioCopo;
            return base_ * Economy.Valor[MejorRaza(s)] * Economy.TostMult(s.Lv("tost"));
        }

        // Dónde cae: en el medio entre la planta y su vecina más cercana del mismo corral (así queda
        // adentro de la valla). Sin vecina, al pie de la planta.
        public static Vector2 Lugar(Vector2 planta, System.Collections.Generic.IReadOnlyList<Vector2> mismoCorral)
        {
            float mejor = float.MaxValue; Vector2 v = planta;
            foreach (var q in mismoCorral)
            {
                float d = (q - planta).sqrMagnitude;
                if (d > 1e-4f && d < mejor) { mejor = d; v = q; }
            }
            return (planta + v) * 0.5f;
        }

        public static string Nombre(Hallazgo h) => h == Hallazgo.Barra ? "Barra Dubai" : h == Hallazgo.Copo ? "Copo de crema" : "";
        public static string Efecto(Hallazgo h) => h == Hallazgo.Barra ? $"cosecha doble por {DubaiDura:0} s" : $"más rápido por {AzucarDura:0} s";
        public static string Rotulo(string nombre, float quedan) => $"{nombre} · {Mathf.Max(1, Mathf.CeilToInt(quedan))} s";
    }

    // Reloj de los hallazgos: qué hay en el piso, cuánto falta para el próximo y los power ups activos.
    // Los números al azar entran por parámetro (0..1) para que los tests sean deterministas.
    public sealed class HallazgoReloj
    {
        public Hallazgo Actual { get; private set; }
        public float Edad { get; private set; }      // segundos que lleva en el piso
        public float Espera { get; private set; }    // segundos hasta el próximo (cuando no hay nada)
        public float Azucar { get; private set; }    // segundos de Azúcar que quedan
        public float Dubai { get; private set; }     // segundos de Subidón Dubai que quedan

        public float VelMult => Azucar > 0 ? Hallazgos.AzucarVel : 1f;
        public int CosechaMult => Dubai > 0 ? Hallazgos.DubaiCosecha : 1;
        public float Derretido => Actual == Hallazgo.Ninguno ? 0 : Hallazgos.Derretido(Edad);

        public HallazgoReloj(float r01) { Espera = Hallazgos.Espera(r01); }

        // rTipo decide qué aparece (si toca) y también la espera siguiente si se derrite.
        public HallazgoEvento Tick(float dt, float rTipo)
        {
            Azucar = Mathf.Max(0, Azucar - dt);
            Dubai = Mathf.Max(0, Dubai - dt);
            if (Actual == Hallazgo.Ninguno)
            {
                Espera -= dt;
                if (Espera > 0) return HallazgoEvento.Nada;
                Actual = Hallazgos.Tipo(rTipo); Edad = 0;
                return HallazgoEvento.Aparece;
            }
            Edad += dt;
            if (Edad < Hallazgos.Dura) return HallazgoEvento.Nada;
            Sacar(rTipo);
            return HallazgoEvento.SeDerrite;
        }

        // Te lo comés: devuelve lo que era (Ninguno si no había nada).
        public Hallazgo Comer(float rEspera)
        {
            var h = Actual;
            if (h == Hallazgo.Copo) Azucar = Hallazgos.AzucarDura;
            else if (h == Hallazgo.Barra) Dubai = Hallazgos.DubaiDura;
            else return h;
            Sacar(rEspera);
            return h;
        }

        // Lo vendés: cobra y devuelve cuánto pagó.
        public float Vender(GameState s, float rEspera)
        {
            if (Actual == Hallazgo.Ninguno) return 0;
            float v = Hallazgos.Precio(s, Actual);
            s.money += v; s.earned += v;
            Sacar(rEspera);
            return v;
        }

        // Se saca sin efecto (no había dónde ponerlo).
        public void Descartar(float rEspera) { if (Actual != Hallazgo.Ninguno) Sacar(rEspera); }

        // Para las capturas automáticas.
        public void Forzar(Hallazgo h) { Actual = h; Edad = 0; }

        void Sacar(float rEspera) { Actual = Hallazgo.Ninguno; Edad = 0; Espera = Hallazgos.Espera(rEspera); }
    }
}
