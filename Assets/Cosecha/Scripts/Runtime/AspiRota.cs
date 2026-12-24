// La aspiradora rota: está en un banco al costado del club y el Gordo te la arregla ahí mismo, con E (ROADMAP §8.6).
// Ya no figura en el mostrador. Sigue siendo el ToolItem "aspi" ($300, pide las tijeras). Funciones puras.
using UnityEngine;

namespace Cosecha
{
    public static class AspiRota
    {
        public const string Item = "aspi";
        public const float Alcance = 2.2f;                 // a cuántos metros del banco aparece el arreglo
        public const float LadoX = 4.7f, Z = -7.5f;        // el banco: delante del club, del lado opuesto a la tolva

        public static bool Rota(GameState s) => s == null || !s.Has(Item);

        // Al lado del banco y la aspiradora sigue rota.
        public static bool Cerca(GameState s, Vector3 jugador, Vector3 banco) => Rota(s) && Plano(jugador - banco) < Alcance;

        // Si también estás al alcance del mostrador, gana el que tengas más cerca.
        public static bool GanaAlMostrador(float aBanco, float aMostrador, float alcanceMostrador) =>
            aMostrador >= alcanceMostrador || aBanco < aMostrador;

        // El banco va del lado del club donde no está la tolva.
        public static Vector2 Lugar(float tolvaX) => new Vector2(tolvaX >= 0 ? -LadoX : LadoX, Z);

        static float Plano(Vector3 d) => Mathf.Sqrt(d.x * d.x + d.z * d.z);
    }
}
