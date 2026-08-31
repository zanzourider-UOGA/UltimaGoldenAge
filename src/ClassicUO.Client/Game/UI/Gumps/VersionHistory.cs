using ClassicUO.Configuration;
using ClassicUO.Game.Data;
using ClassicUO.Game.UI.Controls;

namespace ClassicUO.Game.UI.Gumps;

internal class VersionHistory : NineSliceGump
{
    public VersionHistory(World world)
        : base(
            world,
            0,
            0,
            400,
            300,
            ModernUIConstants.ModernUIPanel,
            ModernUIConstants.ModernUIPanel_BorderSize,
            true,
            200,
            200
        )
    {
        // Golden Age:
        // Desabilita completamente o popup de histórico de versões do TazUO.
        IsVisible = false;
        CanMove = false;
        CanCloseWithRightClick = true;
    }
}
