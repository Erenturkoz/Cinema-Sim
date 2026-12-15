using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Cinema.Core;
using Cinema.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Cinema.Tests.PlayMode
{
    public class SaveStoreTests
    {
        private string folder;
        private SaveStore store;
        private string Main => Path.Combine(folder, "save.json");
        private string Backup => Path.Combine(folder, "save.bak");
        private string Temp => Path.Combine(folder, "save.tmp");

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "CinemaSaveTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            store = new SaveStore(folder);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        private static SaveData Data(int cash = 200) => new SaveData {
            Version = SaveData.CurrentVersion, Day = 8, Cash = cash, PreviousAverage = 4.5f,
            Upgrades = new[] { "Sign", "FifthRow" }, Staff = new[] { "Clerk", "Cleaner" },
            HintsSeen = new[] { "hint.ticket", "Türkçe ipucu" }, AtDayEnd = true,
            DayEnd = new DayEndRecord { Day = 8, TicketIncome = 310, PopcornIncome = 60,
                Expenses = 150, Profit = 220, Sneakers = 2, Average = 4.5f,
                Wages = 140, NightCleaning = 10, CommentKeys = new[] { "comment.None.1" } }
        };

        [Test]
        public void FirstAndRepeatedWrites_RoundTripEveryFieldAndKeepPreviousBackup()
        {
            var data = Data();
            Assert.IsTrue(store.Write(data));
            Assert.AreEqual(LoadResult.Ok, store.Load(out var loaded));
            Assert.AreEqual(JsonUtility.ToJson(data), JsonUtility.ToJson(loaded));
            Assert.IsTrue(store.Write(Data(300)));
            Assert.IsTrue(store.Write(Data(400)));
            Assert.IsFalse(File.Exists(Temp));
            File.Delete(Main);
            Assert.AreEqual(LoadResult.FromBackup, store.Load(out loaded));
            Assert.AreEqual(300, loaded.Cash);
        }

        [Test]
        public void EmptyFolderAndOnlyTemporaryFile_ReturnNone()
        {
            Assert.AreEqual(LoadResult.None, store.Load(out var loaded));
            Assert.IsNull(loaded);
            File.WriteAllText(Temp, JsonUtility.ToJson(Data()), new UTF8Encoding(false));
            Assert.AreEqual(LoadResult.None, store.Load(out loaded));
            Assert.IsNull(loaded);
        }

        [TestCase("")]
        [TestCase("null")]
        [TestCase("{}")]
        [TestCase("{\"Day\":8}")]
        [TestCase("{\"Version\":0}")]
        [TestCase("{\"Version\":-1}")]
        [TestCase("{\"Version\":1,\"Cash\":")]
        public void InvalidMain_UsesGoodBackupAndKeepsOriginalBytes(string broken)
        {
            Assert.IsTrue(store.Write(Data(100)));
            Assert.IsTrue(store.Write(Data(200)));
            File.WriteAllText(Main, broken, new UTF8Encoding(false));
            Assert.AreEqual(LoadResult.FromBackup, store.Load(out var loaded));
            Assert.AreEqual(100, loaded.Cash);
            var kept = Directory.GetFiles(folder, "*.broken-*");
            Assert.AreEqual(1, kept.Length);
            CollectionAssert.AreEqual(Encoding.UTF8.GetBytes(broken), File.ReadAllBytes(kept[0]));
            Assert.IsTrue(store.Write(Data(300)));
            Assert.AreEqual(LoadResult.Ok, store.Load(out loaded));
            Assert.AreEqual(300, loaded.Cash);
            File.Delete(Main);
            Assert.AreEqual(LoadResult.FromBackup, store.Load(out loaded));
            Assert.AreEqual(100, loaded.Cash, "Recovery must not rotate the corrupt main over the good backup.");
        }

        [Test]
        public void BothBroken_AreKeptUnderUniqueNamesAndClearLeavesThemAlone()
        {
            for (int i = 0; i < 2; i++)
            {
                File.WriteAllText(Main, "main-broken-" + i, new UTF8Encoding(false));
                File.WriteAllText(Backup, "backup-broken-" + i, new UTF8Encoding(false));
                Assert.AreEqual(LoadResult.Unreadable, store.Load(out var loaded));
                Assert.IsNull(loaded);
            }
            Assert.AreEqual(4, Directory.GetFiles(folder, "*.broken-*").Length);
            var keptContents = Array.ConvertAll(Directory.GetFiles(folder, "*.broken-*"),
                path => File.ReadAllText(path, Encoding.UTF8));
            CollectionAssert.AreEquivalent(new[] { "main-broken-0", "backup-broken-0",
                "main-broken-1", "backup-broken-1" }, keptContents);
            Assert.IsTrue(store.Write(Data()));
            Assert.IsTrue(store.Write(Data(300)));
            File.WriteAllText(Temp, "leftover", new UTF8Encoding(false));
            store.Clear();
            Assert.IsFalse(File.Exists(Main));
            Assert.IsFalse(File.Exists(Backup));
            Assert.IsFalse(File.Exists(Temp));
            Assert.AreEqual(4, Directory.GetFiles(folder).Length);
        }

        [Test]
        public void NewerMain_IsKeptAndNeverFallsBackOrGetsOverwritten()
        {
            Assert.IsTrue(store.Write(Data(100)));
            Assert.IsTrue(store.Write(Data(200)));
            byte[] newer = Encoding.UTF8.GetBytes("{\"Version\":2,\"FutureData\":\"keep\"}");
            File.WriteAllBytes(Main, newer);
            Assert.AreEqual(LoadResult.Unreadable, store.Load(out var loaded));
            Assert.IsNull(loaded);
            CollectionAssert.AreEqual(newer, File.ReadAllBytes(Main));
            var kept = Directory.GetFiles(folder, "*.broken-*");
            Assert.AreEqual(1, kept.Length);
            CollectionAssert.AreEqual(newer, File.ReadAllBytes(kept[0]));
            LogAssert.Expect(LogType.Warning, new Regex("\\[Cinema\\].*"));
            Assert.IsFalse(new SaveStore(folder).Write(Data()));
            CollectionAssert.AreEqual(newer, File.ReadAllBytes(Main));
        }

        [Test]
        public void InterruptedReplacement_IgnoresTemporaryAndKeepsMain()
        {
            Assert.IsTrue(store.Write(Data(100)));
            Assert.IsTrue(store.Write(Data(200)));
            File.WriteAllText(Temp, "{\"Version\":1,", new UTF8Encoding(false));
            Assert.AreEqual(LoadResult.Ok, store.Load(out var loaded));
            Assert.AreEqual(200, loaded.Cash);
            Assert.IsTrue(store.Write(Data(300)));
            File.Delete(Main);
            Assert.AreEqual(LoadResult.FromBackup, store.Load(out loaded));
            Assert.AreEqual(200, loaded.Cash);
        }

        [Test]
        public void FailedWrite_LockedTemporary_LeavesOldSaveReadable()
        {
            Assert.IsTrue(store.Write(Data(100)));
            using (var locked = new FileStream(Temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                LogAssert.Expect(LogType.Warning, new Regex("\\[Cinema\\].*"));
                Assert.IsFalse(store.Write(Data(200)));
            }
            Assert.AreEqual(LoadResult.Ok, store.Load(out var loaded));
            Assert.AreEqual(100, loaded.Cash);
        }

        [Test]
        public void FailedWrite_ReadOnlyMain_LeavesOldSaveReadable()
        {
            Assert.IsTrue(store.Write(Data(100)));
            File.SetAttributes(Main, FileAttributes.ReadOnly);
            try
            {
                LogAssert.Expect(LogType.Warning, new Regex("\\[Cinema\\].*"));
                Assert.IsFalse(store.Write(Data(200)));
                Assert.AreEqual(LoadResult.Ok, store.Load(out var loaded));
                Assert.AreEqual(100, loaded.Cash);
            }
            finally { File.SetAttributes(Main, FileAttributes.Normal); }
        }

        [Test]
        public void FailedWrite_LockedMain_LeavesOldBytesUnchanged()
        {
            Assert.IsTrue(store.Write(Data(100)));
            byte[] original = File.ReadAllBytes(Main);
            using (var locked = new FileStream(Main, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                LogAssert.Expect(LogType.Warning, new Regex("\\[Cinema\\].*"));
                Assert.IsFalse(store.Write(Data(200)));
            }
            CollectionAssert.AreEqual(original, File.ReadAllBytes(Main));
            Assert.AreEqual(LoadResult.Ok, store.Load(out var loaded));
            Assert.AreEqual(100, loaded.Cash);
        }

        [Test]
        public void InvalidUtf8Main_IsKeptByteForByteAndBackupLoads()
        {
            Assert.IsTrue(store.Write(Data(100)));
            Assert.IsTrue(store.Write(Data(200)));
            byte[] broken = { 0xFF, 0xFE, 0x80 };
            File.WriteAllBytes(Main, broken);
            Assert.AreEqual(LoadResult.FromBackup, store.Load(out var loaded));
            Assert.AreEqual(100, loaded.Cash);
            var kept = Directory.GetFiles(folder, "*.broken-*");
            Assert.AreEqual(1, kept.Length);
            CollectionAssert.AreEqual(broken, File.ReadAllBytes(kept[0]));
        }

        [Test]
        public void MissingFolderIsCreated_AndInvalidDiskPathFailsWithoutThrowing()
        {
            var nested = new SaveStore(Path.Combine(folder, "nested"));
            Assert.IsTrue(nested.Write(Data()));
            string file = Path.Combine(folder, "file");
            File.WriteAllText(file, "blocks directory", new UTF8Encoding(false));
            LogAssert.Expect(LogType.Warning, new Regex("\\[Cinema\\].*"));
            Assert.IsFalse(new SaveStore(file).Write(Data()));
        }

        [Test]
        public void LoadedNullCallerFields_AreEmpty()
        {
            File.WriteAllText(Main, "{\"Version\":1,\"HintsSeen\":null,\"DayEnd\":null}", new UTF8Encoding(false));
            Assert.AreEqual(LoadResult.Ok, store.Load(out var loaded));
            Assert.NotNull(loaded.HintsSeen);
            Assert.IsEmpty(loaded.HintsSeen);
            Assert.NotNull(loaded.DayEnd);
            Assert.NotNull(loaded.DayEnd.CommentKeys);
        }
    }
}
