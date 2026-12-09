using Holdfast.Modding;

namespace Xui.Features.Combat
{
    public sealed class CombatOrder
    {
        public string Word { get; set; } = string.Empty;

        // A player id, or "me".
        public string Target { get; set; } = string.Empty;

        public int Count { get; set; } = 1;

        public float Spread { get; set; }

        public AmmoType Ammo { get; set; }

        public ProjectileStart Start { get; set; } = ProjectileStart.Sky;

        public LauncherType Launcher { get; set; }

        public bool ControlledRockets { get; set; }

        public ExplosionType Explosion { get; set; }

        public ModDamageType DamageType { get; set; }

        public float Damage { get; set; }

        public bool Lethal { get; set; }

        public bool Headshot { get; set; }

        public string Error { get; private set; } = string.Empty;

        public bool IsValid => Error.Length == 0;

        public bool Fail(string error)
        {
            Error = error;
            return false;
        }

        public int Rejected(string error)
        {
            Error = error;
            return -1;
        }
    }
}
