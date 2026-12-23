namespace Hexpanse.Domain.Events
{
    public enum TileEventKind
    {
        /// <summary>타일을 클릭하면 돈이나 자원을 준다.</summary>
        Supply,

        /// <summary>시설 몇 개를 멈춘다. 클릭한 시설은 바로 다시 일한다.</summary>
        Storm,

        /// <summary>클릭해서 진압하지 않으면 그 타일을 반란군에 빼앗긴다.</summary>
        Rebellion,
    }
}
