using System;
using System.Linq;
using Hexpanse.Domain.Economy;

namespace Hexpanse.Tests.EditMode.Economy
{
    internal static class TestMaterials
    {
        /// <summary>모든 자원이 넉넉한 상태. 자원 비용과 상관없는 규칙을 시험할 때 쓴다.</summary>
        public static NationMaterials Plenty()
        {
            return new NationMaterials(Enum.GetValues(typeof(MaterialKind)).Cast<MaterialKind>().Select(kind => new MaterialAmount(kind, 1000000d)).ToArray());
        }
    }
}
