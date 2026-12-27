using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // Una partida guardada con la v0.3.1 (la última publicada antes de los corrales grandes, los hongos, las geodas, los
    // vehículos y la tercera persona) tiene que seguir cargando: con lo que tenía, y con lo nuevo listo para usar.
    public sealed class PartidaV031Tests
    {
        // Así guardaba la v0.3.1 una partida avanzada: corrales de 16 (sin "corralV"), tres medidores de humedad, sin
        // canasta de hongos ni geodas, y por supuesto sin bici ni cuatri. Los nombres son los de GameState en ese tag.
        const string V031 =
            "{\"money\":61250.5,\"time\":9120.25,\"bag\":14,\"gold\":2,\"cuts\":3903,\"sold\":21487,\"papel\":1,\"smoked\":6,\"jn\":12,\"arco\":1," +
            "\"earned\":184108.5,\"won\":false,\"seen\":1797452446196," +
            "\"tools\":[\"guantes\",\"bolso\",\"tijeras\",\"podar\",\"justo\",\"carret\",\"aspi\",\"boq\",\"resorte\",\"manguera\",\"gomera\",\"tolva2\"]," +
            "\"lvKeys\":[\"filo\",\"zap\",\"fert\",\"moch\",\"tij\",\"emp\",\"tost\",\"rinde\"],\"lvVals\":[4,5,6,3,8,4,5,3]," +
            "\"mayor\":3,\"timba\":13,\"timbaNeto\":-55.0,\"bj\":102,\"bjNeto\":-4335.0,\"brujo\":7,\"brujoNeto\":3250.0,\"saltos\":25," +
            "\"peon\":4788,\"triples\":691,\"catas\":39,\"comidas\":12,\"piedras\":40,\"pedradas\":9,\"espantadas\":5,\"plumas\":3," +
            "\"cuotas\":2,\"multa\":150.0,\"cuotaT\":310.5,\"recargos\":1," +
            "\"encRaza\":2,\"encUltima\":1,\"encPide\":60,\"encLleva\":22,\"encHechos\":4,\"encFallados\":1," +
            "\"encResta\":48.5,\"encPremio\":900.0,\"encEspera\":0.0,\"encRitmo\":1.4,\"canos\":31,\"dronados\":120," +
            "\"humedad\":[0.35,0.8,0.1],\"moho\":3," +
            "\"ranRaza\":0,\"ranUltima\":0,\"ranPide\":0,\"ranLleva\":0,\"ranNoches\":0,\"ranHechos\":0,\"ranFallados\":0,\"noches\":2,\"ranPremio\":0.0," +
            "\"tutoFuera\":true,\"plantas\":[16,16,12,8,4,0]," +
            "\"ritmo\":[3,2,1,0,0,0,0],\"zonaDe\":[6,1,0,8,0,0,0],\"corralDe\":[-1,-1,-1,-1,-1,-1,-1],\"hecho\":[9440.5,4808.25,1976.0,658.5,0.0,0.0,0.0]}";

        [Test]
        public void Carga_con_todo_lo_que_tenia()
        {
            var s = GameState.FromJson(V031);
            Assert.IsNotNull(s);
            Assert.AreEqual(61250.5f, s.money); Assert.AreEqual(9120.25f, s.time); Assert.AreEqual(14, s.bag); Assert.AreEqual(2, s.gold);
            Assert.AreEqual(21487, s.sold); Assert.AreEqual(1, s.arco); Assert.AreEqual(1797452446196L, s.seen);
            Assert.AreEqual(12, s.tools.Count);
            foreach (var k in new[] { "tijeras", "aspi", "resorte", "manguera", "gomera", "tolva2" }) Assert.IsTrue(s.Has(k), k);
            Assert.AreEqual(5, s.Lv("zap")); Assert.AreEqual(3, s.Lv("moch")); Assert.AreEqual(4, s.Lv("emp"));
            Assert.AreEqual(3, s.mayor);
            Assert.AreEqual(7, s.metas, "las metas que ya había pasado quedan cumplidas");
            // la deuda, el encargo en curso y la cuadrilla, tal cual
            Assert.AreEqual(2, s.cuotas); Assert.AreEqual(150f, s.multa);
            // el plazo de la cuota en curso y sus recargos arrancan de cero: el monto cambió con la economía nueva (GameState.FromJson, línea chacra)
            Assert.AreEqual(0f, s.cuotaT); Assert.AreEqual(0, s.recargos);
            Assert.AreEqual(2, s.encRaza); Assert.AreEqual(60, s.encPide); Assert.AreEqual(22, s.encLleva); Assert.AreEqual(48.5f, s.encResta);
            CollectionAssert.AreEqual(new[] { 3, 2, 1, 0, 0, 0, 0 }, s.ritmo);
            CollectionAssert.AreEqual(new[] { 6, 1, 0, 8, 0, 0, 0 }, s.zonaDe);
            Assert.AreEqual(9440.5f, s.hecho[0]);
            Assert.IsTrue(s.tutoFuera, "no le vuelve a salir el tutorial");
            Assert.AreEqual(2, s.noches); Assert.AreEqual(3, s.moho);
        }

        [Test]
        public void Los_corrales_de_16_pasan_en_proporcion_a_los_de_ahora()
        {
            var s = GameState.FromJson(V031);
            Assert.AreEqual(Economy.CorralV, s.corralV);
            Assert.AreEqual(Razas.Count, s.plantas.Length);
            Assert.AreEqual(Economy.PlantasMax, s.Plantas(0));
            Assert.AreEqual(Economy.PlantasMax, s.Plantas(1));
            Assert.AreEqual(Economy.MigrarPlantas(12, 0), s.Plantas(2));
            Assert.AreEqual(Economy.PlantasMax / 2, s.Plantas(3));
            Assert.AreEqual(Economy.PlantasMax / 4, s.Plantas(4));
            Assert.AreEqual(0, s.Plantas(5), "el corral cerrado sigue cerrado");
        }

        [Test]
        public void Lo_que_no_existia_arranca_vacio_y_con_su_tamano()
        {
            var s = GameState.FromJson(V031);
            // la cueva tenía tres grupos de macetas: los medidores que traía se conservan y los nuevos arrancan en cero
            Assert.AreEqual(Macetas.Grupos, s.humedad.Length);
            Assert.AreEqual(0.35f, s.humedad[0], 1e-5f); Assert.AreEqual(0.8f, s.humedad[1], 1e-5f); Assert.AreEqual(0.1f, s.humedad[2], 1e-5f);
            for (int g = 3; g < Macetas.Grupos; g++) Assert.AreEqual(0f, s.humedad[g], "grupo " + g);
            // hongos y geodas
            Assert.AreEqual(Hongos.Especies, s.canasta.Length);
            foreach (int n in s.canasta) Assert.AreEqual(0, n);
            Assert.AreEqual(0f, s.canastaValor); Assert.AreEqual(0, s.hongos); Assert.AreEqual(0, s.geodas); Assert.AreEqual(0, s.geoRotas);
            // y lo que mira Pistaccio para asustarse o festejar no explota con una partida de antes
            Assert.AreEqual(2, Deuda.Pagadas(s));
            Assert.DoesNotThrow(() => { Deuda.ConApuro(s); Deuda.Vencida(s); Cotorras.Activas(s); });
        }

        [Test]
        public void No_trae_vehiculos_y_se_pueden_comprar()
        {
            var s = GameState.FromJson(V031);
            Assert.IsFalse(Vehiculos.Alguno(s));
            Assert.IsFalse(Vehiculos.Tiene(s, Vehiculo.Bici)); Assert.IsFalse(Vehiculos.Tiene(s, Vehiculo.Cuatri));
            int tanque = Economy.Capacity(s);
            // ya tiene la aspiradora: la bici está para comprar; el cuatri recién después
            Assert.IsTrue(Economy.CanBuy(s, Vehiculos.Bici, out float costo, out string trabado), trabado);
            Assert.AreEqual(Vehiculos.CostoBici, costo);
            Assert.IsFalse(Economy.CanBuy(s, Vehiculos.Cuatri, out _, out trabado)); Assert.IsNotNull(trabado);
            Assert.IsTrue(Economy.TryBuy(s, Vehiculos.Bici));
            Assert.AreEqual(61250.5f - Vehiculos.CostoBici, s.money, 0.01f);
            Assert.AreEqual(tanque, Economy.Capacity(s));
            // el cuatri queda destrabado: falta solo la plata
            s.money = Vehiculos.CostoCuatri - 1;
            Assert.IsFalse(Economy.CanBuy(s, Vehiculos.Cuatri, out costo, out trabado)); Assert.IsNull(trabado);
            Assert.AreEqual(Vehiculos.CostoCuatri, costo);
            Assert.IsFalse(Economy.TryBuy(s, Vehiculos.Cuatri)); Assert.IsFalse(Vehiculos.Tiene(s, Vehiculo.Cuatri));
            s.money = Vehiculos.CostoCuatri;
            Assert.IsTrue(Economy.CanBuy(s, Vehiculos.Cuatri, out costo, out trabado), trabado);
            Assert.IsTrue(Economy.TryBuy(s, Vehiculos.Cuatri));
            Assert.AreEqual(Mathf.RoundToInt(tanque * 1.5f), Economy.Capacity(s), "el cuatri le agranda el tanque que ya tenía");
            // la manguera y la gomera que ya tenía siguen ahí (de a pie)
            Assert.IsTrue(Extras.Tiene(s, Extra.Manguera)); Assert.IsTrue(Extras.Tiene(s, Extra.Gomera));
        }

        [Test]
        public void Guardada_con_la_version_de_ahora_ya_no_se_vuelve_a_migrar()
        {
            var s = GameState.FromJson(V031);
            string una = JsonUtility.ToJson(s);
            StringAssert.Contains("\"corralV\"", una);
            var t = GameState.FromJson(una);
            Assert.AreEqual(una, JsonUtility.ToJson(t), "cargar y guardar otra vez la deja igual");
            Assert.AreEqual(s.Plantas(2), t.Plantas(2));
        }
    }
}
