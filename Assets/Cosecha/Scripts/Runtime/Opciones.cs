// Opciones del jugador, en la pausa: apagar el porro y la timba (para quien no quiera esa parte, o para una demo),
// y desde la tanda 6 de la línea hud, el sonido, el mouse, la pantalla y la accesibilidad (HudOpciones.cs).
// Se guardan en un archivo aparte de la partida, así «Empezar de cero» no las borra.
// Fumar.cs y Timba.cs leen Opciones.Actual; Game.AplicarOpciones corta lo que esté pasando y guarda.
using System;
using System.IO;
using UnityEngine;

namespace Cosecha
{
    [Serializable]
    public sealed class Opciones
    {
        public bool fumar = true;
        public bool timba = true;
        public bool tercera;          // línea movil: la vista en tercera persona (Tercera.cs). Arranca apagada; con V se cambia

        // Línea hud (tanda 6): sonido, mouse, pantalla y accesibilidad. Las cuentas y los rangos, en Ajustes.cs.
        public float volGeneral = 1f;                   // 0 a 1 · todo lo que suena (AudioListener)
        public float volMusica = 1f;                    // 0 a 1 · lo lee Musica
        public float volEfectos = 1f;                   // 0 a 1 · lo lee Sfx
        public float sensibilidad = Ajustes.SensBase;   // del mouse: multiplica la de siempre
        public bool invertirY;                          // mouse para arriba mira para abajo
        public float fov = Ajustes.FovBase;             // campo de visión, en grados
        public int pantalla = Ajustes.Completa;         // Ajustes.Completa · Ajustes.Ventana
        public int calidad = Ajustes.Automatica;        // Ajustes.Automatica · Liviana · Nitida
        public int interfaz = Ajustes.SinElegir;        // paso de Ajustes.Tamanos; sin elegir, lo decide el alto de la pantalla
        public bool formas;                             // cada raza con su sigla en el tanque y en la canasta
        public bool menosMovimiento;                    // sin vaivén del pegue ni sacudones de cámara
        public bool alternar;                           // cosechar: un toque prende y otro apaga (si no, mantener)

        // Lo que vino de un archivo viejo o tocado a mano vuelve a su rango.
        public Opciones Acomodar()
        {
            volGeneral = Ajustes.Vol(volGeneral); volMusica = Ajustes.Vol(volMusica); volEfectos = Ajustes.Vol(volEfectos);
            sensibilidad = Ajustes.Sens(sensibilidad); fov = Ajustes.Fov(fov);
            pantalla = Ajustes.Modo(pantalla); calidad = Ajustes.CalidadDe(calidad);
            if (interfaz < 0 || interfaz >= Ajustes.Tamanos.Length) interfaz = Ajustes.SinElegir;
            return this;
        }

        public static Opciones Actual = new Opciones();

        const string File_ = "cosecha-opciones.json";
        static string PathOf => Path.Combine(Application.persistentDataPath, File_);

        public string ToJson() => JsonUtility.ToJson(this);

        // Lo que falta o no se puede leer queda prendido.
        public static Opciones FromJson(string json)
        {
            var o = new Opciones();
            if (string.IsNullOrEmpty(json)) return o;
            try { JsonUtility.FromJsonOverwrite(json, o); } catch (Exception) { o = new Opciones(); }
            return o.Acomodar();
        }

        public static Opciones Load()
        {
            if (GameState.NoSave) return new Opciones();
            try { if (File.Exists(PathOf)) return FromJson(File.ReadAllText(PathOf)); }
            catch (Exception e) { Debug.LogWarning("No se pudieron leer las opciones: " + e.Message); }
            return new Opciones();
        }

        public void Save()
        {
            if (GameState.NoSave) return;
            try { File.WriteAllText(PathOf, ToJson()); } catch (Exception e) { Debug.LogWarning("No se pudieron guardar las opciones: " + e.Message); }
        }
    }
}
