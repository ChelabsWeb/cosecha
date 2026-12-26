// Las razas de cogollo: las 6 de la chacra (aprobadas el 10/12/26) y las 6 de la cueva (enjambre, 25/12; índices 6 a 11
// del contrato de SWARM.md), que solo crecen en las macetas de abajo. Los colores salen de cosecha-assets/export/razas.json
// y razas_cueva.json (el máximo de cada rampa: el vertex color del FBX solo oscurece).
//
// Count sigue valiendo 6: es la cantidad de corrales, y media chacra lo usa así (GameState.plantas, la cuadrilla, los
// aspersores, el caño). Lo que tiene que andar con las doce (el tanque, los cogollos sueltos, la venta, fumar) usa Total.
using UnityEngine;

namespace Cosecha
{
    public static class Razas
    {
        public const int Count = 6;                  // las de la chacra, una por corral (índices 0 a 5)
        public const int Cueva = 6;                  // las de la cueva
        public const int PrimeraCueva = Count;       // índice de la primera raza de cueva
        public const int Total = Count + Cueva;

        public static readonly string[] Keys =
        {
            "zorrino", "gasolina", "mandarina", "frutilla", "abuelo", "mono",
            "murcielago", "chicle", "menta", "lava", "neon", "petroleo",
        };
        public static readonly string[] Nombres =
        {
            "Zorrino Default", "Dame Más Gasolina", "Mandarina Tóxica", "Cof Cof Frutilla", "Abuelo Sigma", "Mono con Navaja",
            "Murciélago Insomne", "Chicle de Sótano", "Menta Glacial", "Lava Lámpara", "Neón de Kiosco", "Oro Negro",
        };
        // cuerpo, pelitos, escarcha (hex). Oro Negro: el cuerpo es el del modelo (razas_cueva.json), un punto más claro
        // que el del contrato (#2a2e48) para que no se pierda en lo oscuro de la cueva.
        public static readonly string[] Cuerpo =
        {
            "#9fd05a", "#b4e4c6", "#ffb04a", "#ff8484", "#9c6cd2", "#e4eedc",
            "#6a4cc0", "#ff8ec8", "#62e0cc", "#ff5a36", "#b8ff3a", "#32375c",
        };
        public static readonly string[] Pelitos =
        {
            "#f08a2c", "#d8652a", "#d6ff4a", "#ffe596", "#ffc0a0", "#c98a4a",
            "#ff5ad0", "#5ad8ff", "#f4ffff", "#ffd84a", "#ff3aa8", "#ffcc3d",
        };
        public static readonly string[] Escarcha =
        {
            "#eef8d6", "#ffd0f0", "#f2ff9a", "#b4e684", "#f2ecff", "#ffffff",
            "#d8ccff", "#fff0fa", "#c8fff4", "#ffc8a0", "#f0ffc0", "#ffe9a0",
        };
        // color del relleno del tanque: el tono medio del cuerpo (el claro satura). De las de cueva, los que sugirió arte
        // (25/12): Lava Lámpara corrida al naranja para que no se confunda con Cof Cof Frutilla, y Oro Negro con el oro
        // de sus pelitos, porque el cuerpo es casi negro.
        public static readonly string[] Tanque =
        {
            "#8cc650", "#78bc9e", "#e0962e", "#e64c5c", "#8058b8", "#6a9a5a",
            "#553aa4", "#f47eb8", "#48c8b6", "#f26a1c", "#a0ee2c", "#ffcc3d",
        };

        public static bool EsDeCueva(int i) => i >= PrimeraCueva && i < Total;

        // El pegue de cada raza de cueva (lo que se ve y se oye al fumarla) es el de la raza de la chacra que le toca
        // en orden: Murciélago el de Zorrino, Chicle el de Gasolina, y así. La nota de cata sí es propia (Fumar.Pegues).
        public static int Efecto(int i) => i < 0 ? -1 : i < Count ? i : (i - Count) % Count;

        static Color[] tanque;
        public static Color TanqueColor(int i)
        {
            if (tanque == null) { tanque = new Color[Total]; for (int k = 0; k < Total; k++) tanque[k] = Hex(Tanque[k]); }
            return tanque[Mathf.Clamp(i, 0, Total - 1)];
        }

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
    }
}
