using System.Linq;
using UnityEngine;
namespace Cinema.Game
{
    /// <summary>Small cheap hall-plan lamps, reusing a single property block and updating only when sales change.</summary>
    public sealed class TicketMonitor : MonoBehaviour
    {
        private Seat[] seats;
        private Renderer[] lamps;
        private SeatMap map;
        private SceneLayout layout;
        [SerializeField] private Material lampMaterial; // an asset, so the build contains its shader
        private MaterialPropertyBlock block;
        private int lastRevision = -1;
        private void Start()
        {
            layout = FindFirstObjectByType<SceneLayout>();
            if (layout == null) return;
            map = layout.GetComponent<SeatMap>();
            layout.SeatsChanged += Rebuild;
            Rebuild();
        }
        private void OnDestroy()
        {
            if (layout != null) layout.SeatsChanged -= Rebuild;
        }
        private void Rebuild()
        {
            if (lamps != null)
                foreach (var lamp in lamps)
                {
                    lamp.gameObject.SetActive(false);
                    Destroy(lamp.gameObject);
                }
            PreparePlan(layout.ActiveSeats, map.IsSold);
        }
        public void PreparePlan(Seat[] plan, System.Func<Seat, bool> sold)
        {
            seats = plan;
            int rows = seats.Max(s => s.Row) + 1, columns = seats.Max(s => s.Column) + 1;
            lamps = new Renderer[seats.Length]; block = new MaterialPropertyBlock();
            for (int i = 0; i < seats.Length; i++)
            {
                var lamp = GameObject.CreatePrimitive(PrimitiveType.Cube); lamp.name = seats[i].Name;
                if (Application.isPlaying) Destroy(lamp.GetComponent<Collider>()); else DestroyImmediate(lamp.GetComponent<Collider>()); lamp.layer = LayerMask.NameToLayer("Ignore Raycast");
                lamp.transform.SetParent(transform, false);
                // Looking at the staff face mirrors world X: seat 1 stays at the plan's left.
                lamp.transform.localPosition = new Vector3(.20f - (seats[i].Column + .5f) * .40f / columns,
                    .11f - (seats[i].Row + .5f) * .22f / rows, .036f);
                lamp.transform.localScale = new Vector3(.32f / columns, .15f / rows, .004f);
                lamps[i] = lamp.GetComponent<Renderer>(); lamps[i].sharedMaterial = lampMaterial;
                SetLamp(i, sold(seats[i]));
            }
        }
        private void Update()
        {
            if (map == null || lamps == null || lastRevision == map.Sales.Revision) return;
            lastRevision = map.Sales.Revision;
            for (int i = 0; i < seats.Length; i++) SetLamp(i, map.IsSold(seats[i]));
        }
        private void SetLamp(int i, bool sold)
        {
            block.SetColor("_BaseColor", sold ? new Color(.9f, .45f, .12f) : new Color(.1f, .32f, .25f));
            lamps[i].SetPropertyBlock(block);
        }
    }
}
