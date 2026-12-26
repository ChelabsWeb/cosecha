// Cosecha · llamar a la cuadrilla (línea chacra, vuelta 2, 25/12/26). Con C los empleados dejan su zona y vienen al corral
// donde estás, por un rato; después vuelven a lo suyo y hay que esperar para llamarlos de nuevo. Funciones puras: las usa
// Game.Chacra.cs y tienen tests. PROVISORIO: los tiempos y los textos.
using UnityEngine;

namespace Cosecha
{
    public static class Llamado
    {
        public const float Dura = 45f;      // segundos que la cuadrilla se queda en tu corral
        public const float Espera = 90f;    // desde que se van hasta que los podés llamar de nuevo
        public const float Cerca = 2.5f;    // metros alrededor de la valla que todavía cuentan como «en el corral»

        public enum Res { Ok, SinCuadrilla, YaEstan, Esperando, FueraDeCorral }

        // La zona de un empleado mientras dura el llamado: solo el corral al que lo llamaste. Sin llamado, la suya.
        public static int Zona(int propia, int corral, float queda) =>
            queda > 0 && corral >= 0 && corral < Razas.Count ? 1 << corral : propia;

        // El corral abierto donde estás parado (o pegado a su valla); -1 si no estás en ninguno.
        public static int CorralDe(Vector2 pos, GameState s)
        {
            int mejor = -1; float cerca = float.MaxValue;
            for (int c = 0; c < Razas.Count; c++)
            {
                if (s == null || s.Plantas(c) <= 0) continue;
                var r = Corrales.Valla(c);
                float dx = Mathf.Max(r.xMin - pos.x, pos.x - r.xMax, 0), dz = Mathf.Max(r.yMin - pos.y, pos.y - r.yMax, 0);
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d <= Cerca && d < cerca) { cerca = d; mejor = c; }
            }
            return mejor;
        }

        public static Res Puede(int contratados, int corral, float queda, float espera) =>
            contratados <= 0 ? Res.SinCuadrilla : queda > 0 ? Res.YaEstan : espera > 0 ? Res.Esperando : corral < 0 ? Res.FueraDeCorral : Res.Ok;

        // Lo que se le dice al jugador (va por Toast).
        public static string Texto(Res r, int corral, float queda, float espera)
        {
            switch (r)
            {
                case Res.Ok: return $"Silbaste: la cuadrilla viene al {Nombre(corral)} por {Mathf.RoundToInt(Dura)} segundos.";
                case Res.SinCuadrilla: return "Silbás y no viene nadie: todavía no contrataste empleados.";
                case Res.YaEstan: return $"La cuadrilla ya está en el {Nombre(corral)}: le quedan {Mathf.CeilToInt(queda)} segundos.";
                case Res.Esperando: return $"Recién se fueron. Podés llamarlos de nuevo en {Mathf.CeilToInt(espera)} segundos.";
                default: return "Para llamar a la cuadrilla parate en un corral abierto.";
            }
        }
        public static string Nombre(int corral) => corral >= 0 && corral < Razas.Count ? "corral de " + Razas.Nombres[corral] : "corral";
        public const string Vuelven = "La cuadrilla vuelve a lo suyo.";
    }
}
