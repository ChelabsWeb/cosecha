// El Gordo, dueño del club: atiende detrás del despacho, te sigue con la mirada y cada tanto te apura.
// Acá está qué dice y cuándo; cómo se mueve, en Gordo.Cuerpo.cs.
// Los comentarios salen por contexto (quieto, bolso lleno, venta, dorado, mostrador) o al azar cada 20-35 s.
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public sealed partial class Gordo : MonoBehaviour
    {
        public Transform cuerpo, cabeza, ojos, boca, cejaL, cejaR, brazoR, brazoL, frente;
        // Dónde atiende (Casa.cs): el del mostrador, el primo (brujo) en la mesa de los dados o el Gordo de crupier en el
        // blackjack. Los dos de la casa hablan solo mientras estás adentro y de su lado, cada uno con sus frases.
        public Puesto puesto;

        // ---------- frases ----------
        static readonly Dictionary<string, string[]> Lines = new Dictionary<string, string[]>
        {
            ["lento"] = new[]
            {
                "¡Trabajá más rápido, nene!",
                "Dale, que sos un manos de manteca que no agarra nada.",
                "¿Qué hacés mirando las nubes? Las plantas no se cosechan solas.",
                "Mi abuela cosechaba más rápido, y tiene noventa años.",
                "Moveté, que no te traje de paseo.",
                "A ese ritmo me pagás para el Mundial del 2050.",
                "Vos cosechás como si te doliera.",
                "¡Ey! Esto no es un picnic, eh.",
                "Apurate, botija, que se nos va la tarde.",
                "Dale, que la deuda no se paga sola.",
                "¿Te pesan las manos o qué?",
                "Más rápido, que se me enfría el mate.",
                "Te estoy mirando, eh. No te hagas el vivo.",
            },
            ["quieto"] = new[]
            {
                "¿Te quedaste dormido parado?",
                "¿Qué pasa, se te cortó la luz?",
                "Si te quedás quieto te pongo de espantapájaros.",
                "¿Estás esperando que caigan del cielo?",
            },
            ["lleno"] = new[]
            {
                "Tenés la bolsa llena, genio. Vení a vender.",
                "Eso no entra más. ¡Al pistaccio, nene!",
                "¿Vas a pasear con eso todo el día? Vení a vender.",
            },
            ["venta"] = new[]
            {
                "Eso. Así me gusta. Ahora traé más.",
                "Con eso no me alcanza ni para la yerba.",
                "Mirá qué lindo suena la caja. Seguí así.",
                "Bien, nene. Ahora no aflojes.",
            },
            ["dorado"] = new[]
            {
                "¡Un dorado! Ni se te ocurra guardártelo.",
                "Ese brilla, eh. Traelo derechito para acá.",
            },
            ["mostrador"] = new[]
            {
                "¿Vas a comprar algo o venís a mirar?",
                "No se toca lo que no se paga.",
                "Elegí rápido, que tengo cosas que hacer.",
            },
            ["papel"] = new[]
            {
                "Tomá, papel de armar. Pero primero laburá, eh.",
                "Te dejo un papelito. Que no se te haga costumbre.",
            },
            ["fumar"] = new[]
            {
                "¿Fumando en horario de trabajo? Te lo descuento.",
                "Eso que te fumaste era mercadería, eh.",
                "Dale, que el porro no cosecha solo.",
                "Fumá tranquilo, que la deuda espera. Mentira, no espera.",
                "¿Y para mí no hay?",
            },
            ["salto"] = new[]
            {
                "¡Eh, la valla no se salta! Bueno, si lo hacés rápido, sí.",
                "Mirá el atleta. Saltá menos y cosechá más.",
                "Si rompés la valla, la pagás vos.",
                "¿Qué sos, un canguro? Dale, a laburar.",
                "Con esas zapatillas ahora te creés de la selección.",
            },
            ["empleado"] = new[]
            {
                "¿Otro más? Acá no hay aguinaldo, eh.",
                "Que no se te siente a tomar mate en el surco.",
                "Ese trabaja más que vos y le pagás menos. Aprendé.",
                "Contratá, contratá, que la deuda es tuya igual.",
            },
            ["curri"] = new[]
            {
                "¿Ese no jugaba en la NBA? Bueno, ahora cosecha.",
                "Si tira de tres, el pistaccio lo pagás vos cuando lo rompa.",
                "Cocina también, dice. No le creo nada.",
            },
            ["compra"] = new[]
            {
                "Cuidala bien, que no es un regalo.",
                "Ahora no tenés excusa, eh.",
            },
            // las cotorras (PROGRESION.md, tanda 3): la primera vez sale una de estas sí o sí
            ["cotorras"] = new[]
            {
                "¡Las cotorras! Te pelan las plantas. ¡Corrélas!",
                "Ahí bajaron las cotorras. Esas comen y no pagan.",
                "Si tuvieras una gomera… Yo vendo, eh.",
                "Esas bichas se comen todo. Movete.",
            },
            ["cotorras_gomera"] = new[]
            {
                "Cotorras. Sacá la gomera, que para eso la pagaste.",
                "Ahí están otra vez. Apuntá, nene.",
                "Volvieron. Esas no aprenden.",
            },
            ["gomera"] = new[]
            {
                "Apuntale a las cotorras, no a mí.",
                "Con eso tumbaba naranjas de botija. Las del vecino.",
            },
            // la deuda y los encargos (PROGRESION.md, tanda 5). Textos de trabajo: la historia la escribe el usuario.
            ["cuota"] = new[]
            {
                "Una cuota menos. Ni la cuento, eh. Bueno, la cuento.",
                "Así me gusta. El recibo te lo dejo en el pizarrón.",
                "¿Ves que se puede? Ahora la que sigue.",
            },
            ["deuda_saldada"] = new[]
            {
                "Estamos a mano, nene. Casi me da pena.",
            },
            ["encargo_bien"] = new[]
            {
                "¡Eso! Justo lo que necesitaba. Tomá lo tuyo.",
                "Llegaste. Te pago arriba, como quedamos.",
                "Así da gusto hacer negocios.",
            },
            ["encargo_mal"] = new[]
            {
                "¿Y mi encargo? Te lo sumo a la cuota.",
                "Se te pasó el tiempo. Eso va a la deuda, nene.",
                "Te dije dos minutos, no dos horas.",
            },
            // el caño y el dron (PROGRESION.md, tanda 4)
            ["cano"] = new[]
            {
                "Un caño de punta a punta. Ni en el puerto tienen eso.",
                "Ahora no caminás más. Vas a engordar como yo.",
            },
            // el plazo de la cuota y la gomera automática (24/12). Textos de trabajo.
            ["cuota_apuro"] = new[]
            {
                "Nene, la cuota. Te queda un minuto.",
                "Mirá el reloj, que la cuota no se paga sola.",
                "Un minuto y te empiezo a cobrar intereses, eh.",
            },
            ["cuota_vencida"] = new[]
            {
                "Se te venció. Eso tiene recargo, nene.",
                "Yo espero, pero cobrando.",
                "Cada dos minutos te sumo otro poco. No es personal.",
            },
            ["autogomera"] = new[]
            {
                "Una gomera que tira sola. Ya no hay respeto por el oficio.",
                "Que no me apunte para el club, eh.",
            },
            ["dron"] = new[]
            {
                "Un dron. Si lo ve la policía, es tuyo, eh.",
                "Que junte lo que tirás vos, que es un montón.",
            },
            // le tiraste la cuota en la cara y salió a correrte (28/12, Corrida.cs). Textos de trabajo: los revisa el usuario.
            ["b_cara"] = new[]
            {
                "¿En la cara? ¿A mí, en la cara?",
                "Ah, ¿sos vivo? Esperá que voy.",
                "Eso no se hace, nene. Vení para acá.",
            },
            ["b_corre"] = new[]
            {
                "¡Vení para acá, atrevido!",
                "¡No corras, que es peor!",
                "¡Te voy a agarrar, eh!",
                "¡Pará, que te quiero saludar!",
            },
            ["b_bufa"] = new[]
            {
                "Pará… pará un poquito…",
                "Uf… ya voy… no te muevas.",
                "Esperá que… el bazo… el bazo.",
            },
            ["b_busca"] = new[]
            {
                "¿Dónde te metiste?",
                "Salí, que no te hago nada. Mentira.",
                "Te huelo, eh.",
            },
            ["b_agarra"] = new[]
            {
                "Te tengo. Esto me lo quedo.",
                "¿Ves? Por atrevido. Dame eso.",
                "Mirá lo que juntaste. Gracias, nene.",
            },
            ["b_cansa"] = new[]
            {
                "Andá… andá nomás. Mañana hablamos.",
                "Estoy viejo para esto…",
            },
            ["b_vuelve"] = new[]
            {
                "Ya te voy a agarrar en el mostrador.",
                "Que no se repita, eh.",
            },
            ["b_erra"] = new[]
            {
                "¿Me la tirás? Le erraste, nene. Igual la cuento.",
                "Con esa puntería seguí cosechando.",
            },
            ["pluma"] = new[]
            {
                "¡Le diste! Traé la pluma, que algo vale.",
                "Pobre bicho. Bueno, se lo buscó.",
                "Esa no vuelve más. Por hoy.",
            },
            // el primo del Gordo, disfrazado de brujo, en la mesa de los dados de la casa (ROADMAP §8.10 y §8.22)
            ["brujo_entra"] = new[]
            {
                "Pasá, pasá. Los dados no muerden. Yo sí.",
                "Bienvenido a mi humilde guarida. Sentate, que no cobro la entrada. Todavía.",
                "Te estaba esperando. Lo vi en la bola de cristal. Bueno, te vi venir por la ventana.",
            },
            ["brujo_sienta"] = new[]
            {
                "Elegí cómo tirás y cuánto ponés. El empate es mío, como siempre.",
                "Sentate. Un d20 cada uno y gana el más alto.",
                "¿Con ventaja o con desventaja? La magia cobra distinto.",
            },
            ["brujo_quieto"] = new[]
            {
                "La bola de cristal dice que vas a perder. Pero es medio pesimista.",
                "¿Vas a tirar o venís a mirar los libros?",
                "Este gorro me lo hice yo. Se nota, ¿no?",
                "Los dados están cargados de magia. Nada más que de magia, eh.",
                "El que reparte pasando el arco es mi primo. Lo lindo de la familia lo saqué yo.",
                "Mi primo el Gordo dice que esto es un disfraz. Es envidia.",
            },
            // el Gordo, de crupier detrás de la mesa de blackjack (ROADMAP §8.11 y §8.22)
            ["bj_entra"] = new[]
            {
                "Pasá, que acá reparto yo. El del gorro es mi primo: no le prestes plata.",
                "Dejá los daditos para mi primo. Acá se juega con cartas.",
            },
            ["bj_quieto"] = new[]
            {
                "¿Apostás o venís a mirar las botellas?",
                "Las fichas no se apuestan solas, nene.",
                "Mi primo se cree brujo. La única magia que hace es desaparecer cuando hay que laburar.",
                "Sentate, que el zapato se enfría.",
            },
            ["bj_sienta"] = new[]
            {
                "Fichas al círculo y reparto. Seis mazos, cero trampa. Casi cero.",
                "Pido con dieciséis y me planto con diecisiete. Vos hacé lo que quieras, que para eso pagás.",
                "Blackjack paga tres a dos. Lo dice el paño, no lo digo yo.",
                "Sentate. Acá el que se pasa de veintiuno pierde, aunque yo también me pase después.",
            },
        };

        readonly Dictionary<string, List<string>> bags = new Dictionary<string, List<string>>();
        readonly System.Random rnd = new System.Random();

        string Pick(string cat)
        {
            if (!bags.TryGetValue(cat, out var bag) || bag.Count == 0)
            {
                bag = new List<string>(Lines[cat]);
                for (int i = bag.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); (bag[i], bag[j]) = (bag[j], bag[i]); }
                // las dos frases del pedido original salen primero en la primera vuelta
                if (cat == "lento" && !bags.ContainsKey(cat)) { bag.Remove(Lines[cat][0]); bag.Remove(Lines[cat][1]); bag.Add(Lines[cat][1]); bag.Add(Lines[cat][0]); }
                bags[cat] = bag;
            }
            var s = bag[bag.Count - 1]; bag.RemoveAt(bag.Count - 1); return s;
        }

        // ---------- estado ----------
        Game g;
        float nextLine = 10f, gap, blipT, playT;
        string line; float lineT, lineDur; int shownChars;
        float idleT, sinceSale = 99, pendingSale = -1, pendingFull = -1;
        int lastSold, lastGold, lastSmoked, lastPapel, lastSaltos, lastEmp; bool wasFull, wasShop; ToolKind lastTool;
        Vector3 lastPlayer;

        void Start()
        {
            g = Game.I;
            ArmarCuerpo();
            if (g) { lastSold = g.S.sold; lastGold = g.S.gold; lastSmoked = g.S.smoked; lastPapel = g.S.papel; lastSaltos = g.S.saltos; lastEmp = g.S.Lv("emp"); lastTool = g.Tool; lastPlayer = g.player.transform.position; }
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f), t = Time.time;
            if (!g) { g = Game.I; if (!g) return; }
            bool playing = !g.Paused;
            // hay un solo globo: habla el del mostrador, o adentro de la casa el del lado en el que estás (Casa.Habla)
            if (!Casa.Habla(puesto, g.EnCasa, g.Abajo, g.LadoBJ))
            {
                // en la cueva no habla ninguno: el del club borra el globo para que no quede colgado
                if (puesto == Puesto.Mostrador && !g.EnCasa && line != null) g.hud?.Speech(null, 0, Vector3.zero, fwd, 0);
                line = null; queued = null; if (!Suelto) Animate(dt, t); return;
            }

            bool corrida = puesto == Puesto.Mostrador && g.Corrida != null && g.Corrida.Activa;      // corriéndote no comenta la chacra
            if (playing)
            {
                playT += dt;
                if (corrida) { } else if (puesto == Puesto.Mostrador) Context(dt); else ContextCasa(dt);
            }
            UpdateLine(dt, playing);
            if (!Suelto) Animate(dt, t);      // afuera lo mueve Gordo.Corre.cs
        }

        // ---------- cuándo habla ----------
        void Context(float dt)
        {
            var S = g.S;
            var pp = g.player.transform.position;
            bool busy = g.prog > 0 || g.sucking || g.ShopOpen;
            if ((pp - lastPlayer).sqrMagnitude > 0.0004f || busy) idleT = 0; else idleT += dt;
            lastPlayer = pp;

            bool full = S.bag >= Economy.Capacity(S);
            if (full && !wasFull) pendingFull = 1.5f;
            wasFull = full;

            if (S.sold != lastSold) { sinceSale = 0; pendingSale = 1.4f; lastSold = S.sold; } else sinceSale += dt;
            if (S.gold != lastGold) { lastGold = S.gold; if (rnd.NextDouble() < 0.7) Say("dorado", 0.6f); }
            if (S.papel != lastPapel) { lastPapel = S.papel; if (S.papel > 0) Say("papel", 0.2f, force: true); }
            if (S.saltos != lastSaltos) { bool primero = lastSaltos == 0; lastSaltos = S.saltos; if (primero || rnd.NextDouble() < 0.25) Say("salto", 0.3f, force: primero); }
            // el primero que contratás es el Chef Churri: tiene sus propias frases
            if (S.Lv("emp") != lastEmp) { bool sube = S.Lv("emp") > lastEmp; lastEmp = S.Lv("emp"); if (sube) { if (lastEmp == 1) Say("curri", 2.2f, force: true); else Say("empleado", 1.6f, force: true); } }
            if (S.smoked != lastSmoked) { lastSmoked = S.smoked; if (rnd.NextDouble() < 0.8) Say("fumar", 2.2f, force: true); }
            bool conmigo = g.LocalAbierto == Local.Club;   // en los otros locales del pueblo no atiende él
            if (conmigo && !wasShop && rnd.NextDouble() < 0.7) Say("mostrador", 0.3f);
            wasShop = conmigo;
            if (g.Tool != lastTool) { lastTool = g.Tool; Say("compra", 1.2f, force: true); }

            if (pendingFull > 0 && (pendingFull -= dt) <= 0 && rnd.NextDouble() < 0.65) Say("lleno", 0);
            // la venta se comenta cuando terminó la tanda (1,4 s sin vender)
            if (pendingSale > 0 && sinceSale > 1.4f) { pendingSale = -1; if (rnd.NextDouble() < 0.4) Say("venta", 0); }

            if (line == null)
            {
                gap -= dt;
                if (idleT > 11f && gap <= 0) { Say("quieto", 0); idleT = -14f; }
                else if (playT > nextLine && gap <= 0) Say("lento", 0);
            }
        }

        // Los de la casa: cada tanto, si no estás tirando ni en una mano, te apuran con una de las suyas.
        void ContextCasa(float dt)
        {
            if (line != null || queued != null) return;
            gap -= dt;
            if (puesto == Puesto.Crupier && g.Bj.EnMano) return;
            if (playT > nextLine && gap <= 0) Say(puesto == Puesto.Crupier ? "bj_quieto" : "brujo_quieto", 0);
        }

        float sayDelay; string queued, categoria;      // categoria: de qué grupo es la frase (elige el gesto)
        public void SayNow(string cat) { line = null; queued = Pick(cat); categoria = cat; sayDelay = 0; }
        // Una frase armada afuera (el resultado de una tirada): pisa lo que esté diciendo.
        public void Decir(string texto, float demora = 0) { if (Ocupado) return; line = null; queued = texto; categoria = null; sayDelay = demora; }
        // Lo de la corrida. Mientras dura, lo demás (cotorras, encargos, compras) no lo interrumpe.
        public void Gritar(string cat, float demora = 0) { line = null; queued = Pick(cat); categoria = cat; sayDelay = demora; }
        bool Ocupado => puesto == Puesto.Mostrador && g && g.Corrida != null && g.Corrida.Activa;
        public void DecirDe(string cat, float demora = 0) { if (Ocupado) return; Decir(Pick(cat), demora); categoria = cat; }
        void Say(string cat, float delay, bool force = false)
        {
            if (line != null && !force) return;
            if (!force && gap > 0 && cat != "dorado" && cat != "lleno") return;
            queued = Pick(cat); categoria = cat; sayDelay = delay;
        }

        void UpdateLine(float dt, bool playing)
        {
            if (queued != null && playing)
            {
                sayDelay -= dt;
                if (sayDelay <= 0)
                {
                    line = queued; queued = null; lineT = 0; shownChars = 0; gesticula = false;
                    lineDur = line.Length / 30f + 2.4f + line.Length * 0.025f;
                }
            }
            if (line == null) { g.hud?.Speech(null, 0, Vector3.zero, fwd, 0); return; }
            if (!playing) { g.hud?.Speech(null, 0, Vector3.zero, fwd, 0); return; }

            lineT += dt;
            int n = Mathf.Min(line.Length, Mathf.FloorToInt(lineT * 30f));
            if (n > shownChars)
            {
                // un "bla" cada dos o tres letras, sin sonar en espacios
                blipT -= (n - shownChars);
                if (blipT <= 0 && line[n - 1] != ' ') { g.sfx?.Voice(rnd.Next(6)); blipT = 2 + rnd.Next(2); }
                shownChars = n;
            }
            float alpha = Mathf.Clamp01((lineDur - lineT) / 0.35f) * Mathf.Clamp01(lineT / 0.12f);
            Vector3 anchor = (cabeza ? cabeza.position : transform.position + up * 1.8f) + up * 0.62f;
            g.hud?.Speech(line, n, anchor, Suelto ? g.player.cam.transform.position - anchor : fwd, alpha, Casa.Nombre(puesto));
            if (lineT >= lineDur)
            {
                line = null; gap = 7f;
                nextLine = playT + 20f + (float)rnd.NextDouble() * 15f;
            }
        }

        bool Revealing => line != null && shownChars < line.Length;
    }
}
