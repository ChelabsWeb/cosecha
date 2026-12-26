// Línea hongos (25/12): lo que Game necesita para la galería de hongos. Las paradas del montacargas (E el viaje de
// siempre, H la otra parada), en qué nivel de la cueva estás, la reja del pozo, la luz de abajo, el cultivo que crece,
// la canasta (clic izquierdo apretado: junta todo lo maduro del abanico de adelante) y la venta por la jaula.
// La lógica pura está en Cueva.cs (paradas) y Hongos.cs (cultivo y canasta); lo que se ve, en HongosVista.cs.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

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
        public int OtraParadaDestino => Cueva.OtraParada(Cueva.HongosAbiertos(S), NivelJugador);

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

        // ---------- el cultivo y la canasta (Hongos.cs) ----------
        public readonly Cultivo Cultivo = new Cultivo(System.Environment.TickCount);
        readonly List<int> juntados = new List<int>(64);
        int cargaHongos;                      // de lo que hay en la jaula, cuántos son hongos
        float tragoT, llenaT;
        bool manoOculta;
        [System.NonSerialized] public bool forzarCanasta;   // las pruebas (y los controles táctiles) aprietan por vos
        public bool Juntando { get; private set; }
        public bool NearTableroHongos => EnHongos && !Montado && hongos && hongos.tableroSpot && Flat(player.transform.position - hongos.tableroSpot.position) < 1.9f;
        // A dónde vuelan los hongos que juntás: abajo a la derecha, donde está la canasta.
        Vector3 BocaCanasta => player.cam ? player.cam.transform.TransformPoint(0.3f, -0.34f, 0.55f) : player.transform.position + Vector3.up;

        // Después de una compra: la del nivel abre la parada de abajo; las del tablero de hongos se ven en la galería.
        void HongosCompra(string key)
        {
            if (key == Macetas.KeyNivel && Cueva.HongosAbiertos(S))
            {
                Mc.Abrir(Cueva.Paradas(S));
                hongos?.SyncCanteros(S);
                hud?.Toast("El montacargas ahora baja hasta la galería de hongos. Junto a la jaula: E el viaje de siempre, H la otra parada.", 7);
                return;
            }
            if (!Hongos.Es(key)) return;
            hongos?.SyncCanteros(S);
            int e = Hongos.EspecieDe(key);
            if (e >= 0)
            {
                int n = Hongos.Canteros(S, e);
                Cultivo.Plantar(e, n - 1);   // el cantero nuevo arranca de cero: lo ves crecer
                if (hongos && hongos.Armado) fx?.Burst(hongos.Lugar(Cultivo.Indice(e, n - 1, 5)) + Vector3.up * 0.5f, 14, Fx.CoinColors, 2.5f);
                hud?.Toast(n == 1 ? $"{Hongos.Nombres[e]}. {Hongos.Frases[e]}" : $"{Hongos.Nombres[e]}: ya son {n * Hongos.PorCantero} hongos.", 5);
            }
            else if (key == Hongos.KeyRiego) hud?.Toast($"{Hongos.Riegos[Hongos.Riego(S)]} andando. Humedad {Hongos.Pct(Hongos.Humedad(S))}: acá abajo, cuanto más mojado, mejor.", 5);
            else if (key == Hongos.KeyCanasta) hud?.Toast($"{Hongos.Canastas[Mathf.Clamp(S.Lv(Hongos.KeyCanasta), 0, Hongos.Canastas.Length - 1)]}: entran {Hongos.Cap(S)} hongos.", 4);
            else if (key == Hongos.KeyAbanico) hud?.Toast($"Ahora juntás a {Economy.Num(Hongos.Radio(S), 1)} m. Un brazo así no lo tiene ni el Gordo.", 4);
        }

        // E en la galería, lejos del montacargas.
        void HongosE()
        {
            if (NearTableroHongos) OpenTablero(true);
        }

        // La canasta se vuelca en la jaula (se suma a la carga). Falso si no había nada o la jaula no recibe.
        bool VolcarCanasta()
        {
            if (Hongos.EnCanasta(S) <= 0 || !Carga.Entra(S)) return false;
            int n = Hongos.Vaciar(S, out float v);
            Carga.Cargar(S, n, v); cargaHongos += n;
            sfx?.Pop(); if (cueva && cueva.plataforma) fx?.Burst(JaulaBoca, Mathf.Clamp(n / 4, 6, 26), Fx.CoinColors, 2.2f);   // el volcado se ve y se oye
            return true;
        }

        // Lo que lleva la jaula, dicho en palabras: cogollos, hongos o las dos cosas.
        string CargaTexto(int n) => Hongos.CargaTexto(n, cargaHongos);

        // Se vendió la carga: de los n, cuántos eran hongos (y van a su cuenta, no a la de cogollos).
        int HongosVendidos(int n)
        {
            int h = Hongos.DeLaCarga(n, cargaHongos);
            cargaHongos = 0; S.hongosVendidos += h;
            return h;
        }

        void HongosTick(float dt)
        {
            if (!cueva || !hongos) return;
            if (!hongos.Armado) { hongos.Armar(); hongos.SyncCanteros(S); }
            hongos.Sync(Mc, dt);
            // la reja se abre para que pase la jaula: si estás parado encima, te corrés
            if (Mc.PorLaReja && !Montado && EnCueva && NivelJugador == Cueva.ParadaMacetas && EnLaJaula) FueraDeLaJaula();
            if (Hongos.Abierto(S)) Cultivo.Tick(S, dt);   // crecen aunque no estés mirando
            // subís al campo con la canasta: va a la jaula y se vende al llegar
            if (Montado && Mc.Viajando && Mc.Destino < 0.01f && VolcarCanasta()) hud?.Toast("La canasta sube con vos: arriba se vende.", 3);

            bool abajo = EnHongos && !Montado, canasta = abajo && fumada == null;
            if (viewModel && manoOculta != canasta) { manoOculta = canasta; viewModel.gameObject.SetActive(!canasta); }
            var mouse = Mouse.current; var kb = Keyboard.current;
            bool puedeJuntar = canasta && !ui.Any && !Paused;
            bool tocaJuntar = Gatillo(ref gatilloCanasta, mouse, kb, puedeJuntar);   // línea hud: mantener o alternar (Game.Hud.cs)
            Juntando = puedeJuntar && (forzarCanasta || tocaJuntar);
            tragoT -= dt; llenaT -= dt;
            if (Juntando && hongos.Armado)
            {
                juntados.Clear();
                var p = player.transform.position;
                int n = Cultivo.Barrer(S, hongos.Lugares, new Vector2(p.x, p.z), Mira, juntados);
                foreach (int marca in juntados)
                {
                    int i = Cultivo.Cual(marca), tipo = Cultivo.Tipo(marca), e = Cultivo.Especie(i);
                    hongos.Juntado(i);
                    if (tipo == Hongos.Normal) continue;
                    var at = hongos.Lugar(i) + Vector3.up * 0.4f;
                    fx?.Burst(at, tipo == Hongos.Dorado ? 22 : 12, tipo == Hongos.Dorado ? Fx.GoldColors : Fx.CoinColors, tipo == Hongos.Dorado ? 4f : 2.5f);
                    if (tipo == Hongos.Dorado) sfx?.Gold(); else sfx?.Justo();
                    hud?.Toast(tipo == Hongos.Dorado ? $"¡{Hongos.Nombres[e]} dorado! Vale {Economy.Money(Hongos.ValorDe(e, tipo))}."
                                                     : $"{Hongos.Nombres[e]} gigante: {Economy.Money(Hongos.ValorDe(e, tipo))}.", 4);
                }
                if (n > 0 && tragoT <= 0) { tragoT = 0.06f; sfx?.Gulp(Hongos.EnCanasta(S) / (float)Hongos.Cap(S)); }
                if (n == 0 && Hongos.Llena(S) && llenaT <= 0)
                {
                    llenaT = 3f; sfx?.Thud();
                    hud?.Toast("La canasta está llena. Volcala en la jaula del montacargas con R.", 3);
                }
            }

            if (EnCasa) return;   // la casa pone su propia luz
            float prof = cueva.suelo - player.transform.position.y, k = Cueva.HundidoHongos(prof);
            hongos.Ambiente(k, cueva);
            if (k > 0) hongos.Pintar(Cultivo, S, dt, BocaCanasta);
            if (abajo) HongosJugo(dt);
            hongos.Canasta(canasta, Hongos.EnCanasta(S) / (float)Hongos.Cap(S), Mathf.Clamp01(player.HorizontalSpeed / 4f), dt);
            if (abajo && !hongosVistos)
            {
                hongosVistos = true;
                hud?.Toast("La galería de hongos. Acá abajo no hay lámparas: lo que brilla, crece. Clic izquierdo apretado y caminá: la canasta junta todo.", 8);
            }
        }

        // Lo que se mueve en la galería aunque no hagas nada: esporas que suben de los hongos maduros que tenés cerca,
        // la llovizna del riego sobre los canteros y el brillo del dorado que espera (para que no se te pase).
        float esporaT, riegoT;
        void HongosJugo(float dt)
        {
            if (!hongos.Armado || !fx) return;
            var pies = player.transform.position;
            int plantados = Hongos.Plantados(S);
            if (plantados <= 0) return;
            esporaT -= dt;
            if (esporaT <= 0)
            {
                esporaT = 0.09f;
                // uno al azar de los plantados: si está maduro y a menos de 9 m, larga una espora
                for (int intento = 0; intento < 4; intento++)
                {
                    int e = Random.Range(0, Hongos.Especies), n = Hongos.Plantados(S, e);
                    if (n <= 0) continue;
                    int i = e * Hongos.PorEspecie + Random.Range(0, n);
                    if (!Cultivo.Maduro(i)) continue;
                    var at = hongos.Lugar(i);
                    if (Flat(at - pies) > 9f) continue;
                    fx.Espora(at + Vector3.up * 0.22f);
                    break;
                }
            }
            int riego = Hongos.Riego(S);
            riegoT -= dt;
            if (riego > 0 && riegoT <= 0)
            {
                riegoT = 0.5f / riego;
                int e = Random.Range(0, Hongos.Especies), n = Hongos.Plantados(S, e);
                if (n > 0)
                {
                    var at = hongos.Lugar(e * Hongos.PorEspecie + Random.Range(0, n));
                    if (Flat(at - pies) < 12f) fx.Salpicar(at + new Vector3(Random.Range(-0.4f, 0.4f), 0.35f, Random.Range(-0.3f, 0.3f)), riego);
                }
            }
            // el raro más cercano que está maduro, con su brillo
            int cual = Cultivo.DoradoCerca(S, hongos.Lugares, new Vector2(pies.x, pies.z), 14f);
            if (cual >= 0) fx.Sparkle(hongos.Lugar(cual) + Vector3.up * 0.35f, dt);
        }

        void HongosReset()
        {
            hongosVistos = false; paradaAlBajar = Cueva.ParadaMacetas; cargaDesde = Cueva.ParadaMacetas;
            Cultivo.Reset(); cargaHongos = 0; forzarCanasta = false;
            HongosSync();
        }

        // ---------- lo de abajo que se guarda (línea cueva, vuelta 2) ----------
        // Al cargar la partida: el cultivo como quedó (antes volvía todo maduro) y lo que había en la jaula (antes se perdía).
        void CuevaCargar()
        {
            Cultivo.Cargar(S);
            Carga.Poner(S.cargaN, S.cargaValor); cargaHongos = Hongos.DeLaCarga(Carga.N, S.cargaHongos);
        }

        // Una vez por cuadro: la partida lleva siempre lo último, la guarde quien la guarde.
        void CuevaGuardar()
        {
            if (Hongos.Abierto(S)) Cultivo.Guardar(S);
            S.cargaN = Carga.N; S.cargaValor = Carga.Valor; S.cargaHongos = Hongos.DeLaCarga(Carga.N, cargaHongos);
        }

        // Después de cargar, reiniciar o tocar la partida en bloque: lo de abajo vuelve a leerla.
        void HongosSync()
        {
            if (!hongos) return;
            Mc.Abrir(Cueva.Paradas(S));
            hongos.Sync(Mc, 0);
            if (hongos.Armado) hongos.SyncCanteros(S);
        }

        // ---------- panel de admin (Admin.cs, HudAdmin.cs) ----------
        // Todo lo plantado, maduro ya.
        public void AdminHongosMaduros()
        {
            Cultivo.Madurar();
            hud?.Toast($"Maduros: {Cultivo.Maduros(S)} hongos listos para juntar.", 3);
        }

        // La canasta llena con la mejor especie que tengas abierta.
        public void AdminCanastaLlena()
        {
            int e = 0; for (int i = 0; i < Hongos.Especies; i++) if (Hongos.Desbloqueada(S, i)) e = i;
            int n = 0; while (Hongos.Guardar(S, e, Hongos.Normal)) n++;
            S.Save();
            hud?.Toast(n > 0 ? $"Canasta llena: {Hongos.EnCanasta(S)} hongos. Volcala en la jaula de abajo con R, o subí al campo con ella." : "La canasta ya estaba llena.", 4);
        }

        // Un hongo dorado y uno gigante en el primer cantero, maduros (para verlos sin esperar el sorteo).
        public void AdminHongosRaros()
        {
            Cultivo.g[0] = 1; Cultivo.Poner(0, Hongos.Dorado);
            Cultivo.g[1] = 1; Cultivo.Poner(1, Hongos.Gigante);
            hud?.Toast("En el primer cantero de Champiñón hay uno dorado y uno gigante.", 4);
        }
    }
}
