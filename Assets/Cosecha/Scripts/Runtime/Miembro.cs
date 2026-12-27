// Un brazo o una pierna de un cuerpo con esqueleto: tres huesos que se apuntan (o que llegan a un lugar) arriba de lo que diga
// el clip. Cada hueso se maneja con dos direcciones: hacia dónde va y hacia dónde mira su «lomo» (en el brazo, el lado del
// pulgar; en la pierna, la rodilla; en el pie, el empeine). Se miden una vez, con el modelo en su postura de reposo, y así
// da igual cómo venga girado cada hueso en el FBX.
using UnityEngine;

namespace Cosecha
{
    public sealed class Miembro
    {
        public readonly Transform sup, inf, punta;      // brazo, antebrazo y mano (o muslo, pantorrilla y pie)
        public readonly float lado;                     // -1 izquierda, +1 derecha
        public readonly float lSup, lInf;
        readonly bool rodilla;                          // es una pierna: la articulación dobla para atrás
        readonly Quaternion oSup, oInf, oPunta;
        public float estira = 1;                        // el miembro, más largo que el modelo (Estirar)
        Quaternion cSup, cInf, cPunta;                  // cómo los dejó el clip este cuadro

        // fin: un punto que da la dirección de la mano o del pie; lomo y lomoPunta: en el mundo, con el modelo derecho (lomo cero:
        // se saca de cómo viene doblado).
        public Miembro(Transform sup, Transform inf, Transform punta, Vector3 fin, float lado, bool rodilla, Vector3 lomo, Vector3 lomoPunta)
        {
            this.rodilla = rodilla; this.sup = sup; this.inf = inf; this.punta = punta; this.lado = lado;
            Vector3 a = sup.position, b = inf.position, c = punta.position;
            lSup = Vector3.Distance(a, b); lInf = Vector3.Distance(b, c);
            // sin lomo, el de la articulación como viene doblada: así, llevado a su propio reposo, queda igual que en el modelo
            Vector3 bis = Vector3.Cross((c - b).normalized, (b - a).normalized).normalized * (rodilla ? -1 : 1); bool suyo = lomo == Vector3.zero;
            oSup = Quaternion.Inverse(Quaternion.LookRotation(b - a, suyo ? Lomo(b - a, bis) : lomo)) * sup.rotation;
            oInf = Quaternion.Inverse(Quaternion.LookRotation(c - b, suyo ? Lomo(c - b, bis) : lomo)) * inf.rotation;
            oPunta = Quaternion.Inverse(Quaternion.LookRotation(fin - c, lomoPunta)) * punta.rotation;
        }

        // Agranda el brazo sin agrandar la mano. Para la primera persona arriba de un vehículo: ahí el cuerpo va donde la cámara,
        // un poco más atrás que en el asiento, y los puños le quedan lejos.
        public void Estirar(float k) { estira = k; sup.localScale = Vector3.one * k; punta.localScale = Vector3.one / k; }

        // Después de evaluar el clip y antes de mover nada: con esto se mezcla.
        public void Leer() { cSup = sup.rotation; cInf = inf.rotation; cPunta = punta.rotation; }

        // El giro de la mano (o el pie) que apunta a «dir» con el lomo hacia «lomo».
        public Quaternion Punta(Vector3 dir, Vector3 lomo) => Quaternion.LookRotation(dir, lomo) * oPunta;

        // El lomo de un tramo que cuelga de una bisagra: con el brazo colgando es adelante; levantado al frente, arriba.
        public static Vector3 Lomo(Vector3 dir, Vector3 bisagra)
        {
            Vector3 l = Vector3.Cross(dir, bisagra);
            return l.sqrMagnitude > 1e-6f ? l.normalized : Vector3.up;
        }

        // Los dos tramos y la mano siguiendo al antebrazo, por dirección. k: cuánto manda sobre el clip.
        public void Apuntar(Vector3 dSup, Vector3 dInf, Vector3 bisagra, float k)
        {
            if (k <= 0) return;
            Vector3 lomo = Lomo(dInf, bisagra);
            Poner(Quaternion.LookRotation(dSup, Lomo(dSup, bisagra)) * oSup, Quaternion.LookRotation(dInf, lomo) * oInf, Punta(dInf, lomo), k);
        }

        // La muñeca (o el tobillo) a «meta», doblando hacia «hacia», con la mano girada «mano» (Punta). El antebrazo acompaña
        // la mitad del giro de la mano: sin eso se retuerce la muñeca.
        public void Alcanzar(Vector3 meta, Vector3 hacia, Quaternion mano, float k, float acompana = 0.5f)
        {
            if (k <= 0) return;
            Vector3 a = sup.position, c = Tercera.Articulacion(a, meta, lSup * estira, lInf * estira, hacia), d1 = (c - a).normalized, d2 = meta - c;
            d2 = d2.sqrMagnitude > 1e-8f ? d2.normalized : d1;
            // la bisagra: el codo dobla para adelante y la rodilla para atrás, por eso se elige de qué lado queda
            Vector3 b = Vector3.Cross(d2, d1);
            if (b.sqrMagnitude < 1e-5f) b = Vector3.Cross(hacia, d1) * -1f;
            b.Normalize();
            if (rodilla) b = -b;
            Vector3 l2 = Lomo(d2, b), pulgar = mano * Quaternion.Inverse(oPunta) * Vector3.up;
            pulgar -= d2 * Vector3.Dot(pulgar, d2);
            if (pulgar.sqrMagnitude > 1e-4f && acompana > 0) l2 = Vector3.Slerp(l2, pulgar.normalized, acompana);
            Poner(Quaternion.LookRotation(d1, Lomo(d1, b)) * oSup, Quaternion.LookRotation(d2, l2) * oInf, mano, k);
        }

        void Poner(Quaternion qSup, Quaternion qInf, Quaternion qPunta, float k)
        {
            sup.rotation = k >= 1 ? qSup : Quaternion.Slerp(cSup, qSup, k);
            inf.rotation = k >= 1 ? qInf : Quaternion.Slerp(cInf, qInf, k);
            punta.rotation = k >= 1 ? qPunta : Quaternion.Slerp(cPunta, qPunta, k);
        }
    }

    // Los dedos de una mano: índice, los otros tres juntos y el pulgar, de dos falanges. Doblar cierra hacia la palma.
    public sealed class Dedos
    {
        readonly Transform[] huesos = new Transform[6]; readonly Quaternion[] reposo = new Quaternion[6]; readonly Vector3[] ejes = new Vector3[6];
        Vector3 actual;

        // pulgar: hacia dónde mira el lado del pulgar, en el mundo, con el modelo en reposo.
        public Dedos(System.Func<string, Transform> hueso, string l, float lado, Vector3 pulgar)
        {
            string[] n = { "Indice1", "Indice2", "Dedos1", "Dedos2", "Pulgar1", "Pulgar2" };
            for (int i = 0; i < 6; i++)
            {
                var t = huesos[i] = hueso(n[i] + l); if (!t) continue;
                reposo[i] = t.localRotation; ejes[i] = t.InverseTransformDirection(pulgar * -lado);
            }
        }

        // Grados por falange: x = índice, y = los otros tres, z = pulgar.
        public void Cerrar(Vector3 grados, float k)
        {
            actual = Vector3.Lerp(actual, grados, k);
            for (int i = 0; i < 6; i++) if (huesos[i]) huesos[i].localRotation = reposo[i] * Quaternion.AngleAxis(actual[i / 2], ejes[i]);
        }
    }

    // Una cadena de dos huesos que cuelga y se balancea (las rastas). La punta persigue con un resorte a donde le toca:
    // entre su lugar en la cabeza y colgando derecho para abajo.
    public sealed class Colgante
    {
        public const float Dureza = 90f, Freno = 9f, Cae = 0.45f, Tope = 38f;   // Tope: grados que se aparta de su lugar
        readonly Transform a, b; readonly Quaternion qA, qB; readonly Vector3 dA, dB; readonly float largo;
        Vector3 x, v; bool hay;

        public Colgante(Transform a, Transform b, Vector3 fin)
        {
            this.a = a; this.b = b; qA = a.localRotation; qB = b.localRotation;
            dA = a.parent.InverseTransformDirection((b.position - a.position).normalized); dB = a.InverseTransformDirection((fin - b.position).normalized);
            largo = Vector3.Distance(a.position, b.position) + Vector3.Distance(b.position, fin);
        }

        public void Soltar() => hay = false;

        public void Mover(float dt)
        {
            a.localRotation = qA; b.localRotation = qB;
            Vector3 suyo = a.parent.TransformDirection(dA), quiere = Vector3.Slerp(suyo, Vector3.down, Cae);
            Vector3 meta = a.position + quiere * largo;
            if (!hay || (x - meta).sqrMagnitude > 1f) { x = meta; v = Vector3.zero; hay = true; }
            Paso.Resorte(ref x, ref v, meta, Dureza, Freno, dt);
            Vector3 d = x - a.position; d = d.sqrMagnitude > 1e-8f ? d.normalized : quiere;
            d = Vector3.RotateTowards(suyo, d, Tope * Mathf.Deg2Rad, 0);
            x = a.position + d * Mathf.Clamp((x - a.position).magnitude, largo * 0.8f, largo * 1.1f);
            a.rotation = Quaternion.FromToRotation(suyo, d) * a.rotation;
            // la punta llega un poco después: dobla de más en el segundo hueso
            Vector3 d2 = a.TransformDirection(dB), atras = -v * 0.05f; atras -= d2 * Vector3.Dot(atras, d2);
            b.rotation = Quaternion.FromToRotation(d2, (d2 + Vector3.ClampMagnitude(atras, 0.5f)).normalized) * b.rotation;
        }
    }
}
