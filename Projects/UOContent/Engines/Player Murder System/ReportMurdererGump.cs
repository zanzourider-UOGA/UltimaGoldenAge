using System;
using System.Collections.Generic;
using ModernUO.CodeGeneratedEvents;
using Server.Items;
using Server.Misc;
using Server.Mobiles;

namespace Server.Engines.PlayerMurderSystem;

/*
 * Sistema de murder automatico.
 *
 * Nao existe mais confirmacao da vitima.
 *
 * Quando um jogador mata outro jogador em uma situacao que o
 * ModernUO considera passivel de murder (CanReportMurder),
 * o murder e registrado automaticamente.
 *
 * Mortes ocorridas durante a Arena 1x1 sao ignoradas.
 */
public static class ReportMurdererGump
{
    [OnEvent(nameof(PlayerMobile.PlayerDeathEvent))]
    public static void OnPlayerDeathEvent(PlayerMobile m)
    {
        HashSet<Mobile> toGive = null;

        /*
         * Guards won't take reports of the death of a thief.
         *
         * Mantemos a regra original do ModernUO para membros
         * da Thieves Guild.
         */
        var notInThievesGuild = m.NpcGuild != NpcGuild.ThievesGuild;

        /*
         * Verifica se esta morte ocorreu dentro da Arena 1x1.
         *
         * A morte continua sendo processada normalmente para
         * fame/combat awards, mas nao gera murder count.
         */
        var arenaDuelDeath = ArenaDuelStone.IsArenaDuelist(m);

        foreach (var ai in m.Aggressors)
        {
            /*
             * O sistema original colocava o agressor em uma lista
             * para depois perguntar a vitima se ela queria reportar.
             *
             * Agora o murder e registrado automaticamente.
             */
            if (
                ai.Attacker.Player &&
                ai.CanReportMurder &&
                !ai.Reported &&
                !PlayerMurderSystem.IsRecentlyReported(m, ai.Attacker)
            )
            {
                /*
                 * So registra murder quando:
                 *
                 * - a vitima nao pertence a Thieves Guild;
                 * - a morte nao aconteceu na Arena 1x1.
                 */
                if (notInThievesGuild && !arenaDuelDeath)
                {
                    PlayerMurderSystem.ReportMurder(m, ai.Attacker);
                }

                /*
                 * Marca esta agressao como processada para impedir
                 * que a mesma morte seja contabilizada novamente.
                 */
                ai.Reported = true;
                ai.CanReportMurder = false;
            }

            /*
             * Mantem o sistema original de fame award.
             */
            if (
                ai.Attacker.Player &&
                Core.Now - ai.LastCombatTime < TimeSpan.FromSeconds(30.0)
            )
            {
                toGive ??= new HashSet<Mobile>();
                toGive.Add(ai.Attacker);
            }
        }

        /*
         * Tambem considera jogadores que foram agredidos pela vitima
         * recentemente para o calculo original de fame.
         */
        foreach (var ai in m.Aggressed)
        {
            if (
                ai.Defender.Player &&
                Core.Now - ai.LastCombatTime < TimeSpan.FromSeconds(30.0)
            )
            {
                toGive ??= new HashSet<Mobile>();
                toGive.Add(ai.Defender);
            }
        }

        /*
         * Mantem exatamente a logica original de fame award.
         */
        if (toGive?.Count > 0)
        {
            var (fameAward, _) = Titles.ComputeKillAwards(m, m.Map);

            foreach (var g in toGive)
            {
                Titles.AwardFame(g, fameAward, false);
            }
        }
    }
}
