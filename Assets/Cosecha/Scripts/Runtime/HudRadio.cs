// La indicación de la radio del mostrador (Radio.cs). Va antes que la del mostrador: gana solo si la estás mirando.
namespace Cosecha
{
    public sealed partial class Hud
    {
        // Verdadero si puso la indicación.
        bool PromptRadio()
        {
            if (!g.NearRadio) return false;
            SetPrompt("E", Radio.Indicacion(g.RadioPrendida));
            return true;
        }
    }
}
