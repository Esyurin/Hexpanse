using System;
using System.Collections.Generic;
using System.Linq;

namespace Hexpanse.Domain.Economy
{
    /// <summary>
    /// 자원별 보유량과 초당 생산. NationEconomy가 소유하고 돈과 같은 시점에 시간을 반영한다.
    /// </summary>
    public sealed class NationMaterials
    {
        private static readonly int s_kindCount = Enum.GetValues(typeof(MaterialKind)).Length;

        private readonly double[] _amounts = new double[s_kindCount];
        private readonly double[] _outputsPerSecond = new double[s_kindCount];

        /// <param name="startAmounts">시작 보유량. 없는 종류는 0이다.</param>
        public NationMaterials(params MaterialAmount[] startAmounts)
        {
            foreach (MaterialAmount start in startAmounts)
            {
                // NaN은 모든 비교가 거짓이라 허용 범위 안인지로 판정한다.
                bool isValid = start.Amount >= 0d && !double.IsInfinity(start.Amount);
                if (!isValid)
                {
                    throw new ArgumentException($"{start.Kind}의 시작값은 0 이상의 유한한 수여야 한다: {start.Amount}", nameof(startAmounts));
                }

                _amounts[(int)start.Kind] = start.Amount;
            }
        }

        /// <summary>보유량이나 초당 생산이 바뀐 직후 알린다.</summary>
        public event Action Changed;

        public double GetAmount(MaterialKind kind)
        {
            return _amounts[(int)kind];
        }

        public double GetOutputPerSecond(MaterialKind kind)
        {
            return _outputsPerSecond[(int)kind];
        }

        public bool CanSpend(IEnumerable<MaterialAmount> costs)
        {
            return costs.All(cost => cost.Amount <= GetAmount(cost.Kind));
        }

        // 하나라도 모자라면 상태를 바꾸지 않고 false를 돌려준다. 비용에 같은 종류를 두 번 넣지 않는다.
        public bool TrySpend(IReadOnlyCollection<MaterialAmount> costs)
        {
            if (!CanSpend(costs))
            {
                return false;
            }

            if (costs.Count == 0)
            {
                return true;
            }

            foreach (MaterialAmount cost in costs)
            {
                _amounts[(int)cost.Kind] -= cost.Amount;
            }

            Changed?.Invoke();
            return true;
        }

        /// <summary>종류마다 하나씩 담은 지금의 보유량. 나중에 바뀌어도 돌려준 값은 그대로다.</summary>
        public MaterialAmount[] GetAmounts()
        {
            return _amounts.Select((amount, index) => new MaterialAmount((MaterialKind)index, amount)).ToArray();
        }

        /// <summary>시간 반영과 별개로 얻은 자원을 더한다.</summary>
        public void Earn(MaterialKind kind, double amount)
        {
            _amounts[(int)kind] += amount;
            Changed?.Invoke();
        }

        // NationEconomy가 시설 효과를 받을 때만 부른다.
        internal void SetOutputs(IReadOnlyList<MaterialAmount> outputsPerSecond)
        {
            var outputs = new double[s_kindCount];
            foreach (MaterialAmount output in outputsPerSecond)
            {
                outputs[(int)output.Kind] = output.Amount;
            }

            if (outputs.SequenceEqual(_outputsPerSecond))
            {
                return;
            }

            outputs.CopyTo(_outputsPerSecond, 0);
            Changed?.Invoke();
        }

        // NationEconomy.Advance가 돈과 함께 반영할 때만 부른다.
        internal void Advance(double elapsedSeconds)
        {
            bool hasOutput = false;
            for (int i = 0; i < s_kindCount; i++)
            {
                _amounts[i] += _outputsPerSecond[i] * elapsedSeconds;
                hasOutput |= _outputsPerSecond[i] != 0d;
            }

            if (hasOutput)
            {
                Changed?.Invoke();
            }
        }
    }
}
