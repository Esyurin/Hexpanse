namespace Hexpanse.Domain.Economy
{
    /// <summary>자원 한 종류와 그 양. 비용, 보유량, 초당 생산에 쓴다.</summary>
    public readonly struct MaterialAmount
    {
        public MaterialAmount(MaterialKind kind, double amount)
        {
            Kind = kind;
            Amount = amount;
        }

        public MaterialKind Kind { get; }
        public double Amount { get; }
    }
}
