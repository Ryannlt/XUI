using System;
using System.Globalization;
using Holdfast.Modding;
using Xui.Shared;

namespace Xui.Features.Combat
{
    // The game's own rc combat refuses anyone not logged in with rc, so these run on its mod combat handle instead.
    public static class CombatOrders
    {
        public const string StrikeWord = "strike";
        public const string ExplodeWord = "explode";
        public const string HitWord = "hit";
        public const int MostShots = 200;
        public const int MostBlasts = 20;
        public const float MostSpread = 500f;

        private const int TargetArg = 1;
        private const int AmountsArg = 2;

        private const int TypeArg = 1;
        private const int DamageArg = 2;
        private const int HeadArg = 3;

        private const string Kill = "kill";
        private const string Head = "head";
        private const string Controlled = "controlled";
        private const string FromSelf = "me";

        public static CombatOrder Parse(string word, string[] args)
        {
            var order = new CombatOrder { Word = word };
            _ = word switch
            {
                StrikeWord => ParseStrike(args, order),
                ExplodeWord => ParseExplode(args, order),
                HitWord => ParseHit(args, order),
                _ => order.Fail($"XUI has no combat word {word}."),
            };
            return order;
        }

        public static string Usage(string word) => word switch
        {
            StrikeWord => "Usage: rc admin strike <ammo> <player id|me> [count] [spread] [sky|above|me] [launcher] [controlled]",
            ExplodeWord => "Usage: rc admin explode <explosion> <player id|me> [count] [spread]",
            _ => "Usage: rc admin hit <player id|me> <damage type> <amount|kill> [head]",
        };

        private static bool ParseStrike(string[] args, CombatOrder order)
        {
            if (args.Length < AmountsArg || !TryEnum(args[0], out AmmoType ammo) || ammo == AmmoType.None) return order.Fail(Usage(StrikeWord));

            order.Ammo = ammo;
            order.Target = args[TargetArg];
            int next = ParseAmounts(args, order, MostShots);
            for (int i = next; i >= 0 && i < args.Length; i++)
            {
                if (!TryStrikeExtra(args[i], order)) return order.Fail($"{args[i]} isn't a start, a launcher or controlled. {Usage(StrikeWord)}");
            }
            return next >= 0;
        }

        private static bool TryStrikeExtra(string arg, CombatOrder order)
        {
            if (string.Equals(arg, Controlled, StringComparison.OrdinalIgnoreCase)) order.ControlledRockets = true;
            else if (string.Equals(arg, FromSelf, StringComparison.OrdinalIgnoreCase)) order.Start = ProjectileStart.Player;
            else if (TryEnum(arg, out ProjectileStart start) && (start == ProjectileStart.Sky || start == ProjectileStart.Above)) order.Start = start;
            else if (TryEnum(arg, out LauncherType launcher) && launcher != LauncherType.None) order.Launcher = launcher;
            else return false;
            return true;
        }

        private static bool ParseExplode(string[] args, CombatOrder order)
        {
            if (args.Length < AmountsArg || !TryEnum(args[0], out ExplosionType explosion) || explosion == ExplosionType.None) return order.Fail(Usage(ExplodeWord));

            order.Explosion = explosion;
            order.Target = args[TargetArg];
            int next = ParseAmounts(args, order, MostBlasts);
            return next >= 0 && (next >= args.Length || order.Fail(Usage(ExplodeWord)));
        }

        // Count then spread, both optional; gives the index of the first word left, or -1 when one is out of range.
        private static int ParseAmounts(string[] args, CombatOrder order, int most)
        {
            int next = AmountsArg;
            if (next < args.Length && int.TryParse(args[next], out int count))
            {
                if (count < 1 || count > most) return order.Rejected($"Count is 1 to {most}.");
                order.Count = count;
                next++;
            }
            if (next < args.Length && TryNumber(args[next], out float spread))
            {
                if (spread < 0f || spread > MostSpread) return order.Rejected($"Spread is 0 to {MostSpread} meters.");
                order.Spread = spread;
                next++;
            }
            return next;
        }

        private static bool ParseHit(string[] args, CombatOrder order)
        {
            if (args.Length < HeadArg || args.Length > HeadArg + 1 || !TryEnum(args[TypeArg], out ModDamageType type) || type == ModDamageType.None) return order.Fail(Usage(HitWord));

            order.Target = args[0];
            order.DamageType = type;
            order.Lethal = string.Equals(args[DamageArg], Kill, StringComparison.OrdinalIgnoreCase);
            if (!order.Lethal)
            {
                if (!TryNumber(args[DamageArg], out float damage) || damage <= 0f) return order.Fail("Amount is a number above 0, or kill.");
                order.Damage = damage;
            }
            order.Headshot = args.Length > HeadArg && string.Equals(args[HeadArg], Head, StringComparison.OrdinalIgnoreCase);
            return args.Length == HeadArg || order.Headshot || order.Fail(Usage(HitWord));
        }

        private static bool TryEnum<T>(string text, out T value) where T : struct, Enum => EnumParser.TryParseStrict(text, out value) && Enum.IsDefined(typeof(T), value);

        // NaN and infinity read as numbers too, and would pass every range check here.
        private static bool TryNumber(string text, out float value) =>
            float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
