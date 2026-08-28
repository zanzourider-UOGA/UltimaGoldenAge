using System;
using System.Collections.Generic;
using ModernUO.Serialization;
using Server.Mobiles;

namespace Server.Items;

[SerializationGenerator(0)]
public partial class ArenaDuelStone : Item
{
    private static readonly Point3D Player1Location = new(3762, 2769, 5);
    private static readonly Point3D Player2Location = new(3780, 2769, 5);

    // Posicao de saida
    private static readonly Point3D ExitLocation = new(3759, 2783, 6);

    // Tempo maximo de uma luta
    private static readonly TimeSpan DuelTimeLimit = TimeSpan.FromMinutes(15);

    // Jogadores atualmente participando da Arena 1x1
    private static readonly HashSet<Mobile> ArenaDuelists = new();

    private Mobile _player1;
    private Mobile _player2;

    private TimerExecutionToken _waitingTimer;
    private TimerExecutionToken _countdownTimer;
    private TimerExecutionToken _duelMonitorTimer;
    private TimerExecutionToken _duelTimeoutTimer;
    private TimerExecutionToken _exitTimer;

    private int _countdown;
    private bool _duelStarted;
    private bool _duelFinished;

    // Estado de reputacao antes do duelo
    private int _player1Kills;
    private int _player2Kills;

    private int _player1ShortTermMurders;
    private int _player2ShortTermMurders;

    private int _player1Karma;
    private int _player2Karma;

    // Guarda se o jogador ja era criminal antes de entrar
    private bool _player1WasCriminal;
    private bool _player2WasCriminal;

    public static bool IsArenaDuelist(Mobile mobile)
    {
        return mobile != null && ArenaDuelists.Contains(mobile);
    }

    [Constructible]
    public ArenaDuelStone() : base(0xED4)
    {
        Name = "Arena 1x1";
        Hue = 0x21;
        Movable = false;
    }

    public override void OnDoubleClick(Mobile from)
    {
        if (!from.InRange(GetWorldLocation(), 2))
        {
            from.SendMessage("Voce esta muito longe da pedra.");
            return;
        }

        if (!from.Alive)
        {
            from.SendMessage("Mortos nao podem entrar na arena.");
            return;
        }

        if (_duelStarted || _duelFinished)
        {
            from.SendMessage("A arena ja esta em uso.");
            return;
        }

        if (from == _player1 || from == _player2)
        {
            from.SendMessage("Voce ja esta inscrito nesta luta.");
            return;
        }

        if (_player1 != null && _player2 != null)
        {
            from.SendMessage("A arena ja esta em uso.");
            return;
        }

        if (_player1 == null)
        {
            EnterPlayer1(from);
            return;
        }

        EnterPlayer2(from);
    }

    private void EnterPlayer1(Mobile player)
    {
        _player1 = player;

        ArenaDuelists.Add(player);

        SaveReputation(player, true);

        player.MoveToWorld(Player1Location, Map.Trammel);

        LockPlayer(player);

        player.SendMessage("Aguardando um adversario...");
        player.SendMessage("Se ninguem entrar em 5 segundos, voce sera retirado da arena.");

        _waitingTimer.Cancel();

        Timer.StartTimer(
            TimeSpan.FromSeconds(5),
            Player1Timeout,
            out _waitingTimer
        );
    }

    private void Player1Timeout()
    {
        if (_player1 == null || _player2 != null)
        {
            return;
        }

        var player = _player1;

        ArenaDuelists.Remove(player);

        _player1 = null;

        UnlockPlayer(player);

        if (!player.Deleted)
        {
            player.MoveToWorld(ExitLocation, Map.Trammel);
            player.SendMessage("Nenhum adversario entrou. Voce foi retirado da arena.");
        }
    }

    private void EnterPlayer2(Mobile player)
    {
        _player2 = player;

        ArenaDuelists.Add(player);

        SaveReputation(player, false);

        _waitingTimer.Cancel();

        player.MoveToWorld(Player2Location, Map.Trammel);

        LockPlayer(player);
        LockPlayer(_player1);

        StartCountdown();
    }

    private void StartCountdown()
    {
        if (_player1 == null || _player2 == null)
        {
            return;
        }

        _countdown = 3;

        SendToPlayers("O duelo comeca em 3...");

        _countdownTimer.Cancel();

        Timer.StartTimer(
            TimeSpan.FromSeconds(1),
            TimeSpan.FromSeconds(1),
            3,
            CountdownTick,
            out _countdownTimer
        );
    }

    private void CountdownTick()
    {
        if (_player1 == null || _player2 == null)
        {
            _countdownTimer.Cancel();
            return;
        }

        _countdown--;

        if (_countdown == 2)
        {
            SendToPlayers("2...");
            return;
        }

        if (_countdown == 1)
        {
            SendToPlayers("1...");
            return;
        }

        UnlockPlayer(_player1);
        UnlockPlayer(_player2);

        /*
         * Registra os dois participantes como adversarios legais.
         * Isso evita criminalidade indevida durante a luta.
         */
        RegisterLegalDuelAggression();

        /*
         * Caso alguma acao anterior tenha marcado o jogador como
         * criminal indevidamente, limpa somente se ele entrou azul.
         */
        ClearArenaCriminalStatus();

        SendToPlayers("LUTEM!");
        SendToPlayers("Tempo limite da luta: 15 minutos.");

        /*
         * O timer de 15 minutos comeca exatamente aqui,
         * quando a luta efetivamente comeca.
         */
        StartDuelMonitor();
    }

    private void RegisterLegalDuelAggression()
    {
        if (_player1 == null ||
            _player2 == null ||
            _player1.Deleted ||
            _player2.Deleted)
        {
            return;
        }

        _player2.AggressiveAction(_player1, false);
        _player1.AggressiveAction(_player2, false);
    }

    private void ClearArenaCriminalStatus()
    {
        if (_player1 != null &&
            !_player1.Deleted &&
            !_player1WasCriminal &&
            _player1.Criminal)
        {
            _player1.Criminal = false;
        }

        if (_player2 != null &&
            !_player2.Deleted &&
            !_player2WasCriminal &&
            _player2.Criminal)
        {
            _player2.Criminal = false;
        }
    }

    private void ClearDuelAggression()
    {
        if (_player1 == null || _player2 == null)
        {
            return;
        }

        /*
         * Remove as relacoes especiais de agressao criadas
         * para o duelo.
         */
        if (!_player1.Deleted)
        {
            _player1.RemoveAggressor(_player2);
            _player1.RemoveAggressed(_player2);
        }

        if (!_player2.Deleted)
        {
            _player2.RemoveAggressor(_player1);
            _player2.RemoveAggressed(_player1);
        }
    }

    private void StartDuelMonitor()
    {
        _duelStarted = true;
        _duelFinished = false;

        _duelMonitorTimer.Cancel();
        _duelTimeoutTimer.Cancel();

        /*
         * Verifica a cada 250ms se alguem morreu.
         */
        Timer.StartTimer(
            TimeSpan.FromMilliseconds(250),
            TimeSpan.FromMilliseconds(250),
            CheckDuelState,
            out _duelMonitorTimer
        );

        /*
         * Tempo maximo de 15 minutos.
         */
        Timer.StartTimer(
            DuelTimeLimit,
            DuelTimeout,
            out _duelTimeoutTimer
        );
    }

    private void DuelTimeout()
    {
        if (!_duelStarted || _duelFinished)
        {
            return;
        }

        /*
         * Se alguem morreu praticamente no mesmo instante
         * em que o timer terminou, deixa a morte decidir
         * normalmente o vencedor.
         */
        var player1Dead = _player1 == null ||
                          _player1.Deleted ||
                          !_player1.Alive;

        var player2Dead = _player2 == null ||
                          _player2.Deleted ||
                          !_player2.Alive;

        if (player1Dead || player2Dead)
        {
            if (_player1 != null &&
                _player2 != null &&
                !_player1.Deleted &&
                !_player2.Deleted)
            {
                FinishDuel(player1Dead, player2Dead);
            }

            return;
        }

        _duelFinished = true;
        _duelStarted = false;

        _duelMonitorTimer.Cancel();
        _duelTimeoutTimer.Cancel();
        _exitTimer.Cancel();

        SendToPlayers("O limite de 15 minutos foi atingido.");
        SendToPlayers("O duelo terminou empatado.");

        /*
         * Garante que nenhum efeito de reputacao da arena
         * permaneça nos jogadores.
         */
        RestoreDuelReputation();
        ClearArenaCriminalStatus();
        ClearDuelAggression();

        /*
         * No empate por tempo nao existe periodo de loot.
         * Os dois saem imediatamente.
         */
        ExitPlayer(_player1);
        ExitPlayer(_player2);

        ResetArena();
    }

    private void CheckDuelState()
    {
        if (!_duelStarted || _duelFinished)
        {
            return;
        }

        if (_player1 == null || _player2 == null)
        {
            return;
        }

        if (_player1.Deleted || _player2.Deleted)
        {
            return;
        }

        /*
         * Protecao durante todo o duelo contra criminalidade
         * indevida causada pela luta.
         */
        ClearArenaCriminalStatus();

        var player1Dead = !_player1.Alive;
        var player2Dead = !_player2.Alive;

        if (!player1Dead && !player2Dead)
        {
            return;
        }

        FinishDuel(player1Dead, player2Dead);
    }

    private void FinishDuel(bool player1Dead, bool player2Dead)
    {
        if (_duelFinished)
        {
            return;
        }

        _duelFinished = true;
        _duelStarted = false;

        _duelMonitorTimer.Cancel();

        /*
         * A luta acabou normalmente, portanto o timer
         * de 15 minutos nao e mais necessario.
         */
        _duelTimeoutTimer.Cancel();

        RestoreDuelReputation();
        ClearArenaCriminalStatus();
        ClearDuelAggression();

        PrepareForLoot(_player1);
        PrepareForLoot(_player2);

        if (player1Dead && player2Dead)
        {
            SendToPlayers("Os dois morreram! A arena sera liberada em 30 segundos.");
        }
        else if (player1Dead)
        {
            _player2.SendMessage("Voce venceu o duelo!");
            _player2.SendMessage("Voce tem 30 segundos para saquear seu adversario.");

            _player1.SendMessage("Voce foi derrotado.");
            _player1.SendMessage("A arena sera liberada em 30 segundos.");
        }
        else
        {
            _player1.SendMessage("Voce venceu o duelo!");
            _player1.SendMessage("Voce tem 30 segundos para saquear seu adversario.");

            _player2.SendMessage("Voce foi derrotado.");
            _player2.SendMessage("A arena sera liberada em 30 segundos.");
        }

        _exitTimer.Cancel();

        Timer.StartTimer(
            TimeSpan.FromSeconds(30),
            EndDuel,
            out _exitTimer
        );
    }

    private static void PrepareForLoot(Mobile player)
    {
        if (player == null || player.Deleted)
        {
            return;
        }

        player.Frozen = false;
        player.Blessed = true;
        player.Combatant = null;
    }

    private void EndDuel()
    {
        RestoreDuelReputation();

        ClearArenaCriminalStatus();
        ClearDuelAggression();

        ExitPlayer(_player1);
        ExitPlayer(_player2);

        ResetArena();
    }

    private void SaveReputation(Mobile player, bool player1)
    {
        if (player is not PlayerMobile pm)
        {
            return;
        }

        if (player1)
        {
            _player1Kills = pm.Kills;
            _player1ShortTermMurders = pm.ShortTermMurders;
            _player1Karma = pm.Karma;
            _player1WasCriminal = pm.Criminal;
        }
        else
        {
            _player2Kills = pm.Kills;
            _player2ShortTermMurders = pm.ShortTermMurders;
            _player2Karma = pm.Karma;
            _player2WasCriminal = pm.Criminal;
        }
    }

    private void RestoreDuelReputation()
    {
        if (_player1 is PlayerMobile pm1)
        {
            pm1.Kills = _player1Kills;
            pm1.ShortTermMurders = _player1ShortTermMurders;
            pm1.Karma = _player1Karma;
        }

        if (_player2 is PlayerMobile pm2)
        {
            pm2.Kills = _player2Kills;
            pm2.ShortTermMurders = _player2ShortTermMurders;
            pm2.Karma = _player2Karma;
        }
    }

    private static void LockPlayer(Mobile player)
    {
        if (player == null || player.Deleted)
        {
            return;
        }

        player.Frozen = true;
        player.Blessed = true;
    }

    private static void UnlockPlayer(Mobile player)
    {
        if (player == null || player.Deleted)
        {
            return;
        }

        player.Frozen = false;
        player.Blessed = false;
    }

    private static void ExitPlayer(Mobile player)
    {
        if (player == null)
        {
            return;
        }

        ArenaDuelists.Remove(player);

        if (player.Deleted)
        {
            return;
        }

        player.Combatant = null;
        player.Frozen = false;

        player.MoveToWorld(ExitLocation, Map.Trammel);

        /*
         * Se estiver morto quando sair da arena,
         * ressuscita automaticamente.
         */
        if (!player.Alive)
        {
            player.Resurrect();
        }

        player.Blessed = false;

        player.SendMessage("Voce foi retirado da arena.");
    }

    private void ResetArena()
    {
        _waitingTimer.Cancel();
        _countdownTimer.Cancel();
        _duelMonitorTimer.Cancel();
        _duelTimeoutTimer.Cancel();
        _exitTimer.Cancel();

        ClearDuelAggression();

        ArenaDuelists.Remove(_player1);
        ArenaDuelists.Remove(_player2);

        _player1 = null;
        _player2 = null;

        _player1Kills = 0;
        _player2Kills = 0;

        _player1ShortTermMurders = 0;
        _player2ShortTermMurders = 0;

        _player1Karma = 0;
        _player2Karma = 0;

        _player1WasCriminal = false;
        _player2WasCriminal = false;

        _countdown = 0;
        _duelStarted = false;
        _duelFinished = false;
    }

    private void SendToPlayers(string message)
    {
        if (_player1 != null && !_player1.Deleted)
        {
            _player1.SendMessage(message);
        }

        if (_player2 != null && !_player2.Deleted)
        {
            _player2.SendMessage(message);
        }
    }

    public override void OnAfterDelete()
    {
        _waitingTimer.Cancel();
        _countdownTimer.Cancel();
        _duelMonitorTimer.Cancel();
        _duelTimeoutTimer.Cancel();
        _exitTimer.Cancel();

        RestoreDuelReputation();

        ClearArenaCriminalStatus();
        ClearDuelAggression();

        ArenaDuelists.Remove(_player1);
        ArenaDuelists.Remove(_player2);

        UnlockPlayer(_player1);
        UnlockPlayer(_player2);

        base.OnAfterDelete();
    }
}
