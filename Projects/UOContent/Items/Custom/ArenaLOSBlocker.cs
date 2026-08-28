using ModernUO.Serialization;

namespace Server.Items;

[SerializationGenerator(0)]
public partial class ArenaLOSBlocker : Item, ILineOfSightBlocker
{
    [Constructible]
    public ArenaLOSBlocker() : base(0x0C8F)
    {
        Name = "Arena LOS Blocker";
        Movable = false;
        Visible = true;
    }
}
