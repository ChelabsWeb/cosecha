// La llegada en bote dentro del juego (Bote.cs, BoteVista.cs). Mientras navegás no corre nada más: ni la cuota, ni los
// encargos, ni el Gordo. Se saltea con T, como los primeros pasos. Las partidas guardadas ya llegaron (GameState.llego).
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cosecha
{
    public sealed partial class Game
    {
        public BoteVista bote;
        public Viaje ViajeAhora { get; private set; }
        public bool EnBote => ViajeAhora != null;
        Vector3 dondeSiempre; float dondeYaw; bool dondeListo, remolinea; Vector3 saltoDe;
        [System.NonSerialized] public Vector2 forzarBote;      // las capturas manejan sin teclado: (timón, gas)

        // En Start: una partida que todavía no llegó arranca en el mar.
        void BoteStart()
        {
            dondeSiempre = player.transform.position; dondeYaw = player.yaw; dondeListo = true;
            if (bote) bote.Amarrar();
            if (!S.llego) Embarcar();
        }

        public void Embarcar()
        {
            if (!bote) { S.llego = true; return; }
            ViajeAhora = new Viaje(); remolinea = false;
            if (bote.choque) bote.choque.enabled = false;
            bote.Poner(ViajeAhora.pos, ViajeAhora.rumbo, 0, 0, 1f);
            player.Teleport(bote.pies.position, ViajeAhora.rumbo, -0.05f);
            player.montura = bote.pies; player.monturaLocal = Vector3.zero;
            player.marcha = Vehiculos.Arranque(ViajeAhora.rumbo);
            TerceraAplicar();
        }

        // Al empezar de cero o al saltear: de pie, en el lugar de siempre.
        void BoteReset()
        {
            if (!EnBote) return;
            ViajeAhora = null; player.montura = null; player.marcha.rapidez = 0;
            bote.Amarrar();
            if (dondeListo) player.Teleport(dondeSiempre, dondeYaw, -0.18f);
            TerceraAplicar();
        }

        // Al final de ResetGame: la partida nueva también llega en bote (las pruebas automáticas, no).
        void BoteDeNuevo() { if (GameState.NoSave) S.llego = true; else if (!S.llego) Embarcar(); }

        void BoteTeclas(Keyboard kb)
        {
            if (kb.f1Key.wasPressedThisFrame) ToggleAdmin();
            if (kb.escapeKey.wasPressedThisFrame) Escape();
            if (kb.nKey.wasPressedThisFrame && musica) RadioE();
            if (kb.mKey.wasPressedThisFrame) { bool callar = sfx ? !sfx.muted : !(musica && musica.muted); if (sfx) sfx.muted = callar; if (musica) musica.muted = callar; }
            if (kb.tKey.wasPressedThisFrame) SaltearViaje();
        }
        public void SaltearViaje() { if (EnBote && ViajeAhora.fase != FaseBote.Llego) Fundir(() => { if (EnBote) { ViajeAhora.Ya(); Desembarcar(); } }); }

        // Cada cuadro arriba del bote. En pausa (o en el inicio) solo se mece.
        void BoteTick(float dt, bool quieto)
        {
            var vj = ViajeAhora; var kb = Keyboard.current; float gas = 0, giro = 0;
            if (!quieto)
            {
                vj.Largar();
                if (!ui.Any && kb != null)
                {
                    gas = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1 : 0) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1 : 0);
                    giro = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
                }
                if (forzarBote != Vector2.zero) { giro = forzarBote.x; gas = forzarBote.y; }
                float antes = vj.rumbo; var fase = vj.fase;
                if (vj.Tick(gas, giro, dt)) { sfx?.TocaMuelle(); player.shake = Mathf.Max(player.shake, 0.35f); }
                if (fase == FaseBote.Navega) player.yaw += Mathf.DeltaAngle(antes * Mathf.Rad2Deg, vj.rumbo * Mathf.Rad2Deg) * Mathf.Deg2Rad * 0.8f;   // la vista dobla con el bote
                if (vj.fase == FaseBote.Salta && fase != FaseBote.Salta) { saltoDe = bote.pies.position; sfx?.Subir(Vehiculo.Bici); }
            }
            bote.Poner(vj.pos, vj.rumbo, vj.v, vj.timon, dt);
            player.marcha.rumbo = vj.rumbo; player.marcha.rapidez = vj.v; player.marcha.manillar = vj.timon * Vehiculos.ManillarMax * 0.5f;
            if (vj.fase == FaseBote.Salta)
            {
                // del asiento a las tablas, con un arco
                player.montura = null;
                player.Teleport(Bote.Salto(saltoDe, PieMuelle, vj.t / Bote.SaltaDura), player.yaw, player.pitch);
            }
            else if (vj.fase == FaseBote.Llego) { Desembarcar(); return; }
            else player.Tick(dt, 0);
            TerceraTick(dt);
            field.Tick(dt, S, player.transform.position, targets, null, 0);
            sfx?.SetBote(quieto ? 0 : 0.25f + 0.75f * Mathf.Clamp01(vj.v / Bote.AFondo));
            if (!quieto && vj.v > 3f) Salpica(vj, dt);
        }
        static Vector3 PieMuelle => new Vector3(Bote.Baja.x, Isla.MuelleAlto + 0.04f, Bote.Baja.y);

        float salpicaT; static readonly Color[] Espuma = { new Color(1, 0.98f, 0.93f), new Color(0.86f, 0.95f, 0.94f) };
        void Salpica(Viaje vj, float dt)
        {
            salpicaT -= dt; if (salpicaT > 0) return;
            salpicaT = 0.09f;
            Vector3 f = new Vector3(Mathf.Sin(vj.rumbo), 0, Mathf.Cos(vj.rumbo)), der = new Vector3(f.z, 0, -f.x), c = new Vector3(vj.pos.x, Isla.Mar + 0.05f, vj.pos.y);
            float lado = Random.value < 0.5f ? -1 : 1;
            fx?.Burst(c + f * 1.35f + der * lado * 0.62f, vj.v > 7f ? 4 : 2, Espuma, 1.3f);
            fx?.Burst(c - f * 2.3f, 2, Espuma, 1.1f);
        }

        void Desembarcar()
        {
            ViajeAhora = null; player.montura = null; player.marcha.rapidez = 0; player.velocity = Vector3.zero;
            bote.Amarrar();
            player.Teleport(PieMuelle, player.yaw, player.pitch);
            // si estabas mirando para cualquier lado, te deja de cara a la isla
            if (Mathf.Abs(Mathf.DeltaAngle(player.yaw * Mathf.Rad2Deg, 90f)) > 70f) player.yaw = Mathf.PI / 2;
            S.llego = true; S.Save();
            TerceraAplicar(); ApplyUi();
            hud?.Toast("Seguí el sendero: termina en el club.", 6f);
        }
    }
}
