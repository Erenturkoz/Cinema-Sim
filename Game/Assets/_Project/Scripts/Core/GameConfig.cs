namespace Cinema.Core
{
    public class GameConfig
    {
        public float BoxOfficeSeconds = 90;
        public float FilmSeconds = 150;
        public float CleanupSeconds = 60;
        public int[] BaseCustomers = { 6, 10, 14 };
        public int Seats = 24;
        public int TicketPrice = 10;
        public int PopcornPrice = 6;
        public int DailyCost = 120;
        public int BucketCost = 1;
        public float CustomerProgressMeters = .5f;
        public float CustomerRepathSeconds = 5;
        public float CustomerWarpSeconds = 10;
        public float SpawnWindowSeconds = 60;
        public float CustomerWalkSpeed = 1.6f;
        public float PopcornShare = .5f;
        public float TicketPrintSeconds = .4f;
        public float PatienceSeconds = 40;
        public float FastTicketSeconds = 15;
        public float FilmLateStep = 10;
        public float FilmLatePenalty = 3;
        public float StartMood = 70;
        public int[] ProblemsPerFilm = { 2, 3, 4 };
        public int MaxActiveProblems = 2;
        public float ProblemGap = 15;
        public float FilmEdge = 15;
        public float NearMeters = 2;
        public float DemandPerStar = .15f;
        public float MoodMinimum = 0;
        public float MoodMaximum = 100;
        public float FastTicketBonus = 10;
        public float GotPopcornBonus = 10;
        public float NoPopcornPenalty = 15;
        public float DirtyHallPenalty = 10;
        public float FastFixBonus = 5;
        public float FastFixSeconds = 15;
        public float NeighbourEjectedPenalty = 10;
        public float SufferPerSecond = .5f;
        public float[] StarThresholds = { 20, 40, 60, 80 };
        public int MinimumStars = 1;
        public int MaximumStars = 5;
        public float NeutralStars = 3;
        public float WarnSuccessProbability = .7f;
        public float PhoneResumeMinSeconds = 10;
        public float PhoneResumeMaxSeconds = 20;
        public double RepairNeedleSpeed = 1.2;
        public float RepairGreenMin = .40f;
        public float RepairGreenMax = .60f;
        public int RepairRequiredHits = 3;
        public float PopcornFillSeconds = 3;
        public float PopcornOverflowFill = 1.25f;
        public float WalkSpeed = 3.5f;
        public float RunSpeed = 5.5f;
        public float EyeHeight = 1.6f;
        public float InteractDistance = 2.2f;
        public float ToolFloorY = -2f;
        public float ToolReachMeters = 1.5f;
        public float Gravity = 20f;
        public float DropDistance = 1f;
        public float MouseSensitivity = 0.1f;
        public float PlayerFloorY = -5f;
    }
}
