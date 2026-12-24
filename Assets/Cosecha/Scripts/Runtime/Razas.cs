// Las 6 razas de cogollo (aprobadas el 10/12/26). Los colores salen de cosecha-assets/export/razas.json
// (el máximo de cada rampa: el vertex color del FBX solo oscurece).
using UnityEngine;

namespace Cosecha
{
    public static class Razas
    {
        public const int Count = 6;
        public static readonly string[] Keys = { "zorrino", "gasolina", "mandarina", "frutilla", "abuelo", "mono" };
        public static readonly string[] Nombres = { "Zorrino Default", "Dame Más Gasolina", "Mandarina Tóxica", "Cof Cof Frutilla", "Abuelo Sigma", "Mono con Navaja" };
        // cuerpo, pelitos, escarcha (hex)
        public static readonly string[] Cuerpo = { "#9fd05a", "#b4e4c6", "#ffb04a", "#ff8484", "#9c6cd2", "#e4eedc" };
        public static readonly string[] Pelitos = { "#f08a2c", "#d8652a", "#d6ff4a", "#ffe596", "#ffc0a0", "#c98a4a" };
        public static readonly string[] Escarcha = { "#eef8d6", "#ffd0f0", "#f2ff9a", "#b4e684", "#f2ecff", "#ffffff" };
        // color del relleno del tanque: el tono medio del cuerpo (el claro satura)
        public static readonly string[] Tanque = { "#8cc650", "#78bc9e", "#e0962e", "#e64c5c", "#8058b8", "#6a9a5a" };

        static Color[] tanque;
        public static Color TanqueColor(int i)
        {
            if (tanque == null) { tanque = new Color[Count]; for (int k = 0; k < Count; k++) tanque[k] = Hex(Tanque[k]); }
            return tanque[Mathf.Clamp(i, 0, Count - 1)];
        }

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
    }
}
