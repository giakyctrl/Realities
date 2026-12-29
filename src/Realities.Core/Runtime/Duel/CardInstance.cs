#nullable enable
using System;
using Realities.Core.Cards;

namespace Realities.Core.Duel
{
    public sealed class CardInstance
    {
        public CardInstance(int instanceId, CardDefinition definition, PlayerId owner)
        {
            InstanceId = instanceId;
            BaseDefinition = definition ?? throw new ArgumentNullException(nameof(definition));
            Definition = BaseDefinition;
            Owner = owner;
        }

        public int InstanceId { get; }
        public CardDefinition BaseDefinition { get; }
        public CardDefinition Definition { get; private set; }
        public PlayerId Owner { get; }
        public bool IsTransformed =>
            !string.Equals(Definition.Id, BaseDefinition.Id, StringComparison.Ordinal);

        internal void TransformTo(CardDefinition newDefinition)
        {
            Definition = newDefinition ?? throw new ArgumentNullException(nameof(newDefinition));
        }

        internal void RevertToBase()
        {
            Definition = BaseDefinition;
        }
    }
}
