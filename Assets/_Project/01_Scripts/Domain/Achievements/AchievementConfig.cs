using System;
using System.Collections.Generic;
using System.Linq;

namespace Hexpanse.Domain.Achievements
{
    /// <summary>
    /// 업적마다 차례로 달성할 목표. 목표가 없는 업적은 쓰지 않는다.
    /// </summary>
    public sealed class AchievementConfig
    {
        private readonly Dictionary<AchievementKind, double[]> _goalsByKind = new();

        public AchievementConfig(IEnumerable<KeyValuePair<AchievementKind, double[]>> goalsByKind)
        {
            foreach (KeyValuePair<AchievementKind, double[]> pair in goalsByKind)
            {
                double previous = 0d;
                foreach (double goal in pair.Value)
                {
                    // NaN도 함께 걸러진다.
                    bool isValid = goal > previous && !double.IsInfinity(goal);
                    if (!isValid)
                    {
                        throw new ArgumentException($"{pair.Key}의 목표는 0보다 크고 점점 커져야 한다: {string.Join(", ", pair.Value)}", nameof(goalsByKind));
                    }

                    previous = goal;
                }

                if (pair.Value.Length > 0)
                {
                    _goalsByKind.Add(pair.Key, pair.Value);
                }
            }
        }

        /// <summary>목표가 있는 업적. 보여 줄 순서다.</summary>
        public IEnumerable<AchievementKind> Kinds => _goalsByKind.Keys.OrderBy(kind => kind);

        public int GoalCount => _goalsByKind.Values.Sum(goals => goals.Length);

        /// <summary>작은 것부터 늘어놓은 목표. 쓰지 않는 업적이면 비어 있다.</summary>
        public IReadOnlyList<double> GetGoals(AchievementKind kind)
        {
            return _goalsByKind.TryGetValue(kind, out double[] goals) ? goals : Array.Empty<double>();
        }
    }
}
