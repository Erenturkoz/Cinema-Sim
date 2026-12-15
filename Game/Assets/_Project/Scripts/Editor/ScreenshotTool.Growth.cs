using Cinema.Core;
using Cinema.Game;
using UnityEngine;

namespace Cinema.Editor
{
    public static partial class ScreenshotTool
    {
        /// <summary>Production UXML and views only; isolated in-memory fixtures never touch SaveStore.</summary>
        private static void CaptureGrowthScreens()
        {
            var config = new GameConfig();
            var settings = GreyboxUi.CreatePanelSettings();
            var camera = DeliveryPlayerCamera();
            var arms = camera.GetComponentInParent<PlayerArms>();
            arms.HiddenForTicket = true;
            string previousLanguage = Loc.Language;
            var saved = Career.FromSave(new SaveData { Day = 4, Cash = 1450, AtDayEnd = true }, config);
            var poor = Career.FromSave(new SaveData { Day = 4, Cash = 120, AtDayEnd = true }, config);
            var rich = Career.FromSave(new SaveData { Day = 4, Cash = 1450, AtDayEnd = true,
                Upgrades = new[] { nameof(Upgrade.FastPopcorn), nameof(Upgrade.Sign) },
                Staff = new[] { nameof(StaffRole.Clerk) } }, config);
            var record = new DayEndRecord { Day = 4, TicketIncome = 420, PopcornIncome = 96,
                Wages = config.ClerkWage, NightCleaning = config.NightCleaningCostPerDirt * 5,
                Expenses = config.DailyCost + config.ClerkWage + config.NightCleaningCostPerDirt * 5,
                Average = 4.3f, CommentKeys = new[] { "comment.Happy.1", "comment.GotPopcorn.1", "comment.None.1" } };
            record.Profit = record.TicketIncome + record.PopcornIncome - record.Expenses;
            Vector3 eye = new Vector3(25, 1.6f, 11), target = new Vector3(16, 1.7f, 8);
            try
            {
                foreach (string language in new[] { Loc.Turkish, Loc.English })
                {
                    Loc.SetLanguage(language);
                    foreach (var size in new[] { ("", 1920, 1080), ("-720p", 1280, 720), ("-ultrawide", 2560, 1080) })
                    {
                        if (language == Loc.English && size.Item1.Length != 0) continue;
                        string suffix = "-" + language + size.Item1;
                        void StartShot(string name, Career career, LoadResult result, bool confirm = false) =>
                            ShootUi(camera, settings, name + suffix, eye, target, "Start.uxml", root =>
                            {
                                var view = new StartView(root, career, result);
                                view.Confirm(confirm); view.SetVisible(true);
                            }, size.Item2, size.Item3);
                        StartShot("d-start-save", saved, LoadResult.Ok);
                        StartShot("d-start-empty", new Career(config), LoadResult.None);
                        StartShot("d-start-confirm", saved, LoadResult.Ok, true);
                        void ShopShot(string name, Career career) =>
                            ShootUi(camera, settings, name + suffix, eye, target, "Shop.uxml", root =>
                            {
                                var view = new ShopView(root, career, config); view.SetVisible(true);
                            }, size.Item2, size.Item3);
                        ShopShot("d-shop-poor", poor);
                        ShopShot("d-shop-rich", rich);
                        ShootUi(camera, settings, "d-dayend" + suffix, eye, target, "DayEnd.uxml", root =>
                        {
                            var view = new DayEndView(root, config);
                            view.Apply(record); view.SetCash(saved.Cash); view.SetVisible(true);
                        }, size.Item2, size.Item3);
                    }
                }
            }
            finally { Loc.SetLanguage(previousLanguage); arms.HiddenForTicket = false; }
        }
    }
}
