using System;

namespace Xui.Features.Combat
{
    public sealed class CombatFeature : IDisposable
    {
        private static readonly string[] Words = { CombatOrders.StrikeWord, CombatOrders.ExplodeWord, CombatOrders.HitWord };

        public CombatFeature(ModContext context)
        {
            if (!context.IsServer) return;

            var strikes = new Strikes(context, context.Panel.Access);
            foreach (string word in Words) context.AdminWords.Add(new CombatWord(word, strikes.Run, context.Replies));
        }

        // It only adds words, which go with the context.
        public void Dispose()
        {
        }
    }
}
