using System;
using Realities.Core.Cards;

namespace Realities.Core.Duel
{
    public sealed class CardInstance
    {
        public CardInstance(int instanceId, CardDefinition definition, PlayerId owner)
        {
            InstanceId = instanceId;
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            Owner = owner;
        }

        public int InstanceId { get; }
        public CardDefinition Definition { get; }
        public PlayerId Owner { get; }
    }
}
