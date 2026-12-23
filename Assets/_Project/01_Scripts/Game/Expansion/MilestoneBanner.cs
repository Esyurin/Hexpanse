using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Map;
using TMPro;
using UnityEngine;

namespace Hexpanse.Game.Expansion
{
    /// <summary>
    /// 축하할 타일 수에 닿거나 타일을 빼앗기면 문구를 잠시 보여 준다. 축하할 때만 효과음을 내고, 조작은 막지 않는다.
    /// </summary>
    public sealed class MilestoneBanner : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _content;
        [SerializeField] private TMP_Text _text;
        [SerializeField, Min(0.1f)] private float _visibleSeconds = 2f;
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 0.25f;
        [SerializeField, Header("Sound")] private AudioSource _audioSource;
        [SerializeField] private AudioClip _celebrationClip;

        private HexWorld _world;
        private TerritoryMilestones _milestones;
        private float _elapsedSeconds;

        public void Bind(HexWorld world, TerritoryMilestones milestones)
        {
            _world = world;
            _milestones = milestones;
            _world.TileLost += OnTileLost;
            _milestones.Reached += OnMilestoneReached;
        }

        private void Awake()
        {
            _content.alpha = 0f;
            enabled = false;
        }

        // 한 번에 여러 개를 넘으면 마지막 수만 남는다. 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다.
        private void Show(string text)
        {
            _text.text = text;
            _elapsedSeconds = 0f;
            enabled = true;
        }

        private void OnTileLost(HexCoord coord)
        {
            Show("영토를 빼앗김");
        }

        private void OnMilestoneReached(int tileCount)
        {
            Show($"영토 {tileCount}타일 달성");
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
                _world.TileLost -= OnTileLost;
                _milestones.Reached -= OnMilestoneReached;
            }
        }
    }
}
