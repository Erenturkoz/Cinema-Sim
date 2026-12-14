using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Cinema.Tests.PlayMode
{
    public class SmokePlayTests
    {
        [UnityTest]
        public IEnumerator PlayModeRuns()
        {
            yield return null;
            Assert.IsTrue(Application.isPlaying);
        }
    }
}
