// Con un local abierto la cámara se corre para mirar el mostrador al costado del mueble de compras (CamaraLocal.cs), y
// vuelve a los ojos al cerrarlo. Usa la misma cámara prestada que el blackjack (PlayerController.arriba).
using UnityEngine;

namespace Cosecha
{
    public sealed partial class Game
    {
        float localT; Local localMira = Local.Ninguno;

        // Mientras se mira un local (o la cámara está yendo o volviendo) no se ve ni la mano ni el cuerpo.
        public bool MirandoLocal => localT > 0 || agarreK > 0;

        void LocalTick(float dt)
        {
            var abierto = LocalAbierto;
            if (abierto != Local.Ninguno && !Abajo) localMira = abierto;
            float hacia = abierto != Local.Ninguno && !Abajo ? 1 : 0;
            localT = Opciones.Actual.menosMovimiento ? hacia : Mathf.MoveTowards(localT, hacia, dt / CamaraLocal.Tarda);
            player.arribaFov = localT > 0 ? CamaraLocal.Fov : 0;
            if (localT <= 0) return;
            player.arriba = localT;
            var o = Pueblo.Mostrador(localMira); float piso = GroundShape.Height(o.x, o.y);
            Vector3 ojo = CamaraLocal.Mundo(localMira, CamaraLocal.Ojo(localMira), piso), foco = CamaraLocal.Mundo(localMira, CamaraLocal.Foco(localMira), piso);
            player.arribaPos = ojo;
            player.arribaRot = CamaraLocal.Mira(ojo, foco, hud ? hud.Libre : 0.42f, player.cam ? player.cam.aspect : 16f / 9f);
        }

        // Dónde termina la cabeza del Gordo, para su globo.
        static readonly Vector3 CabezaGordo = new Vector3(0, 1.98f, -0.75f);
        void LateUpdate()
        {
            if (localT > 0 && localMira == Local.Club && hud) hud.GloboEn(CamaraLocal.Mundo(Local.Club, CabezaGordo, 0));
        }

        // Esc o la E con la libreta abierta: primero se cierra la libreta.
        bool CierraLibreta()
        {
            if (ui.Top != UiPanel.Mostrador || !hud || !hud.LibretaAbierta) return false;
            hud.VerLibreta(false); return true;
        }
    }
}
