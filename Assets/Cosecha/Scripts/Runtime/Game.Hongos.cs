// Línea hongos (25/12): lo que Game necesita para la galería de hongos. Las paradas del montacargas (E el viaje de
// siempre, H la otra parada), en qué nivel de la cueva estás, la reja del pozo y la luz de abajo.
// La lógica pura está en Cueva.cs (paradas) y Hongos.cs (cultivo); lo que se ve, en HongosVista.cs.
using UnityEngine;

namespace Cosecha
{
    public sealed partial class Game
    {
        [Header("La galería de hongos (línea hongos)")]
        public HongosVista hongos;

        // En qué nivel estás parado: 0 el campo, 1 las macetas, 2 los hongos.
        public int NivelJugador => cueva && !EnCasa ? Cueva.Nivel(cueva.suelo - player.transform.position.y) : Cueva.ParadaCampo;
        public bool EnHongos => EnCueva && NivelJugador == Cueva.ParadaHongos;
        // El montacargas está quieto en tu parada.
        public bool McAca => Mc.En == NivelJugador;
        // Está en tu parada o, con tres paradas, quieto en otra (se lo llama con E).
        bool McAlAlcance => McAca || (!Mc.Viajando && Cueva.HongosAbiertos(S));
        int paradaAlBajar = Cueva.ParadaMacetas, cargaDesde = Cueva.ParadaMacetas;
        bool hongosVistos;

        // A dónde lleva la H desde donde estás (-1 si no hay otra parada): del campo y de las macetas, a los hongos;
        // de los hongos, a las macetas. La E hace el viaje de siempre: campo ↔ macetas, y de los hongos al campo.
        public int OtraParadaDestino => !Cueva.HongosAbiertos(S) ? -1 : NivelJugador == Cueva.ParadaHongos ? Cueva.ParadaMacetas : Cueva.ParadaHongos;

        public void OtraParada()
        {
            if (!cueva || Montado || Mc.Viajando || EnCasa || Fundiendo || OtraParadaDestino < 0) return;
            if (EnCueva)
            {
                if (!NearMontacargas) return;
                if (McAca) MontarA(OtraParadaDestino);
                else if (Mc.IrA(NivelJugador)) sfx?.MontacargasArranca();
            }
            else if (NearTrampilla) Trampilla(Cueva.ParadaHongos);
        }

        // El piso de la cueva donde estás parado: el mapa de alturas en las macetas, plano en los hongos.
        float PisoCueva(float x, float z) => EnHongos && hongos ? hongos.PisoY : cueva.PisoEn(x, z);

        // La jaula llega a donde estás parado: te corrés para adelante, hacia la galería.
        void FueraDeLaJaula()
        {
            var fuera = cueva.Centro + new Vector3(0, 0, Cueva.Plat / 2 + 0.8f);
            fuera.y = PisoCueva(fuera.x, fuera.z) + 0.05f;
            player.Teleport(fuera, player.yaw, 0);
        }

        // Después de una compra: la del nivel abre la parada de abajo.
        void HongosCompra(string key)
        {
            if (key == Macetas.KeyNivel && Cueva.HongosAbiertos(S))
            {
                Mc.Abrir(Cueva.Paradas(S));
                hud?.Toast("El montacargas ahora baja hasta la galería de hongos. Junto a la jaula: E el viaje de siempre, H la otra parada.", 7);
            }
        }

        // E en la galería, lejos del montacargas.
        void HongosE()
        {
        }

        void HongosTick(float dt)
        {
            if (!cueva || !hongos) return;
            hongos.Sync(Mc, dt);
            // la reja se abre para que pase la jaula: si estás parado encima, te corrés
            if (Mc.PorLaReja && !Montado && EnCueva && NivelJugador == Cueva.ParadaMacetas && EnLaJaula) FueraDeLaJaula();
            if (EnCasa) return;   // la casa pone su propia luz
            float prof = cueva.suelo - player.transform.position.y;
            hongos.Ambiente(Cueva.HundidoHongos(prof), cueva);
            if (EnHongos && !Montado && !hongosVistos)
            {
                hongosVistos = true;
                hud?.Toast("La galería de hongos. Acá abajo no hay lámparas: lo que brilla, crece.", 6);
            }
        }

        void HongosReset()
        {
            hongosVistos = false; paradaAlBajar = Cueva.ParadaMacetas; cargaDesde = Cueva.ParadaMacetas;
            HongosSync();
        }

        // Después de cargar, reiniciar o tocar la partida en bloque: lo de abajo vuelve a leerla.
        void HongosSync()
        {
            if (!hongos) return;
            Mc.Abrir(Cueva.Paradas(S));
            hongos.Sync(Mc, 0);
        }
    }
}
