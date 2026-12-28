// Darles de fumar a los empleados (28/12, pedido del usuario: «clave que les puedas dar de fumar a los empleados»).
// Con el porro en la mano, al lado de un empleado, E: se lo pasás. Deja lo que hace, viene, lo agarra, pita, larga el humo y te
// lo devuelve; si era la última pitada se lo queda y tira él la colilla. El tiempo del pase corre en Fumada (Fumar.cs).
// Le pega según la raza y le cambia el trabajo por un rato. La segunda seguida pega más; la tercera lo sienta pálido.
// Lógica pura, sin escena: la prueba ConviteTests. PROVISORIO: los números y los textos.
using UnityEngine;

namespace Cosecha
{
    public static class Convite
    {
        public const float Alcance = 3.4f, Angulo = 32f;    // a qué distancia y a cuántos grados de la mira se lo podés ofrecer
        public const float Mano = 1.1f;                     // a cuánto se para para agarrarlo
        public const float Paciencia = 5f;                  // si en este tiempo no llegó a agarrarlo, te lo quedás
        public const float SeQueda = 2.5f;                  // lo que se queda con vos después de pitar
        public const float SeVa = 4.5f;                     // si te alejás más que esto mientras lo tiene, no te lo devuelve
        public const float Dura = 90f, DuraDos = 120f;      // el pegue con una pitada y con dos
        public const float Palida = 16f;                    // sentado, blanco como un papel
        public const float Contagia = 9f;                   // hasta dónde contagia el que baila
        public const float ContagioCorte = 1.3f;            // y cuánto más rápido cortan los contagiados
        public const float TosDura = 1.1f, TosCada = 8f;

        // Qué le hace cada raza de arriba (las de cueva, por Razas.Efecto).
        public readonly struct Efecto
        {
            public readonly float Paso, Corte, Paga, Manojo, Erra;      // multiplicadores: 1 = como siempre
            public readonly string Nota;                                // qué cambia, para la ficha y el aviso
            public Efecto(float paso, float corte, float paga, float manojo, float erra, string nota)
            { Paso = paso; Corte = corte; Paga = paga; Manojo = manojo; Erra = erra; Nota = nota; }
        }
        public static readonly Efecto Nada = new Efecto(1, 1, 1, 1, 1, "");
        public static readonly Efecto[] Efectos =
        {
            new Efecto(1.15f, 1.3f, 1f, 1f, 1f, "Trabaja contento: camina y corta un poco más rápido."),
            new Efecto(1.6f, 1.8f, 1f, 1f, 2.5f, "Va a mil: camina y corta rapidísimo, pero emboca menos."),
            new Efecto(1f, 1f, 1.4f, 1f, 1f, "Ve de colores y elige los mejores cogollos: su carga paga más."),
            new Efecto(1f, 1f, 1f, 2f, 1f, "Tose tan fuerte que sacude las plantas: corta el doble por parada, pero frena a toser."),
            new Efecto(0.8f, 1f, 1.7f, 1f, 0f, "Trabaja a la antigua: camina más lento, no erra una y su carga paga mucho más."),
            new Efecto(1f, 1.3f, 1f, 1f, 1f, "Baila y contagia: él y los que tiene cerca cortan más rápido."),
        };

        // Con la segunda, lo que cambia cambia la mitad más (para bien y para mal).
        static float Mas(float x, int nivel) => nivel < 2 ? x : Mathf.Max(0, 1 + (x - 1) * 1.5f);

        public static Efecto De(int raza, int nivel)
        {
            int e = Razas.Efecto(raza);
            if (e < 0 || nivel <= 0) return Nada;
            var f = Efectos[e];
            return new Efecto(Mas(f.Paso, nivel), Mas(f.Corte, nivel), Mas(f.Paga, nivel), Mas(f.Manojo, nivel), Mas(f.Erra, nivel), f.Nota);
        }

        // Al que se le puede pasar: el más centrado en la mira de los que están al alcance. dist y grados, por candidato.
        public static bool AlAlcance(Vector3 ojos, Vector3 mira, Vector3 pie, out float cuanto)
        {
            cuanto = 0;
            Vector3 d = pie - ojos; d.y = 0; mira.y = 0;
            float m = d.magnitude;
            if (m > Alcance || mira.sqrMagnitude < 1e-6f) return false;
            // pegado, el ángulo no dice nada: alcanza con que esté adelante
            float a = m < 0.05f ? 0 : Vector3.Angle(mira, d);
            if (a > Mathf.Lerp(75f, Angulo, Mathf.Clamp01((m - 0.8f) / 1.2f))) return false;
            cuanto = 1f / (1f + m + a / 20f);
            return true;
        }

        // La indicación al lado de la E.
        public static string Prompt(string nombre, int nivel, int quedan) =>
            nivel >= 2 ? $"Pasárselo a {nombre} · una más y se sienta" : quedan == 1 ? $"Darle la última a {nombre}" : $"Pasárselo a {nombre}";
        public static string Pego(string nombre, int raza, int nivel) =>
            nivel >= 2 ? $"{nombre} va con doble pegue. Una más y se sienta." : $"{nombre} · {Fumar.Pegues[raza].Nombre}. {De(raza, nivel).Nota}";
        public static string PonePalido(string nombre) => $"{nombre} se puso pálido: se sienta un rato.";
        public const string Pista = "Acercate a un empleado y pasáselo con E: le cambia el trabajo por un rato.";
        public const string SinFumar = "No fumó. Armate uno con G y pasáselo de cerca con E.";
        public const string SeSento = "Pálido: se sienta hasta que se le pase.";
    }

    // Lo que tiene encima un empleado.
    public sealed class Colocon
    {
        public int raza { get; private set; } = -1;
        public int nivel { get; private set; }                 // 0 = nada, 1 y 2 = pitadas encima
        public float queda { get; private set; }
        public float palida { get; private set; }              // lo que le queda sentado
        float edad;

        public bool Colocado => nivel > 0;
        public bool Palido => palida > 0;
        public int Efecto => Colocado ? Razas.Efecto(raza) : -1;
        public Convite.Efecto Trabajo => Convite.De(raza, nivel);
        // Cuánto se le nota: 0..1, sube y baja suave. Pálido se le nota del todo.
        public float Cuanto => Palido ? 1 : Colocado ? Fumar.Intensidad(edad, queda) * (nivel >= 2 ? 1f : 0.7f) : 0;

        // Pitó. Devuelve si fue la que lo sentó.
        public bool Pitar(int r)
        {
            if (Palido) return false;
            if (nivel >= 2) { nivel = 0; queda = 0; raza = r; palida = Convite.Palida; return true; }
            if (nivel == 0 || raza != r) edad = 0;
            nivel++; raza = r; queda = nivel >= 2 ? Convite.DuraDos : Convite.Dura;
            return false;
        }

        public void Tick(float dt)
        {
            palida = Mathf.Max(0, palida - dt);
            if (!Colocado) return;
            edad += dt; queda = Mathf.Max(0, queda - dt);
            if (queda <= 0) { nivel = 0; raza = -1; }
        }

        public void Cortar() { nivel = 0; queda = 0; raza = -1; palida = 0; }

        // El renglón de la ficha.
        public string Texto => Palido ? Convite.SeSento : !Colocado ? Convite.SinFumar : Convite.Efectos[Efecto].Nota;
        public string Titulo => Palido ? "Pálido" : !Colocado ? "Pegue" : $"{Fumar.Pegues[raza].Nombre} · {Mathf.CeilToInt(queda)} s";
    }
}
