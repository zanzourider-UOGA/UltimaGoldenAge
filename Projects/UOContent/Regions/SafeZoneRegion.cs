using System.Text.Json.Serialization;
using Server.Mobiles;

namespace Server.Regions;

public class SafeZoneRegion : BaseRegion
{
    [JsonConstructor]
    public SafeZoneRegion(string name, Map map, int priority, params Rectangle3D[] area)
        : base(name, map, priority, area)
    {
    }

    private static bool IsProtected(Mobile m)
    {
        if (m is PlayerMobile)
        {
            return true;
        }

        if (m is BaseCreature creature &&
            creature.Controlled &&
            creature.ControlMaster is PlayerMobile)
        {
            return true;
        }

        return false;
    }

    public override bool AllowHarmful(Mobile from, Mobile target)
    {
        // Bloqueia combate envolvendo players ou pets controlados.
        if (IsProtected(from) || IsProtected(target))
        {
            return false;
        }

        return base.AllowHarmful(from, target);
    }

    public override bool OnCombatantChange(Mobile m, Mobile old, Mobile newMobile)
    {
        if (newMobile != null && (IsProtected(m) || IsProtected(newMobile)))
        {
            m.SendMessage("Combat is not allowed in this safe zone.");
            return false;
        }

        return base.OnCombatantChange(m, old, newMobile);
    }

    public override bool OnSkillUse(Mobile m, int skill)
    {
        if (skill == (int)SkillName.Stealing || skill == (int)SkillName.Snooping)
        {
            m.SendMessage("Stealing and snooping are not allowed in this safe zone.");
            return false;
        }

        return base.OnSkillUse(m, skill);
    }
    public override bool OnDamage(Mobile m, ref int damage)
    {
        damage = 0;
        return false;
    }
    public override void OnEnter(Mobile m)
    {
        base.OnEnter(m);

        if (m is PlayerMobile)
        {
            m.SendMessage(68, "You have entered a protected commerce zone.");
        }
    }

    public override void OnExit(Mobile m)
    {
        base.OnExit(m);

        if (m is PlayerMobile)
        {
            m.SendMessage(38, "You have left the protected commerce zone.");
        }
    }
}
