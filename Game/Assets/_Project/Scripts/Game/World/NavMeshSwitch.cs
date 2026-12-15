using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Cinema.Game
{
    [RequireComponent(typeof(NavMeshSurface))]
    public sealed class NavMeshSwitch : MonoBehaviour
    {
        public NavMeshData fourRows, fiveRows;

        internal void Apply(bool expanded)
        {
            var surface = GetComponent<NavMeshSurface>();
            var data = expanded ? fiveRows : fourRows;
            if (surface.navMeshData == data) return;
            surface.RemoveData();
            surface.navMeshData = data;
            surface.AddData();
        }
    }
}
