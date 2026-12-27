// Línea hud (25/12): la plata corta del HUD. Desde el millón, «$1,25 M», «$695,5 M», «$1.899 M»; por debajo, la cifra
// entera de siempre (Economy.Money). El mostrador y la venta siguen mostrando todos los dígitos: acá solo se abrevia
// lo que se lee de un vistazo mientras se juega (HUD_PASADA.md, H6).
// Siempre se redondea para abajo: el HUD nunca dice que tenés más de lo que tenés.
using System;
using System.Globalization;

namespace Cosecha
{
    public static class Cifras
    {
        public const float Millon = 1000000f;
        static readonly CultureInfo UY = new CultureInfo("es-UY");

        // Cuántos decimales lleva una cifra en millones: dos hasta 10 M, uno hasta 1.000 M, ninguno después.
        public static int Decimales(double millones) => millones < 10 ? 2 : millones < 1000 ? 1 : 0;

        // La plata para el HUD: entera hasta $999.999, en millones desde $1 M.
        public static string Hud(float v)
        {
            return v >= Millon ? "$" + EnMillones(v) : Economy.Money(Math.Max(0f, v));
        }

        // Una cuenta de cosas, con la misma regla y sin el signo: «642», «21.487», «1,25 M».
        public static string Cantidad(int n) => n >= Millon ? EnMillones(n) : Economy.Num(Math.Max(0, n), 0);

        static string EnMillones(double v)
        {
            double m = v / Millon;
            int dec = Decimales(m);
            double p = Math.Pow(10, dec);
            // la plata es un float: 1.899.000.000 llega como 1898,99999994 millones. El margen (una parte en diez
            // millones) lo corrige sin que se note en ninguna cifra que el float pueda distinguir.
            m = Math.Floor(m * p * (1 + 1e-7)) / p;
            return m.ToString(dec == 0 ? "#,0" : "#,0." + new string('#', dec), UY) + " M";
        }

        // Lo mismo para algo que se junta por segundo: «$2,4/s», «$1.235/s», «$1,25 M/s».
        public static string PorSegundo(float v) => v < Millon ? HudLogic.PorSegundo(v) : Hud(v) + "/s";
    }
}
