using System;
using System.Linq;
using Hexpanse.Domain.Events;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Rivals
{
    /// <summary>
    /// 진압하지 못한 반란의 타일과 그 주변 타일을 반란군에 넘기고, 정해진 간격으로 이웃한 타일을 하나씩 얻게 한다. 되찾는 일은 TerritoryInfluence가 한다.
    /// </summary>
    public sealed class RebelForces
    {
        private readonly HexWorld _world;
        private readonly TerritoryInfluence _influence;
        private readonly RebellionConfig _config;
        private readonly Func<int, int> _pickIndex;
        private double _waitedSeconds;

        /// <param name="pickIndex">후보 수를 받아 0 이상 후보 수 미만의 번호를 돌려주는 함수.</param>
        public RebelForces(HexWorld world, TerritoryInfluence influence, TileEvents events, RebellionConfig config, Func<int, int> pickIndex)
        {
            _world = world;
            _influence = influence;
            _config = config;
            _pickIndex = pickIndex;

            // 도메인 객체는 함께 만들고 함께 버리므로 구독을 해제하지 않는다.
            events.RebellionIgnored += Rise;
        }

        // 타일을 빼앗기 전의 시간을 경제에 먼저 반영(NationEconomy.Advance)한 뒤에 불러야 한다.
        public void Advance(double elapsedSeconds)
        {
            _waitedSeconds += elapsedSeconds;
            while (_waitedSeconds >= _config.ExpandSeconds)
            {
                _waitedSeconds -= _config.ExpandSeconds;
                Expand();
            }
        }

        private void Rise(HexCoord coord)
        {
            // 첫 반란군은 온전한 간격을 기다린 뒤에 넓어진다.
            if (!_world.GetRivalTiles(HexWorld.Rebels).Any())
            {
                _waitedSeconds = 0d;
            }

            // 방어해서 고정한 타일의 반란은 주변으로도 번지지 않는다.
            if (!CanTake(coord))
            {
                return;
            }

            Take(coord);
            foreach (HexCoord neighbor in coord.Neighbors())
            {
                if (CanTake(neighbor))
                {
                    Take(neighbor);
                }
            }
        }

        private void Expand()
        {
            HexCoord[] candidates = _world.GetRivalTiles(HexWorld.Rebels)
                .SelectMany(coord => coord.Neighbors())
                .Distinct()
                .Where(CanTake)
                .ToArray();
            if (candidates.Length > 0)
            {
                Take(candidates[_pickIndex(candidates.Length)]);
            }
        }

        // 수도, 방어해서 고정한 내 타일, 다른 국가의 타일은 빼앗지 못한다.
        private bool CanTake(HexCoord coord)
        {
            return _world.IsOwned(coord)
                ? !_world.IsCapital(coord) && _influence.GetHoldSeconds(coord) <= 0d
                : !_world.GetRival(coord).HasValue;
        }

        private void Take(HexCoord coord)
        {
            if (_world.IsOwned(coord))
            {
                _world.TryLose(coord, HexWorld.Rebels);
            }
            else
            {
                _world.TryClaimForRival(HexWorld.Rebels, coord);
            }
        }
    }
}
