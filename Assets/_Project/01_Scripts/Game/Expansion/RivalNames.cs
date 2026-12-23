using Hexpanse.Domain.Map;

namespace Hexpanse.Game.Expansion
{
    /// <summary>
    /// 화면에 보이는 다른 국가와 반란군의 이름. 영토의 색과 맞춘다. 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
    /// </summary>
    internal static class RivalNames
    {
        private static readonly string[] s_names = { "검은 왕국", "보라 왕국" };

        public static string GetName(int rival)
        {
            return rival == HexWorld.Rebels ? "반란군" : s_names[rival % s_names.Length];
        }
    }
}
