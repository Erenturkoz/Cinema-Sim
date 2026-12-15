using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Cinema.Tests.EditMode
{
    public class SourceTextTests
    {
        [Test]
        public void GameCode_FindsNoShaderThatTheBuildStrips()
        {
            // Only always-included shaders may be looked up by name at run time; others must come from material assets.
            string folder = Path.Combine(Application.dataPath, "_Project/Scripts/Game");
            var bad = Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories)
                .Where(f => File.ReadAllText(f).Replace("Shader.Find(\"Sprites/Default\")", "").Contains("Shader.Find("))
                .Select(Path.GetFileName).ToArray();
            Assert.IsEmpty(bad, string.Join(", ", bad));
        }

        [Test]
        public void PlayerFacingFiles_HaveNoDoublyEncodedText()
        {
            // UTF-8 read as Windows-1252 and saved again: a multiplication sign turns into U+00C3 U+2014.
            var broken = new Regex("[\u00C2-\u00C5][\u0080-\u00BF\u0152-\u0178\u2013-\u203A]|\u00E2[\u0080-\u00BF\u0152-\u0178\u2013-\u20AC]");
            string root = Path.Combine(Application.dataPath, "_Project");
            var bad = new[] { "Scripts", "UI", "Resources" }
                .SelectMany(f => Directory.GetFiles(Path.Combine(root, f), "*", SearchOption.AllDirectories))
                .Where(f => f.EndsWith(".cs") || f.EndsWith(".uxml") || f.EndsWith(".uss") || f.EndsWith(".csv"))
                .Where(f => broken.IsMatch(File.ReadAllText(f))).Select(Path.GetFileName).ToArray();
            Assert.IsEmpty(bad, string.Join(", ", bad));
        }
    }
}
