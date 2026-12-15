using UnityEngine;

namespace Cinema.Game
{
    /// <summary>Layer names created by GreyboxBuilder. Tools never collide with people.</summary>
    public static class GameLayers
    {
        public const string Tool = "Tool";
        public const string Customer = "Customer";
        public const string Player = "Player";
        public const int PlayerArmsIndex = 11;

        public static int ToolIndex => LayerMask.NameToLayer(Tool);
        public static int CustomerIndex => LayerMask.NameToLayer(Customer);
        public static int PlayerIndex => LayerMask.NameToLayer(Player);

        public static void ApplyCollisionRules()
        {
            int tool = ToolIndex, customer = CustomerIndex, player = PlayerIndex;
            if (tool < 0 || customer < 0 || player < 0) return;
            Physics.IgnoreLayerCollision(tool, customer, true);
            Physics.IgnoreLayerCollision(tool, player, true);
            Physics.IgnoreLayerCollision(tool, tool, true);
        }
    }
}
