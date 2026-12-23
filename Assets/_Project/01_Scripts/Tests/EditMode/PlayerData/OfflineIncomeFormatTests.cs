using Hexpanse.Game.PlayerData;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.PlayerData
{
    public sealed class OfflineIncomeFormatTests
    {
        // VS-002 S-04 / AC-007
        [TestCase(60d, "1분")]
        [TestCase(119d, "1분")]
        [TestCase(2700d, "45분")]
        [TestCase(3599d, "59분")]
        [TestCase(3600d, "1시간")]
        [TestCase(7200d, "2시간")]
        [TestCase(36300d, "10시간 5분")]
        [TestCase(2147483647d, "596523시간 14분")]
        public void FormatElapsed_DropsZeroUnitsAndSeconds(double elapsedSeconds, string duration)
        {
            Assert.That(OfflineIncomeFormat.FormatElapsed(elapsedSeconds), Is.EqualTo($"자리를 비운 동안 ({duration})"));
        }

        // VS-002 S-04 / AC-007
        [Test]
        public void FormatMoneyAndCap_UseHudNotation()
        {
            Assert.That(OfflineIncomeFormat.FormatMoney(999.9d), Is.EqualTo("돈 +999"));
            Assert.That(OfflineIncomeFormat.FormatMoney(14040d), Is.EqualTo("돈 +14.0K"));
            Assert.That(OfflineIncomeFormat.FormatCap(8d), Is.EqualTo("최대 8시간까지 쌓입니다"));
            Assert.That(OfflineIncomeFormat.FormatCap(0.5d), Is.EqualTo("최대 0.5시간까지 쌓입니다"));
        }
    }
}
