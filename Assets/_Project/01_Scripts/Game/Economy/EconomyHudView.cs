using System;
using System.Globalization;
using Hexpanse.Domain.Economy;
using TMPro;
using UnityEngine;

namespace Hexpanse.Game.Economy
{
    /// <summary>
    /// 경제 상태를 화면 상단에 표시한다. 규칙은 계산하지 않고 도메인 조회와 이벤트만 쓴다 (NFR-002).
    /// </summary>
    public sealed class EconomyHudView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _populationText;

        private NationEconomy _economy;

        public void Bind(NationEconomy economy)
        {
            _economy = economy;
            ShowPopulation(_economy.Population);
            _economy.PopulationChanged += ShowPopulation;
        }

        // 실제보다 많아 보이지 않게 소수를 버린다 (Spec 5.4).
        private void ShowPopulation(double population)
        {
            _populationText.text = Math.Floor(population).ToString("F0", CultureInfo.InvariantCulture);
        }

        private void OnDestroy()
        {
            // 저장 데이터가 거부되면 연결 없이 파괴될 수 있다.
            if (_economy != null)
            {
                _economy.PopulationChanged -= ShowPopulation;
            }
        }
    }
}
