using ClassicUO.Configuration;
using ClassicUO.Game.GameObjects;
using System;

namespace ClassicUO.Game.Managers
{
    /// <summary>
    /// Golden Age: Bandage Agent automático desabilitado.
    ///
    /// Mantemos a classe e a API pública esperada pelo restante do cliente
    /// para não quebrar packet handlers/GameScene, mas nenhuma mudança de HP,
    /// poison, perfil antigo ou macro de ToggleBandageAgent consegue iniciar
    /// bandagem automática.
    ///
    /// Os macros manuais BandageSelf/BandageTarget continuam separados no
    /// MacroManager e não dependem deste manager.
    /// </summary>
    internal class BandageManager : IDisposable
    {
        public static BandageManager Instance
        {
            get
            {
                if (field == null)
                    field = new();

                return field;
            }
            private set;
        }

        public int PendingHealCount => 0;
        public int PendingInGlobalQueueCount => 0;

        private BandageManager()
        {
            Disable();
        }

        public void SetPoisoned(uint serial, bool status)
        {
            Disable();
        }

        public void OnMobileHpChanged(Mobile mobile, int oldHp, int newHp)
        {
            Disable();
        }

        public void Update()
        {
            // Reforça a regra a cada frame para impedir que perfil antigo,
            // importação ou qualquer outro código religue o Bandage Agent.
            Disable();
        }

        private static void Disable()
        {
            Profile profile = ProfileManager.CurrentProfile;

            if (profile != null)
                profile.EnableBandageAgent = false;
        }

        public void Dispose()
        {
            Disable();
            Instance = null;
        }
    }
}
