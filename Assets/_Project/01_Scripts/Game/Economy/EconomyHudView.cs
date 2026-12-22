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
        [SerializeField] private TMP_Text _moneyText;
        [SerializeField] private TMP_Text _incomeText;

        private NationEconomy _economy;

        public void Bind(NationEconomy economy)
        {
            _economy = economy;
            ShowPopulation(_economy.Population);
            ShowMoney(_economy.Money);
            ShowIncome();
            _economy.PopulationChanged += OnPopulationChanged;
            _economy.MoneyChanged += ShowMoney;
        }

        private void ShowPopulation(double population)
        {
            _populationText.text = EconomyNumberFormat.FormatAmount(population);
        }

        private void ShowMoney(double money)
        {
            _moneyText.text = EconomyNumberFormat.FormatAmount(money);
        }

        private void ShowIncome()
        {
            _incomeText.text = EconomyNumberFormat.FormatRate(_economy.IncomePerSecond);
        }

        // 초당 수입은 인구가 바뀔 때만 달라진다.
        private void OnPopulationChanged(double population)
        {
            ShowPopulation(population);
            ShowIncome();
        }

        private void OnDestroy()
        {
            // 저장 데이터가 거부되면 연결 없이 파괴될 수 있다.
            if (_economy != null)
            {
                _economy.PopulationChanged -= OnPopulationChanged;
                _economy.MoneyChanged -= ShowMoney;
            }
        }
    }
}
