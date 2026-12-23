using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Development
{
    /// <summary>
    /// 자원 타일의 개발 단계를 소유하고, 돈을 써서 단계를 올리는 규칙 (ResourceDevelopment ADR-001).
    /// </summary>
    public sealed class ResourceDevelopment
    {
        private readonly HexWorld _world;
        private readonly NationEconomy _economy;
        private readonly DevelopmentConfig _config;

        // 1단계 이상인 타일만 담는다.
        private readonly Dictionary<HexCoord, int> _levelByCoord = new();

        // 잘못된 기록은 ArgumentException으로 거부한다. 돈은 쓰지 않고 개발 알림도 내지 않는다 (Spec 5.5).
        public ResourceDevelopment(HexWorld world, NationEconomy economy, DevelopmentConfig config, IEnumerable<DevelopedTile> developedTiles)
        {
            _world = world;
            _economy = economy;
            _config = config;

            Restore(developedTiles);
            _economy.SetResourceIncome(CalculateIncome());

            // 도메인 객체는 함께 만들고 함께 버리므로 구독을 해제하지 않는다.
            _world.TileLost += OnTileLost;
        }

        /// <summary>타일이 한 단계 개발된 직후 그 좌표를 알린다. 돈과 초당 수입도 이미 바뀌어 있다.</summary>
        public event Action<HexCoord> TileDeveloped;

        /// <summary>타일의 개발 단계. 개발하지 않았거나 자원이 아니면 0이다.</summary>
        public int GetLevel(HexCoord coord)
        {
            return _levelByCoord.TryGetValue(coord, out int level) ? level : 0;
        }

        /// <summary>타일의 지금 초당 수입. 개발하지 않았으면 0이다. 시설 효과는 들어 있지 않다.</summary>
        public double GetIncome(HexCoord coord)
        {
            int level = GetLevel(coord);
            if (level == 0)
            {
                return 0d;
            }

            _world.TryGetTile(coord, out ResourceTier tier);
            return _config.GetLevel(tier, level).Income;
        }

        /// <summary>타일의 자원 등급이 가질 수 있는 최고 단계. 자원이 아니면 0이다.</summary>
        public int GetMaxLevel(HexCoord coord)
        {
            return _world.TryGetTile(coord, out ResourceTier tier) && tier != ResourceTier.None ? _config.GetMaxLevel(tier) : 0;
        }

        /// <summary>다음 개발 단계. 소유한 자원 타일이 아니거나 최고 단계면 false를 돌려준다.</summary>
        public bool TryGetNextLevel(HexCoord coord, out ResourceLevel nextLevel)
        {
            nextLevel = null;
            if (!_world.IsOwned(coord) || !_world.TryGetTile(coord, out ResourceTier tier) || tier == ResourceTier.None)
            {
                return false;
            }

            int level = GetLevel(coord);
            if (level >= _config.GetMaxLevel(tier))
            {
                return false;
            }

            nextLevel = _config.GetLevel(tier, level + 1);
            return true;
        }

        /// <summary>지금 클릭하면 개발되는지 알린다.</summary>
        public bool CanDevelop(HexCoord coord)
        {
            return TryGetNextLevel(coord, out ResourceLevel nextLevel) && _economy.CanSpend(nextLevel.Cost);
        }

        /// <summary>1단계 이상인 타일의 기록. 나중에 개발해도 돌려준 값은 그대로다.</summary>
        public DevelopedTile[] GetDevelopedTiles()
        {
            return _levelByCoord.Select(developed => new DevelopedTile(developed.Key, developed.Value)).ToArray();
        }

        // 개발할 수 없으면 이유와 관계없이 상태를 바꾸지 않고 false를 돌려준다 (FR-003).
        public bool TryDevelop(HexCoord coord)
        {
            if (!TryGetNextLevel(coord, out ResourceLevel nextLevel) || !_economy.TrySpend(nextLevel.Cost))
            {
                return false;
            }

            _levelByCoord[coord] = nextLevel.Level;
            _economy.SetResourceIncome(CalculateIncome());
            TileDeveloped?.Invoke(coord);
            return true;
        }

        private void Restore(IEnumerable<DevelopedTile> developedTiles)
        {
            var restored = new HashSet<HexCoord>();
            foreach (DevelopedTile tile in developedTiles)
            {
                if (tile.Level < 1)
                {
                    throw new ArgumentException($"{tile.Coord}의 개발 단계는 1 이상이어야 한다: {tile.Level}", nameof(developedTiles));
                }

                if (!_world.IsOwned(tile.Coord))
                {
                    throw new ArgumentException($"소유하지 않은 {tile.Coord}에 개발 기록이 있다", nameof(developedTiles));
                }

                if (!restored.Add(tile.Coord))
                {
                    throw new ArgumentException($"{tile.Coord}의 개발 기록이 두 번 이상 있다", nameof(developedTiles));
                }

                // 등장 규칙이나 단계 표가 바뀌어 생긴 차이로는 계정을 막지 않는다 (EC-006).
                _world.TryGetTile(tile.Coord, out ResourceTier tier);
                if (tier == ResourceTier.None)
                {
                    continue;
                }

                _levelByCoord.Add(tile.Coord, Math.Min(tile.Level, _config.GetMaxLevel(tier)));
            }
        }

        // 빼앗긴 자원 타일을 되찾으면 처음부터 다시 개발한다.
        private void OnTileLost(HexCoord coord)
        {
            if (_levelByCoord.Remove(coord))
            {
                _economy.SetResourceIncome(CalculateIncome());
            }
        }

        // 더하고 빼며 고치지 않고 매번 전체를 다시 합한다 (ResourceDevelopment ADR-001).
        private double CalculateIncome()
        {
            return _levelByCoord.Keys.Sum(GetIncome);
        }
    }
}
