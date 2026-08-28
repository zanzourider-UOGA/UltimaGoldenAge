using System;
using ModernUO.Serialization;
using Server.Items;

namespace Server.Mobiles;

[SerializationGenerator(0, false)]
public partial class PardonJudge : BaseCreature
{
    // PREÇO DO PERDÃO - alteramos depois se quiser
    private const int PardonPrice = 20000;

    [Constructible]
    public PardonJudge() : base(AIType.AI_Vendor, FightMode.None)
    {
        Name = "o Juiz";
        Title = "Magistrado Real";

        Body = 0x190;
        Hue = Race.Human.RandomSkinHue();

        Blessed = true;

        SetStr(100);
        SetDex(100);
        SetInt(100);

        AddItem(new Robe(0x497));
        AddItem(new Cloak(0x455));
        AddItem(new Sandals());

        Utility.AssignRandomHair(this);
    }



    public override void OnDoubleClick(Mobile from)
    {
        if (from is not PlayerMobile pm)
        {
            return;
        }

        if (!from.InRange(this, 6))
        {
            from.SendMessage("Chegue mais perto do Juiz.");
            return;
        }

        Direction = GetDirectionTo(from);

        SayTo(from, $"Teu karma atual é {pm.Karma}.");
        SayTo(from, $"Tens {pm.Kills} assassinatos registrados.");

        if (pm.ShortTermMurders > 0)
        {
            SayTo(from, $"Destes, {pm.ShortTermMurders} ainda pesam sobre tua consciência.");
        }

        if (pm.Kills < 1)
        {
            SayTo(from, "Não és considerado um assassino pelas leis de Britannia.");
            return;
        }

        SayTo(from, $"Posso conceder-te um perdão por {PardonPrice:N0} moedas de ouro.");
        SayTo(from, "Se aceitas, mantenha o ouro em tua mochila e diga: perdao");
    }

    public override bool HandlesOnSpeech(Mobile from)
    {
        return from is PlayerMobile && from.InRange(this, 3);
    }

    public override void OnSpeech(SpeechEventArgs e)
    {
        base.OnSpeech(e);

        if (e.Mobile is not PlayerMobile pm || !pm.InRange(this, 3))
        {
            return;
        }

        var speech = e.Speech;

        if (!speech.Contains("perdao", StringComparison.OrdinalIgnoreCase) &&
            !speech.Contains("perdão", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        e.Handled = true;

        if (pm.Kills < 1)
        {
            SayTo(pm, "Não necessitas de perdão. Não és um assassino.");
            return;
        }

        if (pm.Backpack == null ||
            !pm.Backpack.ConsumeTotal(typeof(Gold), PardonPrice))
        {
            SayTo(pm, $"Não possuis {PardonPrice:N0} moedas de ouro em tua mochila.");
            return;
        }

        pm.Kills--;

        if (pm.ShortTermMurders > 0)
        {
            pm.ShortTermMurders--;
        }

        SayTo(pm, "A Coroa aceitou teu pagamento.");
        SayTo(pm, "Um de teus crimes mais graves foram perdoados. Não desperdice esta segunda chance.");
    }
}
