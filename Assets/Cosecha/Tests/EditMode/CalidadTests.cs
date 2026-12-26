using NUnit.Framework;

namespace Cosecha.Tests
{
    // Línea chacra (25/12/26): la resolución automática.
    public sealed class CalidadTests
    {
        [Test]
        public void Con_pocos_cuadros_baja_un_paso_y_con_muchos_sube()
        {
            Assert.AreEqual(0.9f, Calidad.Ajustar(1f, Calidad.Baja - 1), 1e-4f);
            Assert.AreEqual(0.8f, Calidad.Ajustar(0.9f, 30), 1e-4f);
            Assert.AreEqual(0.9f, Calidad.Ajustar(0.8f, Calidad.Sube + 1), 1e-4f);
            Assert.AreEqual(0.8f, Calidad.Ajustar(0.8f, 60), 1e-4f, "entre los dos umbrales se queda");
            Assert.AreEqual(1f, Calidad.Ajustar(1f, 60), 1e-4f);
        }

        [Test]
        public void No_se_pasa_de_los_topes()
        {
            Assert.AreEqual(Calidad.Min, Calidad.Ajustar(Calidad.Min, 10), 1e-4f);
            Assert.AreEqual(Calidad.Max, Calidad.Ajustar(Calidad.Max, 200), 1e-4f);
            float e = 1f; for (int i = 0; i < 20; i++) e = Calidad.Ajustar(e, 5);
            Assert.AreEqual(Calidad.Min, e, 1e-4f);
            for (int i = 0; i < 20; i++) e = Calidad.Ajustar(e, 500);
            Assert.AreEqual(Calidad.Max, e, 1e-4f);
        }

        [Test]
        public void Subir_un_paso_no_lo_hace_bajar_de_nuevo()
        {
            // lo peor: todo el costo son píxeles. Al subir de e a e + paso, los cuadros caen como (e / (e + paso))²
            for (float e = Calidad.Min; e < Calidad.Max - 1e-3f; e += Calidad.Paso)
            {
                float despues = Calidad.Sube * (e * e) / ((e + Calidad.Paso) * (e + Calidad.Paso));
                Assert.Greater(despues, Calidad.Baja, $"de {e:0.0} a {e + Calidad.Paso:0.0}");
            }
            Assert.Greater(Calidad.Ventana, 0); Assert.Greater(Calidad.Reposo, 0); Assert.Greater(Calidad.Arranque, 0);
        }

        [Test]
        public void En_las_capturas_automaticas_no_corre_salvo_que_se_pida()
        {
            Assert.IsTrue(Calidad.Corre(null));
            Assert.IsTrue(Calidad.Corre(new[] { "Cosecha.exe", "-screen-width", "1920" }));
            Assert.IsFalse(Calidad.Corre(new[] { "Cosecha.exe", "-autoshot-cueva", "C:/x" }));
            Assert.IsFalse(Calidad.Corre(new[] { "Cosecha.exe", null, "-autoshot" }));
            Assert.IsTrue(Calidad.Corre(new[] { "Cosecha.exe", "-autoshot-chacra-perf", "C:/x", "-calidad-auto" }));
        }
    }
}
