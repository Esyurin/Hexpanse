using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Expansion
{
    /// <summary>
    /// 이웃한 타일의 영향력 차이로 영향도를 바꾸고, 100%가 되면 타일의 주인을 바꾸는 규칙. 인구 조건과 상관없이 일어난다.
    /// 빈 타일은 내가 점령하고, 다른 국가의 타일은 빼앗고, 내 타일은 빼앗긴다. 수도의 주인은 바뀌지 않는다.
    /// </summary>
    public sealed class TerritoryInfluence
    {
        private readonly HexWorld _world;
        private readonly InfluenceConfig _config;
        private readonly NationFacilities _facilities;
        private readonly NationCapital _capital;
        private readonly Dictionary<HexCoord, ContestedTile> _tiles = new();
        private readonly Dictionary<HexCoord, double> _holdSecondsByCoord = new();
        private readonly List<HexCoord> _heldCoords = new();
        private readonly List<HexCoord> _completed = new();
        private bool _isDirty = true;

        /// <param name="savedTiles">저장된 영향도. 지금 겨루지 않는 타일이나 0과 1 사이가 아닌 값은 버린다.</param>
        public TerritoryInfluence(
            HexWorld world, InfluenceConfig config, NationFacilities facilities, NationCapital capital, IEnumerable<TileInfluence> savedTiles)
        {
            _world = world;
            _config = config;
            _facilities = facilities;
            _capital = capital;
            Refresh();

            // 영향도는 다시 차오르므로 값이 이상해도 저장 데이터 전체를 거부하지 않는다.
            foreach (TileInfluence saved in savedTiles)
            {
                if (saved.Progress > 0d && saved.Progress < 1d && _tiles.TryGetValue(saved.Coord, out ContestedTile tile))
                {
                    tile.Progress = saved.Progress;
                }

                if (saved.HoldSeconds > 0d && !double.IsInfinity(saved.HoldSeconds) && _world.IsOwned(saved.Coord))
                {
                    Hold(saved.Coord, saved.HoldSeconds);
                }
            }

            // 도메인 객체는 함께 만들고 함께 버리므로 구독을 해제하지 않는다.
            _world.TileClaimed += OnOwnerChanged;
            _world.TileLost += OnOwnerChanged;
            _world.RivalTileClaimed += OnOwnerChanged;
            _facilities.FacilityPlaced += OnFacilityChanged;
            _facilities.FacilityRemoved += OnFacilityChanged;
            _capital.LevelChanged += OnCapitalLevelChanged;
        }

        /// <summary>그 타일이 이웃에게 주는 영향력. 빈 타일은 0이다.</summary>
        public double GetInfluence(HexCoord coord)
        {
            if (_world.IsOwned(coord))
            {
                return _config.GetTileInfluence(_facilities.TryGetFacility(coord, out _), _capital.Level) + _facilities.GetInfluenceBonus(coord);
            }

            return _world.GetRival(coord).HasValue ? _config.RivalTileInfluence : 0d;
        }

        /// <summary>타일의 주인을 바꾸려는 쪽의 영향력에서 막는 쪽의 영향력을 뺀 값. 0보다 커야 영향도가 오른다.</summary>
        public double GetEffectiveInfluence(HexCoord coord)
        {
            Refresh();
            return _tiles.TryGetValue(coord, out ContestedTile tile) ? tile.EffectiveInfluence : 0d;
        }

        /// <summary>0부터 1까지의 영향도. 겨루지 않는 타일은 0이다.</summary>
        public double GetProgress(HexCoord coord)
        {
            return _tiles.TryGetValue(coord, out ContestedTile tile) ? tile.Progress : 0d;
        }

        /// <summary>내 영토와 이웃하거나 빼앗기고 있어 영향도가 바뀔 수 있는 타일인지 알린다.</summary>
        public bool IsContested(HexCoord coord)
        {
            Refresh();
            return _tiles.ContainsKey(coord);
        }

        /// <summary>유효 영향력이 그대로일 때 주인이 바뀔 때까지 남은 시간. 영향도가 오르지 않으면 무한대다.</summary>
        public double GetRemainingSeconds(HexCoord coord)
        {
            double effectiveInfluence = GetEffectiveInfluence(coord);
            return effectiveInfluence > 0d && !IsHeld(coord)
                ? (1d - GetProgress(coord)) * _config.GetClaimSeconds(effectiveInfluence)
                : double.PositiveInfinity;
        }

        /// <summary>내 타일을 빼앗으려는 국가의 번호. 내 타일이 아니거나 이웃한 국가가 없으면 null이다.</summary>
        public int? GetAttacker(HexCoord coord)
        {
            return _tiles.TryGetValue(coord, out ContestedTile tile) ? tile.Attacker : null;
        }

        /// <summary>다른 국가의 영향력이 더 강해 빼앗기고 있는 내 타일인지 알린다. 고정한 타일은 아니다.</summary>
        public bool IsAtRisk(HexCoord coord)
        {
            return _world.IsOwned(coord) && GetEffectiveInfluence(coord) > 0d && !IsHeld(coord);
        }

        /// <summary>빼앗기고 있는 내 타일을 먼저 빼앗길 순서로 담는다. 기존 내용은 지운다.</summary>
        public void CopyTilesAtRiskTo(List<HexCoord> results)
        {
            Refresh();
            results.Clear();
            results.AddRange(_tiles.Keys.Where(IsAtRisk).OrderBy(GetRemainingSeconds));
        }

        /// <summary>상대의 영향도를 지우고, 그 시간 동안 내 타일을 빼앗기지 않게 한다.</summary>
        public void Hold(HexCoord coord, double seconds)
        {
            _holdSecondsByCoord[coord] = seconds;
            if (_tiles.TryGetValue(coord, out ContestedTile tile))
            {
                tile.Progress = 0d;
            }
        }

        /// <summary>그 타일을 빼앗기지 않는 남은 시간. 고정하지 않았으면 0이다.</summary>
        public double GetHoldSeconds(HexCoord coord)
        {
            return _holdSecondsByCoord.TryGetValue(coord, out double seconds) ? seconds : 0d;
        }

        /// <summary>고정한 내 타일을 모두 담는다. 기존 내용은 지운다.</summary>
        public void CopyHeldTilesTo(List<HexCoord> results)
        {
            results.Clear();
            results.AddRange(_holdSecondsByCoord.Keys);
        }

        /// <summary>영향도가 0보다 크거나 고정한 타일을 모두 담는다. 기존 내용은 지운다.</summary>
        public void CopyTo(List<TileInfluence> results)
        {
            results.Clear();
            foreach (KeyValuePair<HexCoord, ContestedTile> pair in _tiles)
            {
                if (pair.Value.Progress > 0d)
                {
                    results.Add(new TileInfluence(pair.Key, pair.Value.Progress));
                }
            }

            // 고정한 타일의 영향도는 언제나 0이라 위에서 담지 않는다.
            foreach (KeyValuePair<HexCoord, double> pair in _holdSecondsByCoord)
            {
                results.Add(new TileInfluence(pair.Key, 0d, pair.Value));
            }
        }

        public void Advance(double elapsedSeconds)
        {
            Refresh();
            _completed.Clear();
            foreach (KeyValuePair<HexCoord, ContestedTile> pair in _tiles)
            {
                ContestedTile tile = pair.Value;
                if (IsHeld(pair.Key))
                {
                    continue;
                }

                tile.Progress = Math.Max(0d, tile.Progress + (elapsedSeconds * GetProgressPerSecond(tile)));
                if (tile.Progress >= 1d)
                {
                    _completed.Add(pair.Key);
                }
            }

            AdvanceHolds(elapsedSeconds);

            // 주인이 바뀌면 이웃의 영향력도 바뀌므로 모두 올린 뒤에 바꾼다.
            foreach (HexCoord coord in _completed)
            {
                ChangeOwner(coord);
            }
        }

        private bool IsHeld(HexCoord coord)
        {
            return _holdSecondsByCoord.ContainsKey(coord);
        }

        private void AdvanceHolds(double elapsedSeconds)
        {
            // 돌면서 값을 바꿀 수 없어 좌표를 먼저 옮긴다.
            CopyHeldTilesTo(_heldCoords);
            foreach (HexCoord coord in _heldCoords)
            {
                double remainingSeconds = _holdSecondsByCoord[coord] - elapsedSeconds;
                if (remainingSeconds > 0d)
                {
                    _holdSecondsByCoord[coord] = remainingSeconds;
                }
                else
                {
                    _holdSecondsByCoord.Remove(coord);
                }
            }
        }

        private double GetProgressPerSecond(ContestedTile tile)
        {
            if (tile.EffectiveInfluence > 0d)
            {
                return 1d / _config.GetClaimSeconds(tile.EffectiveInfluence);
            }

            // 주인이 있는 타일은 막는 쪽이 강한 만큼 되돌아가고, 빈 타일은 그대로 남는다.
            return tile.HasOwner ? -1d / _config.GetClaimSeconds(-tile.EffectiveInfluence) : 0d;
        }

        private void ChangeOwner(HexCoord coord)
        {
            if (_world.IsOwned(coord))
            {
                if (_tiles.TryGetValue(coord, out ContestedTile tile) && tile.Attacker is int attacker)
                {
                    _world.TryLose(coord, attacker);
                }
            }
            else if (_world.GetRival(coord).HasValue)
            {
                _world.TryCapture(coord);
            }
            else
            {
                _world.TryClaim(coord);
            }
        }

        // 영향력이 바뀐 뒤 처음 쓸 때 한 번만 전체를 다시 계산한다.
        private void Refresh()
        {
            if (!_isDirty)
            {
                return;
            }

            _isDirty = false;
            var refreshed = new Dictionary<HexCoord, ContestedTile>();
            foreach (HexCoord owned in _world.OwnedTiles)
            {
                if (TryContestOwned(owned, out ContestedTile ownedTile))
                {
                    refreshed.Add(owned, ownedTile);
                }

                foreach (HexCoord neighbor in owned.Neighbors())
                {
                    if (!_world.IsOwned(neighbor) && !_world.IsRivalCapital(neighbor) && !refreshed.ContainsKey(neighbor))
                    {
                        refreshed.Add(neighbor, ContestOutside(neighbor));
                    }
                }
            }

            foreach (KeyValuePair<HexCoord, ContestedTile> pair in refreshed)
            {
                pair.Value.Progress = GetProgress(pair.Key);
            }

            _tiles.Clear();
            foreach (KeyValuePair<HexCoord, ContestedTile> pair in refreshed)
            {
                _tiles.Add(pair.Key, pair.Value);
            }
        }

        // 다른 국가와 이웃하지 않고 되돌릴 영향도도 없는 내 타일은 겨루지 않는다.
        private bool TryContestOwned(HexCoord coord, out ContestedTile tile)
        {
            tile = null;
            if (_world.IsCapital(coord))
            {
                return false;
            }

            int? attacker = FindStrongestRival(coord, out double attack);
            if (!attacker.HasValue && GetProgress(coord) <= 0d)
            {
                return false;
            }

            double defense = SumMyInfluence(coord) + (GetInfluence(coord) * _config.DefenseRate);

            // 빼앗던 국가가 물러나도 영향도가 모두 되돌아갈 때까지 누구의 것인지 기억한다.
            tile = new ContestedTile(attack - defense, true, attacker ?? GetAttacker(coord));
            return true;
        }

        private ContestedTile ContestOutside(HexCoord coord)
        {
            if (_world.GetRival(coord) is int owner)
            {
                double defense = SumRivalInfluence(coord, owner) + (GetInfluence(coord) * _config.DefenseRate);
                return new ContestedTile(SumMyInfluence(coord) - defense, true, null);
            }

            FindStrongestRival(coord, out double strongest);
            return new ContestedTile(GetNeutralInfluence(coord) - strongest, false, null);
        }

        // 시설과 수도 레벨의 영향력은 다른 국가와 겨룰 때만 쓴다.
        private double GetNeutralInfluence(HexCoord coord)
        {
            int ownedCount = 0;
            double specialInfluence = 0d;
            foreach (HexCoord neighbor in coord.Neighbors())
            {
                if (_world.IsOwned(neighbor))
                {
                    ownedCount++;
                    specialInfluence += _facilities.GetInfluenceBonus(neighbor);
                }
            }

            return _config.GetNeutralInfluence(ownedCount, specialInfluence);
        }

        private double SumMyInfluence(HexCoord coord)
        {
            return coord.Neighbors().Where(_world.IsOwned).Sum(GetInfluence);
        }

        private double SumRivalInfluence(HexCoord coord, int rival)
        {
            return coord.Neighbors().Count(neighbor => _world.GetRival(neighbor) == rival) * _config.RivalTileInfluence;
        }

        // 반란군도 국가처럼 겨룬다. 이웃한 국가가 없으면 null과 0을 돌려준다.
        private int? FindStrongestRival(HexCoord coord, out double influence)
        {
            int? strongest = null;
            influence = 0d;
            for (int rival = HexWorld.Rebels; rival < _world.RivalCapitals.Count; rival++)
            {
                double sum = SumRivalInfluence(coord, rival);
                if (sum > influence)
                {
                    strongest = rival;
                    influence = sum;
                }
            }

            return strongest;
        }

        private void OnOwnerChanged(HexCoord coord)
        {
            _tiles.Remove(coord);
            _isDirty = true;
        }

        private void OnFacilityChanged(HexCoord coord)
        {
            _isDirty = true;
        }

        private void OnCapitalLevelChanged(int level)
        {
            _isDirty = true;
        }

        private sealed class ContestedTile
        {
            public ContestedTile(double effectiveInfluence, bool hasOwner, int? attacker)
            {
                EffectiveInfluence = effectiveInfluence;
                HasOwner = hasOwner;
                Attacker = attacker;
            }

            public double EffectiveInfluence { get; }
            public bool HasOwner { get; }
            public int? Attacker { get; }
            public double Progress { get; set; }
        }
    }
}
