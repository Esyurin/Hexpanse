using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Map;
using Hexpanse.Game.Map;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hexpanse.Game.Expansion
{
    /// <summary>
    /// 빼앗기고 있는 타일과 지켜 낸 타일을 표시하고, 빼앗기고 있는 타일이 있으면 화면에 알린다. 알림을 누르면 가장 먼저 빼앗길 타일로 카메라를 옮긴다.
    /// </summary>
    public sealed class TerritoryRiskView : MonoBehaviour
    {
        [SerializeField] private HexMapView _mapView;
        [SerializeField] private MapCameraRig _cameraRig;

        [Header("Markers")]
        [SerializeField] private SpriteRenderer _markerPrefab;
        [SerializeField] private Sprite _riskIcon;
        [SerializeField] private Sprite _heldIcon;
        [SerializeField, Min(0f)] private float _markerRise = 0.6f;
        [SerializeField, Min(0f)] private float _bobHeight = 0.12f;
        [SerializeField, Min(0f)] private float _bobsPerSecond = 1.6f;

        [Header("Notice")]
        [SerializeField] private Button _noticeButton;
        [SerializeField] private TMP_Text _noticeText;

        [Header("Sound")]
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip _clip;

        private readonly List<SpriteRenderer> _markers = new();
        private readonly List<HexCoord> _tilesAtRisk = new();
        private readonly List<HexCoord> _heldTiles = new();
        private readonly HashSet<HexCoord> _announcedTiles = new();
        private TerritoryInfluence _influence;

        public void Bind(TerritoryInfluence influence)
        {
            _influence = influence;
        }

        private void Awake()
        {
            _noticeButton.gameObject.SetActive(false);
            _noticeButton.onClick.AddListener(FocusOnMostUrgent);
        }

        private void FocusOnMostUrgent()
        {
            // 누르는 사이에 위험이 사라졌을 수 있다.
            if (_tilesAtRisk.Count > 0)
            {
                _cameraRig.FocusOn(_mapView.GetTileView(_tilesAtRisk[0]).transform.position);
            }
        }

        // 새로 위험해진 타일이 있을 때만 소리를 낸다.
        private void Announce()
        {
            if (_tilesAtRisk.Any(coord => !_announcedTiles.Contains(coord)))
            {
                _audioSource.PlayOneShot(_clip);
            }

            _announcedTiles.Clear();
            _announcedTiles.UnionWith(_tilesAtRisk);
        }

        private void ShowNotice()
        {
            _noticeButton.gameObject.SetActive(_tilesAtRisk.Count > 0);
            if (_tilesAtRisk.Count > 0)
            {
                _noticeText.text = InfluenceFormat.FormatRiskNotice(_tilesAtRisk.Count, _influence.GetRemainingSeconds(_tilesAtRisk[0]));
            }
        }

        private void ShowMarkers()
        {
            int count = _tilesAtRisk.Count + _heldTiles.Count;
            while (_markers.Count < count)
            {
                _markers.Add(Instantiate(_markerPrefab, transform));
            }

            float bob = Mathf.Sin(Time.time * _bobsPerSecond * 2f * Mathf.PI) * _bobHeight;
            for (int i = 0; i < _markers.Count; i++)
            {
                SpriteRenderer marker = _markers[i];
                marker.gameObject.SetActive(i < count);
                if (i >= count)
                {
                    continue;
                }

                // 위험한 타일만 움직여 눈에 띄게 한다.
                bool isAtRisk = i < _tilesAtRisk.Count;
                HexCoord coord = isAtRisk ? _tilesAtRisk[i] : _heldTiles[i - _tilesAtRisk.Count];
                Transform anchor = _mapView.GetTileView(coord).IconAnchor;
                marker.sprite = isAtRisk ? _riskIcon : _heldIcon;
                marker.transform.SetPositionAndRotation(anchor.position + (anchor.up * (_markerRise + (isAtRisk ? bob : 0f))), anchor.rotation);
            }
        }

        private void LateUpdate()
        {
            // 저장 데이터가 거부되면 연결 없이 남는다.
            if (_influence == null)
            {
                return;
            }

            _influence.CopyTilesAtRiskTo(_tilesAtRisk);
            _influence.CopyHeldTilesTo(_heldTiles);
            Announce();
            ShowNotice();
            ShowMarkers();
        }
    }
}
