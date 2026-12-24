using System.Collections.Generic;
using Hexpanse.Domain.Map;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hexpanse.Game.Economy
{
    /// <summary>
    /// 클릭으로 인구가 늘어나는 것을 알린다. 첫 확장 전에는 안내 문구를, 클릭할 때마다 늘어난 양을 보여 준다.
    /// </summary>
    public sealed class PopulationClickView : MonoBehaviour
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private RectTransform _hint;
        [SerializeField] private Vector3 _hintWorldOffset = new(0f, 0f, -2.1f);
        [SerializeField] private TMP_Text _gainPrefab;
        [SerializeField, Min(0.1f)] private float _gainDurationSeconds = 0.8f;
        [SerializeField, Min(0f)] private float _gainRise = 70f;

        private readonly List<(TMP_Text Text, float StartTime, Vector3 StartPosition)> _activeGains = new();
        private readonly Stack<TMP_Text> _idleGains = new();
        private HexWorld _world;

        // 수도만 가진 동안이 첫 확장 전이다. 저장된 게임을 이어 할 때도 같은 기준을 쓴다.
        public void Bind(HexWorld world)
        {
            _world = world;
            RefreshHint();
            _world.TileClaimed += OnTileClaimed;
        }

        private void Awake()
        {
            _hint.gameObject.SetActive(false);
        }

        /// <summary>마우스를 누른 자리에 늘어난 인구를 띄운다.</summary>
        public void ShowGain(double amount)
        {
            ShowText($"+{EconomyNumberFormat.FormatRateTrimmed(amount)}");
        }

        /// <summary>마우스를 누른 자리에 짧은 글자를 띄운다.</summary>
        public void ShowText(string text)
        {
            if (!_idleGains.TryPop(out TMP_Text gain))
            {
                gain = Instantiate(_gainPrefab, transform);
            }

            gain.text = text;
            gain.gameObject.SetActive(true);
            var gainRect = (RectTransform)gain.transform;
            gainRect.position = Mouse.current.position.ReadValue();
            _activeGains.Add((gain, Time.time, gainRect.localPosition));
        }

        private void RefreshHint()
        {
            _hint.gameObject.SetActive(_world.OwnedTiles.Count == 1);
        }

        private void OnTileClaimed(HexCoord coord)
        {
            RefreshHint();
        }

        // 오래된 것이 앞에 있어, 뒤에서부터 훑으면 지워도 순서가 어긋나지 않는다.
        private void UpdateGains()
        {
            for (int i = _activeGains.Count - 1; i >= 0; i--)
            {
                (TMP_Text gain, float startTime, Vector3 startPosition) = _activeGains[i];
                float progress = (Time.time - startTime) / _gainDurationSeconds;
                if (progress >= 1f)
                {
                    gain.gameObject.SetActive(false);
                    _idleGains.Push(gain);
                    _activeGains.RemoveAt(i);
                    continue;
                }

                gain.transform.localPosition = startPosition + new Vector3(0f, _gainRise * progress, 0f);
                gain.alpha = 1f - (progress * progress);
            }
        }

        // 카메라가 이번 프레임에 움직인 뒤의 위치를 따라간다.
        private void LateUpdate()
        {
            UpdateGains();
            if (_hint.gameObject.activeSelf)
            {
                _hint.position = (Vector2)_camera.WorldToScreenPoint(_hintWorldOffset);
            }
        }

        private void OnDestroy()
        {
            // 저장 데이터가 거부되면 연결 없이 파괴될 수 있다.
            if (_world != null)
            {
                _world.TileClaimed -= OnTileClaimed;
            }
        }
    }
}
