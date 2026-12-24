using Hexpanse.Domain.Economy;
using UnityEngine;

namespace Hexpanse.Game.Economy
{
    /// <summary>
    /// 실제로 지난 시간을 재서 배속을 곱해 경제에 넘긴다. 수입 계산은 도메인이 한다 (Economy ADR-002).
    /// </summary>
    public sealed class EconomyTicker : MonoBehaviour
    {
        private NationEconomy _economy;
        private GameSpeed _speed;
        private double _lastAppliedTime;

        /// <summary>경제를 연결하고, 지금부터의 시간을 재기 시작한다.</summary>
        public void Bind(NationEconomy economy, GameSpeed speed)
        {
            _economy = economy;
            _speed = speed;
            _lastAppliedTime = Time.realtimeSinceStartupAsDouble;
        }

        /// <summary>마지막 반영 뒤 지난 시간을 경제에 반영한다. 인구나 개발 수입을 바꾸기 직전에도 부른다.</summary>
        public void ApplyElapsed()
        {
            // Time.deltaTime은 상한이 있어 탭이 뒤에 있던 긴 시간을 잃으므로 실제 시각의 차이를 쓴다.
            double now = Time.realtimeSinceStartupAsDouble;
            double elapsed = now - _lastAppliedTime;
            _lastAppliedTime = now;
            _economy.Advance(_speed.Scale(elapsed));
        }

        private void Update()
        {
            // 저장 데이터가 거부되면 경제 없이 남는다 (EC-007).
            if (_economy == null)
            {
                return;
            }

            ApplyElapsed();
        }
    }
}
