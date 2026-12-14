using UnityEngine;

namespace Cinema.Game
{
    public class FilmScreen : MonoBehaviour
    {
        [SerializeField] private Renderer surface;
        private Material material;
        private bool playing;
        private bool broken;
        private void Awake() { material = surface.material; Refresh(); }
        public void Show(bool playing) { this.playing = playing; Refresh(); }
        public void SetBroken(bool broken) { this.broken = broken; Refresh(); }
        private void Refresh()
        {
            Color color = broken ? Color.black : playing ? new Color(.85f, .92f, 1f) : new Color(.12f, .12f, .14f);
            material.SetColor("_BaseColor", color);
            material.SetColor("_EmissionColor", color);
        }
        private void OnDestroy() { if (material != null) Destroy(material); }
    }
}
