using System.Threading;
using Cysharp.Threading.Tasks;

namespace Hexpanse.Network
{
    /// <summary>
    /// 지금 시각과 대기. 테스트가 실제로 기다리지 않도록 바꿔 끼운다 (Auth ADR-002).
    /// </summary>
    public interface IClock
    {
        double NowSeconds { get; }
        UniTask DelayAsync(double seconds, CancellationToken cancellationToken);
    }
}
