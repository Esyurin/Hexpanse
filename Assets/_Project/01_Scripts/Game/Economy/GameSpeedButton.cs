using Hexpanse.Domain.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hexpanse.Game.Economy
{
    /// <summary>
    /// 누를 때마다 배속을 바꾸고 이 기기에 기억한다.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class GameSpeedButton : MonoBehaviour
    {
        private const string MultiplierKey = "Hexpanse.GameSpeed";

        [SerializeField] private TMP_Text _label;
        [SerializeField] private Color _normalColor = Color.white;
        [SerializeField] private Color _fastColor = Color.yellow;

        private EconomyTicker _economyTicker;
        private GameSpeed _speed;

        /// <summary>이 기기에서 마지막으로 고른 배속.</summary>
        public static GameSpeed LoadSpeed()
        {
            return new GameSpeed(PlayerPrefs.GetInt(MultiplierKey, GameSpeed.Normal));
        }

        public void Bind(GameSpeed speed, EconomyTicker economyTicker)
        {
            _speed = speed;
            _economyTicker = economyTicker;
            GetComponent<Button>().onClick.AddListener(OnClicked);
            Refresh();
        }

        private void OnClicked()
        {
            // 지금까지의 시간은 이전 배속으로 반영한다.
            _economyTicker.ApplyElapsed();
            _speed.SelectNext();
            PlayerPrefs.SetInt(MultiplierKey, _speed.Multiplier);
            PlayerPrefs.Save();
            Refresh();
        }

        private void Refresh()
        {
            _label.text = $"{_speed.Multiplier}배속";
            _label.color = _speed.Multiplier == GameSpeed.Normal ? _normalColor : _fastColor;
        }
    }
}
