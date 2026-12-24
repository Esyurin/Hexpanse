using System;

namespace Hexpanse.Domain.Map
{
    /// <summary>
    /// 산과 강이 얼마나 나오는지 정하는 기획 데이터. 생성할 때 검증하고 이후 바뀌지 않는다.
    /// </summary>
    public sealed class TerrainConfig
    {
        public TerrainConfig(double mountainThreshold, double riverHalfWidth)
        {
            // NaN은 모든 비교가 거짓이라 허용 범위 안인지로 판정한다.
            bool isThresholdValid = mountainThreshold >= 0d && mountainThreshold <= 1d;
            if (!isThresholdValid)
            {
                throw new ArgumentException($"산의 기준값은 0~1이어야 한다: {mountainThreshold}", nameof(mountainThreshold));
            }

            bool isWidthValid = riverHalfWidth >= 0d && riverHalfWidth <= 0.5d;
            if (!isWidthValid)
            {
                throw new ArgumentException($"강의 폭은 0~0.5여야 한다: {riverHalfWidth}", nameof(riverHalfWidth));
            }

            MountainThreshold = mountainThreshold;
            RiverHalfWidth = riverHalfWidth;
        }

        /// <summary>산이 없고 강도 없는 지도.</summary>
        public static TerrainConfig None { get; } = new(1d, 0d);

        /// <summary>산의 노이즈(0~1)가 이 값보다 크면 산이다. 낮출수록 산이 많다.</summary>
        public double MountainThreshold { get; }

        /// <summary>강의 노이즈(0~1)가 0.5에서 이 값보다 가까우면 강이다. 높일수록 강이 많고 넓다.</summary>
        public double RiverHalfWidth { get; }
    }
}
