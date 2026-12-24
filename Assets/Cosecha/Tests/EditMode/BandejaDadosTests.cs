using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // Los d20 de la mesa del brujo tirados con física de verdad (ROADMAP §8.24). La bandeja se arma en el aire, lejos de
    // todo, y la física se corre a mano, paso a paso.
    public class BandejaDadosTests
    {
        const float Inradio = 0.0318f, Paso = 0.02f;
        static readonly Vector2 Tam = new Vector2(0.62f, 0.42f);
        static readonly Vector3 Lugar = new Vector3(0, 500, 0);

        GameObject raiz; Transform[] dados; BandejaDados b; SimulationMode antes; Vector3[] cara;

        [SetUp]
        public void Armar()
        {
            antes = Physics.simulationMode; Physics.simulationMode = SimulationMode.Script;
            raiz = new GameObject("PruebaBandeja"); raiz.transform.position = Lugar;
            var bandeja = new GameObject("Bandeja").transform; bandeja.SetParent(raiz.transform, false);
            bandeja.rotation = Quaternion.Euler(0, 35, 0);   // la sala no está alineada con el mundo
            cara = DadoFisico.Canonico(Inradio);
            dados = new Transform[3];
            for (int i = 0; i < 3; i++) { dados[i] = new GameObject("Dado" + i).transform; dados[i].SetParent(raiz.transform, false); }
            b = new BandejaDados(bandeja, Tam, dados, new[] { cara, cara, cara });
        }

        [TearDown]
        public void Desarmar()
        {
            b?.Destruir();
            if (raiz) Object.DestroyImmediate(raiz);
            Physics.simulationMode = antes;
        }

        // Tira y deja correr la física hasta que la bandeja avisa que están todos quietos. Devuelve los segundos.
        float Rodar(Modo m, System.Random azar)
        {
            b.Tirar(m, azar);
            float t = 0;
            while (b.Rodando && t < 30) { Physics.Simulate(Paso); b.Paso(Paso); t += Paso; }
            return t;
        }

        void QuietoYEnElPano(int i, string donde)
        {
            Assert.IsTrue(b.Visible(i), $"{donde}: el dado {i} se ve");
            Assert.IsTrue(b.Quieto(i), $"{donde}: el dado {i} quedó quieto");
            var l = b.Local(dados[i].position);
            Assert.LessOrEqual(Mathf.Abs(l.x), Tam.x / 2, $"{donde}: el dado {i} no se fue por el costado");
            Assert.LessOrEqual(Mathf.Abs(l.z), Tam.y / 2, $"{donde}: el dado {i} no se fue por el frente ni por el fondo");
            Assert.AreEqual(Inradio, l.y, 0.004f, $"{donde}: el dado {i} está apoyado en el paño");
            int n = DadoFisico.Arriba(dados[i].rotation, cara, out float plano);
            Assert.IsTrue(DadoFisico.Apoyado(plano), $"{donde}: el dado {i} quedó sobre una cara");
            Assert.AreEqual(n, b.Numero(i), $"{donde}: el número del dado {i} es el de la cara de arriba");
        }

        [Test]
        public void Los_dados_ruedan_y_quedan_quietos_sobre_una_cara_adentro_de_la_bandeja()
        {
            var azar = new System.Random(7);
            float peor = 0, suma = 0; const int N = 60;
            for (int k = 0; k < N; k++)
            {
                var m = (Modo)(k % 4);
                float t = Rodar(m, azar); peor = Mathf.Max(peor, t); suma += t;
                Assert.IsFalse(b.Rodando, $"tirada {k}: terminó");
                QuietoYEnElPano(0, "tirada " + k); QuietoYEnElPano(2, "tirada " + k);
                if (Brujo.Dados(m) == 2) QuietoYEnElPano(1, "tirada " + k);
                else Assert.IsFalse(b.Visible(1), $"tirada {k}: con un solo dado el segundo queda guardado");
            }
            Debug.Log($"[Cosecha] dados: {N} tiradas, promedio {suma / N:0.00} s, la más larga {peor:0.00} s, acomodados {b.Acomodados}");
            Assert.Less(peor, BandejaDados.Limite + 1f, "ninguna tirada se cuelga");
            Assert.Less(suma / N, 4f, "en promedio se resuelve rápido");
        }

        [Test]
        public void El_dado_rueda_de_verdad_antes_de_quedarse_quieto()
        {
            var azar = new System.Random(3);
            b.Tirar(Modo.Normal, azar);
            float t = 0;
            while (!b.Visible(0) && t < 2) { Physics.Simulate(Paso); b.Paso(Paso); t += Paso; }
            var l0 = b.Local(dados[0].position);
            Assert.Less(l0.z, 0, "el tuyo sale de tu lado"); Assert.Greater(l0.y, 0.1f, "y sale del aire, no del paño");
            float lejos = 0, giro = 0; var antesRot = dados[0].rotation;
            while (b.Rodando && t < 30)
            {
                Physics.Simulate(Paso); b.Paso(Paso); t += Paso;
                if (!b.Visible(0)) continue;
                lejos = Mathf.Max(lejos, b.Local(dados[0].position).z - l0.z);
                giro += Quaternion.Angle(antesRot, dados[0].rotation); antesRot = dados[0].rotation;
            }
            Assert.Greater(lejos, 0.15f, "cruza el paño hacia el brujo");
            Assert.Greater(giro, 360f, "da más de una vuelta");
            Assert.Greater(t, 0.6f, "no cae clavado");
        }

        [Test]
        public void El_brujo_tira_de_enfrente_y_un_poco_despues()
        {
            b.Reposar(0, 7, Lugar, 0); b.Reposar(2, 12, Lugar + new Vector3(0.1f, 0, 0.1f), 0);
            b.Tirar(Modo.Normal, new System.Random(5));
            Assert.IsFalse(b.Visible(0), "los de la tirada anterior se levantan de la bandeja"); Assert.IsFalse(b.Visible(2));
            float t = 0;
            while (!b.Visible(0) && t < 2) { Physics.Simulate(Paso); b.Paso(Paso); t += Paso; }
            Assert.AreEqual(BandejaDados.Arranque, t, Paso * 1.5f, "los tuyos salen cuando la cámara ya subió");
            Assert.IsFalse(b.Visible(2), "su dado todavía no salió");
            while (!b.Visible(2) && t < 2) { Physics.Simulate(Paso); b.Paso(Paso); t += Paso; }
            Assert.AreEqual(BandejaDados.Arranque + BandejaDados.Demora, t, Paso * 1.5f);
            Assert.Greater(b.Local(dados[2].position).z, 0, "sale del lado del brujo");
        }

        [Test]
        public void El_d20_es_parejo()
        {
            var azar = new System.Random(2026);
            var veces = new int[Brujo.Caras + 1]; int total = 0; const int N = 500;
            for (int k = 0; k < N; k++)
            {
                Rodar(Modo.Ventaja, azar);
                for (int i = 0; i < 3; i++) { veces[b.Numero(i)]++; total++; }
            }
            float esperado = total / (float)Brujo.Caras, chi = 0; int min = int.MaxValue, max = 0;
            for (int n = 1; n <= Brujo.Caras; n++) { chi += (veces[n] - esperado) * (veces[n] - esperado) / esperado; min = Mathf.Min(min, veces[n]); max = Mathf.Max(max, veces[n]); }
            Debug.Log($"[Cosecha] dados parejos: {total} dados, chi² {chi:0.0} (19 grados), cara menos salida {min}, más salida {max}, esperado {esperado:0}, acomodados {b.Acomodados}");
            Assert.AreEqual(0, veces[0], "siempre sale un número del 1 al 20");
            Assert.Less(chi, 43.8f, "ninguna cara sale de más ni de menos (chi², p = 0,001)");
            Assert.Less(b.Acomodados, total * 0.03f, "casi todos se asientan solos, sin ayuda");
        }

        [Test]
        public void La_mesa_y_lo_demas_de_la_sala_no_estorban()
        {
            // la mesa de la sala tiene un choque que sobresale unos milímetros del paño: los dados no lo tienen que sentir
            var mesa = new GameObject("ColMesa"); mesa.transform.SetParent(raiz.transform, false);
            var bc = mesa.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.02f - 0.4f, 0); bc.size = new Vector3(1.5f, 0.8f, 1.5f);
            Physics.SyncTransforms();
            var azar = new System.Random(11);
            for (int k = 0; k < 10; k++) { Rodar(Modo.Ventaja, azar); for (int i = 0; i < 3; i++) QuietoYEnElPano(i, "tirada " + k); }
        }

        [Test]
        public void Las_paredes_invisibles_no_frenan_los_rayos_del_juego()
        {
            Physics.SyncTransforms();
            var arriba = Lugar + Vector3.up * (BandejaDados.Techo + 1f);
            Assert.IsFalse(Physics.Raycast(arriba, Vector3.down, 1.2f), "un rayo común pasa por la tapa");
        }

        [Test]
        public void Reposar_deja_el_numero_pedido_arriba_y_guardar_lo_esconde()
        {
            b.Reposar(0, 17, Lugar + new Vector3(0.05f, 0, -0.03f), 40f);
            QuietoYEnElPano(0, "en reposo");
            Assert.AreEqual(17, b.Numero(0));
            b.Guardar(0);
            Assert.IsFalse(b.Visible(0));
        }

        [Test]
        public void Al_terminar_la_tirada_la_fisica_del_resto_del_juego_queda_como_estaba()
        {
            float umbral = Physics.bounceThreshold;
            Rodar(Modo.Normal, new System.Random(1));
            Assert.AreEqual(umbral, Physics.bounceThreshold, "el rebote mínimo solo se baja mientras ruedan los dados");
        }
    }
}
