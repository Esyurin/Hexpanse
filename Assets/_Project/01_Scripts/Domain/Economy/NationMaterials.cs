using System;

namespace Hexpanse.Domain.Economy
{
    /// <summary>
    /// 밀과 철의 보유량과 초당 생산. NationEconomy가 소유하고 돈과 같은 시점에 시간을 반영한다.
    /// </summary>
    public sealed class NationMaterials
    {
        private static readonly int s_kindCount = Enum.GetValues(typeof(MaterialKind)).Length;

        private readonly double[] _amounts = new double[s_kindCount];
        private readonly double[] _outputsPerSecond = new double[s_kindCount];

        public NationMaterials(double wheat = 0d, double iron = 0d)
        {
            ValidateStartAmount(wheat, nameof(wheat));
            ValidateStartAmount(iron, nameof(iron));
            _amounts[(int)MaterialKind.Wheat] = wheat;
            _amounts[(int)MaterialKind.Iron] = iron;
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

        public bool CanSpend(MaterialKind kind, double amount)
        {
            return amount <= GetAmount(kind);
        }

        // 모자라면 상태를 바꾸지 않고 false를 돌려준다.
        public bool TrySpend(MaterialKind kind, double amount)
        {
            if (!CanSpend(kind, amount))
            {
                return false;
            }

            if (amount != 0d)
            {
                _amounts[(int)kind] -= amount;
                Changed?.Invoke();
            }

            return true;
        }

        /// <summary>시간 반영과 별개로 얻은 자원을 더한다.</summary>
        public void Earn(MaterialKind kind, double amount)
        {
            _amounts[(int)kind] += amount;
            Changed?.Invoke();
        }

        // NationEconomy가 시설 효과를 받을 때만 부른다.
        internal void SetOutputs(double wheatPerSecond, double ironPerSecond)
        {
            if (wheatPerSecond == GetOutputPerSecond(MaterialKind.Wheat) && ironPerSecond == GetOutputPerSecond(MaterialKind.Iron))
            {
                return;
            }

            _outputsPerSecond[(int)MaterialKind.Wheat] = wheatPerSecond;
            _outputsPerSecond[(int)MaterialKind.Iron] = ironPerSecond;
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

        private static void ValidateStartAmount(double amount, string paramName)
        {
            // NaN은 모든 비교가 거짓이라 허용 범위 안인지로 판정한다.
            bool isValid = amount >= 0d && !double.IsInfinity(amount);
            if (!isValid)
            {
                throw new ArgumentException($"자원의 시작값은 0 이상의 유한한 수여야 한다: {amount}", paramName);
            }
        }
    }
}
