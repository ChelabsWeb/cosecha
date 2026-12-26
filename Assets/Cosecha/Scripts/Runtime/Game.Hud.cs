// Línea hud (25/12): atajos del admin para forzar los estados del HUD (la plata abreviada, el tanque casi lleno y
// lleno), y lo que las opciones nuevas cambian en el juego. Nada del admin se cobra ni cuenta como plata ganada.
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cosecha
{
    public sealed partial class Game
    {
        // ───────── opciones (tanda 6): lo que cambia en el juego ─────────
        // Cambia una opción, la acomoda a su rango, la aplica y la guarda. Con null, aplica y guarda lo que haya.
        public void Ajustar(System.Action<Opciones> cambio)
        {
            cambio?.Invoke(Opciones.Actual); Opciones.Actual.Acomodar();
            AplicarAjustes(); Opciones.Actual.Save(); hud?.RefreshOpciones();
        }

        // Lo que nadie lee por su cuenta: el volumen general y el tamaño de la interfaz. La sensibilidad, el campo de
        // visión y el vaivén los lee PlayerController; los efectos, Sfx; la música, Musica; la calidad, CalidadAuto.
        public void AplicarAjustes()
        {
            AudioListener.volume = Ajustes.Vol(Opciones.Actual.volGeneral);
            hud?.AplicarTamano();
        }

        // Pantalla completa o ventana. Unity recuerda solo el modo entre una sesión y otra; acá se cambia en el momento.
        // En las capturas y las pruebas no se toca la ventana.
        public void SetPantalla(int modo)
        {
            modo = Ajustes.Modo(modo);
            if (!GameState.NoSave)
            {
                int w = Display.main.systemWidth, h = Display.main.systemHeight;
                if (modo == Ajustes.Ventana) { var v = Ajustes.VentanaDe(w, h); Screen.SetResolution(v.x, v.y, FullScreenMode.Windowed); }
                else Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
            }
            Ajustar(o => o.pantalla = modo);
        }

        // Hace cuánto se guardó la partida (la pausa lo cuenta). En las capturas no se guarda.
        public float DesdeGuardado => GameState.NoSave ? -1f : saveT;

        // Cosechar manteniendo o alternando (Opciones → Controles). Un estado para el campo y otro para la canasta;
        // si pasó más de un cuadro sin preguntar (la pausa, la casa), lo que estaba prendido se apaga.
        bool gatilloCampo, gatilloCanasta; int gatilloFrame = -10;
        bool Gatillo(ref bool prendido, Mouse mouse, Keyboard kb, bool puede)
        {
            if (Time.frameCount - gatilloFrame > 1) gatilloCampo = gatilloCanasta = false;
            gatilloFrame = Time.frameCount;
            bool apretado = (mouse != null && mouse.leftButton.isPressed) || (kb != null && kb.fKey.isPressed);
            bool toque = (mouse != null && mouse.leftButton.wasPressedThisFrame) || (kb != null && kb.fKey.wasPressedThisFrame);
            prendido = Ajustes.Gatillo(Opciones.Actual.alternar, prendido, toque, apretado, puede);
            return prendido;
        }

        // Montos para ver cómo se abrevia la plata arriba: en millones y en miles de millones.
        public static readonly float[] AdminPlatas = { 5970000f, 1898980000f };

        // Deja la plata justo en ese monto (no la suma).
        public void AdminPlataJusta(float v) { S.money = Mathf.Max(0, v); S.Save(); hud?.RefreshAdmin(); }

        // Lo que llevás encima a esa parte del tope (0,85: casi lleno; 1: lleno), de la mejor raza que tengas.
        public void AdminTanqueA(float parte)
        {
            int raza = 0; for (int c = 0; c < Razas.Count; c++) if (S.Plantas(c) > 0) raza = c;
            int quiero = HudLogic.Cuantos(Economy.Capacity(S), parte);
            if (S.bag > quiero) VaciarTanque();
            if (quiero > S.bag) TankAdd(raza, quiero - S.bag);
            hud?.RefreshAdmin();
        }

        // Todo lo pendiente a la vez (Pendientes.Forzar) y, si la galería está abierta, la canasta llena: para ver que
        // la columna de la izquierda no pasa de cinco piezas.
        public void AdminTodoPendiente()
        {
            Pendientes.Forzar(S, Random.value);
            if (Hongos.Abierto(S)) { int e = 0; for (int i = 0; i < Hongos.Especies; i++) if (Hongos.Desbloqueada(S, i)) e = i; while (Hongos.Guardar(S, e, Hongos.Normal)) { } }
            hud?.CuotaPulso(); hud?.EncargoPulso(); hud?.PedidoPulso();
            S.Save(); hud?.RefreshAdmin();
        }
    }
}
