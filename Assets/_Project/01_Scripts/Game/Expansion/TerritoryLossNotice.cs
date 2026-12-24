using System.Collections.Generic;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Map;
using Hexpanse.Game.Map;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hexpanse.Game.Expansion
{
    /// <summary>
    /// 타일을 빼앗기면 미니맵 옆에 알림을 띄운다. 여러 번이면 카드를 겹치고 수를 보여 준다.
    /// 누를 때마다 최근에 빼앗긴 타일부터 하나씩 카메라를 옮기고 그 타일을 깜빡인다.
    /// </summary>
    public sealed class TerritoryLossNotice : MonoBehaviour
    {
        [SerializeField] private HexMapView _mapView;
        [SerializeField] private MapCameraRig _cameraRig;
        [SerializeField] private TileFlashView _tileFlash;

        [Header("Card")]
        [SerializeField] private CanvasGroup _content;
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _countText;
        [SerializeField] private List<GameObject> _stackedCards; // 앞에 있는 카드부터

        [Header("Timing")]
        [SerializeField, Min(0.1f)] private float _visibleSeconds = 10f;
        [SerializeField, Min(0.01f)] private float _slideSeconds = 0.2f;
        [SerializeField, Min(0f)] private float _slideDistance = 48f;

        private RectTransform _contentTransform;
        private TerritoryLosses _losses;
        private float _remainingSeconds;
        private float _shownRatio;

        public void Bind(TerritoryLosses losses)
        {
            _losses = losses;
            _losses.Changed += Refresh;
        }

        private void Awake()
        {
            _contentTransform = (RectTransform)_content.transform;
            _button.onClick.AddListener(FocusOnLatest);
            _content.blocksRaycasts = false;
            ApplySlide();
            enabled = false;
        }

        private void FocusOnLatest()
        {
            if (_losses.TryTakeLatest(out HexCoord coord))
            {
                _cameraRig.FocusOn(_mapView.GetTileView(coord).transform.position);
                _tileFlash.Flash(coord);
            }
        }

        // 마지막 알림은 사라지는 동안에도 내용을 그대로 둔다.
        private void Refresh()
        {
            int count = _losses.Count;
            _content.blocksRaycasts = count > 0;
            enabled = true;
            if (count == 0)
            {
                return;
            }

            _remainingSeconds = _visibleSeconds;
            _countText.text = count > 1 ? $"x{count}" : string.Empty;
            for (int i = 0; i < _stackedCards.Count; i++)
            {
                _stackedCards[i].SetActive(count > i + 1);
            }
        }

        private void ApplySlide()
        {
            _content.alpha = _shownRatio;
            float hiddenRatio = 1f - _shownRatio;
            _contentTransform.anchoredPosition = new Vector2(-_slideDistance * hiddenRatio * hiddenRatio, 0f);
        }

        private void Update()
        {
            _remainingSeconds -= Time.deltaTime;
            if (_remainingSeconds <= 0f)
            {
                _losses.Clear();
            }

            bool isShown = _losses.Count > 0;
            _shownRatio = Mathf.MoveTowards(_shownRatio, isShown ? 1f : 0f, Time.deltaTime / _slideSeconds);
            ApplySlide();
            if (!isShown && _shownRatio == 0f)
            {
                enabled = false;
            }
        }

        private void OnDestroy()
        {
            // 저장 데이터가 거부되면 연결 없이 파괴될 수 있다.
            if (_losses != null)
            {
                _losses.Changed -= Refresh;
            }
        }
    }
}
