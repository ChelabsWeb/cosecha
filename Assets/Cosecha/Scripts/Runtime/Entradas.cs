// La entrada de cada corral (26/12, pedido del usuario: «los carteles, las entradas y eso se podrían mejorar»): qué dice
// el pizarrón y para dónde gira cada hoja del portón. Funciones puras: las usan la vista, el editor y los tests.
// Los modelos salen de cosecha-assets/blender/entradas.py; las medidas del hueco están en Corrales.cs.
using UnityEngine;

namespace Cosecha
{
    public static class Entradas
    {
        public const int Hojas = 2;                 // por corral: la del lado del fondo (0) y la del lado del club (1)
        public const float Metida = 0.34f;          // el portón va detrás de los pilares: así al abrir no los atraviesa
        public const float Abierta = 172f;          // grados: cada hoja queda casi pegada a la valla, del lado de adentro
        public const float LargoHoja = Corrales.Hueco / 2 - 0.04f;

        // Lo que dice el pizarrón, en dos renglones: uno chico arriba y el dato grande abajo.
        public static (string arriba, string dato) Pizarra(GameState s, int c)
        {
            int n = s.Plantas(c);
            if (n >= Economy.PlantasMax) return ("Corral lleno", n + " plantas");
            if (n > 0) return ("Plantas", $"{n} de {Economy.PlantasMax}");
            if (Economy.OfertaCartel(s, c) != null) return ("Se abre con", Economy.Money(Economy.Desbloqueo[c]));
            return ("Primero abrí", c > 0 ? Razas.Nombres[c - 1] : "");
        }

        // De qué lado de la entrada está la bisagra: 1 hacia el fondo (+z), -1 hacia el club.
        public static int Lado(int hoja) => hoja == 0 ? 1 : -1;

        // El pivote de la hoja, en planta.
        public static Vector2 Bisagra(int c, int hoja) =>
            Corrales.Tranquera(c) + new Vector2(-Metida * Corrales.HaciaCamino(c), Lado(hoja) * Corrales.Hueco / 2);

        // El giro del pivote (grados en Y) para una apertura dada. Cerrada, la hoja va de la bisagra al medio de la entrada;
        // las dos abren hacia adentro del corral.
        public static float Giro(int c, int hoja, float apertura) => Lado(hoja) * Corrales.HaciaCamino(c) * apertura;

        // Un cuadro del portón: arranca rápido y frena al llegar. Con la tarjeta de raza nueva abierta espera: si no, se
        // abriría detrás de la tarjeta y el jugador no lo vería.
        public static float Mover(float ang, float objetivo, float dt, bool espera)
        {
            if (espera || Mathf.Abs(ang - objetivo) < 0.05f) return ang;
            return Mathf.MoveTowards(ang, objetivo, dt * Mathf.Lerp(40, 260, Mathf.Clamp01(Mathf.Abs(objetivo - ang) / 60f)));
        }

        // La punta de la hoja en planta, para una apertura dada.
        public static Vector2 Punta(int c, int hoja, float apertura)
        {
            var d = Quaternion.Euler(0, Giro(c, hoja, apertura), 0) * new Vector3(0, 0, -Lado(hoja));
            return Bisagra(c, hoja) + new Vector2(d.x, d.z) * LargoHoja;
        }
    }
}
