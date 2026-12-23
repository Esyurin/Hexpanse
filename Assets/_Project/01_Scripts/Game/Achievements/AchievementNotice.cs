using System.Collections.Generic;
using Hexpanse.Domain.Achievements;
using TMPro;
using UnityEngine;

namespace Hexpanse.Game.Achievements
{
    /// <summary>
    /// 달성한 업적을 차례로 잠시 보여 준다. 조작은 막지 않는다.
    /// </summary>
    public sealed class AchievementNotice : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _content;
        [SerializeField] private TMP_Text _text;
        [SerializeField, Min(0.1f)] private float _visibleSeconds = 2.5f;
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 0.25f;
        [SerializeField, Min(1)] private int _maxQueuedCount = 3;

        private readonly Queue<string> _queuedTexts = new();
        private NationAchievements _achievements;
        private float _elapsedSeconds;

        public void Bind(NationAchievements achievements)
        {
            _achievements = achievements;
            _achievements.Reached += OnReached;
        }

        private void Awake()
        {
            _content.alpha = 0f;
            enabled = false;
        }

        private void OnReached(AchievementKind kind, double goal)
        {
            _queuedTexts.Enqueue($"업적 달성: {AchievementFormat.FormatGoal(kind, goal)}");
            if (!enabled)
            {
                ShowNext();
            }
        }

        // 밀린 알림이 많으면 하나씩 보여 주는 대신 개수만 알린다. 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다.
        private void ShowNext()
        {
            if (_queuedTexts.Count > _maxQueuedCount)
            {
                _text.text = $"업적 {_queuedTexts.Count}개 달성";
                _queuedTexts.Clear();
            }
            else
            {
                _text.text = _queuedTexts.Dequeue();
            }

            _elapsedSeconds = 0f;
            enabled = true;
        }

        private void Update()
        {
            _elapsedSeconds += Time.deltaTime;
            float fadeIn = _elapsedSeconds / _fadeSeconds;
            float fadeOut = (_visibleSeconds - _elapsedSeconds) / _fadeSeconds;
            _content.alpha = Mathf.Clamp01(Mathf.Min(fadeIn, fadeOut));
            if (_elapsedSeconds < _visibleSeconds)
            {
                return;
            }

            if (_queuedTexts.Count > 0)
            {
                ShowNext();
            }
            else
            {
                enabled = false;
            }
        }

        private void OnDestroy()
        {
            // 저장 데이터가 거부되면 연결 없이 파괴될 수 있다.
            if (_achievements != null)
            {
                _achievements.Reached -= OnReached;
            }
        }
    }
}
