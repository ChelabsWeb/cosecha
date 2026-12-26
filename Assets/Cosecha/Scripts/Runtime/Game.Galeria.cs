// Línea cueva (enjambre, 25/12): lo que la galería grande y las razas de cueva le suman a Game.
// Va aparte de Game.cs; allá solo quedan las llamadas.
using UnityEngine;

namespace Cosecha
{
    public sealed partial class Game
    {
        // ---------- panel de admin ----------
        // Una raza de cueva distinta en cada grupo prendido (solo las abiertas).
        public void AdminRazasCueva()
        {
            int n = Macetas.Repartir(S);
            hud?.Toast(n > 0 ? "Una raza de cueva en cada grupo. Arrancan de cero." : "Ya estaban repartidas, o falta prender grupos y abrir razas.", 4);
            if (n > 0) AdminSync();
        }

        // Llena lo que llevás encima con la raza de cueva más cara que tengas abierta.
        public void AdminTanqueCueva()
        {
            int n = Economy.Capacity(S) - S.bag;
            if (n > 0) TankAdd(Macetas.MejorRaza(S), n);
            hud?.RefreshAdmin();
        }

        // ---------- la vagoneta y las geodas (Vagoneta.cs, Geodas.cs) ----------
        [Header("La galería (línea cueva)")]
        public VagonetaVista vagoneta;
        public GeodasVista geodas;
        public GoterasVista goteras;           // el adorno que se mueve (Goteras.cs, Murcielagos.cs): no toca la plata
        public MurcielagosVista murcielagos;
        readonly Picada picada = new Picada();
        const float BrilloGeodas = 18f;   // hasta qué distancia chispean las geodas enteras
        bool vagonetaVista;
        [System.NonSerialized] public float forzarVagoneta;   // las capturas automáticas: el mando sin teclado (+1 / -1)
        public bool UsarECueva() => TeclaECueva();

        public bool EnVagoneta => vagoneta && vagoneta.Montada;
        public bool NearVagoneta => vagoneta && vagoneta.Lista && EnCueva && !EnVagoneta && !Fundiendo
                                    && Vagoneta.AlAlcance(player.transform.position, vagoneta.transform.position);
        Vector3 Ojos => player.transform.position + Vector3.up * player.eyeHeight;
        public int GeodaCerca => geodas && EnCueva && !Fundiendo ? geodas.Cerca(S, Ojos, Geodas.Alcance) : -1;
        public int GeodaFaltan => picada.Faltan(GeodaCerca);

        // La E de abajo, antes que el montacargas, el tablero y la cama. Verdadero si la usó.
        bool TeclaECueva()
        {
            if (!EnCueva) return false;
            if (EnVagoneta) { BajarDeLaVagoneta(); return true; }
            if (NearMontacargas || NearTablero || NearCama) return false;
            if (NearVagoneta) { SubirALaVagoneta(); return true; }
            int gi = GeodaCerca;
            if (gi >= 0) { PicarGeoda(gi); return true; }
            return false;
        }

        public void SubirALaVagoneta()
        {
            if (!vagoneta || !vagoneta.Subir(player)) return;
            sfx?.Thud();
            if (!vagonetaVista) { vagonetaVista = true; hud?.Toast("La vagoneta da la vuelta a toda la galería. Desde arriba se cosecha igual.", 6); }
        }

        public void BajarDeLaVagoneta()
        {
            if (!EnVagoneta) return;
            // del lado del salón, que siempre hay lugar
            var centro = Vector3.zero; int n = 0;
            foreach (var m in vagoneta.marcas) { centro += m; n++; }
            centro /= Mathf.Max(1, n);
            float lado = Vector3.Dot(centro - vagoneta.transform.position, vagoneta.Lado) >= 0 ? 1 : -1;
            var p = vagoneta.Bajar(lado);
            p.y = cueva ? cueva.PisoEn(p.x, p.z) + 0.05f : p.y;
            player.Teleport(p, player.yaw, player.pitch);
            sfx?.Thud();
        }

        void PicarGeoda(int i)
        {
            geodas.Golpe(i);
            var at = geodas.Pos(i);
            player.shake = Mathf.Max(player.shake, 0.25f);
            if (!picada.Golpe(i)) { sfx?.Thud(); fx?.Chispas(at, 8); return; }
            float premio = Geodas.Romper(S, i, Random.value, Random.value, out bool dorada);
            geodas.Sync(S);
            sfx?.Pop(); sfx?.Cash(dorada ? 12 : 4);
            fx?.Chispas(at, dorada ? 40 : 18);
            hud?.Toast(dorada ? $"Geoda dorada. Adentro había {Economy.Money(premio)}." : $"Geoda partida: {Economy.Money(premio)} en cristales.", dorada ? 5 : 3);
            S.Save();
        }

        // Una vez por cuadro, después del montacargas.
        void GaleriaTick(float dt)
        {
            if (vagoneta && vagoneta.Lista)
            {
                if (EnVagoneta && (!EnCueva || Montado)) vagoneta.Bajar(1);   // te sacaron de abajo (admin, partida nueva)
                float mando = 0;
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (EnVagoneta && kb != null && !ui.Any && !Fundiendo) mando = (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0);
                if (EnVagoneta && forzarVagoneta != 0) mando = forzarVagoneta;
                float d = vagoneta.Tick(dt, mando);
                if (Mathf.Abs(d) > 0 && vagoneta.Junta() && (EnVagoneta || Flat(player.transform.position - vagoneta.transform.position) < 12f)) sfx?.Cambio();
            }
            if (geodas)
            {
                Geodas.Tick(S, dt, geodas.Huecos);
                geodas.Sync(S);   // barato, y así una partida nueva o cargada queda al día sola
                // un brillito cada tanto en alguna geoda entera que tengas cerca, para que se dejen ver en la penumbra
                if (EnCueva && fx && geodas.Huecos > 0)
                {
                    int i = Random.Range(0, geodas.Huecos);
                    var at = geodas.Pos(i); var a = Ojos - at;
                    if (!Geodas.Rota(S, i) && a.sqrMagnitude < BrilloGeodas * BrilloGeodas) fx.Sparkle(at + a.normalized * 0.4f + Vector3.up * 0.15f, dt * 3f);
                }
            }
            AdornoTick(dt);
        }

        // Las goteras y los murciélagos: solo con vos abajo (arriba no se ven ni se oyen).
        void AdornoTick(float dt)
        {
            if (!EnCueva) return;
            var pies = player.transform.position;
            if (goteras) goteras.Tick(dt, Ojos, sfx, fx);
            if (murcielagos) murcielagos.Tick(dt, pies, EnVagoneta, vagoneta ? vagoneta.transform.position : pies, sfx);   // la vagoneta quieta no asusta a nadie
        }

        // ---------- admin ----------
        public void AdminMurcielagos()
        {
            if (!murcielagos) return;
            if (!EnCueva) { hud?.Toast("Los murciélagos están abajo, en la cueva. Bajá primero.", 4); return; }
            murcielagos.Espantar();
            ToggleAdmin();
        }

        public void AdminVagoneta()
        {
            if (!vagoneta || !vagoneta.Lista || !EnCueva) { hud?.Toast("La vagoneta está abajo, en la cueva. Bajá primero.", 4); return; }
            if (EnVagoneta) return;
            ToggleAdmin();
            SubirALaVagoneta();
        }

        public void AdminGeodas()
        {
            if (!geodas) return;
            int n = Geodas.Reponer(S, geodas.Huecos);
            geodas.Sync(S); S.Save();
            hud?.Toast(n > 0 ? $"Volvieron {n} geodas a la pared." : "Las geodas ya estaban todas enteras.", 4);
            hud?.RefreshAdmin();
        }
    }
}
