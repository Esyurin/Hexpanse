using System;
using System.Linq;
using Hexpanse.Domain.Achievements;
using Hexpanse.Game.Achievements;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Achievements
{
    public sealed class AchievementFormatTests
    {
        [Test]
        public void GetTitle_EveryKind_IsUniqueAndNotEmpty()
        {
            string[] titles = Enum.GetValues(typeof(AchievementKind)).Cast<AchievementKind>().Select(AchievementFormat.GetTitle).ToArray();

            Assert.That(titles, Is.All.Not.Empty);
            Assert.That(titles, Is.Unique);
        }

        [TestCase(AchievementKind.Tiles, 50d, "영토 50타일")]
        [TestCase(AchievementKind.HeldMoney, 1000000d, "가진 돈 1.0M")]
        [TestCase(AchievementKind.Libraries, 5d, "도서관 5개")]
        [TestCase(AchievementKind.Wheat, 1000d, "밀 1.0K 보유")]
        [TestCase(AchievementKind.Knowledge, 100d, "지식 100 보유")]
        public void FormatGoal_ByKind_HasNameAndAmount(AchievementKind kind, double goal, string expected)
        {
            Assert.That(AchievementFormat.FormatGoal(kind, goal), Is.EqualTo(expected));
        }

        // 거의 다 왔어도 달성한 것처럼 보이지 않게 버린다.
        [Test]
        public void FormatProgress_JustBelowGoal_IsTruncated()
        {
            Assert.That(AchievementFormat.FormatProgress(99.9d, 100d), Is.EqualTo("99 / 100"));
        }
    }
}
