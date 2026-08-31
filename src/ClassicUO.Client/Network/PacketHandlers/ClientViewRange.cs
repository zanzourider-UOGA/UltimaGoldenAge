using ClassicUO.Game;
using ClassicUO.IO;
using ClassicUO.Utility;

namespace ClassicUO.Network.PacketHandlers;

internal static class ClientViewRange
{
    public static void Receive(World world, ref StackDataReader p)
    {
        p.ReadUInt8(); // lê e descarta o valor enviado pelo servidor
        world.ClientViewRange = Constants.MAX_VIEW_RANGE;
    }
}
