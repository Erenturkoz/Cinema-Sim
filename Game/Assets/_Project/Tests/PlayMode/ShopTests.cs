using System.Collections;
using System.IO;
using System.Linq;
using Cinema.Core;
using Cinema.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Cinema.Tests.PlayMode
{
    public class ShopTests : PlayTestBase
    {
        private VisualElement Root<T>() where T : Component => Object.FindFirstObjectByType<T>().GetComponent<UIDocument>().rootVisualElement;
        private void Save(int cash = 1450, bool end = true)
        {
            Assert.IsTrue(new SaveStore(CinemaGame.SaveFolderOverride).Write(new SaveData {
                Version = SaveData.CurrentVersion, Day = 4, Cash = cash, AtDayEnd = end,
                DayEnd = new DayEndRecord { Day = 4, TicketIncome = 300, PopcornIncome = 60,
                    Expenses = 225, Wages = 80, NightCleaning = 25, Profit = 135,
                    Average = 4, Sneakers = 2,
                    CommentKeys = new[] { "comment.Happy.1", "comment.GotPopcorn.1", "comment.None.1" } }
            }));
        }
        private IEnumerator Prepare(bool menu = false)
        {
#if UNITY_EDITOR
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Shop pointer tests");
#endif
            CinemaGame.MenuEnabled = menu;
            Loc.SetLanguage(Loc.Turkish);
            yield return LoadCinema();
            yield return new WaitForSecondsRealtime(.3f);
        }
        private IEnumerator Click(VisualElement button, VisualElement root)
        {
            // A scene load can take longer than the wait in Prepare, so layout may still be pending.
            for (int frame = 0; frame < 30 && !(button.worldBound.width > 0); frame++) yield return null;
            Assert.Greater(button.worldBound.width, 0, button.name + " is not laid out");
            Vector2 p = button.worldBound.center, size = root.panel.visualTree.layout.size;
            Set(mouse.position, new Vector2(p.x / size.x * Screen.width, Screen.height - p.y / size.y * Screen.height));
            yield return null; yield return null;
            Press(mouse.leftButton); yield return null; yield return null;
            Release(mouse.leftButton); yield return null; yield return null; // second frame: layout of changed text
        }
        [UnityTest] public IEnumerator RealMouse_BuyOnce_RefreshAllRows_HireDismiss_BackAndNext()
        {
            Save(); yield return Prepare();
            yield return Click(Root<DayEndPanel>().Q<Button>("shop"), Root<DayEndPanel>());
            var root = Root<ShopPanel>();
            Assert.IsFalse(Object.FindFirstObjectByType<DayEndPanel>().IsOpen);
            yield return Click(root.Q<Button>("buy-FastPopcorn"), root);
            yield return Click(root.Q<Button>("buy-FastPopcorn"), root);
            Assert.AreEqual(1150, CinemaGame.Instance.Career.Cash);
            Assert.AreEqual("Alındı", root.Q<Button>("buy-FastPopcorn").text);
            Assert.IsFalse(root.Q<Button>("buy-FifthRow").enabledSelf);
            StringAssert.Contains("50 $", root.Q<Label>("state-FifthRow").text);
            StringAssert.Contains("1150", root.Q<Label>("cash").text);
            yield return Click(root.Q<Button>("hire-Clerk"), root);
            Assert.IsTrue(CinemaGame.Instance.Career.IsHired(StaffRole.Clerk));
            StringAssert.Contains("Yarın", root.Q<Label>("state-Clerk").text);
            yield return Click(root.Q<Button>("hire-Clerk"), root);
            Assert.IsFalse(CinemaGame.Instance.Career.IsHired(StaffRole.Clerk));
            Press(keyboard.escapeKey); yield return null; Release(keyboard.escapeKey); yield return null;
            Assert.IsTrue(Object.FindFirstObjectByType<DayEndPanel>().IsOpen);
            Assert.IsFalse(CinemaGame.Instance.Paused, "Esc returns from shop without also opening pause");
            Assert.IsTrue(CinemaGame.Instance.CursorFree);
            yield return Click(Root<DayEndPanel>().Q<Button>("next"), Root<DayEndPanel>());
            Assert.IsFalse(CinemaGame.Instance.InputLocked);
            Assert.IsFalse(CinemaGame.Instance.CursorFree);
        }
        [UnityTest] public IEnumerator Opening_Save_ConfirmationCancel_Escape_ContinueSummary()
        {
            Save(); yield return Prepare(true);
            var root = Root<StartPanel>();
            StringAssert.Contains("4", root.Q<Button>("continue").text);
            StringAssert.Contains("1450", root.Q<Button>("continue").text);
            Assert.IsTrue(root.Q<Button>("continue").ClassListContains("primary"));
            Assert.IsTrue(CinemaGame.Instance.WaitingInMenu);
            Assert.AreEqual(0, Time.timeScale);
            Assert.IsFalse(Object.FindFirstObjectByType<PausePanel>().View.IsVisible);
            string before = File.ReadAllText(Path.Combine(CinemaGame.SaveFolderOverride, "save.json"));
            yield return Click(root.Q<Button>("new"), root);
            StringAssert.Contains("1450", root.Q<Label>("loss").text);
            yield return Click(root.Q<Button>("cancel"), root);
            Assert.IsTrue(File.Exists(Path.Combine(CinemaGame.SaveFolderOverride, "save.json")));
            Assert.AreEqual(before, File.ReadAllText(Path.Combine(CinemaGame.SaveFolderOverride, "save.json")));
            yield return Click(root.Q<Button>("new"), root);
            Press(keyboard.escapeKey); yield return null; Release(keyboard.escapeKey); yield return null;
            Assert.IsTrue(root.Q("confirmation").ClassListContains("hidden"));
            yield return Click(root.Q<Button>("continue"), root);
            Assert.IsFalse(CinemaGame.Instance.WaitingInMenu);
            Assert.IsTrue(Object.FindFirstObjectByType<DayEndPanel>().IsOpen);
        }
        [UnityTest] public IEnumerator Opening_NoSave_AndUnreadable_AreExplained()
        {
            yield return Prepare(true);
            var root = Root<StartPanel>();
            Assert.IsTrue(root.Q<Button>("continue").ClassListContains("hidden"));
            Assert.IsTrue(root.Q<Button>("new").ClassListContains("primary"));
            File.WriteAllText(Path.Combine(CinemaGame.SaveFolderOverride, "save.json"), "broken");
            yield return ReloadCinema(); yield return null;
            StringAssert.Contains("kenara", Root<StartPanel>().Q<Label>("notice").text);
        }
        [UnityTest] public IEnumerator Opening_Backup_IsExplained_AndConfirmedNewGameStartsFresh()
        {
            Save(); Save(120);
            File.WriteAllText(Path.Combine(CinemaGame.SaveFolderOverride, "save.json"), "broken");
            yield return Prepare(true);
            var root = Root<StartPanel>();
            Assert.AreEqual(LoadResult.FromBackup, CinemaGame.Instance.LoadResult);
            StringAssert.Contains("Önceki", root.Q<Label>("notice").text);
            yield return Click(root.Q<Button>("lang-en"), root);
            StringAssert.Contains("previous", root.Q<Label>("notice").text);
            yield return Click(root.Q<Button>("new"), root);
            var oldGame = CinemaGame.Instance;
            yield return Click(root.Q<Button>("confirm"), root);
            yield return WaitUntil(() => CinemaGame.Instance != null && CinemaGame.Instance != oldGame
                && !CinemaGame.Instance.WaitingInMenu, 20, "fresh game from confirmation");
            Assert.AreEqual(1, CinemaGame.Instance.Career.Day);
            Assert.AreEqual(0, CinemaGame.Instance.Career.Cash);
            Assert.IsFalse(CinemaGame.Instance.InputLocked);
        }
        [UnityTest] public IEnumerator Shop_UsesConfiguredEffects_AndPredictsWagesClerkFirst_InBothLanguages()
        {
            Save(120); yield return Prepare();
            var game = CinemaGame.Instance;
            game.Config.FastPopcornFillSeconds = 2.7f;
            game.Config.SignBaseCustomers = 11;
            game.Config.SturdyProjectorRepairRequiredHits = 7;
            game.Config.ComfySeatsStartMood = 83;
            game.Config.FifthRowSeats = 8;
            game.Config.FifthRowBaseCustomers = 9;
            yield return Click(Root<DayEndPanel>().Q<Button>("shop"), Root<DayEndPanel>());
            var root = Root<ShopPanel>();
            StringAssert.Contains("2,7", root.Q<Label>("effect-FastPopcorn").text);
            StringAssert.Contains("11", root.Q<Label>("effect-Sign").text);
            StringAssert.Contains("7", root.Q<Label>("effect-SturdyProjector").text);
            StringAssert.Contains("83", root.Q<Label>("effect-ComfySeats").text);
            StringAssert.Contains("8", root.Q<Label>("effect-FifthRow").text);
            StringAssert.Contains("9", root.Q<Label>("effect-FifthRow").text);
            yield return Click(root.Q<Button>("hire-Clerk"), root);
            yield return Click(root.Q<Button>("hire-Cleaner"), root);
            StringAssert.Contains("Temizlikçi", root.Q<Label>("wage-warning").text);
            StringAssert.DoesNotContain("Gişe görevlisi", root.Q<Label>("wage-warning").text);
            Loc.SetLanguage(Loc.English); yield return null;
            StringAssert.Contains("Cleaner", root.Q<Label>("wage-warning").text);
            StringAssert.Contains("2.7", root.Q<Label>("effect-FastPopcorn").text);
            Assert.IsTrue(game.InputLocked);
            Assert.IsTrue(game.CursorFree);
        }
        [UnityTest] public IEnumerator DayEnd_VisibleAmountsAddToProfit()
        {
            Save(); yield return Prepare();
            var root = Root<DayEndPanel>();
            int Amount(string name) => int.Parse(root.Q<Label>(name).text.Replace(" $", ""));
            Assert.AreEqual(Amount("v-profit"), Amount("v-tickets") + Amount("v-popcorn")
                + Amount("v-expenses") + Amount("v-wages") + Amount("v-cleaning"));
            var panel = Object.FindFirstObjectByType<DayEndPanel>();
            panel.View.Apply(new DayEndRecord { CommentKeys = new string[0] });
            Assert.IsTrue(root.Q("row-wages").ClassListContains("hidden"));
            Assert.IsTrue(root.Q("row-cleaning").ClassListContains("hidden"));
        }
        [UnityTest] public IEnumerator AllScreens_TextFits_AtFourResolutions_InBothLanguages()
        {
            Save(120); yield return Prepare(true);
            foreach (string language in new[] { Loc.Turkish, Loc.English })
            foreach (var size in new[] { new Vector2Int(1280,720), new Vector2Int(1920,1080), new Vector2Int(2560,1080), new Vector2Int(1024,768) })
            {
#if UNITY_EDITOR
                if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                    UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)size.x, (uint)size.y, "Growth layout");
#endif
                Loc.SetLanguage(language); yield return null; yield return null;
                AssertFits(Root<StartPanel>());
                yield return Click(Root<StartPanel>().Q<Button>("new"), Root<StartPanel>());
                AssertFits(Root<StartPanel>());
                yield return Click(Root<StartPanel>().Q<Button>("cancel"), Root<StartPanel>());
            }
            yield return Click(Root<StartPanel>().Q<Button>("continue"), Root<StartPanel>());
            foreach (string language in new[] { Loc.Turkish, Loc.English })
            foreach (var size in new[] { new Vector2Int(1280,720), new Vector2Int(1920,1080), new Vector2Int(2560,1080), new Vector2Int(1024,768) })
            {
#if UNITY_EDITOR
                if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                    UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)size.x, (uint)size.y, "Growth layout");
#endif
                Loc.SetLanguage(language); yield return null; yield return null;
                AssertFits(Root<DayEndPanel>());
                yield return Click(Root<DayEndPanel>().Q<Button>("shop"), Root<DayEndPanel>());
                AssertFits(Root<ShopPanel>());
                yield return Click(Root<ShopPanel>().Q<Button>("hire-Clerk"), Root<ShopPanel>());
                yield return Click(Root<ShopPanel>().Q<Button>("hire-Cleaner"), Root<ShopPanel>());
                AssertFits(Root<ShopPanel>());
                yield return Click(Root<ShopPanel>().Q<Button>("back"), Root<ShopPanel>());
                CinemaGame.Instance.SetPaused(true); yield return null;
                AssertFits(Root<PausePanel>());
                CinemaGame.Instance.SetPaused(false);
            }
        }
        private static void AssertFits(VisualElement root)
        {
            Rect bounds = root.panel.visualTree.worldBound;
            foreach (var text in root.Query<TextElement>().ToList())
            {
                bool visible = true;
                for (VisualElement p = text; p != null; p = p.parent)
                    if (p.resolvedStyle.display == DisplayStyle.None || p.resolvedStyle.visibility == Visibility.Hidden) visible = false;
                if (!visible || string.IsNullOrEmpty(text.text)) continue;
                Assert.IsFalse(text.isElided, text.name + " is elided");
                var r = text.worldBound;
                Assert.GreaterOrEqual(r.xMin, bounds.xMin - 1, text.name);
                Assert.GreaterOrEqual(r.yMin, bounds.yMin - 1, text.name);
                Assert.LessOrEqual(r.xMax, bounds.xMax + 1, text.name);
                Assert.LessOrEqual(r.yMax, bounds.yMax + 1, text.name);
                bool wraps = text.resolvedStyle.whiteSpace == WhiteSpace.Normal;
                Vector2 measured = text.MeasureTextSize(text.text, wraps ? text.contentRect.width : 0,
                    wraps ? VisualElement.MeasureMode.AtMost : VisualElement.MeasureMode.Undefined,
                    0, VisualElement.MeasureMode.Undefined);
                Assert.LessOrEqual(measured.y, text.contentRect.height + 2, text.name + " clipped vertically");
                Assert.LessOrEqual(measured.x, text.contentRect.width + 2, text.name + " clipped horizontally");
            }
        }
    }
}
