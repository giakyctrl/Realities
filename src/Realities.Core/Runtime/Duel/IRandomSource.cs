#nullable enable
namespace Realities.Core.Duel
{
    public interface IRandomSource
    {
        int Next(int maxValue);
    }
}
