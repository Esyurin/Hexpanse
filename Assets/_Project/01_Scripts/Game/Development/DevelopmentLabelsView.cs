using System.Collections.Generic;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Map;
using Hexpanse.Game.Economy;
using Hexpanse.Game.Map;
using TMPro;
using UnityEngine;

namespace Hexpanse.Game.Development
{
    /// <summary>
    /// 소유한 자원 타일 위에 이름, 개발 단계, 다음 비용을 표시한다 (ResourceDevelopment ADR-002).
    /// 단계, 비용, 개발 가능 여부는 도메인 조회만 쓴다 (NFR-002).
    /// </summary>
    public sealed class DevelopmentLabelsView : MonoBehaviour
    {
        [SerializeField] private HexMapView _mapView;
        [SerializeField] private Transform _cameraTransform;
        [SerializeField] private TMP_Text _labelPrefab;
        [SerializeField] private Vector3 _labelOffset = new(0f, 0.75f, -0.25f);
        [SerializeField] private Color _developableColor = new(1f, 0.85f, 0.2f);
        [SerializeField] private Color _defaultColor = Color.white;

        private readonly Dictionary<HexCoord, TMP_Text> _labelByCoord = new();
        private HexWorld _world;
        private NationEconomy _economy;
        private ResourceDevelopment _development;

        // 카메라 각도를 읽으므로 카메라를 맞춘 뒤에 부른다.
        public void Bind(HexWorld world, NationEconomy economy, ResourceDevelopment development)
        {
            _world = world;
            _economy = economy;
            _development = development;

            foreach (HexCoord coord in world.OwnedTiles)
            {
                TryCreateLabel(coord);
            }

            _world.TileClaimed += TryCreateLabel;
            _economy.MoneyChanged += OnMoneyChanged;
            _development.TileDeveloped += RefreshLabel;
        }

        // 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
        private static string GetResourceName(ResourceTier tier)
        {
            return tier switch
            {
                ResourceTier.Tier1 => "나무",
                ResourceTier.Tier2 => "돌",
                ResourceTier.Tier3 => "금",
                _ => string.Empty,
            };
        }

        private void TryCreateLabel(HexCoord coord)
        {
            _world.TryGetTile(coord, out ResourceTier tier);
            if (tier == ResourceTier.None)
            {
                return;
            }

            // 카메라는 회전하지 않으므로 만들 때 한 번만 맞춘다.
            Vector3 position = HexLayout.ToWorld(coord, _mapView.TileSize) + _labelOffset;
            TMP_Text label = Instantiate(_labelPrefab, position, _cameraTransform.rotation, transform);
            label.name = $"Label {coord}";
            _labelByCoord.Add(coord, label);
            RefreshLabel(coord);
        }

        private void RefreshLabel(HexCoord coord)
        {
            _world.TryGetTile(coord, out ResourceTier tier);
            string text = $"{GetResourceName(tier)} {_development.GetLevel(coord)}/{_development.GetMaxLevel(coord)}";
            if (_development.TryGetNextLevel(coord, out ResourceLevel nextLevel))
            {
                text += $"\n{EconomyNumberFormat.FormatAmountCeiling(nextLevel.Cost)}";
            }

            _labelByCoord[coord].text = text;
            RefreshColor(coord);
        }

        // 같은 색을 다시 넣으면 TextMeshPro가 메시를 새로 만들지 않는다.
        private void RefreshColor(HexCoord coord)
        {
            _labelByCoord[coord].color = _development.CanDevelop(coord) ? _developableColor : _defaultColor;
        }

        private void OnMoneyChanged(double money)
        {
            foreach (HexCoord coord in _labelByCoord.Keys)
            {
                RefreshColor(coord);
            }
        }

        private void OnDestroy()
        {
            // 저장 데이터가 거부되면 연결 없이 파괴될 수 있다.
            if (_world != null)
            {
                _world.TileClaimed -= TryCreateLabel;
                _economy.MoneyChanged -= OnMoneyChanged;
                _development.TileDeveloped -= RefreshLabel;
            }
        }
    }
}
