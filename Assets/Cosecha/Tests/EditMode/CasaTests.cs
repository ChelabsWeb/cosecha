using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    public class CasaTests
    {
        static readonly Vector3 Puerta = new Vector3(-4.15f, 0, -9.1f), Afuera = Vector3.forward;

        // 23/12, pedido del usuario: en la casa hay dos personas, el Gordo en una mesa y su primo en la otra.
        static readonly Vector3 SitioBrujo = new Vector3(0, 0, 1.35f), SitioCrupier = new Vector3(4.7f, 0, 1.45f);

        [Test]
        public void Cada_mesa_de_la_casa_tiene_su_dueno()
        {
            Assert.AreEqual(Puesto.Brujo, Casa.Atiende(false), "los dados son del primo");
            Assert.AreEqual(Puesto.Crupier, Casa.Atiende(true), "el blackjack lo reparte el Gordo");
        }

        [Test]
        public void El_globo_lleva_el_nombre_del_que_habla()
        {
            Assert.AreEqual("Gordo", Casa.Nombre(Puesto.Mostrador));
            Assert.AreEqual("Gordo", Casa.Nombre(Puesto.Crupier), "el crupier es el mismo Gordo del mostrador");
            Assert.AreEqual("El primo", Casa.Nombre(Puesto.Brujo), "el de los dados es otra persona y el globo lo dice");
        }

        [Test]
        public void Habla_uno_solo_el_que_tenes_del_lado()
        {
            Assert.IsTrue(Casa.Habla(Puesto.Mostrador, false, false, false), "afuera, el del mostrador");
            Assert.IsFalse(Casa.Habla(Puesto.Mostrador, false, true, false), "en la cueva no se lo oye");
            Assert.IsTrue(Casa.Habla(Puesto.Brujo, true, true, false), "del lado de los dados, el primo");
            Assert.IsTrue(Casa.Habla(Puesto.Crupier, true, true, true), "pasando el arco, el Gordo");
            // hay un solo globo: en ningún lugar hablan dos
            foreach (bool enCasa in new[] { false, true })
                foreach (bool cueva in new[] { false, true })
                    foreach (bool ladoBJ in new[] { false, true })
                    {
                        int hablan = 0;
                        foreach (Puesto p in System.Enum.GetValues(typeof(Puesto))) if (Casa.Habla(p, enCasa, enCasa || cueva, ladoBJ)) hablan++;
                        Assert.LessOrEqual(hablan, 1, $"casa {enCasa}, cueva {cueva}, lado bj {ladoBJ}");
                        if (enCasa) Assert.AreEqual(1, hablan, "adentro siempre hay uno que te habla");
                    }
        }

        [Test]
        public void El_lado_del_blackjack_es_el_del_crupier_y_no_titila_en_el_arco()
        {
            Assert.IsFalse(Casa.LadoBJ(false, SitioBrujo + new Vector3(0, 0, -1.6f), SitioBrujo, SitioCrupier), "en la banqueta de los dados");
            Assert.IsTrue(Casa.LadoBJ(false, SitioCrupier + new Vector3(0, 0, -1.9f), SitioBrujo, SitioCrupier), "en la banqueta del blackjack");
            // justo en el medio no cambia: se queda con el lado en el que venías
            var medio = (SitioBrujo + SitioCrupier) * 0.5f;
            Assert.IsFalse(Casa.LadoBJ(false, medio, SitioBrujo, SitioCrupier));
            Assert.IsTrue(Casa.LadoBJ(true, medio, SitioBrujo, SitioCrupier));
            Assert.IsTrue(Casa.LadoBJ(false, medio + new Vector3(0.6f, 0, 0), SitioBrujo, SitioCrupier), "un paso más y ya cambió");
            Assert.IsFalse(Casa.LadoBJ(true, medio - new Vector3(0.6f, 0, 0), SitioBrujo, SitioCrupier));
            Assert.IsTrue(Casa.LadoBJ(false, SitioCrupier + new Vector3(0, 3f, -1.9f), SitioBrujo, SitioCrupier), "la altura no cuenta");
        }

        [Test]
        public void La_puerta_se_abre_de_cerca_y_del_lado_de_afuera()
        {
            Assert.IsTrue(Casa.FrenteAPuerta(Puerta + new Vector3(0.3f, 0, 1.2f), Puerta, Afuera));
            Assert.IsFalse(Casa.FrenteAPuerta(Puerta + new Vector3(0, 0, 2.5f), Puerta, Afuera), "muy lejos");
            Assert.IsFalse(Casa.FrenteAPuerta(Puerta + new Vector3(0, 0, -1f), Puerta, Afuera), "del otro lado de la pared");
            Assert.IsTrue(Casa.FrenteAPuerta(Puerta + new Vector3(0, 1.6f, 1f), Puerta, Afuera), "la altura no cuenta");
        }

        [Test]
        public void Con_el_banco_de_la_aspiradora_al_lado_gana_el_que_miras()
        {
            var puerta = new Vector2(0, 1.4f); var banco = new Vector2(0.9f, 0.3f);     // el banco más cerca, a la derecha
            Assert.IsTrue(Casa.GanaPuerta(new Vector2(0, 1), puerta, banco, true), "mirando la puerta, la puerta");
            Assert.IsFalse(Casa.GanaPuerta(new Vector2(1, 0.2f), puerta, banco, true), "mirando el banco, el banco");
            Assert.IsTrue(Casa.GanaPuerta(new Vector2(1, 0.2f), puerta, banco, false), "con la aspiradora arreglada el banco no compite");
        }

        [Test]
        public void Para_salir_hay_que_mirar_la_puerta()
        {
            var aPuerta = new Vector2(0, -1);
            Assert.IsTrue(Casa.Mirando(new Vector2(0, -1), aPuerta, Casa.MiraSalida));
            Assert.IsTrue(Casa.Mirando(new Vector2(0.6f, -1), aPuerta, Casa.MiraSalida), "un poco de costado sirve");
            Assert.IsFalse(Casa.Mirando(new Vector2(0, 1), aPuerta, Casa.MiraSalida), "de espaldas, recién entrado, no");
            Assert.IsTrue(Casa.Mirando(new Vector2(0, 1), Vector2.zero, Casa.MiraSalida), "parado encima, cualquier mirada");
        }

        // La puerta de salida tiene su aplique (la vela que titila y el punto de la luz): sin él quedaba casi negra.
        [Test]
        public void La_salida_tiene_su_luz()
        {
            var pf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Cosecha/Art/Models/Casa.fbx");
            Assert.IsNotNull(pf, "falta Casa.fbx");
            Transform luz = PlantField.FindDeep(pf.transform, "Luz_Salida"), salida = PlantField.FindDeep(pf.transform, "Salida");
            Assert.IsNotNull(luz, "Casa.fbx sin Luz_Salida");
            Assert.IsNotNull(PlantField.FindDeep(pf.transform, "Llama_Salida"), "Casa.fbx sin la vela de la salida");
            Vector3 d = luz.position - salida.position;
            Assert.Less(new Vector2(d.x, d.z).magnitude, 1.2f, "la luz está al lado de la puerta");
            Assert.Greater(d.y, 1.5f, "y arriba de la cabeza");
        }

        [Test]
        public void La_casa_abre_con_la_timba()
        {
            var s = new GameState();
            Opciones.Actual = new Opciones();
            Assert.IsFalse(Casa.Abierta(s));
            s.earned = Timba.AbreCon;
            Assert.IsTrue(Casa.Abierta(s));
            Opciones.Actual.timba = false;
            Assert.IsFalse(Casa.Abierta(s), "la timba apagada en las opciones cierra la casa");
            Opciones.Actual = new Opciones();
        }

        [Test]
        public void El_fundido_llega_a_negro_en_la_mitad_y_vuelve()
        {
            Assert.AreEqual(0, Casa.Negro(0), 1e-6);
            Assert.AreEqual(1, Casa.Negro(Casa.Fundido), 1e-6);
            Assert.AreEqual(0, Casa.Negro(2 * Casa.Fundido), 1e-6);
            Assert.Less(Casa.Negro(Casa.Fundido * 0.5f), 1);
            Assert.Greater(Casa.Negro(Casa.Fundido * 0.5f), 0);
            Assert.AreEqual(Casa.Negro(Casa.Fundido * 0.4f), Casa.Negro(Casa.Fundido * 1.6f), 1e-5, "simétrico");
        }

        [Test]
        public void Con_dos_dados_se_descarta_el_que_no_cuenta()
        {
            Assert.AreEqual(-1, Casa.Descartado(Modo.Normal, 4, 15));
            Assert.AreEqual(-1, Casa.Descartado(Modo.TodoONada, 4, 15));
            Assert.AreEqual(0, Casa.Descartado(Modo.Ventaja, 4, 15));
            Assert.AreEqual(1, Casa.Descartado(Modo.Desventaja, 4, 15));
            Assert.AreEqual(1, Casa.Descartado(Modo.Ventaja, 9, 9), "empatados: cuenta el primero");
        }

        [Test]
        public void La_camara_mira_la_bandeja_de_arriba_mientras_ruedan_y_un_rato_mas()
        {
            Assert.IsFalse(Casa.DesdeArriba(true, false, false, 0), "sentado y sin tirar, la vista de siempre");
            Assert.IsTrue(Casa.DesdeArriba(true, false, true, 0), "mientras ruedan los dados");
            Assert.IsTrue(Casa.DesdeArriba(true, false, false, Casa.MiraResultado), "y un momento más, para leer el resultado");
            Assert.IsTrue(Casa.DesdeArriba(true, true, false, 0), "con Tab se queda arriba");
            Assert.IsFalse(Casa.DesdeArriba(false, true, true, 1), "parado, nunca");
            Assert.Greater(Casa.MiraResultado, 1f, "da tiempo a leer los dados");
        }
    }
}
