using System.Collections.Generic;
using Hexpanse.Domain.Events;
using Hexpanse.Domain.Map;
using Hexpanse.Game.Economy;
using Hexpanse.Game.Map;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hexpanse.Game.Events
{
    /// <summary>
    /// 사건의 시간을 흘려보내고, 사건이 있는 타일의 표시와 화면 알림을 보여 준다. 알림을 누르면 그 타일로 카메라를 옮긴다.
    /// </summary>
    public sealed class TileEventsView : MonoBehaviour
    {
        [SerializeField] private HexMapView _mapView;
        [SerializeField] private MapCameraRig _cameraRig;
        [SerializeField] private EconomyTicker _economyTicker;

        [Header("Markers")]
        [SerializeField] private SpriteRenderer _markerPrefab;
        [SerializeField] private Sprite _supplyIcon;
        [SerializeField] private Sprite _stormIcon;
        [SerializeField] private Sprite _rebellionIcon;
        [SerializeField, Min(0f)] private float _markerRise = 0.6f;
        [SerializeField, Min(0f)] private float _bobHeight = 0.12f;
        [SerializeField, Min(0f)] private float _bobsPerSecond = 0.8f;

        [Header("Notice")]
        [SerializeField] private Button _noticeButton;
        [SerializeField] private TMP_Text _noticeText;

        [Header("Sound")]
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip _clip;
        [SerializeField, Min(0.1f)] private float _supplyPitch = 1.3f;
        [SerializeField, Min(0.1f)] private float _stormPitch = 0.6f;
        [SerializeField, Min(0.1f)] private float _rebellionPitch = 0.8f;

        private readonly List<SpriteRenderer> _markers = new();
        private TileEvents _events;
        private TileEventKind? _shownKind;

        public void Bind(TileEvents events)
        {
            _events = events;
            _events.Changed += Refresh;
        }

        private void Awake()
        {
            _noticeButton.gameObject.SetActive(false);
            _noticeButton.onClick.AddListener(FocusOnEvent);
        }

        private void FocusOnEvent()
        {
            if (_events.Tiles.Count > 0)
            {
                _cameraRig.FocusOn(_mapView.GetTileView(_events.Tiles[0]).transform.position);
            }
        }

        private void Refresh()
        {
            IReadOnlyList<HexCoord> tiles = _events.Tiles;
            Sprite icon = _events.ActiveKind switch
            {
                TileEventKind.Storm => _stormIcon,
                TileEventKind.Rebellion => _rebellionIcon,
                _ => _supplyIcon,
            };
            while (_markers.Count < tiles.Count)
            {
                _markers.Add(Instantiate(_markerPrefab, transform));
            }

            for (int i = 0; i < _markers.Count; i++)
            {
                bool isUsed = i < tiles.Count;
                _markers[i].gameObject.SetActive(isUsed);
                if (isUsed)
                {
                    _markers[i].sprite = icon;
                }
            }

            _mapView.ShowRebellion(_events.ActiveKind == TileEventKind.Rebellion ? tiles[0] : null);
            _noticeButton.gameObject.SetActive(_events.ActiveKind.HasValue);
            PlayStartSound();
        }

        private void PlayStartSound()
        {
            if (_events.ActiveKind.HasValue && !_shownKind.HasValue)
            {
                _audioSource.pitch = _events.ActiveKind switch
                {
                    TileEventKind.Storm => _stormPitch,
                    TileEventKind.Rebellion => _rebellionPitch,
                    _ => _supplyPitch,
                };
                _audioSource.PlayOneShot(_clip);
            }

            _shownKind = _events.ActiveKind;
        }

        // 타일이 연출로 떠올라도 함께 움직인다.
        private void PlaceMarkers()
        {
            float bob = Mathf.Sin(Time.time * _bobsPerSecond * 2f * Mathf.PI) * _bobHeight;
            for (int i = 0; i < _events.Tiles.Count; i++)
            {
                Transform anchor = _mapView.GetTileView(_events.Tiles[i]).IconAnchor;
                _markers[i].transform.SetPositionAndRotation(anchor.position + anchor.up * (_markerRise + bob), anchor.rotation);
            }
        }

        private void LateUpdate()
        {
            // 저장 데이터가 거부되면 연결 없이 남는다.
            if (_events == null)
            {
                return;
            }

            // 시설이 멈추기 전의 시간을 이전 효과로 반영한다. deltaTime은 상한이 있어 탭이 뒤에 있던 동안에는 사건이 흐르지 않는다.
            _economyTicker.ApplyElapsed();
            // 클릭할 시간이 줄지 않도록 사건에는 배속을 곱하지 않는다.
            _events.Advance(Time.deltaTime);
            if (_events.ActiveKind is TileEventKind kind)
            {
                _noticeText.text = TileEventFormat.FormatNotice(kind, _events.Tiles.Count, _events.RemainingSeconds);
                PlaceMarkers();
            }
        }

        private void OnDestroy()
        {
            // 저장 데이터가 거부되면 연결 없이 파괴될 수 있다.
            if (_events != null)
            {
                _events.Changed -= Refresh;
            }
        }
    }
}
