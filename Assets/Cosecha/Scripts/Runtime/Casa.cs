// La casa del Gordo (ROADMAP §8.10 y §8.22): una sala cerrada abajo del campo, con la mesa del brujo y la de blackjack. Se entra por la puerta
// del club con un fundido a negro y un teletransporte; adentro, la puerta de salida devuelve al campo.
// La sala la arma SceneBuilder.BuildCasa con Casa.fbx (casa.py) y la mueve CasaVista. Acá, solo cuentas puras.
using UnityEngine;

namespace Cosecha
{
    // Los tres que atienden (23/12, pedido del usuario: en la casa hay dos personas, una por mesa): el Gordo en el
    // mostrador del club, su primo disfrazado de brujo en la mesa de los dados y el Gordo de crupier en el blackjack.
    public enum Puesto { Mostrador, Brujo, Crupier }

    public static class Casa
    {
        // Abajo del centro del campo: adentro del círculo de juego (el jugador nunca queda afuera del límite)
        // y lejos de todo lo que mira la distancia en el plano, porque mientras estás adentro nada de afuera responde.
        public static readonly Vector3 Origen = new Vector3(0, -40f, 2f);
        public const float AlcancePuerta = 1.8f;    // del frente de la puerta del club
        public const float AlcanceSalida = 1.5f;    // adentro, de la puerta de salida
        public const float AlcanceSilla = 1.2f;     // de la banqueta frente al brujo
        public const float Fundido = 0.32f;         // segundos hasta el negro (y otros tantos de vuelta)
        public const float OjoSentado = 1.18f;      // altura de los ojos sentado en la banqueta

        // Abre con la timba: cuando el Gordo te invita (y no la apagaste en las opciones).
        public static bool Abierta(GameState s) => Timba.Abierta(s);

        // Al alcance de la puerta y del lado de afuera (no a través de la pared).
        public static bool FrenteAPuerta(Vector3 jugador, Vector3 puerta, Vector3 afuera, float alcance = AlcancePuerta)
        {
            Vector3 d = jugador - puerta; d.y = 0;
            return d.magnitude < alcance && Vector3.Dot(d, new Vector3(afuera.x, 0, afuera.z)) > -0.05f;
        }

        public static bool Cerca(Vector3 a, Vector3 b, float r) { a.y = b.y = 0; return (a - b).sqrMagnitude < r * r; }

        // ---------- quién atiende y quién habla ----------
        // Los dados son del primo y el blackjack, del Gordo (lo dice el paño: «El Gordo pide con 16…»).
        public static Puesto Atiende(bool blackjack) => blackjack ? Puesto.Crupier : Puesto.Brujo;

        // El nombre que lleva el globo. El del primo es provisorio: la historia la escribe el usuario.
        public static string Nombre(Puesto p) => p == Puesto.Brujo ? "El primo" : "Gordo";

        public const float MargenLado = 0.4f;       // metros de más que hay que caminar para cambiar de lado

        // De qué lado de la sala estás: del blackjack si el crupier te queda más cerca que el brujo. En el medio te
        // quedás con el lado en el que venías, así la frase del que te hablaba no se corta al cruzar el arco.
        public static bool LadoBJ(bool antes, Vector3 jugador, Vector3 brujo, Vector3 crupier, float margen = MargenLado)
        {
            jugador.y = brujo.y = crupier.y = 0;
            float d = (jugador - brujo).magnitude - (jugador - crupier).magnitude;   // > 0: más cerca del crupier
            return antes ? d > -margen : d > margen;
        }

        // Hay un solo globo: afuera habla el del mostrador (en la cueva, nadie) y adentro, el del lado en el que estás.
        public static bool Habla(Puesto p, bool enCasa, bool abajo, bool ladoBJ) =>
            p == Puesto.Mostrador ? !abajo : enCasa && (p == Puesto.Crupier) == ladoBJ;

        // La salida pide que mires la puerta: la banqueta queda cerca y al entrar le das la espalda.
        public const float MiraSalida = 60f;
        public static bool Mirando(Vector2 mira, Vector2 aObjetivo, float grados) => aObjetivo.sqrMagnitude < 0.01f || Vector2.Angle(mira, aObjetivo) <= grados;

        // El banco de la aspiradora queda pegado a la puerta: si los dos están al alcance gana el que estás mirando
        // (mira, aPuerta y aBanco van en el plano, desde el jugador).
        public static bool GanaPuerta(Vector2 mira, Vector2 aPuerta, Vector2 aBanco, bool bancoActivo)
            => !bancoActivo || Vector2.Angle(mira, aPuerta) <= Vector2.Angle(mira, aBanco);

        // Negro de 0 a 1 y de vuelta: t corre de 0 a 2·Fundido. El cambio de lugar va en la mitad, con todo negro.
        public static float Negro(float t)
        {
            if (t <= 0 || t >= 2 * Fundido) return 0;
            float u = t < Fundido ? t / Fundido : (2 * Fundido - t) / Fundido;
            return u * u * (3 - 2 * u);
        }

        // La vista de arriba de la bandeja (ROADMAP §8.24): la cámara sube mientras ruedan los dados y se queda un
        // momento con el resultado. Alto sobre el paño, cuánto se corre hacia vos y cuánto más acá del centro mira
        // (así la bandeja queda arriba del panel de apuestas).
        public const float ArribaAlto = 0.5f, ArribaAtras = 0.12f, ArribaFoco = 0.075f;
        public const float MiraResultado = 1.6f;    // segundos que la cámara se queda arriba con los dados ya quietos
        public static bool DesdeArriba(bool sentado, bool fija, bool rodando, float mira) => sentado && (fija || rodando || mira > 0);

        // De los dos dados del jugador, cuál no cuenta (0: el primero, 1: el segundo, -1: ninguno).
        public static int Descartado(Modo m, int a, int b)
        {
            if (Brujo.Dados(m) < 2) return -1;
            int tuyo = Brujo.Tuyo(m, a, b);
            return tuyo == a ? 1 : 0;
        }
    }
}
