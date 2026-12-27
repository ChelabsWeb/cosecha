// Línea movil: la bici y el cuatriciclo dentro del juego (Vehiculos.cs, VehiculosVista.cs).
// Game.cs solo llama: MovilStart (Start), MovilE (la cadena de la E), MovilTick (antes de mover al jugador),
// MovilCompra (Buy), MovilSync (ResetGame y AdminSync) y lee ManosLibres en la línea del clic de cosechar.
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cosecha
{
    public sealed partial class Game
    {
        public VehiculosVista vehiculos;

        public Vehiculo EnVehiculo => player ? player.vehiculo : Vehiculo.Ninguno;
        public bool Rodando => EnVehiculo != Vehiculo.Ninguno;
        // Arriba de la bici no se aspira, corta ni arranca (Vehiculos.Cosecha); tirar a la tolva sigue andando.
        bool ManosLibres => Vehiculos.Cosecha(EnVehiculo);

        float avisoMovilCd, bocinaCd; Traba avisoMovil;
        bool explicoBici, explicoCuatri;
        const float AvisoCada = 3.5f;          // segundos entre dos avisos iguales

        void MovilStart()
        {
            if (!vehiculos) return;
            vehiculos.Sync(S, true, false);
            player.Trabado += MovilAviso;
            TerceraAplicar();
        }

        // El mundo vuelve a leer la partida. reset: todos a su lugar y vos de a pie.
        void MovilSync(bool reset)
        {
            if (!vehiculos) return;
            if (Rodando && (reset || !Vehiculos.Tiene(S, EnVehiculo))) Soltar();
            vehiculos.Sync(S, reset, false);
            if (reset) { explicoBici = explicoCuatri = false; volcado.Cortar(); }
        }

        void MovilCompra(string key)
        {
            if (key == Acoplado.Item) { AcopladoCompra(); return; }
            if (key.StartsWith("corral")) vehiculos?.SyncBahias(S);
            var v = Vehiculos.De(key);
            if (v == Vehiculo.Ninguno || !vehiculos) return;
            vehiculos.Sync(S, false, true);
            var x = vehiculos.De(v);
            if (x) fx?.Burst(x.Pos + Vector3.up * 0.8f, 16, Fx.CoinColors, 3f);
            hud?.Toast(Vehiculos.Compra(v), 6f);
        }

        // ---------- la E ----------
        // El vehículo al alcance para subirte, o ninguno.
        public Vehiculo VehiculoCerca
        {
            get
            {
                if (!vehiculos || Abajo || Rodando || fumada != null) return Vehiculo.Ninguno;
                return vehiculos.Cerca(player.transform.position, Mira);
            }
        }
        // El que quedó lejos y estás parado en su lugar: se puede traer.
        public Vehiculo VehiculoParaTraer => !vehiculos || Abajo || Rodando ? Vehiculo.Ninguno : vehiculos.ParaTraer(S, player.transform.position, out _, out _);

        // Arriba, la E siempre es bajarte. De a pie: subirte al que mirás o traer el que quedó lejos.
        public bool MovilE()
        {
            if (!vehiculos || Fundiendo) return false;
            if (Rodando) { Bajarse(); return true; }
            var v = VehiculoCerca;
            if (v != Vehiculo.Ninguno) { Subirse(v); return true; }
            if (Abajo) return false;
            v = vehiculos.ParaTraer(S, player.transform.position, out var donde, out float rumbo);
            if (v != Vehiculo.Ninguno) { Traer(v, donde, rumbo); return true; }
            return false;
        }

        public void Subirse(Vehiculo v)
        {
            var x = vehiculos ? vehiculos.De(v) : null;
            if (!x || !x.gameObject.activeSelf || Rodando) return;
            if (Saco != Extra.Nada) Sacar(Extra.Nada);            // la manguera y la gomera, de a pie
            if (!Vehiculos.Cosecha(v)) { ClearTargets(); prog = 0; }
            var p = x.Pos;
            player.Teleport(new Vector3(p.x, p.y + 0.05f, p.z), player.yaw, player.pitch);
            player.Subir(v, x.Rumbo);
            x.Montar(true);
            sfx?.Subir(v);
            bool ya = v == Vehiculo.Bici ? explicoBici : explicoCuatri;
            if (!ya) hud?.Toast(Vehiculos.ComoSeManeja(v), 6f);
            if (v == Vehiculo.Bici) explicoBici = true; else explicoCuatri = true;
        }

        // Queda donde lo dejás; vos, parado al costado (o atrás, si los costados están tapados).
        public void Bajarse()
        {
            var v = EnVehiculo; if (v == Vehiculo.Ninguno) return;
            var p = player.transform.position; float rumbo = player.marcha.rumbo;
            Soltar();
            for (int i = 0; i < Vehiculos.Bajadas; i++)
            {
                var b = Vehiculos.Bajada(v, new Vector2(p.x, p.z), rumbo, i, v == Vehiculo.Cuatri && HayAcoplado);
                var q = new Vector3(b.x, GroundShape.Height(b.x, b.y) + 0.05f, b.y);
                if (Vehiculos.CruzaValla(new Vector2(p.x, p.z), b) || !Libre(q)) continue;
                player.Teleport(q, player.yaw, player.pitch);
                break;
            }
            sfx?.Bajar(v);
        }

        // Sin sonido ni lugar: el vehículo queda donde está y vos de a pie, parado ahí mismo.
        void Soltar()
        {
            var v = EnVehiculo; if (v == Vehiculo.Ninguno) return;
            var x = vehiculos ? vehiculos.De(v) : null;
            var p = player.transform.position; float rumbo = player.marcha.rumbo;
            player.Bajar();
            if (x) x.Estacionar(p, rumbo, false);
        }

        // ¿Entra un jugador parado ahí? Ni adentro de una valla, ni de una pared, ni fuera del campo.
        static bool Libre(Vector3 pies)
        {
            if (GroundShape.Radio(pies.x, pies.z) > GroundShape.PlayLim - 0.4f) return false;
            return !Physics.CheckCapsule(pies + Vector3.up * 0.75f, pies + Vector3.up * 1.4f, 0.33f, ~0, QueryTriggerInteraction.Ignore);
        }

        void Traer(Vehiculo v, Vector2 donde, float rumbo)
        {
            // cargado no: volcarlo es ir a buscarlo
            if (v == Vehiculo.Cuatri && Acoplado.Tiene(S) && Acoplado.Carga(S) > 0) { hud?.Toast(Acoplado.ConCarga, 4f); sfx?.Thud(); return; }
            vehiculos.Estacionar(v, donde, rumbo, true);
            sfx?.Traer();
            hud?.Toast(Vehiculos.Trajiste(v), 3f);
        }

        // El panel de admin: te lo deja adelante, lo tengas o no.
        public void AdminVehiculo(Vehiculo v)
        {
            if (!vehiculos || v == Vehiculo.Ninguno) return;
            if (Abajo) { hud?.Toast("Los vehículos andan arriba, en la chacra.", 3f); return; }
            if (Rodando) Soltar();
            Vehiculos.Dar(S, v);
            vehiculos.Sync(S, false, false);
            var p = player.transform.position; var f = Mira;
            var x = vehiculos.De(v);
            x.Estacionar(p + new Vector3(f.x, 0, f.y) * 1.8f, player.yaw + Mathf.PI * 0.5f, true);
            if (v == Vehiculo.Cuatri && vehiculos.acoplado) vehiculos.acoplado.Enderezar(x);
            if (x.choque) x.choque.enabled = false;
            AdminSync();
        }

        // ---------- cada cuadro ----------
        void MovilTick(float dt)
        {
            TerceraTick(dt);
            PistaccioTick(dt);   // línea mascota (Game.Pistaccio.cs)
            avisoMovilCd -= dt; bocinaCd -= dt;
            AcopladoTick(dt);   // Game.Acoplado.cs
            var v = EnVehiculo;
            if (v == Vehiculo.Ninguno) return;
            if (!Vehiculos.Tiene(S, v) || EnCasa || EnCueva || Montado) { Soltar(); return; }
            var kb = Keyboard.current; var mouse = Mouse.current;
            if (!Vehiculos.Extras(v) && Saco != Extra.Nada) { Sacar(Extra.Nada); MovilAviso(Traba.Extras); }
            if (!ui.Any && kb != null)
            {
                if (Extras.Alguna(S) && (kb.digit2Key.wasPressedThisFrame || kb.digit3Key.wasPressedThisFrame)) MovilAviso(Traba.Extras);
                if (kb.spaceKey.wasPressedThisFrame) Bocina();
            }
            if (!ui.Any && !ManosLibres && fumada == null && ((mouse != null && mouse.leftButton.wasPressedThisFrame) || (kb != null && kb.fKey.wasPressedThisFrame) || forzarAspirar))
                MovilAviso(Traba.Cosechar);
            float tope = Economy.Speed(S.Lv("zap")) * RelojHallazgos.VelMult * Vehiculos.VelMult(v);
            sfx?.SetRodar(v, tope > 0 ? player.marcha.rapidez / tope : 0, player.marcha.rodado);
        }

        void Bocina()
        {
            var v = EnVehiculo;
            if (bocinaCd > 0) return;
            bocinaCd = 0.45f;
            sfx?.Bocina(v);
            PistaccioBocina();   // al lado de Pistaccio, lo asusta (Game.Pistaccio.cs)
            // con las zapatillas con resorte, Espacio saltaba la valla: arriba no, y se avisa si la tenés enfrente
            var p = player.transform.position; var f = Vehiculos.Rumbo(player.marcha.rumbo);
            var p2 = new Vector2(p.x, p.z);
            if (S.Has(Salto.Item) && (Corrales.En(p2 + f * 1.8f) >= 0) != (Corrales.En(p2) >= 0)) MovilAviso(Traba.Saltar);
        }

        // Lo que el vehículo no deja hacer, dicho una vez cada tanto (no en cada cuadro que empujás contra la tranquera).
        void MovilAviso(Traba t)
        {
            if (!Rodando) return;
            if (avisoMovilCd > 0 && avisoMovil == t) return;
            avisoMovil = t; avisoMovilCd = AvisoCada;
            hud?.Toast(Vehiculos.Aviso(EnVehiculo, t), 3.5f);
            if (t == Traba.Corral || t == Traba.Cosechar) sfx?.Thud();
        }
    }
}
