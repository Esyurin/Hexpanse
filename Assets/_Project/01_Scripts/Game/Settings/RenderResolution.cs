using System;
using UnityEngine;

namespace Hexpanse.Game.Settings
{
    /// <summary>
    /// 고를 수 있는 해상도와, 해상도를 화면 크기에 대한 배율로 바꾸는 계산. 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
    /// </summary>
    public static class RenderResolution
    {
        /// <summary>화면 크기를 그대로 따르는 해상도.</summary>
        public const int Automatic = 0;

        // URP가 허용하는 배율의 범위.
        private const float MinScale = 0.1f;
        private const float MaxScale = 2f;

        private static readonly int[] s_heights = { Automatic, 1080, 900, 720, 540 };

        /// <summary>다음 해상도의 세로 픽셀 수. 마지막이거나 목록에 없는 값이면 처음으로 돌아간다.</summary>
        public static int GetNext(int height)
        {
            return s_heights[(Array.IndexOf(s_heights, height) + 1) % s_heights.Length];
        }

        /// <summary>그 해상도로 그리기 위해 화면 크기에 곱하는 배율.</summary>
        public static float GetScale(int height, int screenHeight)
        {
            return height == Automatic ? 1f : Mathf.Clamp((float)height / screenHeight, MinScale, MaxScale);
        }

        public static string Format(int height)
        {
            return height == Automatic ? "자동" : $"{height}p";
        }
    }
}
