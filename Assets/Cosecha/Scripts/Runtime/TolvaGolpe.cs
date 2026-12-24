// La tolva acusa cada tiro que entra (ROADMAP §8.7): se aplasta y rebota con un Resorte (Tiro.cs).
// Se arma en tiempo de juego: mete la malla de la tolva dentro de un pivote apoyado en su base,
// así el aplastado sale desde el piso y no desde el origen del club.
using UnityEngine;

namespace Cosecha
{
    public sealed class TolvaGolpe : MonoBehaviour
    {
        Resorte r;

        // padre: un transform sin giro ni escala (la raíz del club o de la tolva del fondo), para que el aplastado
        // quede en ejes del mundo aunque el FBX venga girado.
        public static TolvaGolpe Envolver(Transform malla, Vector3 base_, Transform padre)
        {
            if (!malla) return null;
            var p = new GameObject(malla.name + "_Golpe").transform;
            p.SetParent(padre ? padre : malla.parent, false);
            p.position = base_; p.rotation = Quaternion.identity;
            malla.SetParent(p, true);
            return p.gameObject.AddComponent<TolvaGolpe>();
        }

        public void Golpe(float fuerza) { r.Golpe(fuerza); enabled = true; }

        void Update()
        {
            r.Step(Time.deltaTime);
            transform.localScale = Tiro.Escala(r.x);
            if (r.Quieto) { r = default; transform.localScale = Vector3.one; enabled = false; }
        }
    }
}
