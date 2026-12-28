// Fumar (ROADMAP punto 4): con papel y un cogollo del tanque te armás uno (G). La mano baja, vuelve con el
// porro y el encendedor lo prende. Queda en la mano: cada G es una pitada (sube a la boca, la brasa se aviva,
// baja y largás el humo o los anillos). Son tres pitadas; con la última, o con un clic, tirás la colilla.
// El pegue arranca con la primera pitada, cada pitada lo renueva y depende de la raza del cogollo.
// A vos no te da ventajas de juego: es cómico y visual (ver Pegue.cs). A los empleados sí les cambia el trabajo (Convite.cs).
// Lógica pura, sin escena: la prueban los tests de EditMode. Las curvas de la mano también viven acá.
using System;
using UnityEngine;

namespace Cosecha
{
    public sealed class Fumada
    {
        // Armado: baja la mano, vuelve con el porro, sube el encendedor y lo prende.
        public const float Saca = 0.28f, LlamaOn = 0.8f, Prende = 1.3f, LlamaOff = 1.5f, Armado = 2.0f;
        // Pitada: sube a la boca, chupa (la brasa se aviva), larga el humo y baja.
        public const float Sube = 0.38f, Chupa = 1.05f, Baja = 1.55f, PitadaFin = 1.85f;
        // Colilla: amague, la suelta y la mano vuelve con la herramienta.
        public const float Suelta = 0.22f, Vuelve = 0.62f;
        // Convidar (Convite.cs): estirás la mano y se la aguantás (el reloj para en Extiende) hasta que el empleado la tiene al
        // alcance; lo agarra, pita él, larga el humo y te lo devuelve. Con la última se lo queda.
        public const float Extiende = 0.35f, Toma = 0.6f, SubeEl = 1.05f, ChupaEl = 1.8f, BajaEl = 2.3f, TiendeEl = 3.1f, Devuelve = 3.3f, ConvidaFin = 3.75f;
        public const int Pitadas = 3;
        public const float EntreAnillos = 0.28f, LargoFinal = 0.55f;

        public enum Estado { Armando, Prendido, Pitando, Tirando, Terminada, Convidando }
        [Flags] public enum Evento { Nada = 0, Saca = 1, Llama = 2, Prende = 4, Inhala = 8, Pega = 16, Anillo = 32, Suelta = 64, Termina = 128,
            Pasa = 256, InhalaEl = 512, PegaEl = 1024, Vuelve = 2048, SeLoQueda = 4096 }

        public readonly int raza; public readonly bool primera;
        public Estado estado { get; private set; }
        public float t { get; private set; }          // segundos dentro del estado
        public int pitadas { get; private set; }      // pitadas que ya pegaron
        int anillos;

        public Fumada(int raza, bool primera) { this.raza = raza; this.primera = primera; }

        public bool Terminada => estado == Estado.Terminada;
        public bool EnLaMano => estado == Estado.Prendido;   // quieta, esperando la próxima pitada
        public int Quedan => Pitadas - pitadas;

        // La pitada n (1, 2, 3) hace toser: la primera de tu vida y todas las de Cof Cof Frutilla.
        public bool Tose(int n) => Razas.Efecto(raza) == 3 || (primera && n == 1);   // Cof Cof Frutilla y la que hereda su pegue

        public bool Pitar()
        {
            if (estado != Estado.Prendido || pitadas >= Pitadas) return false;
            estado = Estado.Pitando; t = 0; anillos = 0;
            return true;
        }

        public bool Tirar()
        {
            if (estado != Estado.Prendido) return false;
            estado = Estado.Tirando; t = 0;
            return true;
        }

        // Se lo ofrecés a un empleado. «alcanza»: ya lo tiene a mano (lo dice Peon); mientras no, seguís con el brazo estirado.
        public bool Convidar()
        {
            if (estado != Estado.Prendido || pitadas >= Pitadas) return false;
            estado = Estado.Convidando; t = 0; espera = 0; alcanza = false;
            return true;
        }
        public bool alcanza;
        public float espera { get; private set; }     // cuánto hace que está el brazo estirado
        public bool Ofreciendo => estado == Estado.Convidando && t < Toma;
        public bool LoTieneEl => estado == Estado.Convidando && t >= Toma && t < Devuelve;
        // Todavía no lo agarró: te lo quedás.
        public void Arrepentirse() { if (Ofreciendo) { estado = Estado.Prendido; t = 0; } }
        // Te fuiste mientras lo tenía: se lo fuma él. La mano vuelve con la herramienta.
        public Evento SeLoQuedo()
        {
            if (!LoTieneEl) return Evento.Nada;
            estado = Estado.Tirando; t = (Suelta + Vuelve) / 2;       // la mano está abajo y vacía: vuelve con lo que tenía
            return Evento.SeLoQueda;
        }

        public Evento Tick(float dt)
        {
            if (estado == Estado.Terminada || dt <= 0) return Evento.Nada;
            float t0 = t; t += dt;
            bool Cruza(float x) => t0 < x && t >= x;
            var e = Evento.Nada;
            switch (estado)
            {
                case Estado.Armando:
                    if (Cruza(Saca)) e |= Evento.Saca;
                    if (Cruza(LlamaOn)) e |= Evento.Llama;
                    if (Cruza(Prende)) e |= Evento.Prende;
                    if (t >= Armado) { estado = Estado.Prendido; t = 0; }
                    break;
                case Estado.Pitando:
                    if (Cruza(Sube)) e |= Evento.Inhala;
                    if (Cruza(Chupa)) { pitadas++; e |= Evento.Pega; }
                    if (pitadas > 0 && t >= Chupa && !Tose(pitadas) && anillos < 3 && t >= Chupa + 0.12f + anillos * EntreAnillos) { anillos++; e |= Evento.Anillo; }
                    if (t >= PitadaFin) { estado = pitadas >= Pitadas ? Estado.Tirando : Estado.Prendido; t = 0; }
                    break;
                case Estado.Convidando:
                    if (t0 <= Extiende && t >= Extiende && !alcanza) { t = Extiende; espera += dt; break; }
                    if (Cruza(Toma)) e |= Evento.Pasa;
                    if (Cruza(SubeEl)) e |= Evento.InhalaEl;
                    if (Cruza(ChupaEl)) { pitadas++; e |= Evento.PegaEl; }
                    if (t >= Devuelve && pitadas >= Pitadas) { t = TiendeEl; e |= SeLoQuedo(); break; }
                    if (Cruza(Devuelve)) e |= Evento.Vuelve;
                    if (t >= ConvidaFin) { estado = Estado.Prendido; t = 0; }
                    break;
                case Estado.Tirando:
                    if (Cruza(Suelta)) e |= Evento.Suelta;
                    if (t >= Vuelve) { estado = Estado.Terminada; e |= Evento.Termina; }
                    break;
            }
            return e;
        }

        // ───────── curvas para la mano y los efectos (0..1) ─────────
        static float S(float x) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(x));

        // La mano se va abajo, fuera de cuadro: para cambiar la herramienta por el porro y al revés.
        public float Oculta
        {
            get
            {
                if (estado == Estado.Armando) return t < Saca ? S(t / Saca) : 1 - S((t - Saca) / 0.32f);
                if (estado == Estado.Tirando && t >= Suelta)
                {
                    float m = (Suelta + Vuelve) / 2;
                    return t < m ? S((t - Suelta) / (m - Suelta)) : 1 - S((t - m) / (Vuelve - m));
                }
                // mientras pita el otro, la mano espera abajo; si le toca devolverlo, vuelve a subir vacía
                if (estado == Estado.Convidando && t > Toma + 0.12f)
                    return S((t - Toma - 0.12f) / 0.4f) * (pitadas >= Pitadas ? 1 : 1 - S((t - TiendeEl + 0.45f) / 0.4f));
                return 0;
            }
        }

        // Tu brazo estirado hacia el empleado: para dárselo y para que te lo devuelva.
        public float Ofrece => estado != Estado.Convidando ? 0
            : t < BajaEl ? S(t / Extiende) * (1 - S((t - Toma - 0.1f) / 0.3f)) : pitadas >= Pitadas ? 0 : S((t - TiendeEl + 0.45f) / 0.4f) * (1 - S((t - Devuelve - 0.08f) / (ConvidaFin - Devuelve - 0.08f)));
        // La mano del empleado: estirada hacia la tuya y en la boca.
        public float TiendeSuMano => estado != Estado.Convidando ? 0
            : t < BajaEl ? 1 - S((t - Toma) / 0.3f) : pitadas >= Pitadas ? 0 : S((t - TiendeEl + 0.4f) / 0.4f) * (1 - S((t - Devuelve - 0.05f) / 0.3f));
        public float SuBoca => estado != Estado.Convidando ? 0 : t < ChupaEl ? S((t - Toma) / (SubeEl - Toma)) : 1 - S((t - ChupaEl) / (BajaEl - ChupaEl));
        // Lo que chupa él (0..1).
        public float InhalaEl => estado != Estado.Convidando ? 0 : t < ChupaEl ? S((t - SubeEl) / 0.25f) : 1 - S((t - ChupaEl) / 0.2f);

        // Cuánto se acerca la mano a la boca al pitar. Se prende con la mano en reposo, donde se ve la llama.
        public float Boca
        {
            get
            {
                switch (estado)
                {
                    case Estado.Pitando:
                        return t < Sube ? S(t / Sube) : t < Chupa ? 1 : 1 - S((t - Chupa) / (Baja - Chupa));
                    default: return 0;
                }
            }
        }

        // El tiro de la colilla: amague hacia atrás (negativo) y latigazo hacia adelante.
        public float Tiro
        {
            get
            {
                if (estado != Estado.Tirando) return 0;
                if (t < 0.1f) return -0.35f * S(t / 0.1f);
                if (t < Suelta) return Mathf.Lerp(-0.35f, 1f, S((t - 0.1f) / (Suelta - 0.1f)));
                return 1 - S((t - Suelta) / ((Vuelve - Suelta) / 2));   // vuelve al reposo mientras la mano está abajo
            }
        }

        // El encendedor entra desde abajo, prende y se va.
        public float Encendedor => estado != Estado.Armando ? 0 : t < LlamaOff ? S((t - LlamaOn + 0.25f) / 0.25f) : 1 - S((t - LlamaOff) / 0.25f);
        public bool Llama => estado == Estado.Armando && t >= LlamaOn && t < LlamaOff;

        // Brillo de la brasa: 0 apagada, ~0.4 quieta, 1 al chupar.
        public const float BrasaQuieta = 0.4f;
        public float Brasa
        {
            get
            {
                switch (estado)
                {
                    case Estado.Armando: return BrasaQuieta * S((t - Prende + 0.25f) / 0.25f) + 0.5f * Mathf.Max(0, 1 - Mathf.Abs(t - Prende) / 0.25f);
                    case Estado.Pitando:
                        return t < Chupa ? BrasaQuieta + (1 - BrasaQuieta) * S((t - Sube + 0.1f) / (Chupa - Sube + 0.1f))
                                         : BrasaQuieta + (1 - BrasaQuieta) * Mathf.Exp(-(t - Chupa) * 3f);
                    case Estado.Convidando: return BrasaQuieta + (1 - BrasaQuieta) * (t < ChupaEl ? InhalaEl : Mathf.Exp(-(t - ChupaEl) * 3f));
                    case Estado.Terminada: return 0;
                    default: return BrasaQuieta;
                }
            }
        }

        // Aire que entra: para el FOV al chupar.
        public float Inhalando => estado != Estado.Pitando ? 0 : t < Chupa ? S((t - Sube) / 0.25f) : 1 - S((t - Chupa) / 0.2f);

        // Lo que queda de porro: 1 entero, LargoFinal la colilla. Se consume mientras chupás.
        public float Largo
        {
            get
            {
                float c = pitadas;
                if (estado == Estado.Pitando && t < Chupa) c += S((t - Sube) / (Chupa - Sube));
                if (estado == Estado.Convidando && t < ChupaEl) c += S((t - SubeEl) / (ChupaEl - SubeEl));
                return 1 - (1 - LargoFinal) * Mathf.Clamp01(c / Pitadas);
            }
        }

        public bool ConPorro => estado == Estado.Armando ? t >= Saca : estado == Estado.Tirando ? t < Suelta : estado != Estado.Terminada && !LoTieneEl;
        public bool Encendido => estado == Estado.Armando ? t >= Prende : estado != Estado.Terminada;
        public bool MuestraHerramienta => estado == Estado.Armando ? t < Saca : estado == Estado.Tirando ? t >= (Suelta + Vuelve) / 2 : estado == Estado.Terminada;
    }

    public static class Fumar
    {
        public const float PapelEn = 180f, Duracion = 30f, Fundido = 1.5f;

        public sealed class Pegue { public string Nombre, Nota; }

        // Uno por raza, en el orden de Razas. Nombre corto para el HUD y una nota de cata para la primera vez.
        public static readonly Pegue[] Pegues =
        {
            new Pegue { Nombre = "El de siempre", Nota = "Pega como pegaba antes. Los colores suben un cambio." },
            new Pegue { Nombre = "Todo va a mil", Nota = "Sentís que corrés aunque estés parado. El Gordo habla finito." },
            new Pegue { Nombre = "Mundo cítrico", Nota = "Notas de mandarina, cloro y arcoíris. El cielo cambia de color." },
            new Pegue { Nombre = "Cof cof", Nota = "Dulce como frutilla, raspa como lija. Vas a toser un rato." },
            new Pegue { Nombre = "Película vieja", Nota = "Todo en sepia, como en las fotos del abuelo. El Gordo se ve cabezón." },
            new Pegue { Nombre = "Bailan las plantas", Nota = "Las plantas se ponen a bailar y vos te ladeás con ellas." },
            // Las de cueva (25/12): nombre y nota propios; lo que se ve y se oye es lo de la raza de arriba que le toca
            // en orden (Razas.Efecto).
            new Pegue { Nombre = "Ojos de lechuza", Nota = "No pegás un ojo en toda la noche. Los colores tampoco se duermen." },
            new Pegue { Nombre = "Globo rosa", Nota = "Sabe a chicle olvidado en la mochila. Todo va a mil y el Gordo habla finito." },
            new Pegue { Nombre = "Aliento polar", Nota = "Fresca como heladera abierta. El cielo no se decide de qué color ser." },
            new Pegue { Nombre = "Quema lento", Nota = "Sube despacito y raspa como brasa. Vas a toser un rato." },
            new Pegue { Nombre = "Cartel prendido", Nota = "Zumba como tubo de kiosco a las tres de la mañana. Todo queda de foto vieja." },
            new Pegue { Nombre = "Pozo surgente", Nota = "Espesa y cara. Las plantas se ponen a bailar y vos con ellas." },
        };

        public static bool Puede(GameState s, out string porQue)
        {
            porQue = !Opciones.Actual.fumar ? "Fumar está apagado en las opciones."
                : s.papel == 0 ? "Todavía no tenés papel de armar. Pasá por el club."
                : s.bag < 1 ? "Necesitás al menos un cogollo en el tanque."
                : null;
            return porQue == null;
        }

        public static bool TocaPapel(GameState s, bool cerca) => Opciones.Actual.fumar && s.papel == 0 && s.time >= PapelEn && cerca;

        // edad: segundos desde que pegó; restante: lo que le queda (cada pitada lo renueva). Sube y baja en 1,5 s.
        public static float Intensidad(float edad, float restante)
        {
            if (restante <= 0) return 0;
            return Mathf.Clamp01(Mathf.Min(edad / Fundido, restante / Fundido));
        }

        public static bool PrimeraDe(GameState s, int raza) => (s.catas & (1 << raza)) == 0;
        public static void Probada(GameState s, int raza) => s.catas |= 1 << raza;
    }
}
