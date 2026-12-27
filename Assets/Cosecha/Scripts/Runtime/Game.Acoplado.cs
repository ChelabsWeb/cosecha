// El acoplado del cuatri dentro del juego (Acoplado.cs, AcopladoVista.cs): de boca para los empleados y para vos, el trasvase
// cuando se llena el tanque y el volcado en un pistaccio. Corre desde MovilTick (Game.Movil.cs).
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cosecha
{
    public sealed partial class Game
    {
        readonly Volcado volcado = new Volcado();
        public Volcado VolcadoAhora => volcado;
        const int PeonDelAcoplado = 98;            // en LooseBud.peon: lo juntaron los empleados, no cuenta para tu encargo
        [System.NonSerialized] public int trasvases, acoCargasPeon;   // para las pruebas automáticas
        bool acoAvisoLleno;

        AcopladoVista AcoVista => vehiculos ? vehiculos.acoplado : null;
        public bool HayAcoplado => AcoVista && AcoVista.gameObject.activeSelf;
        public Vector3 AcoBoca => AcoVista.Boca;
        // Estacionado y sin volcar: ahí se le puede tirar.
        public bool AcopladoQuieto => HayAcoplado && EnVehiculo != Vehiculo.Cuatri && !volcado.Activo;

        // Dónde descarga un empleado que está en «desde».
        public Vector3 DescargaPara(Vector3 desde)
        {
            var t = TolvaPara(desde);
            return HayAcoplado && Acoplado.Conviene(S, AcopladoLejos, desde, AcoBoca, t) ? AcoBoca : t;
        }
        // Al lado de un pistaccio nadie le tira al acoplado: ahí lo que toca es volcarlo.
        bool AcopladoLejos => AcopladoQuieto && Flat(AcoBoca - TolvaPara(AcoBoca)) > Acoplado.Alcance;
        // ¿Esa boca es la del acoplado, todavía ahí y con lugar?
        public bool EsAcoplado(Vector3 boca) => AcopladoLejos && EnElAcoplado(boca) && !Acoplado.Lleno(S);
        bool EnElAcoplado(Vector3 boca) => HayAcoplado && Flat(boca - AcoBoca) < 0.6f;

        // De a pie, el acoplado es tu boca más cercana.
        public bool HopEsAcoplado
        {
            get
            {
                if (Abajo || Rodando || !AcopladoLejos) return false;
                var yo = player.transform.position;
                return Acoplado.Conviene(S, true, yo, AcoBoca, HopPara(yo, out _));
            }
        }
        public string TiraleTexto => HopEsAcoplado ? Acoplado.Tirale : HopEsCano ? "Tirale: va por el caño" : "Tirale a Pistaccio";

        public bool PuedeVolcar => HayAcoplado && !Abajo && !volcado.Activo && Acoplado.PuedeVolcar(S, player.transform.position, AcoBoca, TolvaPara(AcoBoca));

        void AcopladoCompra()
        {
            vehiculos?.Sync(S, false, true);
            if (HayAcoplado) fx?.Burst(AcoBoca, 16, Fx.CoinColors, 3f);
            hud?.Toast(Acoplado.Compra, 7f);
        }

        // ---------- lo que entra ----------
        // De qué raza es lo que trae un empleado: la del corral que tiene al lado el acoplado.
        int RazaDelAcoplado
        {
            get
            {
                int mejor = 0; float d = float.MaxValue; var p = Plano(AcoBoca);
                for (int c = 0; c < Corrales.Cuantos; c++)
                {
                    float m = Vector2.Distance(Corrales.CentroDe(c), p);
                    if (S.Plantas(c) > 0 && m < d) { d = m; mejor = c; }
                }
                return mejor;
            }
        }

        void AcopladoVentaPeon(int quien, float val, int n)
        {
            Acoplado.Cargar(S, n, val, RazaDelAcoplado, false);
            cuadrilla?.Cobro(quien, val); acoCargasPeon++;
            AcopladoCargado();
        }

        // Un tiro que cayó adentro: tuyo o de un empleado.
        void AcopladoEntra(LooseBud b)
        {
            float val = b.valor > 0 ? b.valor : Humedad.Valor(S, b.raza, b.gold, b.moho, b.arco);
            if (b.curri || b.peon >= 0)
            {
                Acoplado.Cargar(S, b.n, val, RazaDelAcoplado, false); acoCargasPeon++;
                if (b.curri) { S.triples++; sfx?.Red(); }
                cuadrilla?.Cobro(b.peon, val);
            }
            else
            {
                float parte = b.n > 0 ? b.ne / (float)b.n : 0;
                if (b.ne > 0) Acoplado.Cargar(S, b.ne, val * parte, b.er, true);
                Acoplado.Cargar(S, b.n - b.ne, val * (1 - parte), b.raza, true);
            }
            AcopladoCargado();
        }

        // Avisa cuánto lleva y, la primera vez que se llena, que hay que llevarlo.
        void AcopladoCargado()
        {
            fx?.Burst(AcoBoca, 4, Fx.LeafColors, 2f);
            if (Flat(player.transform.position - AcoBoca) < 30f) { sfx?.Thud(); hud?.FloatText(AcoBoca + Vector3.up * 0.7f, Acoplado.Cuenta(S), new Color(1f, 0.86f, 0.5f)); }
            if (Acoplado.Lleno(S)) { if (!acoAvisoLleno) { acoAvisoLleno = true; hud?.Toast(Acoplado.AvisoLleno, 5f); hud?.AcopladoPulso(); } }
            else acoAvisoLleno = false;
        }

        // Todo el tanque (o lo que entre) pasa al acoplado. Los dorados y los que tienen moho valen lo suyo.
        void Trasvasar()
        {
            int n = Mathf.Min(S.bag, Acoplado.Lugar(S));
            if (n <= 0) return;
            for (int k = 0; k < n; k++)
            {
                float v = SacarUno(out int raza, out _, out _, out _);
                Acoplado.Cargar(S, 1, v, raza, true);
            }
            trasvases++;
            sfx?.Volcar(0.6f); viewModel?.TankFlash();
            AcoVista.Saltito();
            AcopladoCargado();
        }

        // Saca un cogollo del tanque y dice cuánto vale.
        float SacarUno(out int raza, out bool oro, out bool arco, out bool moho)
        {
            oro = S.gold > 0 && Random.value < (float)S.gold / S.bag;
            moho = !oro && S.moho > 0 && Random.value < (float)S.moho / Mathf.Max(1, S.bag - S.gold);
            arco = oro && S.arco > 0 && Random.value < (float)S.arco / S.gold;
            if (oro) S.gold--;
            if (arco) S.arco--;
            if (moho) S.moho--;
            S.bag--; Humedad.Acotar(S);
            raza = TakeFromTank();
            return Economy.ValorCogollo(S, raza) * (oro ? Economy.MultEspecial(true, arco) : moho ? Humedad.MohoMult : 1);
        }

        // ---------- cada cuadro ----------
        void AcopladoTick(float dt)
        {
            player.remolca = HayAcoplado && EnVehiculo == Vehiculo.Cuatri;
            if (!HayAcoplado) { volcado.Cortar(); return; }
            if (Acoplado.Carga(S) == 0) acoAvisoLleno = false;
            // arriba del cuatri, el tanque lleno se vacía atrás y seguís aspirando
            if (EnVehiculo == Vehiculo.Cuatri && !volcado.Activo && S.bag >= Economy.Capacity(S) && Acoplado.Lugar(S) > 0 && !PuedeVolcar) Trasvasar();

            var kb = Keyboard.current; var mouse = Mouse.current;
            bool tira = !ui.Any && Cosecha_ && !Abajo && fumada == null && Saco == Extra.Nada && !trabaDerecho
                        && (forzarTiro || (mouse != null && mouse.rightButton.isPressed) || (kb != null && kb.qKey.isPressed));
            var boca = TolvaPara(AcoBoca);
            if (tira && PuedeVolcar) { volcado.Arrancar(Acoplado.Tamano(Acoplado.Carga(S), Economy.Junta(S))); sfx?.Volcar(1f); }
            bool hay = Acoplado.Carga(S) > 0 && Flat(AcoBoca - boca) <= Acoplado.Alcance + Acoplado.Soltarlo;
            bool soltaba = volcado.Soltando;
            if (volcado.Tick(dt, hay)) SoltarBultoAcoplado(boca);
            if (soltaba && !volcado.Soltando && volcado.Van > 0)
            {
                hud?.Toast(Acoplado.AvisoVolcado(volcado.Van, volcado.Plata), 5f);
                S.Save();
            }
            AcoVista.Volcar(volcado.Angulo);
        }

        void SoltarBultoAcoplado(Vector3 boca)
        {
            int raza = S.acoRaza, er = Encargos.Raza(S);
            var u = Acoplado.Sacar(S, volcado.Tamano, er);
            if (u.n <= 0) return;
            Vector3 p = AcoVista.Salida + new Vector3(Random.Range(-0.3f, 0.3f), 0.1f, Random.Range(-0.3f, 0.3f));
            // un arco hasta la boca, más alto cuanto más lejos
            float t = 0.62f + Flat(boca - p) * 0.035f;
            var v = new Vector3((boca.x - p.x) / t, (boca.y - 0.05f - p.y) / t + 6f * t, (boca.z - p.z) / t);
            var b = Spawn(p, v, false, 0, t + 0.6f, false, raza);
            b.n = u.n; b.valor = u.valor; b.mio = true;
            if (u.tuyo) { b.er = er; b.ne = u.delEncargo; } else b.peon = PeonDelAcoplado;
            if (u.n > 1) Vestir(b, u.n, 1 + 0.45f * Mathf.Log(u.n, 5));
            volcado.Salio(u.n, u.valor);
            sfx?.Shot();
        }

        // El panel de admin: el cuatri al lado con el acoplado cargado a tres cuartos.
        public void AdminAcoplado()
        {
            if (Abajo) { hud?.Toast("Los vehículos andan arriba, en la chacra.", 3f); return; }
            S.Give(Acoplado.Item);
            AdminVehiculo(Vehiculo.Cuatri);
            int raza = 0; for (int c = 0; c < Razas.Count; c++) if (S.Plantas(c) > 0) raza = c;
            int n = Acoplado.Cap * 3 / 4 - Acoplado.Carga(S);
            Acoplado.Cargar(S, n, n * Economy.ValorCogollo(S, raza), raza, true);
            AdminSync();
        }

        // Para las capturas y las pruebas: n cogollos tuyos de una raza, directo al acoplado.
        public void AcopladoPoner(int raza, int n) => Acoplado.Cargar(S, n, n * Economy.ValorCogollo(S, raza), raza, true);

        // La malla y los materiales de una raza, para el montón de la caja.
        public bool MallaRaza(int raza, out Mesh malla, out Material[] mats)
        {
            malla = null; mats = null;
            if (razaMesh == null || raza < 0 || raza >= razaMesh.Length || !razaMesh[raza]) return false;
            malla = razaMesh[raza]; mats = razaMats[raza];
            return true;
        }
    }
}
