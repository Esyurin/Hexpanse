using System.Collections.Generic;
using Hexpanse.Domain.Achievements;
using TMPro;
using UnityEngine;

namespace Hexpanse.Game.Achievements
{
    /// <summary>
    /// 업적 창의 한 칸. 다음 목표와 진행도, 달성한 목표 수를 보여 준다.
    /// </summary>
    public sealed class AchievementRowView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _stageText;
        [SerializeField] private TMP_Text _goalText;
        [SerializeField] private TMP_Text _progressText;
        [SerializeField] private RectTransform _fill;
        [SerializeField] private Color _completedColor = Color.white;

        private NationAchievements _achievements;
        private AchievementKind _kind;

        public void Bind(NationAchievements achievements, AchievementKind kind)
        {
            _achievements = achievements;
            _kind = kind;
            _titleText.text = AchievementFormat.GetTitle(kind);
        }

        public void Refresh()
        {
            IReadOnlyList<double> goals = _achievements.GetGoals(_kind);
            int reachedCount = _achievements.GetReachedCount(_kind);
            bool isCompleted = reachedCount == goals.Count;
            double goal = goals[isCompleted ? reachedCount - 1 : reachedCount];
            double value = _achievements.GetValue(_kind);
            _stageText.text = $"{reachedCount}/{goals.Count}";
            _goalText.text = AchievementFormat.FormatGoal(_kind, goal);
            _progressText.text = isCompleted ? "모두 달성" : AchievementFormat.FormatProgress(value, goal);
            _fill.anchorMax = new Vector2(Mathf.Clamp01((float)(value / goal)), 1f);
            if (isCompleted)
            {
                _titleText.color = _completedColor;
                _stageText.color = _completedColor;
                _progressText.color = _completedColor;
            }
        }
    }
}
