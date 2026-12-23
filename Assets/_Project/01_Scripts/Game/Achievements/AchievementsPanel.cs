using System.Collections.Generic;
using Hexpanse.Domain.Achievements;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hexpanse.Game.Achievements
{
    /// <summary>
    /// 업적 창을 열고 닫는다. 창이 떠 있는 동안 뒤의 조작은 막히고 게임은 계속되므로 진행도도 계속 갱신한다.
    /// </summary>
    public sealed class AchievementsPanel : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private Button _openButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private TMP_Text _summaryText;
        [SerializeField] private AchievementRowView _rowPrefab;
        [SerializeField] private RectTransform _rowRoot;
        [SerializeField, Min(0.1f)] private float _refreshSeconds = 0.5f;

        private readonly List<AchievementRowView> _rows = new();
        private NationAchievements _achievements;
        private float _waitedSeconds;

        public void Bind(NationAchievements achievements)
        {
            _achievements = achievements;
            foreach (AchievementKind kind in achievements.Kinds)
            {
                AchievementRowView row = Instantiate(_rowPrefab, _rowRoot);
                row.Bind(achievements, kind);
                _rows.Add(row);
            }

            // 서버에 업적 목표가 아직 없으면 열어도 볼 것이 없다.
            _openButton.gameObject.SetActive(achievements.GoalCount > 0);
        }

        private void Awake()
        {
            _openButton.onClick.AddListener(Open);
            _closeButton.onClick.AddListener(Close);
            _openButton.gameObject.SetActive(false);
            enabled = false;
        }

        private void Open()
        {
            _content.SetActive(true);
            Refresh();
            enabled = true;
        }

        private void Close()
        {
            _content.SetActive(false);
            enabled = false;
        }

        private void Refresh()
        {
            _waitedSeconds = 0f;
            _summaryText.text = $"달성 {_achievements.ReachedGoalCount}/{_achievements.GoalCount}";
            foreach (AchievementRowView row in _rows)
            {
                row.Refresh();
            }
        }

        private void Update()
        {
            _waitedSeconds += Time.unscaledDeltaTime;
            if (_waitedSeconds >= _refreshSeconds)
            {
                Refresh();
            }
        }
    }
}
