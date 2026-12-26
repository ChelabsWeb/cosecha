// La manguera y los aspersores (PROGRESION.md, tanda 1). Funciones puras: las usan el juego, el HUD y los tests.
// Manguera: cuelga de una canilla en un poste al costado del corral 1 y se compra ahí con E. Con la tecla 2 la sacás;
// apretando el clic mojás las plantas del chorro, y una planta mojada rebrota al doble durante un minuto y medio.
// Aspersor: uno por corral, se compra con R en el cartel del corral (pide la manguera). Ese corral rebrota un tercio más
// rápido para siempre (rebrote ×0,75).
using UnityEngine;

namespace Cosecha
{
    public static class Riego
    {
        public const string Item = "manguera";
        public const float Costo = 300;
        // 23/12, pedido del usuario: «que el efecto de la manguera se quede activo por un rato, como 1 min o más» (antes 20 s).
        public const float Mojada = 90f;            // segundos que dura mojada una planta
        public const float MultMojada = 2f;         // mojada, rebrota al doble
        public const float Alcance = 7f;            // largo del chorro
        public const float Cono = 0.16f;            // radianes a cada lado del centro de la mira
        public const float AlcanceCanilla = 2.2f;

        public const string PrefijoAspersor = "aspersor";
        public const float CostoAspersorBase = 300, CostoAspersorMult = 3f;
        public const float RebroteAspersor = 0.75f;  // con aspersor, el rebrote del corral pasa a ×0,75

        // Con 21 m de lado, uno solo en el medio no llegaba a los bordes: van cuatro, uno en el medio de cada cuarto del
        // corral, siempre entre surcos y entre plantas (26/12).
        public const int AspersoresPorCorral = 4;
        public static Vector2 LugarAspersor(int corral, int i)
        {
            float q = Mathf.Max(1, Mathf.Round(Corrales.PorFila / 4f)) * Corrales.Paso;
            return Corrales.CentroDe(corral) + new Vector2(i % 2 == 0 ? -q : q, i < 2 ? -q : q);
        }

        // Dónde está la canilla: en un poste al lado del corral 1, del lado del camino y del club.
        public static readonly Vector2 Canilla = new Vector2(-(Corrales.MedioCamino + 0.6f), Corrales.Arranque - 1.3f);

        public static bool Tiene(GameState s) => s != null && s.Has(Item);

        public static string KeyAspersor(int corral) => PrefijoAspersor + corral;
        public static int CorralDe(string key) =>
            key != null && key.StartsWith(PrefijoAspersor) && int.TryParse(key.Substring(PrefijoAspersor.Length), out int c) && c >= 0 && c < Razas.Count ? c : -1;
        public static bool ConAspersor(GameState s, int corral) => s != null && s.Has(KeyAspersor(corral));
        public static float CostoAspersor(int corral) => Mathf.Round(CostoAspersorBase * Mathf.Pow(CostoAspersorMult, corral));

        // Qué se puede comprar con R en el cartel del corral: el aspersor, si tenés la manguera y el corral está abierto.
        public static string OfertaCartel(GameState s, int corral) =>
            Tiene(s) && s.Plantas(corral) > 0 && !ConAspersor(s, corral) ? KeyAspersor(corral) : null;

        // Cuánto más rápido rebrota una planta: mojada ×2 y con aspersor ×4/3 (se multiplican).
        public static float Velocidad(bool mojada, bool aspersor) => (mojada ? MultMojada : 1f) / (aspersor ? RebroteAspersor : 1f);

        // Lo que le queda de mojada a una planta después de dt segundos.
        public static float Secar(float moja, float dt) => Mathf.Max(0f, moja - dt);

        // Cómo se dice una duración en la interfaz: en minutos cuando da justo (o justo y medio), si no en segundos.
        public static string Dura(float seg)
        {
            int medios = Mathf.RoundToInt(seg / 30f);
            if (seg < 60f || Mathf.Abs(seg - medios * 30f) > 0.01f) return $"{seg:0} s";
            return medios % 2 == 0 ? $"{medios / 2} min" : $"{medios / 2} min y medio";
        }
        public static string DuraTexto => Dura(Mojada);

        // Segundos de rebrote que se ven en el anillo de la planta.
        public static float RebroteVisto(float rebrote, bool mojada, bool aspersor) => rebrote / Velocidad(mojada, aspersor);

        // ¿La planta está en el chorro? A menos del alcance y adentro del cono de la mira (en 3D, desde la boca).
        public static bool EnElChorro(Vector3 boca, Vector3 dir, Vector3 planta)
        {
            Vector3 d = planta - boca; float m = d.magnitude;
            if (m > Alcance) return false;
            if (m < 0.6f) return true;
            return Vector3.Angle(dir, d) * Mathf.Deg2Rad < Cono + 0.35f / m;   // de cerca, el chorro abierto agarra más
        }

        public static bool CercaCanilla(GameState s, Vector3 jugador, Vector3 canilla) =>
            !Tiene(s) && Plano(jugador - canilla) < AlcanceCanilla;

        static float Plano(Vector3 d) => Mathf.Sqrt(d.x * d.x + d.z * d.z);
    }
}
