// Línea cueva (enjambre, 25/12): la vagoneta en la escena. La cuenta está en Vagoneta.cs; acá el modelo sigue la vía,
// giran las ruedas y, si llevás a alguien, lo lleva parado en la batea.
using UnityEngine;

namespace Cosecha
{
    public sealed class VagonetaVista : MonoBehaviour
    {
        [Tooltip("Las marcas de la vía, en orden y en el mundo (Via<i> de cueva.py).")]
        public Vector3[] marcas;
        public Transform[] ruedas;
        [Tooltip("El bloque que no te deja atravesarla y te sostiene arriba.")]
        public Collider cuerpo;
        [Tooltip("En qué metro de la vía espera al empezar (el 0 queda justo frente a la entrada del salón).")]
        public float inicio = 5f;

        public Via Via { get; private set; }
        public readonly Carro carro = new Carro();
        PlayerController jinete;
        float traqueteo;

        void Awake() { Preparar(); }

        public void Preparar()
        {
            if (Via != null) return;
            Via = new Via(marcas ?? new Vector3[0]);
            carro.s = Via.Mod(inicio);
            Colocar();
        }

        public bool Lista => Via != null && Via.Largo > 0;
        public bool Montada => carro.montado;
        public Vector3 Lado => Vector3.Cross(Vector3.up, Via.Dir(carro.s)).normalized;   // la derecha del avance

        // Arriba de la batea, mirando para donde ya miraba.
        public Vector3 Asiento => transform.TransformPoint(new Vector3(0, Vagoneta.Piso + 0.03f, 0));

        public bool Subir(PlayerController p)
        {
            if (!Lista || !carro.Subir()) return false;
            jinete = p; Llevar();
            return true;
        }

        // Te deja al costado de la vía que le pidan (+1 derecha del avance, -1 izquierda).
        public Vector3 Bajar(float lado)
        {
            carro.Bajar(); jinete = null;
            return transform.position + Lado * Mathf.Sign(lado) * Vagoneta.Bajada;
        }

        // Devuelve los metros que avanzó en este cuadro.
        public float Tick(float dt, float mando)
        {
            if (!Lista) return 0;
            float d = carro.Tick(dt, mando, Via.Largo);
            Colocar();
            if (ruedas != null)
                foreach (var r in ruedas) if (r) r.Rotate(Vector3.right, d / Vagoneta.RadioRueda * Mathf.Rad2Deg, Space.Self);
            traqueteo += Mathf.Abs(d);
            return d;
        }

        // Cada tantos metros pasa una junta del riel: para el ruido.
        public bool Junta(float cada = 2f) { if (traqueteo < cada) return false; traqueteo -= cada; return true; }

        public void IrA(float s) { carro.s = Via.Mod(s); carro.v = 0; Colocar(); }

        void Colocar()
        {
            var p = Via.Pos(carro.s); var d = Via.Dir(carro.s);
            transform.SetPositionAndRotation(p, Quaternion.LookRotation(d, Vector3.up));
        }

        void Llevar()
        {
            if (!jinete) return;
            var cc = jinete.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            jinete.transform.position = Asiento;
            if (cc) cc.enabled = true;
            jinete.velocity = Vector3.zero;
        }

        // Después de que el jugador se movió por su cuenta: vuelve a la batea.
        void LateUpdate() { if (carro.montado) Llevar(); }
    }
}
