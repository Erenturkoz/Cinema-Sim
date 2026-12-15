namespace Cinema.Editor
{
    /// <summary>All measurements of the greybox cinema in meters. 1 unit = 1 m. x east, z north, y up.</summary>
    internal static class GreyboxLayout
    {
        public const float FoyerWidth = 32f;
        public const float FoyerDepth = 16f;
        public const float WallHeight = 4.5f;
        public const float WallThickness = 0.3f;
        public const float WallBottom = -1.5f;

        public const float EntranceX = 13f;
        public const float EntranceWidth = 3f;
        public const float DoorWidth = 1.2f;
        public const float DoorHeight = 2.2f;
        public const float DepotDoorX = 3.5f;
        public const float ProjectionDoorX = 11.5f;
        public const float HallDoorX = 30f;

        public const float DepotRight = 7f;
        public const float DepotTop = 24f;
        public const float ProjectionRight = 16f;
        public const float ProjectionTop = 26f;

        public const float HallLeft = 16f;
        public const float HallRight = 32f;
        public const float HallDepth = 20f;
        public const float HallTop = FoyerDepth + HallDepth;
        public const float LandingDepth = 3f;
        public const int Rows = 4;
        public const int Columns = 6;
        public const float RowDepth = 2f;
        public const float RowStep = 0.25f;
        public const float SeatInset = .5f;
        public const float PitSeatInset = .75f;
        public const float SeatedEyeHeight = 1.2f;
        public const float ExtraFoyerZ = 9.4f;
        public const float EntranceSignY = 2.8f;
        public const float FacadeZ = -WallThickness / 2;
        public const float InnerPosterOffset = 2.8f;
        public const float OuterPosterOffset = 4.5f;
        public const float SurveyFov = 55;
        public static readonly UnityEngine.Vector3 HallSurveyEye = new UnityEngine.Vector3(21, 2.8f, 16.7f);
        public static readonly UnityEngine.Vector3 HallSurveyTarget = new UnityEngine.Vector3(24, .3f, 26);
        public static readonly UnityEngine.Vector3 EntranceSurveyEye = new UnityEngine.Vector3(EntranceX, 1.6f, -7);
        public static readonly UnityEngine.Vector3 EntranceSurveyTarget = new UnityEngine.Vector3(EntranceX, 2, 0);
        public static readonly UnityEngine.Vector3 MachineSurveyOffset = new UnityEngine.Vector3(1.2f, 1.6f, -2.3f);
        public static readonly UnityEngine.Vector3 ProjectorSurveyOffset = new UnityEngine.Vector3(-1.5f, 1.6f, -2);
        public const float SeatPitch = 1.1f;
        public static readonly float SeatLaneOffset = new Cinema.Core.GameConfig().CustomerSeatLaneOffset;

        public const float CeilingThickness = 0.2f;
        /// <summary>Looks-only objects (ceiling, carpet, posters) live here so the NavMesh bake and ray casts skip them.</summary>
        public const int VisualOnlyLayer = 2;

        public const float TicketDeskX = 5f;
        public const float PopcornX = 18f;
        public const float DeskZ = 9f;
        public const float StandZ = 9.85f;
        public const float QueueFirstZ = 8.2f;
        public const float QueueSpacing = 0.9f;

        /// <summary>Row 0 is nearest to the screen. Higher rows are further back and higher up.</summary>
        public static float RowTop(int row) => -RowStep * (Rows - 1 - row);
        public static float RowMinZ(int row) => FoyerDepth + LandingDepth + RowDepth * (Rows - 1 - row);
        public static float PitTop => RowTop(0) - RowStep;
        public static float PitMinZ => RowMinZ(0) + RowDepth;
        public static float SeatX(int column) => (HallLeft + HallRight) * 0.5f + (column - (Columns - 1) * 0.5f) * SeatPitch;
    }
}
