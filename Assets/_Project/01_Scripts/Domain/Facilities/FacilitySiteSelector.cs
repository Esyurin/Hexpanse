using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Facilities
{
    /// <summary>
    /// 자동 배치에 쓸 자리를 고른다. 시설이 받는 보너스와 이웃 시설에 주는 보너스가 크고, 다른 시설에 더 어울리는 자리를 덜 차지하는 타일이 좋은 자리다.
    /// </summary>
    public sealed class FacilitySiteSelector
    {
        // 다른 시설을 그 자리에 놓지 않을 수도 있으므로 놓쳤을 때의 손해는 일부만 본다.
        private const double ReservationWeight = 0.25d;
        private const double Tolerance = 1e-9d;

        private readonly HexWorld _world;
        private readonly ResourceDevelopment _development;
        private readonly NationFacilities _facilities;

        public FacilitySiteSelector(HexWorld world, ResourceDevelopment development, NationFacilities facilities)
        {
            _world = world;
            _development = development;
            _facilities = facilities;
        }

        /// <summary>그 시설을 놓기에 가장 좋은 타일. 똑같이 좋은 타일이 여럿이면 모두 돌려주고, 놓을 자리가 없으면 비어 있다.</summary>
        public IReadOnlyList<HexCoord> GetBestTiles(FacilityKind kind)
        {
            IReadOnlyList<HexCoord> tiles = _facilities.GetPlaceableTiles();
            if (tiles.Count <= 1)
            {
                return tiles;
            }

            double[] losses = CalculateReservationLosses(kind, tiles);

            FacilityStats stats = _facilities.GetStats(kind);
            if (stats.IsSpecial)
            {
                Dictionary<HexCoord, double> lossByCoord = tiles.Zip(losses, (coord, loss) => (coord, loss)).ToDictionary(pair => pair.coord, pair => pair.loss);

                // 자동 옵션을 여는 시설은 빼앗기면 옵션이 멈추므로 국경에서 먼 자리에 놓는다.
                if (stats.EffectKind == FacilityEffectKind.Automation)
                {
                    return KeepHighest(KeepHighest(tiles, coord => -CountPressedNeighbors(coord)), coord => -lossByCoord[coord]);
                }

                // 영향력 시설은 하나뿐이라 영향력이 먼저고, 자리의 손해는 비길 때만 본다.
                return KeepHighest(KeepHighest(tiles, coord => SumPressedNeighbors(coord, stats.InfluenceRange)), coord => -lossByCoord[coord]);
            }

            double[] rates = CalculateRates(kind, tiles);
            Dictionary<HexCoord, double> scoreByCoord = tiles
                .Select((coord, index) => (coord, score: rates[index] + _facilities.GetBonusToNeighbors(kind, coord) - (ReservationWeight * losses[index])))
                .ToDictionary(pair => pair.coord, pair => pair.score);

            // 아직 개발하지 않은 자원도 같은 값으로 봤으므로, 비기면 지금 더 많이 내는 자리를 고른다.
            return KeepHighest(KeepHighest(tiles, coord => scoreByCoord[coord]), coord => _facilities.CalculateOutput(kind, coord));
        }

        private static IReadOnlyList<HexCoord> KeepHighest(IReadOnlyList<HexCoord> tiles, Func<HexCoord, double> getScore)
        {
            double[] scores = tiles.Select(getScore).ToArray();
            double highest = scores.Max();
            return tiles.Where((_, index) => scores[index] >= highest - Tolerance).ToArray();
        }

        // 다른 시설이 보통 자리보다 그 자리에서 얼마나 더 좋은지. 가장 아까운 시설 하나만 센다.
        private double[] CalculateReservationLosses(FacilityKind placedKind, IReadOnlyList<HexCoord> tiles)
        {
            var losses = new double[tiles.Count];
            foreach (FacilityKind kind in Enum.GetValues(typeof(FacilityKind)))
            {
                if (kind == placedKind || _facilities.GetStats(kind).IsSpecial)
                {
                    continue;
                }

                double[] rates = CalculateRates(kind, tiles);
                double average = rates.Average();
                for (int i = 0; i < losses.Length; i++)
                {
                    losses[i] = Math.Max(losses[i], rates[i] - average);
                }
            }

            return losses;
        }

        /// <summary>이웃도 지형도 없는 자리를 1로 본 효과. 종류가 달라도 견줄 수 있다.</summary>
        private double[] CalculateRates(FacilityKind kind, IReadOnlyList<HexCoord> tiles)
        {
            switch (kind)
            {
                case FacilityKind.Temple:
                    double capitalRate = _facilities.GetStats(kind).AdjacencyBonus;
                    return tiles.Select(coord => coord.Neighbors().Any(_world.IsCapital) ? capitalRate : 1d).ToArray();
                case FacilityKind.Market:
                    FacilityStats market = _facilities.GetStats(kind);
                    double bonusRate = market.Effect > 0d ? market.AdjacencyBonus / market.Effect : market.AdjacencyBonus;
                    return tiles.Select(coord => 1d + (bonusRate * coord.Neighbors().Count(neighbor => GetExpectedIncome(neighbor) > 0d))).ToArray();
                case FacilityKind.Mine:
                    // 수입의 크기는 진행에 따라 크게 달라지므로 가장 좋은 자리를 1로 맞춰 철 생산과 더한다.
                    double[] outputRates = tiles.Select(coord => _facilities.GetRate(kind, coord)).ToArray();
                    double[] incomes = tiles.Select((coord, index) => coord.Neighbors().Sum(GetExpectedIncome) * outputRates[index]).ToArray();
                    double highestIncome = incomes.Max();
                    return outputRates.Select((rate, index) => highestIncome > 0d ? rate + (incomes[index] / highestIncome) : rate).ToArray();
                default:
                    return tiles.Select(coord => _facilities.GetRate(kind, coord)).ToArray();
            }
        }

        // 개발하지 않은 내 자원 타일은 곧 개발할 것으로 보고 첫 단계의 수입으로 센다.
        private double GetExpectedIncome(HexCoord coord)
        {
            double income = _development.GetIncome(coord);
            return income == 0d && _development.TryGetNextLevel(coord, out ResourceLevel firstLevel) ? firstLevel.Income : income;
        }

        // 영향력은 국경에서만 쓰인다.
        private int SumPressedNeighbors(HexCoord center, int range)
        {
            return _world.OwnedTiles.Where(coord => range == 0 || coord.DistanceTo(center) <= range).Sum(CountPressedNeighbors);
        }

        // 내 땅이 아닌 이웃의 수. 다른 국가와 닿은 곳은 빼앗기도 하고 지키기도 하므로 두 번 센다.
        private int CountPressedNeighbors(HexCoord coord)
        {
            return coord.Neighbors().Where(neighbor => !_world.IsOwned(neighbor)).Sum(neighbor => _world.GetRival(neighbor).HasValue ? 2 : 1);
        }
    }
}
