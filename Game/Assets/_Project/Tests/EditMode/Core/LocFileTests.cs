using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Cinema.Core;
using NUnit.Framework;

namespace Cinema.Tests.EditMode
{
    /// <summary>Checks the real Resources/loc.csv against the code that uses it.</summary>
    public class LocFileTests
    {
        private static string Root([CallerFilePath] string here = "") =>
            Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here), "..", "..", ".."));

        private static LocTable Load() => LocTable.Parse(File.ReadAllText(Path.Combine(Root(), "Resources", "loc.csv")));

        [Test]
        public void ShopAndOpening_KeysAndDynamicRows_HaveBothLanguages()
        {
            var table = Load();
            var keys = new System.Collections.Generic.HashSet<string>();
            foreach (string file in Directory.GetFiles(Path.Combine(Root(), "Scripts"), "*.cs", SearchOption.AllDirectories))
                foreach (Match match in Regex.Matches(File.ReadAllText(file), "\"((?:shop|start)\\.[A-Za-z0-9_.]+)\""))
                    if (!match.Groups[1].Value.EndsWith(".")) keys.Add(match.Groups[1].Value);
            foreach (Upgrade upgrade in Enum.GetValues(typeof(Upgrade)))
            { keys.Add("shop.name." + upgrade); keys.Add("shop.effect." + upgrade); }
            foreach (StaffRole role in Enum.GetValues(typeof(StaffRole)))
            { keys.Add("shop.name." + role); keys.Add("shop.effect." + role); }
            Assert.Greater(keys.Count, 25);
            foreach (string key in keys)
                foreach (string language in new[] { "tr", "en" })
                    Assert.AreNotEqual("#" + key, table.Get(key, language), key + " / " + language);
        }

        [Test]
        public void DoorSale_ShowsConfiguredPriceInBothLanguages()
        {
            var table = Load();
            Assert.AreEqual("12 $ bilet kes", string.Format(table.Get("prompt.sell_at_door", "tr"), 12));
            Assert.AreEqual("Sell ticket ($12)", string.Format(table.Get("prompt.sell_at_door", "en"), 12));
        }

        [Test]
        public void EveryKey_HasTurkishAndEnglish()
        {
            var table = Load();
            Assert.Greater(table.Keys.Count, 50);
            foreach (string key in table.Keys)
                foreach (string lang in new[] { "tr", "en" })
                    Assert.AreNotEqual("#" + key, table.Get(key, lang), $"{key} has no {lang} text");
        }

        [Test]
        public void EveryMoodReason_HasAtLeastTwoComments()
        {
            var table = Load();
            foreach (MoodReason reason in Enum.GetValues(typeof(MoodReason)))
                for (int i = 1; i <= CommentKeys.Variants; i++)
                    Assert.IsTrue(table.Has($"comment.{reason}.{i}"), $"comment.{reason}.{i} is missing");
            Assert.GreaterOrEqual(CommentKeys.Variants, 2);
            for (int i = 1; i <= CommentKeys.HappyVariants; i++) Assert.IsTrue(table.Has($"comment.Happy.{i}"));
        }

        [Test]
        public void CommentKeys_Pick_AlwaysReturnsAKeyThatExists()
        {
            var table = Load();
            var config = new GameConfig();
            var rng = new Random(3);
            foreach (MoodReason reason in Enum.GetValues(typeof(MoodReason)))
                for (int stars = 1; stars <= 5; stars++)
                    for (int n = 0; n < 20; n++)
                        Assert.IsTrue(table.Has(CommentKeys.Pick(reason, stars, rng, config)), $"{reason} {stars}");
        }

        [Test]
        public void CommentKeys_Pick_StarsDecideOnlyForNone()
        {
            var config = new GameConfig();
            var rng = new Random(1);
            for (int n = 0; n < 40; n++)
            {
                Assert.That(CommentKeys.Pick(MoodReason.None, 5, rng, config), Does.StartWith("comment.Happy."));
                Assert.That(CommentKeys.Pick(MoodReason.None, 4, rng, config), Does.StartWith("comment.None."));
                Assert.That(CommentKeys.Pick(MoodReason.None, 3, rng, config), Does.StartWith("comment.None."));
                Assert.That(CommentKeys.Pick(MoodReason.None, 1, rng, config), Does.StartWith("comment.None."));
                Assert.That(CommentKeys.Pick(MoodReason.NoPopcorn, 5, rng, config), Does.StartWith("comment.NoPopcorn."));
                Assert.That(CommentKeys.Pick(MoodReason.GotPopcorn, 1, rng, config), Does.StartWith("comment.GotPopcorn."));
            }
        }

        [Test]
        public void EveryKeyUsedInCode_ExistsInTable()
        {
            var table = Load();
            var pattern = new Regex("\"((?:prompt|msg|hud|day|pause|hint|repair|comment)\\.[A-Za-z0-9_.]*)\"");
            var missing = new System.Collections.Generic.List<string>();
            int found = 0;
            foreach (string file in Directory.GetFiles(Path.Combine(Root(), "Scripts"), "*.cs", SearchOption.AllDirectories))
                foreach (Match match in pattern.Matches(File.ReadAllText(file)))
                {
                    found++;
                    string key = match.Groups[1].Value;
                    if (!table.Has(key)) missing.Add($"{key} ({Path.GetFileName(file)})");
                }
            Assert.Greater(found, 15, "The scan found almost no keys; the pattern or the path is wrong");
            CollectionAssert.IsEmpty(missing, "Keys used in code but missing from loc.csv");
        }
    }
}
