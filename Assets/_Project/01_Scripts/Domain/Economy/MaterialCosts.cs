using System;
using System.Collections.Generic;
using System.Linq;

namespace Hexpanse.Domain.Economy
{
    /// <summary>
    /// 자원만 쓰는 비용의 검증.
    /// </summary>
    internal static class MaterialCosts
    {
        /// <summary>비어 있거나, 같은 자원이 두 번 있거나, 0보다 큰 유한한 수가 아니면 ArgumentException으로 거부한다.</summary>
        public static void Validate(IReadOnlyList<MaterialAmount> costs, string paramName)
        {
            if (costs.Count == 0)
            {
                throw new ArgumentException("자원 비용이 비어 있다", paramName);
            }

            if (costs.Select(cost => cost.Kind).Distinct().Count() != costs.Count)
            {
                throw new ArgumentException("같은 자원의 비용이 두 번 이상 있다", paramName);
            }

            foreach (MaterialAmount cost in costs)
            {
                // NaN은 모든 비교가 거짓이라 허용 범위 안인지로 판정한다.
                bool isValid = cost.Amount > 0d && !double.IsInfinity(cost.Amount);
                if (!isValid)
                {
                    throw new ArgumentException($"{cost.Kind} 비용은 0보다 큰 유한한 수여야 한다: {cost.Amount}", paramName);
                }
            }
        }
    }
}
