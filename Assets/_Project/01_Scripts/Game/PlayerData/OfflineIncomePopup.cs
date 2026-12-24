using Hexpanse.Domain.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hexpanse.Game.PlayerData
{
    /// <summary>
    /// 이미 지급한 오프라인 수익을 알리고, 닫힐 때까지 뒤의 조작을 막는다. 씬에는 꺼진 채로 둔다 (OfflineIncome FR-006~008).
    /// </summary>
    public sealed class OfflineIncomePopup : MonoBehaviour
    {
        [SerializeField] private TMP_Text _elapsedText;
        [SerializeField] private TMP_Text _moneyText;
        [SerializeField] private TMP_Text _capText;
        [SerializeField] private Button _confirmButton;

        public void Show(OfflineIncome income, double maxHours)
        {
            _elapsedText.text = OfflineIncomeFormat.FormatElapsed(income.ElapsedSeconds);
            _moneyText.text = OfflineIncomeFormat.FormatMoney(income.Money);
            _capText.text = OfflineIncomeFormat.FormatCap(maxHours);
            _capText.gameObject.SetActive(income.IsCapped);
            gameObject.SetActive(true);
        }

        private void Awake()
        {
            _confirmButton.onClick.AddListener(() => gameObject.SetActive(false));
        }
    }
}
