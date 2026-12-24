using System;
using Hexpanse.Domain.Economy;
using UnityEngine;

namespace Hexpanse.Game.Economy
{
    /// <summary>
    /// 인스펙터에서 편집하는 자원 한 종류의 양. 도메인 값으로 바꿔 쓴다.
    /// </summary>
    [Serializable]
    public sealed class MaterialAmountSettings
    {
        [SerializeField] private MaterialKind _kind;
        [SerializeField] private double _amount;

        public MaterialAmountSettings(MaterialKind kind, double amount)
        {
            _kind = kind;
            _amount = amount;
        }

        public MaterialAmount ToAmount()
        {
            return new MaterialAmount(_kind, _amount);
        }
    }
}
