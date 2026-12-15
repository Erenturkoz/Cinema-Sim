using System.IO;
using Cinema.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Cinema.Editor
{
    /// <summary>Creates the PanelSettings asset and the HUD, day-end and pause documents in the scene.</summary>
    internal static class GreyboxUi
    {
        public const string Folder = "Assets/_Project/UI";
        public const string PanelSettingsPath = Folder + "/CinemaPanel.asset";

        public static RepairPanel Build()
        {
            PanelSettings settings = CreatePanelSettings();
            // UI Toolkit receives the mouse through an event system; the Input System module wires up its default UI actions.
            var events = new GameObject("EventSystem");
            events.AddComponent<UnityEngine.EventSystems.EventSystem>();
            events.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            var root = new GameObject("UI").transform;
            Document<Hud>(root, "Hud", settings, "Hud.uxml", 0);
            Document<TicketPanel>(root, "TicketSales", settings, "Ticket.uxml", 4);
            Document<DayEndPanel>(root, "DayEnd", settings, "DayEnd.uxml", 10);
            Document<ShopPanel>(root, "Shop", settings, "Shop.uxml", 11);
            Document<PausePanel>(root, "Pause", settings, "Pause.uxml", 20);
            Document<StartPanel>(root, "Start", settings, "Start.uxml", 30);
            return Document<RepairPanel>(root, "Repair", settings, "Repair.uxml", 5);
        }

        public static PanelSettings CreatePanelSettings()
        {
            foreach (string file in new[] { "CinemaTheme.tss", "Cinema.uss", "Hud.uxml", "DayEnd.uxml", "Pause.uxml", "Repair.uxml", "Ticket.uxml", "Shop.uxml", "Start.uxml" })
                AssetDatabase.ImportAsset(Folder + "/" + file, ImportAssetOptions.ForceUpdate);

            var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(settings, PanelSettingsPath);
            }
            settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Folder + "/CinemaTheme.tss");
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            settings.match = 1f;
            settings.sortingOrder = 0;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            return settings;
        }

        private static T Document<T>(Transform parent, string name, PanelSettings settings, string uxml, int order) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = settings;
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Folder + "/" + uxml);
            document.sortingOrder = order;
            return go.AddComponent<T>();
        }
    }
}
