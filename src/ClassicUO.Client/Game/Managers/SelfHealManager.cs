using ClassicUO.Configuration;
using ClassicUO.Game.Managers.Hotkeys;
using SDL3;

namespace ClassicUO.Game.Managers
{
    /// <summary>
    /// Golden Age: Self Heal / Auto Cure automático do TazUO desabilitado.
    /// Cure e Heal manuais continuam disponíveis por hotkeys/macros comuns.
    /// </summary>
    public static class SelfHealManager
    {
        public const string SelfHealHotkeyId = "selfheal";

        public static void Load()
        {
            Disable();
        }

        internal static HotKeyEntry RegisterHotkey()
        {
            Profile p = ProfileManager.CurrentProfile;

            var imported = new HotkeyBinding(
                (SDL.SDL_Keycode)(p?.SelfHeal_Key ?? 0),
                (SDL.SDL_Keymod)(p?.SelfHeal_Mod ?? 0)
            );

            return HotKeys.Register(SelfHealHotkeyId, "Self Heal", imported, "Self Heal");
        }

        public static void Unload()
        {
            Disable();
        }

        public static void Update()
        {
            // Impede que perfis antigos ou configurações carregadas reativem o recurso.
            Disable();
        }

        public static void HandleKeyDown(SDL.SDL_Keycode key, SDL.SDL_Keymod mod, bool repeat)
        {
            // Golden Age: execução automática bloqueada.
        }

        private static void Disable()
        {
            Profile p = ProfileManager.CurrentProfile;

            if (p != null)
            {
                p.SelfHeal_Enabled = false;
                p.SelfHeal_Key = 0;
                p.SelfHeal_Mod = 0;
            }
        }
    }
}
