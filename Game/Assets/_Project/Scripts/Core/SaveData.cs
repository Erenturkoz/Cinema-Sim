using System;

namespace Cinema.Core
{
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        // Deliberately no version initializer: JSON without a version is not a save.
        public int Version;
        public int Day;
        public int Cash;
        public float PreviousAverage;
        public string[] Upgrades = Array.Empty<string>();
        public string[] Staff = Array.Empty<string>();
        public string[] HintsSeen = Array.Empty<string>();
        public bool AtDayEnd;
        public DayEndRecord DayEnd = new DayEndRecord();

        // JsonUtility may bypass initializers or explicitly deserialize null fields.
        public void EnsureCollections()
        {
            Upgrades = Upgrades ?? Array.Empty<string>();
            Staff = Staff ?? Array.Empty<string>();
            HintsSeen = HintsSeen ?? Array.Empty<string>();
            DayEnd = DayEnd ?? new DayEndRecord();
            DayEnd.CommentKeys = DayEnd.CommentKeys ?? Array.Empty<string>();
        }
    }

    [Serializable]
    public class DayEndRecord
    {
        public int Day, TicketIncome, PopcornIncome, Expenses, Profit, Sneakers;
        public float Average;
        public string[] CommentKeys = Array.Empty<string>();
        public int Wages, NightCleaning;
    }
}
