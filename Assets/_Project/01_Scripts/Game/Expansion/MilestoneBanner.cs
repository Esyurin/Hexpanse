using Hexpanse.Domain.Expansion;
using TMPro;
using UnityEngine;

namespace Hexpanse.Game.Expansion
{
    /// <summary>
    /// 축하할 타일 수에 닿으면 문구를 잠시 보여 주고 효과음을 낸다. 조작은 막지 않는다.
    /// </summary>
    public sealed class MilestoneBanner : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _content;
        [SerializeField] private TMP_Text _text;
        [SerializeField, Min(0.1f)] private float _visibleSeconds = 2f;
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 0.25f;
        [SerializeField, Header("Sound")] private AudioSource _audioSource;
        [SerializeField] private AudioClip _celebrationClip;

        private TerritoryMilestones _milestones;
        private float _elapsedSeconds;

        public void Bind(TerritoryMilestones milestones)
        {
            _milestones = milestones;
            _milestones.Reached += OnMilestoneReached;
        }

        private void Awake()
        {
            _content.alpha = 0f;
            enabled = false;
        }

        // 한 번에 여러 개를 넘으면 마지막 수만 남는다. 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다.
        private void OnMilestoneReached(int tileCount)
        {
            _text.text = $"영토 {tileCount}타일 달성";
            _elapsedSeconds = 0f;
            enabled = true;
            _audioSource.Stop();
            _audioSource.clip = _celebrationClip;
            _audioSource.Play();
        }

        private void Update()
        {
            _elapsedSeconds += Time.deltaTime;
            float fadeIn = _elapsedSeconds / _fadeSeconds;
            float fadeOut = (_visibleSeconds - _elapsedSeconds) / _fadeSeconds;
            _content.alpha = Mathf.Clamp01(Mathf.Min(fadeIn, fadeOut));
            if (_elapsedSeconds >= _visibleSeconds)
            {
                enabled = false;
            }
        }

        private void OnDestroy()
        {
            // 저장 데이터가 거부되면 연결 없이 파괴될 수 있다.
            if (_milestones != null)
            {
                _milestones.Reached -= OnMilestoneReached;
            }
        }
    }
}
