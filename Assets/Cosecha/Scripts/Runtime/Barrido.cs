// Cosecha · cosechar de a muchas (línea chacra, 25/12/26, tanda 2). Funciones puras: las usa Game y tienen tests.
// Con los corrales grandes, los escalones de arriba cortan de a decenas. Para que eso no sean cientos de
// cogollos sueltos por corte, cuando el corte es grande cada planta larga menos objetos y cada uno lleva varios
// cogollos (en el tanque entran todos: no se pierde nada).
using UnityEngine;

namespace Cosecha
{
    public static class Barrido
    {
        public const int PorCorte = 96;        // cogollos sueltos nuevos por corte, como mucho
        public const int Tope = 300;           // con más que esto volando, cada planta larga uno solo
        public const int Aviso = 4;            // desde cuántas plantas de un corte aparece el «+N» flotando
        public const float EntreTragos = 0.03f;   // el sonido de tragar, como mucho uno cada tanto
        public const int HojasHasta = 8;          // un corte de más plantas que esto larga la mitad de hojas por planta
        public const int AnillosConTexto = 5;     // anillos de rebrote que muestran los segundos (los más cercanos); el resto, solo el anillo

        // Cuántos objetos larga una planta que da 'cogollos', en un corte de 'plantas', con 'sueltos' ya en el aire.
        public static int Bultos(int cogollos, int plantas, int sueltos)
        {
            if (cogollos <= 0) return 0;
            int lugar = Mathf.Min(PorCorte, Tope - sueltos);
            return Mathf.Clamp(lugar / Mathf.Max(1, plantas), 1, cogollos);
        }

        // Cuántos cogollos lleva el bulto i (0..bultos-1): parejo, los primeros con el resto.
        public static int Parte(int cogollos, int bultos, int i)
        {
            if (bultos <= 0 || i < 0 || i >= bultos) return 0;
            return cogollos / bultos + (i < cogollos % bultos ? 1 : 0);
        }

        // El primer slot que cubre el bulto i (para saber de dónde sale y qué cogollos con moho lleva).
        public static int Desde(int cogollos, int bultos, int i)
        {
            int d = 0;
            for (int k = 0; k < i; k++) d += Parte(cogollos, bultos, k);
            return d;
        }

        public static bool Avisa(int plantas) => plantas >= Aviso;

        // ---------- corral barrido (tanda «referencia», 25/12) ----------
        // Dejar un corral entero sin una planta madura, de una pasada, tiene premio: cuando rebrota, algunas plantas salen
        // doradas seguro. Es la recompensa por limpiar el campo completo en vez de picar acá y allá. PROVISORIO: el
        // simulador no lo cuenta (son, como mucho, 2 cogollos dorados cada 64 plantas).
        public const int MinimoLimpio = 64;       // con menos plantas que esto el corral no cuenta (un corral recién abierto tiene justo 64)
        public const float ParteLimpio = 0.5f;    // de las plantas del corral, cuántas tuviste que cortar vos (el resto, la cuadrilla)
        public const int PlantasPorDorada = 32;   // una dorada segura por cada tantas plantas del corral

        // La racha de un corral dura lo que tarda en rebrotar: pasado eso, lo primero que cortaste ya volvió a crecer.
        public static bool SigueRacha(float segundos, float rebrote) => segundos >= 0 && segundos <= rebrote;

        // Lo que dura la racha: el rebrote de la planta más rápida del corral (regada o con aspersor rebrota antes).
        // Con el rebrote sin regar, una planta mojada volvía a crecer dentro de la racha y se contaba dos veces.
        public static float Ventana(float rebrote, float velocidad) => rebrote / Mathf.Max(1f, velocidad);

        // racha: plantas del corral que cortaste en la racha; maduras: las que quedan listas después del corte.
        public static bool Limpio(int racha, int plantas, int maduras) =>
            plantas >= MinimoLimpio && maduras == 0 && racha >= Mathf.CeilToInt(plantas * ParteLimpio);

        public static int Doradas(int plantas) => Mathf.Max(0, plantas) / PlantasPorDorada;

        // ---------- tierra curtida (vuelta 2, 25/12): el premio que queda ----------
        // Cada corral barrido suma en ese corral. Al pasar cada umbral la tierra queda curtida un nivel más y los cogollos
        // de ese corral valen un poco más, para siempre (se guarda en la partida: GameState.barridos).
        // PROVISORIO: el nombre y los números. Son los mismos que usa sim/economia.py (CURTIDO_UMBRAL, CURTIDO_PASO).
        public static readonly int[] CurtidoUmbral = { 4, 10, 20, 35, 55 };   // corrales barridos para llegar a cada nivel
        public const float CurtidoPaso = 0.04f;                               // +4 % de valor por nivel: el tope es +20 %
        public static int CurtidoMax => CurtidoUmbral.Length;
        public static int BarridosTope => CurtidoUmbral[CurtidoUmbral.Length - 1];

        public static int CurtidoNivel(int barridos) { int n = 0; foreach (int u in CurtidoUmbral) if (barridos >= u) n++; return n; }
        public static float CurtidoMult(int nivel) => 1f + CurtidoPaso * Mathf.Clamp(nivel, 0, CurtidoMax);
        // Cuántos barridos le faltan para el nivel que sigue (0 = ya está en el tope).
        public static int CurtidoFalta(int barridos) { foreach (int u in CurtidoUmbral) if (barridos < u) return u - barridos; return 0; }

        public static int BarridosDe(GameState s, int corral) =>
            s != null && s.barridos != null && corral >= 0 && corral < s.barridos.Length ? s.barridos[corral] : 0;
        public static int CurtidoNivel(GameState s, int corral) => CurtidoNivel(BarridosDe(s, corral));
        public static float CurtidoMult(GameState s, int corral) => CurtidoMult(CurtidoNivel(s, corral));

        // Suma un barrido al corral (no pasa del último umbral). Devuelve true si con ese subió de nivel.
        public static bool SumarBarrido(GameState s, int corral)
        {
            if (s == null || s.barridos == null || corral < 0 || corral >= s.barridos.Length) return false;
            int antes = CurtidoNivel(s.barridos[corral]);
            s.barridos[corral] = Mathf.Min(BarridosTope, s.barridos[corral] + 1);
            return CurtidoNivel(s.barridos[corral]) > antes;
        }

        // Deja el corral en ese nivel (panel de admin). Devuelve true si cambió algo.
        public static bool CurtirA(GameState s, int corral, int nivel)
        {
            if (s == null || s.barridos == null || corral < 0 || corral >= s.barridos.Length) return false;
            nivel = Mathf.Clamp(nivel, 0, CurtidoMax);
            int quiero = nivel == 0 ? 0 : CurtidoUmbral[nivel - 1];
            if (s.barridos[corral] == quiero) return false;
            s.barridos[corral] = quiero; return true;
        }

        public static string CurtidoPorciento(int nivel) => Economy.Num((CurtidoMult(nivel) - 1f) * 100f, 0) + " %";
        // El aviso cuando un corral sube de nivel.
        public static string CurtidoAviso(int corral, int nivel) =>
            $"La tierra de {Razas.Nombres[Mathf.Clamp(corral, 0, Razas.Count - 1)]} quedó curtida, nivel {nivel} de {CurtidoMax}: sus cogollos valen {CurtidoPorciento(nivel)} más.";
        // Una línea para mostrar en el cartel del corral o en el panel (la interfaz es de la línea hud).
        public static string CurtidoTexto(GameState s, int corral)
        {
            int b = BarridosDe(s, corral), n = CurtidoNivel(b), falta = CurtidoFalta(b);
            string hoy = n == 0 ? "Tierra sin curtir" : $"Tierra curtida {n} de {CurtidoMax}: +{CurtidoPorciento(n)} de valor";
            return falta == 0 ? hoy + "." : $"{hoy}. {(falta == 1 ? "Falta 1 barrido" : $"Faltan {falta} barridos")} para el nivel que sigue.";
        }

        // ---------- cuántas plantas listas tiene cada corral (para el contador de la línea hud) ----------
        // Llena 'maduras' y 'plantas' (uno por corral) con las plantas de arriba; las de las macetas no cuentan.
        public static void Contar(System.Collections.Generic.IReadOnlyList<Plant> plantas, int[] maduras, int[] total)
        {
            System.Array.Clear(maduras, 0, maduras.Length); System.Array.Clear(total, 0, total.Length);
            if (plantas == null) return;
            for (int i = 0; i < plantas.Count; i++)
            {
                var p = plantas[i];
                if (p == null || p.maceta >= 0 || p.raza < 0 || p.raza >= maduras.Length) continue;
                total[p.raza]++;
                if (p.g >= 1f) maduras[p.raza]++;
            }
        }

        // El número con el que brota una planta (Economy.Brote): la premiada cae justo arriba de la chance del
        // multicolor, así que sale dorada; las demás, con el azar de siempre.
        public static float Suerte(bool premio, float azar, float chanceArco) => premio ? chanceArco : azar;

        // El bulto de varios cogollos se ve un poco más grande que uno solo (sin pasarse: sigue siendo un cogollo).
        public const float EscalaMax = 1.7f;
        public static float Escala(int cogollos) => cogollos <= 1 ? 1f : Mathf.Min(EscalaMax, 1f + 0.22f * Mathf.Log(cogollos, 2f));
    }

    // La cuenta de la racha de cada corral: cuántas plantas cortaste vos desde que arrancó y cuándo arrancó. Estado puro
    // (el reloj viene de afuera): lo lleva Game.Chacra.cs y tiene tests.
    public sealed class Rachas
    {
        readonly int[] n; readonly float[] desde;
        public Rachas(int corrales) { n = new int[Mathf.Max(0, corrales)]; desde = new float[n.Length]; }
        public int De(int c) => c >= 0 && c < n.Length ? n[c] : 0;

        // Cortaste 'cortadas' plantas del corral c. Si la racha anterior ya venció, arranca una nueva.
        public void Corte(int c, int cortadas, float ahora, float ventana)
        {
            if (c < 0 || c >= n.Length || cortadas <= 0) return;
            if (n[c] == 0 || !Barrido.SigueRacha(ahora - desde[c], ventana)) { n[c] = 0; desde[c] = ahora; }
            n[c] += cortadas;
        }

        // Después de un corte en el corral c, tuyo o de un empleado: ¿quedó barrido? Si quedó, la racha vuelve a cero.
        public bool Cierra(int c, int plantas, int maduras, float ahora, float ventana)
        {
            if (De(c) == 0) return false;
            if (!Barrido.SigueRacha(ahora - desde[c], ventana)) { n[c] = 0; return false; }
            if (!Barrido.Limpio(n[c], plantas, maduras)) return false;
            n[c] = 0;
            return true;
        }
    }
}
