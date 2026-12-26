using NUnit.Framework;
using UnityEngine.UIElements;

namespace Cosecha.Tests
{
    public class ArranqueUiTests
    {
        [Test]
        public void Prepara_la_interfaz_sin_romper_y_se_puede_llamar_dos_veces()
        {
            Assert.DoesNotThrow(ArranqueUi.Preparar);
            Assert.DoesNotThrow(ArranqueUi.Preparar);
            CollectionAssert.Contains(ArranqueUi.Clases, typeof(UIDocument));
        }
    }
}
