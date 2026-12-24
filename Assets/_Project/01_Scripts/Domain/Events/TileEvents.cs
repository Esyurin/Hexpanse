using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Events
{
    /// <summary>
    /// 접속해 있는 동안 내 영토에 가끔 생기는 보급, 태풍, 반란. 한 번에 하나만 일어나고 저장하지 않는다.
    /// </summary>
    public sealed class TileEvents
    {
        private readonly HexWorld _world;
        private readonly NationEconomy _economy;
        private readonly NationFacilities _facilities;
        private readonly TileEventConfig _config;
        private readonly Func<int, int> _pickIndex;
        private readonly Func<double> _rollUnit;
        private readonly List<HexCoord> _tiles = new();
        private double _waitSeconds;

        /// <param name="pickIndex">후보 수를 받아 0 이상 후보 수 미만의 번호를 돌려주는 함수.</param>
        /// <param name="rollUnit">0 이상 1 미만의 수를 돌려주는 함수.</param>
        public TileEvents(
            HexWorld world, NationEconomy economy, NationFacilities facilities, TileEventConfig config, Func<int, int> pickIndex, Func<double> rollUnit)
        {
            _world = world;
            _economy = economy;
            _facilities = facilities;
            _config = config;
            _pickIndex = pickIndex;
            _rollUnit = rollUnit;
            _waitSeconds = config.IntervalSeconds;

            // 도메인 객체는 함께 만들고 함께 버리므로 구독을 해제하지 않는다.
            _world.TileLost += DropTile;
            _facilities.FacilityRemoved += OnFacilityRemoved;
        }

        /// <summary>사건이 생기거나, 한 타일이 해결되거나, 사라진 직후 알린다.</summary>
        public event Action Changed;

        /// <summary>사건의 타일 하나를 클릭해 해결한 직후 그 사건의 종류를 알린다.</summary>
        public event Action<TileEventKind> TileResolved;

        /// <summary>진압하지 않은 반란의 시간이 끝난 직후 그 타일을 알린다.</summary>
        public event Action<HexCoord> RebellionIgnored;

        /// <summary>지금 일어나고 있는 사건. 없으면 null이다.</summary>
        public TileEventKind? ActiveKind { get; private set; }

        /// <summary>일어나고 있는 사건이 사라질 때까지 남은 시간.</summary>
        public double RemainingSeconds { get; private set; }

        /// <summary>아직 클릭하지 않은 사건의 타일.</summary>
        public IReadOnlyList<HexCoord> Tiles => _tiles;

        // 시설이 멈추거나 다시 일할 수 있으므로 경제의 시간을 먼저 반영(NationEconomy.Advance)한 뒤에 불러야 한다.
        public void Advance(double elapsedSeconds)
        {
            if (ActiveKind.HasValue)
            {
                RemainingSeconds -= elapsedSeconds;
                if (RemainingSeconds <= 0d)
                {
                    Expire();
                }

                return;
            }

            _waitSeconds -= elapsedSeconds;
            if (_waitSeconds <= 0d)
            {
                Begin();
            }
        }

        // 사건이 없는 타일이면 상태를 바꾸지 않고 false를 돌려준다. 태풍과 반란이면 받은 것이 없다(Amount 0).
        // 경제의 시간을 먼저 반영한 뒤에 불러야 한다.
        public bool TryResolve(HexCoord coord, out TileEventReward reward)
        {
            reward = default;
            if (ActiveKind is not TileEventKind kind || !_tiles.Remove(coord))
            {
                return false;
            }

            if (kind == TileEventKind.Supply)
            {
                reward = GrantSupply(coord);
            }
            else if (kind == TileEventKind.Storm)
            {
                _facilities.SetSuspended(_tiles);
            }

            if (_tiles.Count == 0)
            {
                End();
            }
            else
            {
                Changed?.Invoke();
            }

            TileResolved?.Invoke(kind);
            return true;
        }

        private TileEventReward GrantSupply(HexCoord coord)
        {
            MaterialKind? material = GetSupplyMaterial(coord);
            double outputPerSecond = material is MaterialKind outputKind ? _economy.Materials.GetOutputPerSecond(outputKind) : _economy.IncomePerSecond;
            double amount = Math.Max(_config.RewardMinimum, outputPerSecond * _config.RewardSeconds);
            if (material is MaterialKind kind)
            {
                _economy.Materials.Earn(kind, amount);
            }
            else
            {
                _economy.Earn(amount);
            }

            return new TileEventReward(material, amount);
        }

        /// <summary>그 타일의 보급이 줄 자원. null이면 돈이다.</summary>
        private MaterialKind? GetSupplyMaterial(HexCoord coord)
        {
            if (_facilities.TryGetFacility(coord, out FacilityKind kind))
            {
                return _facilities.GetStats(kind).Material;
            }

            return _facilities.GetFavoringStats(_world.GetTerrain(coord)).FirstOrDefault()?.Material;
        }

        private void Begin()
        {
            HexCoord[] facilityTiles = _facilities.GetPlacedFacilities()
                .Where(facility => !_facilities.GetStats(facility.Kind).IsSpecial)
                .Select(facility => facility.Coord)
                .ToArray();
            TileEventKind kind = PickKind(facilityTiles.Length > 0);
            bool isStorm = kind == TileEventKind.Storm;
            HexCoord[] candidates = isStorm ? facilityTiles : _world.OwnedTiles.Where(coord => !_world.IsCapital(coord)).ToArray();

            // 수도뿐이면 다음 간격까지 다시 기다린다.
            if (candidates.Length == 0)
            {
                _waitSeconds = _config.IntervalSeconds;
                return;
            }

            PickTiles(candidates, isStorm ? _config.StormFacilityCount : 1);
            ActiveKind = kind;
            RemainingSeconds = _config.DurationSeconds;
            if (isStorm)
            {
                _facilities.SetSuspended(_tiles);
            }

            Changed?.Invoke();
        }

        // 태풍이 멈출 시설이 없거나 반란이 일어나기에 영토가 작으면 대신 보급이 생긴다.
        private TileEventKind PickKind(bool hasFacility)
        {
            double roll = _rollUnit();
            if (roll < _config.StormChance)
            {
                return hasFacility ? TileEventKind.Storm : TileEventKind.Supply;
            }

            bool isRebellion = roll < _config.StormChance + _config.Rebellion.Chance && _world.OwnedTiles.Count >= _config.Rebellion.MinimumTiles;
            return isRebellion ? TileEventKind.Rebellion : TileEventKind.Supply;
        }

        private void PickTiles(IEnumerable<HexCoord> candidates, int count)
        {
            var remaining = new List<HexCoord>(candidates);
            while (_tiles.Count < count && remaining.Count > 0)
            {
                int index = _pickIndex(remaining.Count);
                _tiles.Add(remaining[index]);
                remaining.RemoveAt(index);
            }
        }

        // 사건의 타일을 빼앗기거나 태풍으로 멈춘 시설을 팔면 그 타일은 해결된 것으로 본다.
        private void DropTile(HexCoord coord)
        {
            if (!_tiles.Remove(coord))
            {
                return;
            }

            if (_tiles.Count == 0)
            {
                End();
            }
            else
            {
                Changed?.Invoke();
            }
        }

        private void OnFacilityRemoved(HexCoord coord)
        {
            if (ActiveKind == TileEventKind.Storm)
            {
                DropTile(coord);
            }
        }

        // 타일을 빼앗기는 알림이 사건을 다시 건드리지 않도록 먼저 끝낸다.
        private void Expire()
        {
            HexCoord? rebelling = ActiveKind == TileEventKind.Rebellion ? _tiles[0] : null;
            End();
            if (rebelling is HexCoord coord)
            {
                RebellionIgnored?.Invoke(coord);
            }
        }

        private void End()
        {
            _tiles.Clear();
            _facilities.SetSuspended(_tiles);
            ActiveKind = null;
            RemainingSeconds = 0d;
            _waitSeconds = _config.IntervalSeconds;
            Changed?.Invoke();
        }
    }
}
