// El acoplado del cuatriciclo (ROADMAP §9, tanda G4, 26/12). Funciones puras: las usan el juego, la vista, el HUD y los tests.
// Se compra en el taller cuando ya tenés el cuatri y queda enganchado atrás, siempre.
//  · Estacionado es una boca más: los empleados descargan ahí si les queda más cerca que un pistaccio, y vos también.
//  · Arriba del cuatri, cuando el tanque se llena pasa solo al acoplado y seguís aspirando.
//  · Se cobra recién al volcarlo en un pistaccio (el del club o el del camino), y paga Premio de más. En los caños no entra.
// Las cuentas están en ECONOMIA.md, al final (sim/economia.py).
using System;
using UnityEngine;

namespace Cosecha
{
    public static class Acoplado
    {
        public const string Item = "acoplado";
        // ---------- economía (PROVISORIO, sim/economia.py) ----------
        public const float Costo = 50000f;
        public const int Cap = 5000;               // cogollos
        public const float Premio = 1.2f;          // lo que llega en el acoplado paga esto

        public static bool Tiene(GameState s) => s != null && s.Has(Item) && s.Has(Vehiculos.Cuatri);
        public static string Desc => $"Va atrás del cuatri y lleva {Economy.Num(Cap, 0)}. Los empleados lo cargan donde lo dejes; volcado en un pistaccio paga {Porciento} más";
        static string Porciento => Mathf.RoundToInt((Premio - 1) * 100) + " %";

        // ---------- la carga ----------
        // Va en la partida: cuántos hay (S.acoN), lo que valen sin el premio (S.acoValor), cuántos de esos juntaste vos, por
        // raza (S.acoTuyos: son los que cuentan para el encargo del Gordo; el último lugar es para las razas de la cueva) y
        // la mejor raza que tiene adentro (S.acoRaza), que es la que se ve.
        public const int Lugares = Razas.Count + 1;
        public static int Carga(GameState s) => s == null ? 0 : s.acoN;
        public static int Lugar(GameState s) => Mathf.Max(0, Cap - Carga(s));
        public static bool Lleno(GameState s) => Carga(s) >= Cap;
        public static float Avance(GameState s) => Mathf.Clamp01(Carga(s) / (float)Cap);

        // Entran n cogollos que valen «valor» entre todos. Lo que ya venía volando entra aunque se pase un poco del tope.
        public static void Cargar(GameState s, int n, float valor, int raza, bool tuyo)
        {
            if (s == null || n <= 0) return;
            s.acoRaza = s.acoN > 0 ? Mathf.Max(s.acoRaza, raza) : raza;
            s.acoN += n; s.acoValor += Mathf.Max(0, valor);
            if (tuyo) s.acoTuyos[Casillero(raza)] += n;
        }
        static int Casillero(int raza) => raza >= 0 && raza < Razas.Count ? raza : Razas.Count;
        public static int Tuyos(GameState s) { int n = 0; foreach (int k in s.acoTuyos) n += k; return n; }

        // Un bulto que sale al volcar: o son todos tuyos o son todos de los empleados.
        public struct Bulto
        {
            public int n; public float valor;      // ya con el premio
            public bool tuyo; public int delEncargo;   // de los n, cuántos son de la raza que pide el Gordo
        }

        // De a cuántos sale: lo que dé tu venta por mayor, o más si no el volcado no termina nunca.
        public const int BultosMax = 24;
        public static int Tamano(int carga, int junta) => Mathf.Max(1, Mathf.Max(junta, Mathf.CeilToInt(carga / (float)BultosMax)));

        // Saca hasta n: primero lo tuyo (y de lo tuyo, lo del encargo), después lo de los empleados.
        public static Bulto Sacar(GameState s, int n, int razaEncargo)
        {
            var b = new Bulto();
            if (Carga(s) <= 0 || n <= 0) return b;
            int tuyos = Tuyos(s);
            b.tuyo = tuyos > 0; b.n = Mathf.Min(n, b.tuyo ? tuyos : s.acoN);
            if (b.tuyo)
            {
                int falta = b.n;
                if (razaEncargo >= 0 && razaEncargo < Razas.Count) { b.delEncargo = Mathf.Min(falta, s.acoTuyos[razaEncargo]); s.acoTuyos[razaEncargo] -= b.delEncargo; falta -= b.delEncargo; }
                for (int i = Lugares - 1; i >= 0 && falta > 0; i--) { int k = Mathf.Min(falta, s.acoTuyos[i]); s.acoTuyos[i] -= k; falta -= k; }
            }
            float v = b.n >= s.acoN ? s.acoValor : s.acoValor * (b.n / (float)s.acoN);
            s.acoN -= b.n; s.acoValor = s.acoN > 0 ? Mathf.Max(0, s.acoValor - v) : 0;
            b.valor = v * Premio;
            if (s.acoN <= 0) Vaciar(s);
            return b;
        }

        public static void Vaciar(GameState s) { s.acoN = 0; s.acoValor = 0; s.acoRaza = 0; Array.Clear(s.acoTuyos, 0, s.acoTuyos.Length); }

        // Una partida recién leída: las de antes no lo traen, y si algo no cierra se arregla.
        public static void AlDia(GameState s)
        {
            if (s.acoTuyos == null || s.acoTuyos.Length != Lugares) { var t = new int[Lugares]; if (s.acoTuyos != null) Array.Copy(s.acoTuyos, t, Mathf.Min(t.Length, s.acoTuyos.Length)); s.acoTuyos = t; }
            for (int i = 0; i < Lugares; i++) s.acoTuyos[i] = Mathf.Max(0, s.acoTuyos[i]);
            if (!Tiene(s) || s.acoN <= 0) { Vaciar(s); return; }
            s.acoRaza = Mathf.Max(0, s.acoRaza); s.acoValor = Mathf.Max(0, s.acoValor);
            if (Tuyos(s) > s.acoN) Array.Clear(s.acoTuyos, 0, Lugares);
        }

        // ---------- dónde se descarga ----------
        public const float BocaAlto = 1.2f;        // a qué altura entra lo que le tiran
        public const float Alcance = 7.5f;         // de la caja a la boca del pistaccio, para poder volcar
        public const float Soltarlo = 3f;          // si te vas esto más lejos, deja de volcar
        public const float DesdeAcoplado = 8f;     // y vos, a no más de esto del acoplado

        // ¿Al que está en «desde» le conviene el acoplado antes que el pistaccio más cercano?
        public static bool Conviene(GameState s, bool quieto, Vector3 desde, Vector3 acoplado, Vector3 pistaccio) =>
            Tiene(s) && quieto && !Lleno(s) && Plano(desde - acoplado) < Plano(desde - pistaccio);

        public static bool PuedeVolcar(GameState s, Vector3 jugador, Vector3 acoplado, Vector3 pistaccio) =>
            Tiene(s) && Carga(s) > 0 && Plano(acoplado - pistaccio) <= Alcance && Plano(jugador - acoplado) <= DesdeAcoplado;

        static float Plano(Vector3 d) => Mathf.Sqrt(d.x * d.x + d.z * d.z);

        // ---------- cómo sigue al cuatri ----------
        public const float Enganche = 0.98f;       // del centro del cuatri a la bocha, para atrás
        public const float Lanza = 1.55f;          // de la bocha al eje del acoplado
        public const float Quiebre = 55f;          // grados que dobla la lanza antes de que la caja toque al cuatri
        public const float Largo = 1.95f, Ancho = 1.68f, Alto = 1.1f, Atras = 0.09f;   // la caja, para el choque (Atras: cuánto queda el centro adelante del eje)

        public static Vector2 Bocha(Vector2 cuatri, float rumbo) => cuatri - Vehiculos.Rumbo(rumbo) * Enganche;
        public static Vector2 Eje(Vector2 bocha, float rumbo) => bocha - Vehiculos.Rumbo(rumbo) * Lanza;
        // Las ruedas no van de costado: el eje queda donde estaba y la lanza apunta a la bocha, sin pasarse del quiebre.
        public static float Seguir(Vector2 ejeAntes, Vector2 bocha, float rumboCuatri)
        {
            var d = bocha - ejeAntes;
            if (d.sqrMagnitude < 1e-6f) return rumboCuatri;
            float dif = Mathf.DeltaAngle(rumboCuatri * Mathf.Rad2Deg, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg);
            return Vuelta(rumboCuatri + Mathf.Clamp(dif, -Quiebre, Quiebre) * Mathf.Deg2Rad);
        }
        static float Vuelta(float r) => Mathf.Repeat(r + Mathf.PI, 2 * Mathf.PI) - Mathf.PI;

        // ---------- lo que se lee ----------
        public static string Cuenta(GameState s) => $"{Cifras.Cantidad(Carga(s))} de {Cifras.Cantidad(Cap)}";
        public const string Volcar = "Volcar el acoplado";
        public const string Tirale = "Tirale al acoplado";
        public static string Compra => "Acoplado. Va enganchado al cuatri: dejalo al lado de un corral y los empleados lo cargan. Después volcalo en un pistaccio.";
        public static string AvisoLleno => $"Acoplado lleno. Llevalo a un pistaccio: volcado paga {Porciento} más.";
        public static string AvisoVolcado(int n, float plata) => $"Volcaste {Economy.Num(n, 0)} cogollos: {Economy.Money(plata)}, con el {Porciento} de más.";
        public const string ConCarga = "El cuatri tiene el acoplado cargado: andá a buscarlo y volcalo.";
    }

    // El volcado: la caja sube, suelta un bulto cada tanto y vuelve a bajar. Quién mueve la plata es el juego.
    public sealed class Volcado
    {
        public const float Sube = 0.55f, Baja = 0.6f, Cada = 0.075f, Grados = 38f;
        public bool Activo { get; private set; }
        public int Tamano { get; private set; }    // cogollos por bulto
        public int Van { get; private set; }       // cogollos que ya salieron
        public float Plata { get; private set; }
        float a, cd; bool bajando;

        public void Arrancar(int tamano) { if (Activo && !bajando) return; Activo = true; bajando = false; Tamano = Mathf.Max(1, tamano); Van = 0; Plata = 0; cd = 0; }
        public void Cortar() { a = 0; Activo = bajando = false; }
        public bool Soltando => Activo && !bajando;

        // Avanza un cuadro. hay = queda carga y el pistaccio sigue a mano. Devuelve true si en este cuadro sale un bulto.
        public bool Tick(float dt, bool hay)
        {
            if (!Activo) return false;
            if (!hay) bajando = true;
            a = Mathf.MoveTowards(a, bajando ? 0 : 1, dt / (bajando ? Baja : Sube));
            if (bajando) { if (a <= 0) Activo = bajando = false; return false; }
            if (a < 0.7f) return false;
            cd -= dt;
            if (cd > 0) return false;
            cd = Mathf.Max(cd + Cada, 0);
            return true;
        }
        public void Salio(int n, float plata) { Van += n; Plata += plata; }

        public float Angulo => Grados * a * a * (3 - 2 * a);   // de la caja, en grados
    }
}
