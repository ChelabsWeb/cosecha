// Las piezas de los menús «el local» (28/12): el mueble con su cartel pintado, los carteles que cuelgan de sogas (la pausa
// y el inicio) y el lienzo que los acomoda a cualquier tamaño de interfaz. Los colores de cada lugar son la clase
// «tema--…» de Hud.uss. Reemplazan a los paneles de crema de pistacho.
using UnityEngine;
using UnityEngine.UIElements;

namespace Cosecha
{
    public sealed partial class Hud
    {
        // Un cartel de madera: el marco, la tabla pintada con el color del tema y las letras en relieve.
        static VisualElement Cartel(string titulo, out Label letras, out VisualElement tabla)
        {
            var c = Img("tablon");
            c.Add(Img("sombra"));
            var marco = Img("tablon-marco"); c.Add(marco);
            tabla = Img("tablon-tabla"); marco.Add(tabla);
            tabla.Add(Img("listones")); tabla.Add(Img("hundido"));
            letras = L("letrero", titulo); tabla.Add(letras);
            return c;
        }

        // El mueble: el cuerpo pintado y, adentro, el fondo con su trama. Lo que se pone va en «inner».
        static VisualElement Mueble(out VisualElement inner)
        {
            var m = Img("mueble");
            m.Add(Img("sombra"));
            var cuerpo = Img("mueble-cuerpo"); m.Add(cuerpo);
            cuerpo.Add(Img("mueble-cinta"));
            inner = new VisualElement(); inner.AddToClassList("mueble-fondo"); cuerpo.Add(inner);
            inner.Add(Img("trama")); inner.Add(Img("hundido"));
            return m;
        }

        // Un mueble ancho a pantalla completa con su cartel arriba (tablero, opciones, admin, raza nueva). «barra»: la derecha del cartel.
        static void MuebleAncho(VisualElement scrim, string tema, string titulo, out Label letras, out VisualElement barra, out VisualElement inner, params string[] cls)
        {
            var l = Img("lienzo"); l.AddToClassList("lienzo--ancho"); l.AddToClassList(tema); scrim.Add(l);
            var ancho = Img("ancho"); l.Add(ancho); foreach (var c in cls) ancho.AddToClassList(c);
            ancho.Add(Mueble(out inner));
            ancho.Add(Cartel(titulo, out letras, out barra));
        }

        // El título de una sección de la grilla: la placa sola en su renglón.
        static VisualElement Seccion(string titulo) { var s = Img("seccion"); s.Add(L("placa", titulo)); return s; }

        // Un cartel colgado de dos sogas. Con acción es un botón.
        static VisualElement Colgante(string texto, System.Action onClick, out Label letras, params string[] cls)
        {
            VisualElement c;
            if (onClick != null) c = new Button(onClick) { text = "", focusable = false }; else c = Img("colgante-titulo");
            c.AddToClassList("colgante"); foreach (var k in cls) c.AddToClassList(k);
            var izq = Img("soga"); izq.AddToClassList("soga--izq"); c.Add(izq);
            var der = Img("soga"); der.AddToClassList("soga--der"); c.Add(der);
            c.Add(Cartel(texto, out letras, out _));
            return c;
        }

        // ───────── que entre en la pantalla ─────────
        // Cada menú vive en un lienzo del tamaño de la pantalla. Si quedó más chico que lo mínimo del menú (interfaz al 130 %
        // en una pantalla casi cuadrada), el lienzo se agranda y se achica entero, así nada se corta.
        const float AnchoMin = 1420f, AnchoMinAlto = 790f, LocalMin = 1240f, LocalMinAlto = 700f;
        Vector2 encajeVisto;
        void EncajarLienzos()
        {
            var lugar = root.layout.size;
            if (float.IsNaN(lugar.x) || lugar.x <= 0 || lugar == encajeVisto) return;
            encajeVisto = lugar;
            root.parent.Query<VisualElement>(className: "lienzo").ForEach(c =>
            {
                bool ancho = c.ClassListContains("lienzo--ancho");
                float k = Ajustes.Encaje(ancho ? AnchoMin : LocalMin, ancho ? AnchoMinAlto : LocalMinAlto, lugar.x, lugar.y);
                c.style.width = lugar.x / k; c.style.height = lugar.y / k;
                c.style.scale = new Scale(new Vector3(k, k, 1));
            });
            float lienzo = lugar.x / Ajustes.Encaje(LocalMin, LocalMinAlto, lugar.x, lugar.y);
            local.style.width = Vidriera.Ancho(lienzo); Libre = Vidriera.Libre(lienzo);
            local.EnableInClassList("es-angosto", lugar.y / Ajustes.Encaje(LocalMin, LocalMinAlto, lugar.x, lugar.y) < 1000f);   // interfaz grande: cartel más bajo y letras más chicas
        }
    }
}
