using Hexpanse.Domain.Economy;

namespace Hexpanse.Domain.Events
{
    /// <summary>
    /// 보급을 받아 얻은 돈이나 자원.
    /// </summary>
    public readonly struct TileEventReward
    {
        public TileEventReward(MaterialKind? material, double amount)
        {
            Material = material;
            Amount = amount;
        }

        /// <summary>얻은 자원의 종류. null이면 돈이다.</summary>
        public MaterialKind? Material { get; }

        public double Amount { get; }
    }
}
