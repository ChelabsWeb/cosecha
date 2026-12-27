// Los vehículos de la chacra (Vehiculos.cs, VehiculoVista.cs): cuál tenés, dónde estaciona cada uno y cuál está al alcance.
using UnityEngine;

namespace Cosecha
{
    public sealed class VehiculosVista : MonoBehaviour
    {
        public VehiculoVista bici, cuatri;
        public Transform lugarBici, lugarCuatri;      // el estacionamiento de cada uno (Vehiculos.Lugar)
        public AcopladoVista acoplado;                // enganchado al cuatri (Acoplado.cs)
        public GameObject[] bahias;                   // el lugar de cada parcela, desde Bahias.Primera: se ven con el corral abierto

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
            SyncBahias(s);
            if (!acoplado) return;
            bool lleva = Acoplado.Tiene(s) && Hay(Vehiculo.Cuatri), llevaba = acoplado.gameObject.activeSelf;
            if (lleva != llevaba) acoplado.gameObject.SetActive(lleva);
            if (lleva) { if (!llevaba) acoplado.Enderezar(cuatri); acoplado.Mostrar(s); if (avisar && !llevaba) acoplado.Saltito(); }
        }

        public void SyncBahias(GameState s)
        {
            if (bahias == null) return;
            for (int i = 0; i < bahias.Length; i++)
            {
                bool ver = Bahias.Abierta(s, i + Bahias.Primera);
                if (bahias[i] && bahias[i].activeSelf != ver) bahias[i].SetActive(ver);
            }
        }

        public void Estacionar(Vehiculo v, bool saltito)
        {
            var l = LugarDe(v); if (!l) return;
            Estacionar(v, new Vector2(l.position.x, l.position.z), l.eulerAngles.y * Mathf.Deg2Rad, saltito);
        }

        public void Estacionar(Vehiculo v, Vector2 donde, float rumbo, bool saltito)
        {
            var x = De(v); if (!x) return;
            x.Estacionar(new Vector3(donde.x, 0, donde.y), rumbo, saltito);
            if (x.choque) x.choque.enabled = false;   // lo prende Seguir cuando el jugador no está encima
            if (v == Vehiculo.Cuatri && acoplado) acoplado.Enderezar(x);
        }

        // El que está al alcance para subirse (Vehiculos.Elegir), o ninguno.
        public Vehiculo Cerca(Vector3 jugador, Vector2 mira) =>
            Vehiculos.Elegir(jugador, mira, Hay(Vehiculo.Bici), bici ? bici.Pos : Vector3.zero, Hay(Vehiculo.Cuatri), cuatri ? cuatri.Pos : Vector3.zero);

        // El que quedó lejos y se puede traer al estacionamiento donde estás parado (el del taller o el de un corral abierto),
        // o ninguno. donde y rumbo: cómo queda.
        public Vehiculo ParaTraer(GameState s, Vector3 jugador, out Vector2 donde, out float rumbo)
        {
            foreach (var v in Orden)
            {
                if (!Hay(v) || De(v).Montado) continue;
                var l = LugarDe(v);
                if (l)
                {
                    donde = new Vector2(l.position.x, l.position.z); rumbo = l.eulerAngles.y * Mathf.Deg2Rad;
                    if (Vehiculos.SePuedeTraer(jugador, De(v).Pos, donde)) return v;
                }
                for (int c = Bahias.Primera; c < Corrales.Cuantos; c++)
                {
                    donde = Bahias.Lugar(c, v); rumbo = Bahias.Rumbo(c);
                    if (Bahias.Abierta(s, c) && Vehiculos.SePuedeTraer(jugador, De(v).Pos, donde)) return v;
                }
            }
            donde = default; rumbo = 0;
            return Vehiculo.Ninguno;
        }
        static readonly Vehiculo[] Orden = { Vehiculo.Cuatri, Vehiculo.Bici };

        void LateUpdate()
        {
            var g = Game.I; if (!g || !g.player) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (bici && bici.gameObject.activeSelf) bici.Seguir(g.player, dt);
            if (cuatri && cuatri.gameObject.activeSelf) cuatri.Seguir(g.player, dt);
            if (acoplado && acoplado.gameObject.activeSelf) { acoplado.Seguir(cuatri, g.player, dt); acoplado.Mostrar(g.S); }
        }
    }
}
