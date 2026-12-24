using System;
using System.Collections.Generic;
using Hexpanse.Domain.Achievements;
using UnityEngine;

namespace Hexpanse.Game.Achievements
{
    /// <summary>
    /// 인스펙터에서 편집하는 업적 하나의 목표. 도메인 값으로 바꿔 쓴다.
    /// </summary>
    [Serializable]
    public sealed class AchievementGoalSettings
    {
        [SerializeField] private AchievementKind _kind;
        [SerializeField] private double[] _goals;

        public KeyValuePair<AchievementKind, double[]> ToGoals()
        {
            return new KeyValuePair<AchievementKind, double[]>(_kind, _goals);
        }
    }
}
