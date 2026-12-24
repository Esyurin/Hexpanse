using System.Collections.Generic;
using Hexpanse.Game.Settings;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Settings
{
    public sealed class RenderResolutionTests
    {
        [Test]
        public void GetNext_FromAutomatic_VisitsEveryResolutionAndReturns()
        {
            var visited = new List<int>();
            int height = RenderResolution.Automatic;
            do
            {
                height = RenderResolution.GetNext(height);
                visited.Add(height);
            }
            while (height != RenderResolution.Automatic && visited.Count < 10);

            Assert.That(visited, Is.EqualTo(new[] { 1080, 900, 720, 540, RenderResolution.Automatic }));
        }

        [Test]
        public void GetNext_FromUnknownHeight_ReturnsAutomatic()
        {
            Assert.That(RenderResolution.GetNext(123), Is.EqualTo(RenderResolution.Automatic));
        }

        [TestCase(RenderResolution.Automatic, 675, 1f)]
        [TestCase(1080, 1080, 1f)]
        [TestCase(540, 1080, 0.5f)]
        [TestCase(900, 600, 1.5f)]
        [TestCase(1080, 400, 2f)]
        public void GetScale_ReachesHeightWithinLimits(int height, int screenHeight, float expected)
        {
            Assert.That(RenderResolution.GetScale(height, screenHeight), Is.EqualTo(expected).Within(1e-6f));
        }

        [TestCase(RenderResolution.Automatic, "자동")]
        [TestCase(720, "720p")]
        public void Format_ShowsHeight(int height, string expected)
        {
            Assert.That(RenderResolution.Format(height), Is.EqualTo(expected));
        }
    }
}
