// Los vehículos de la chacra (Vehiculos.cs, VehiculoVista.cs): cuál tenés, dónde estaciona cada uno y cuál está al alcance.
using UnityEngine;

namespace Cosecha
{
    public sealed class VehiculosVista : MonoBehaviour
    {
        public VehiculoVista bici, cuatri;
        public Transform lugarBici, lugarCuatri;      // el estacionamiento de cada uno (Vehiculos.Lugar)

        public VehiculoVista De(Vehiculo v) => v == Vehiculo.Bici ? bici : v == Vehiculo.Cuatri ? cuatri : null;
        public Transform LugarDe(Vehiculo v) => v == Vehiculo.Bici ? lugarBici : v == Vehiculo.Cuatri ? lugarCuatri : null;
        public bool Hay(Vehiculo v) { var x = De(v); return x && x.gameObject.activeSelf; }

        // Aparecen los que tenés. reset = todos a su lugar (al cargar o empezar de cero); avisar = recién comprado (saltito).
        public void Sync(GameState s, bool reset, bool avisar)
        {
            foreach (var v in new[] { Vehiculo.Bici, Vehiculo.Cuatri })
            {
                var x = De(v); if (!x) continue;
                bool tengo = Vehiculos.Tiene(s, v), estaba = x.gameObject.activeSelf;
                if (tengo != estaba) x.gameObject.SetActive(tengo);
                if (tengo && (reset || !estaba)) Estacionar(v, avisar && !estaba);
            }
        }

        public void Estacionar(Vehiculo v, bool saltito)
        {
            var x = De(v); var l = LugarDe(v); if (!x || !l) return;
            x.Estacionar(l.position, l.eulerAngles.y * Mathf.Deg2Rad, saltito);
            if (x.choque) x.choque.enabled = false;   // lo prende Seguir cuando el jugador no está encima
        }

        // El que está al alcance para subirse (Vehiculos.Elegir), o ninguno.
        public Vehiculo Cerca(Vector3 jugador, Vector2 mira) =>
            Vehiculos.Elegir(jugador, mira, Hay(Vehiculo.Bici), bici ? bici.Pos : Vector3.zero, Hay(Vehiculo.Cuatri), cuatri ? cuatri.Pos : Vector3.zero);

        // El que quedó lejos y se puede traer desde su lugar, o ninguno.
        public Vehiculo ParaTraer(Vector3 jugador)
        {
            foreach (var v in new[] { Vehiculo.Cuatri, Vehiculo.Bici })
            {
                var l = LugarDe(v);
                if (Hay(v) && l && !De(v).Montado && Vehiculos.SePuedeTraer(jugador, De(v).Pos, new Vector2(l.position.x, l.position.z))) return v;
            }
            return Vehiculo.Ninguno;
        }

        void LateUpdate()
        {
            var g = Game.I; if (!g || !g.player) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (bici && bici.gameObject.activeSelf) bici.Seguir(g.player, dt);
            if (cuatri && cuatri.gameObject.activeSelf) cuatri.Seguir(g.player, dt);
        }
    }
}
