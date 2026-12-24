using System;

namespace Hexpanse.Domain.Map
{
    /// <summary>
    /// 시드와 좌표로 지형을 정한다. 산은 뭉치고 강은 이어지도록 이웃 타일끼리 값이 비슷한 노이즈를 쓴다.
    /// 격자 크기와 계산 순서를 바꾸면 이미 만든 지도의 지형이 달라진다.
    /// </summary>
    public static class TerrainGenerator
    {
        private const int MountainCellSize = 3;
        private const int RiverCellSize = 5;
        private const double RiverCenter = 0.5d;

        public static TerrainKind GetTerrain(int seed, TerrainConfig config, HexCoord coord)
        {
            // 수도의 자리는 언제나 평지다.
            if (coord == HexCoord.Zero)
            {
                return TerrainKind.Plain;
            }

            if (Math.Abs(GetNoise(seed, coord, RiverCellSize, TileHash.RiverSalt) - RiverCenter) < config.RiverHalfWidth)
            {
                return TerrainKind.River;
            }

            return GetNoise(seed, coord, MountainCellSize, TileHash.MountainSalt) > config.MountainThreshold
                ? TerrainKind.Mountain
                : TerrainKind.Plain;
        }

        // 격자의 꼭짓점마다 정한 0~1 값을 부드럽게 이은 값.
        private static double GetNoise(int seed, HexCoord coord, int cellSize, uint salt)
        {
            double x = (double)coord.Q / cellSize;
            double y = (double)coord.R / cellSize;
            int cellX = (int)Math.Floor(x);
            int cellY = (int)Math.Floor(y);
            double blendX = Smooth(x - cellX);
            double blendY = Smooth(y - cellY);

            double near = Blend(GetCorner(seed, cellX, cellY, salt), GetCorner(seed, cellX + 1, cellY, salt), blendX);
            double far = Blend(GetCorner(seed, cellX, cellY + 1, salt), GetCorner(seed, cellX + 1, cellY + 1, salt), blendX);
            return Blend(near, far, blendY);
        }

        private static double GetCorner(int seed, int cellX, int cellY, uint salt)
        {
            return TileHash.ToUnit(TileHash.Hash(seed, cellX, cellY, salt));
        }

        private static double Smooth(double t)
        {
            return t * t * (3d - (2d * t));
        }

        private static double Blend(double from, double to, double t)
        {
            return from + ((to - from) * t);
        }
    }
}
