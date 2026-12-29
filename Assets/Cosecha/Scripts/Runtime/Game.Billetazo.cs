// La cuota en la cara del Gordo y la corrida (Billetazo.cs, Corrida.cs): el fajo en la mano, el tiro, a quién le pega, los billetes
// que quedan tirados y lo que pasa cuando te alcanza. Corre desde Game.Update, antes de mover al jugador.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cosecha
{
    public sealed partial class Game
    {
        public BilletesVista billetes;
        public Corrida Corrida { get; private set; }
        public Fajo FajoAhora { get; private set; }
        [System.NonSerialized] public bool forzarFajo;          // las capturas lo tiran sin mouse
        [System.NonSerialized] public Botin ultimoBotin;        // para las pruebas automáticas
        [System.NonSerialized] public int agarradas, zafadas;

        float cuotaTirada, juntado, agarreK, bufaT, pasoFase; int cayendo; bool pagoTirando;
        Vector3 agarreOjo;

        public bool ConFajo => FajoAhora != null;
        bool ManosVacias => fumada == null && !ConFajo && !Agarrado;
        public bool Agarrado => Corrida != null && Corrida.fase == Corrida.Fase.Agarra;
        // El Gordo está atrás del mostrador.
        public bool GordoAtiende => Corrida == null || !Corrida.Activa;
        bool CercaDelClub => !Abajo && shopSpot && Flat(player.transform.position - shopSpot.position) < 2.6f;
        // Por qué no atiende, para la indicación del mostrador.
        public string GordoNoAtiende => GordoAtiende || !Corrida.EnLaCalle || !CercaDelClub ? null : Corrida.fase >= Corrida.Fase.Vuelve ? Billetazo.Vuelve : Billetazo.Atiende;

        void ArmarCorrida()
        {
            var gd = GordoClub(); if (!gd) return;
            var a = Plano(gd.transform.position);
            Corrida = new Corrida(a, Pueblo.Punto(Local.Club, 0, 2.75f), Camino.DelPueblo(Corrida.Radio), c => S.Plantas(c) > 0, System.Environment.TickCount);
        }

        // ---------- el fajo ----------
        public bool PuedeTirarla => Deuda.PuedePagar(S) && GordoAtiende && Corrida != null && billetes && !ConFajo && !billetes.Volando;

        // El botón de la libreta: cierra el mostrador y te deja el fajo en la mano.
        public void SacarFajo()
        {
            if (!PuedeTirarla) return;
            OpenShop(false);
            if (fumada != null) fumada = null;
            if (Saco != Extra.Nada) Sacar(Extra.Nada);
            ClearTargets(); prog = 0;
            FajoAhora = new Fajo(); sfx?.FajoSaca();
        }

        // Se arrepintió: lo guarda y no pasó nada.
        public void GuardarFajo() { if (ConFajo && FajoAhora.fase != Fajo.Fase.Tirando) { FajoAhora = null; sfx?.Llevar(); } }

        void FajoTick(float dt)
        {
            if (billetes && billetes.Volando) FajoVuela(dt);
            var f = FajoAhora; if (f == null) return;
            if (f.fase != Fajo.Fase.Tirando && (Abajo || Rodando || ui.IsOpen(UiPanel.Mostrador) || !Deuda.PuedePagar(S))) { GuardarFajo(); return; }
            var kb = Keyboard.current; var mouse = Mouse.current;
            if (!ui.Any && f.fase == Fajo.Fase.EnMano)
            {
                if (forzarFajo || (mouse != null && mouse.leftButton.wasPressedThisFrame) || (kb != null && kb.fKey.wasPressedThisFrame)) { f.Tirar(); forzarFajo = false; }
                else if ((mouse != null && mouse.rightButton.wasPressedThisFrame) || (kb != null && (kb.qKey.wasPressedThisFrame || kb.digit1Key.wasPressedThisFrame))) { GuardarFajo(); trabaDerecho = true; return; }
            }
            if (f.Tick(dt)) FajoSuelta();
            if (f.fase == Fajo.Fase.Listo) FajoAhora = null;
        }

        void FajoSuelta()
        {
            var ojo = player.Mira; var gd = GordoClub();
            Vector3 mano = EnTercera && cuerpo && cuerpo.Visible ? cuerpo.ManoPos : ojo.position + ojo.forward * 0.45f + ojo.right * 0.14f - ojo.up * 0.08f;
            float d = gd ? Vector3.Distance(ojo.position, gd.CaraPos) : 6f;
            billetes.Tirar(mano, Billetazo.Sale(mano, ojo.position, ojo.forward, d));
            cuotaTirada = Deuda.Proxima(S);
            sfx?.Revolea();
        }

        void FajoVuela(float dt)
        {
            var gd = GordoClub();
            bool sigue = billetes.Volar(dt, out Vector3 antes);
            var dio = gd ? Billetazo.Pega(antes, billetes.FajoPos, gd.CaraPos, gd.transform.position) : Dio.Nada;
            if (dio == Dio.Nada && sigue) return;
            Vector3 en = billetes.FajoPos; billetes.Parar();
            pagoTirando = dio == Dio.Cara;
            bool pago = Buy(Deuda.Key);
            pagoTirando = false;
            if (!pago) return;
            if (dio == Dio.Cara) EnLaCara(gd, en);
            else
            {
                billetes.Explotar(en + Vector3.up * 0.1f, Vector3.up, 7); sfx?.Billetes(0.6f); hud?.Toast(Billetazo.Erraste, 4f);
                gd?.Gritar("b_erra", 0.4f);
            }
        }

        void EnLaCara(Gordo gd, Vector3 en)
        {
            S.billetazos++; juntado = 0; S.Save();
            Corrida.Empezar(Plano(player.transform.position));
            gd.Cachetazo();
            Vector3 cara = gd.CaraPos + gd.Frente * 0.16f;
            billetes.Explotar(cara, gd.Frente, 26);
            billetes.Pegar(gd.Cabeza, gd.CaraPos + gd.Frente * 0.125f + Vector3.Cross(Vector3.up, gd.Frente) * 0.05f + Vector3.up * 0.012f,
                           Quaternion.AngleAxis(-17f, gd.Frente) * Quaternion.LookRotation(Vector3.up, gd.Frente));
            var donde = new List<Vector2>();
            for (int i = 0; i < Billetazo.Sueltos; i++) { var c = Billetazo.Cae(i, Random.value); donde.Add(Corrida.Alcanzable(Pueblo.Punto(Local.Club, c.x, c.y))); }
            billetes.Sembrar(cara, donde);
            fx?.Burst(cara, 10, Fx.LeafColors, 2.5f);
            sfx?.Cachetazo(); sfx?.Billetes(1f);
            player.shake = Mathf.Max(player.shake, 0.35f);
        }

        // ---------- la corrida ----------
        // ¿Estás entre las plantas? Con tres crecidas al lado, no se te ve de lejos.
        bool EntrePlantas()
        {
            var yo = player.transform.position; if (Rodando || Corrales.En(Plano(yo)) < 0) return false;
            int n = 0;
            foreach (var p in field.plants) if (p.g >= 0.6f && (p.x - yo.x) * (p.x - yo.x) + (p.z - yo.z) * (p.z - yo.z) < 2.2f && ++n >= 3) return true;
            return false;
        }

        void CorridaTick(float dt)
        {
            FajoTick(dt); player.apuntaFajo = ConFajo;
            Vector3 yo = player.transform.position;
            if (billetes)
            {
                int n = billetes.Juntar(yo, Billetazo.Junta, out Vector3 donde);
                if (n > 0)
                {
                    float v = n * Billetazo.CadaUno(cuotaTirada); S.money += v; juntado += v; cayendo += n;
                    sfx?.Cash(4 + cayendo * 2); sfx?.Billetes(0.35f); hud?.FloatText(donde + Vector3.up * 0.9f, "+" + Economy.Money(v), new Color(1f, 0.85f, 0.3f));
                }
                billetes.Tick(dt, yo + Vector3.up * 1.1f, fx);
            }
            var c = Corrida; if (c == null || !c.Activa) { AgarreTick(dt); return; }
            var e = c.Tick(dt, new Corrida.Mundo { yo = Plano(yo), vel = Economy.Speed(S.Lv("zap")), escondido = EntrePlantas(), intocable = player.Saltando || Fundiendo, aSalvo = Abajo });
            var gd = GordoClub();
            float lejos = Flat(yo - new Vector3(c.p.x, 0, c.p.y)), cerca = Mathf.Clamp01(1 - (lejos - 2f) / 26f);
            bool Fue(Corrida.Evento x) => (e & x) != 0;
            if (Fue(Corrida.Evento.SeEnoja)) { gd.Gritar("b_cara", 0.05f); sfx?.Grunido(1f); hud?.Toast(Billetazo.Corre, 4f); }
            if (Fue(Corrida.Evento.SeTira)) { sfx?.Panzazo(cerca); if (c.fase == Corrida.Fase.Salto) billetes?.Despegar(gd.Frente * 1.5f); }
            if (Fue(Corrida.Evento.Sale)) { gd.Aterriza(); Pisoton(c, 1f, cerca); gd.Gritar("b_corre", 0.35f); }
            if (Fue(Corrida.Evento.Cae)) { gd.Aterriza(); Pisoton(c, 0.8f, cerca); }
            if (Fue(Corrida.Evento.Valla)) sfx?.Esfuerzo(cerca);
            if (Fue(Corrida.Evento.TeVe)) { gd.Gritar("b_corre", 0.1f); sfx?.TeVio(); }
            if (Fue(Corrida.Evento.Busca)) gd.Gritar("b_busca", 0.5f);
            if (Fue(Corrida.Evento.SeCansa)) gd.Gritar("b_cansa", 0.6f); else if (Fue(Corrida.Evento.Bufa)) gd.Gritar("b_bufa", 0.4f);
            if (Fue(Corrida.Evento.Arranca)) { sfx?.Grunido(cerca); gd.Gritar("b_corre", 0.1f); }
            if (Fue(Corrida.Evento.Agarra)) Agarra(gd);
            if (Fue(Corrida.Evento.Saca)) TeSaca(gd);
            if (Fue(Corrida.Evento.Suelta)) { player.inputBlocked = ui.Any || Durmiendo; player.shake = Mathf.Max(player.shake, 0.3f); sfx?.Thud(); }
            if (Fue(Corrida.Evento.Zafaste)) { zafadas++; S.zafadas++; S.Save(); hud?.Toast(Billetazo.Zafaste(juntado), 6f); sfx?.EncargoBien(); if (!Fue(Corrida.Evento.SeCansa)) gd.Gritar("b_vuelve", 0.4f); }
            if (Fue(Corrida.Evento.Llega)) { gd.Aterriza(); billetes?.Vencer(12f); cayendo = 0; sfx?.Thud(); }
            CorridaSuena(c, gd, dt, cerca);
            AgarreTick(dt);
        }

        // El piso tiembla cuando cae.
        void Pisoton(Corrida c, float k, float cerca)
        {
            sfx?.Pisoton(k * cerca); fx?.Burst(new Vector3(c.p.x, GroundShape.Height(c.p.x, c.p.y) + 0.08f, c.p.y), 14, Fx.DustColors, 2.4f);
            player.shake = Mathf.Max(player.shake, 0.5f * k * cerca * cerca);
        }

        void CorridaSuena(Corrida c, Gordo gd, float dt, float cerca)
        {
            // un paso cada medio ciclo, más fuerte cuanto más cerca; y el polvo en los talones
            float r = c.Valla ? 0 : c.v.magnitude;
            if (c.EnLaCalle && r > 0.8f && c.fase != Corrida.Fase.Entra)
            {
                float antes = pasoFase; pasoFase = Mathf.Repeat(pasoFase + r * Gordo.Zancada / Paso.Ciclo(r * Gordo.Zancada) * dt * 2, 1);
                if (pasoFase < antes)
                {
                    sfx?.PasoGordo(cerca * Mathf.Clamp01(r / 4f)); player.shake = Mathf.Max(player.shake, 0.09f * Mathf.Clamp01(1 - (1 - cerca) * 3f));
                    if (r > 2.5f) fx?.Burst(new Vector3(c.p.x, GroundShape.Height(c.p.x, c.p.y) + 0.05f, c.p.y), 3, Fx.DustColors, 1.1f);
                }
            }
            // furioso o sin aire, larga humo por las orejas
            bool hierve = c.fase == Corrida.Fase.Enojo || c.fase == Corrida.Fase.Bufa;
            if (hierve && fx)
            {
                float g0 = fx.grande; fx.grande = 1.3f;
                Vector3 der = Vector3.Cross(Vector3.up, gd.Frente);
                for (int s = -1; s <= 1; s += 2) fx.Exhalar(gd.Orejas(s), (der * s + Vector3.up * 0.7f).normalized, dt, c.fase == Corrida.Fase.Enojo ? 0.9f : 0.35f);
                fx.grande = g0;
            }
            if (c.fase != Corrida.Fase.Bufa) bufaT = 0; else if ((bufaT -= dt) <= 0) { bufaT = 0.74f; sfx?.Bufido(cerca); }
            sfx?.SetCorrida(c.fase == Corrida.Fase.Corre ? (c.ve ? 0.55f + 0.45f * cerca : 0.4f) : c.fase == Corrida.Fase.Busca ? 0.25f : 0, dt);
        }

        // ---------- te agarró ----------
        void Agarra(Gordo gd)
        {
            agarradas++;
            if (Rodando) Bajarse();
            if (fumada != null) fumada = null;
            FajoAhora = null; if (Saco != Extra.Nada) Sacar(Extra.Nada);
            ClearTargets(); prog = 0; if (CuadrillaOpen) ToggleCuadrilla();
            player.inputBlocked = true; player.velocity = Vector3.zero; player.shake = Mathf.Max(player.shake, 0.6f);
            sfx?.Agarron(); gd.Gritar("b_agarra", 0.25f);
        }

        void TeSaca(Gordo gd)
        {
            var b = ultimoBotin = Billetazo.Saca(S, cuotaTirada);
            Vector3 bolsa = player.transform.position + Vector3.up * 1.05f + player.Mira.forward * 0.3f;
            if (b.cogollos > 0) { VaciarTanque(); fx?.Burst(bolsa, 26, Fx.LeafColors, 3.2f); sfx?.Volcar(1f); hud?.FloatText(bolsa + Vector3.up * 0.5f, "-" + Economy.Num(b.cogollos, 0), new Color(1f, 0.42f, 0.32f)); }
            else if (b.plata > 0) { S.money -= b.plata; billetes?.Explotar(bolsa, Vector3.up, 6); sfx?.Billetes(0.8f); hud?.FloatText(bolsa + Vector3.up * 0.5f, "-" + Economy.Money(b.plata), new Color(1f, 0.42f, 0.32f)); }
            player.shake = Mathf.Max(player.shake, 0.7f);
            hud?.Toast(Billetazo.TeSaco(b), 5f); S.Save();
        }

        // Mientras te tiene, la cámara lo mira a la cara; te levanta un poco del piso.
        void AgarreTick(float dt)
        {
            bool si = Agarrado; if (si) player.inputBlocked = true;
            agarreK = Mathf.MoveTowards(agarreK, si ? 1 : 0, dt / (si ? 0.16f : 0.3f));
            if (agarreK <= 0 || localT > 0) return;
            var gd = GordoClub(); if (!gd) return;
            Vector3 cara = gd.CaraPos, atras = player.transform.position - gd.transform.position; atras.y = 0; atras.Normalize();
            float s = Opciones.Actual.menosMovimiento ? 0 : Mathf.Sin(Time.time * 21f) * 0.011f;
            if (si) agarreOjo = cara + atras * 0.74f + Vector3.up * (0.03f + s) + Vector3.Cross(Vector3.up, atras) * (0.06f + s);
            player.arriba = agarreK; player.arribaPos = agarreOjo; player.arribaFov = 62f;
            player.arribaRot = Quaternion.LookRotation(cara - Vector3.up * 0.07f - agarreOjo, Vector3.up);
        }

        void CorridaReset() { Corrida?.Reset(); FajoAhora = null; billetes?.Vaciar(); agarreK = 0; sfx?.SetCorrida(0, 1f); }

        // Para las pruebas y el admin: le da en la cara ya, con la cuota que toque y sin cobrarla.
        public void BilletazoYa()
        {
            var gd = GordoClub(); if (!gd || Corrida == null || !GordoAtiende) return;
            cuotaTirada = Deuda.Saldada(S) ? Deuda.Monto[Deuda.Cuotas - 1] : Deuda.Proxima(S);
            EnLaCara(gd, gd.CaraPos);
        }
    }
}
