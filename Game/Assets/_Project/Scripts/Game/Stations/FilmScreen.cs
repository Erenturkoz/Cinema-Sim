using UnityEngine;

namespace Cinema.Game
{
    /// <summary>Original shape films drawn into one reusable texture, at most 15 Hz.</summary>
    public class FilmScreen : MonoBehaviour
    {
        private const int Width = 192, Height = 96;
        [SerializeField] private Renderer surface;
        private readonly Color32[] pixels = new Color32[Width * Height];
        private Material material;
        private Texture2D texture;
        private Light glow;
        private bool playing, broken;
        private float nextFrame;
        public int FilmIndex { get; private set; }

        private void Awake()
        {
            material = surface.material;
            material.EnableKeyword("_EMISSION");
            texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            material.SetTexture("_BaseMap", texture);
            material.SetTexture("_EmissionMap", texture);
            var lamp = new GameObject("ScreenGlow");
            lamp.transform.SetParent(transform, false);
            lamp.transform.position = surface.bounds.center - transform.forward * CinemaGame.Instance.Config.FilmLightAudienceOffset;
            glow = lamp.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.shadows = LightShadows.None;
            glow.range = CinemaGame.Instance.Config.FilmLightRange;
            Refresh();
        }
        public void Show(bool value)
        {
            playing = value;
            if (value) FilmIndex = CinemaGame.Instance.Flow.Session % 3;
            Refresh();
        }
        public void SetBroken(bool value) { broken = value; Refresh(); }
        private void Update()
        {
            var game = CinemaGame.Instance;
            if (!playing || broken || game.Paused || Time.time < nextFrame) return;
            Refresh();
        }
        private void Refresh()
        {
            var game = CinemaGame.Instance;
            nextFrame = Time.time + 1f / Mathf.Clamp(game.Config.FilmTextureFps, 1, 15);
            Color tint = broken ? Color.black : playing ? Color.white : new Color(.12f, .12f, .14f);
            material.SetColor("_BaseColor", tint);
            material.SetColor("_EmissionColor", tint);
            glow.enabled = !broken;
            glow.intensity = game.Config.FilmLightIntensity * (playing ? 1 : .15f);
            float t = game.Flow.Elapsed;
            glow.color = Color.Lerp(new Color(.3f, .5f, 1), new Color(1, .35f, .45f), .5f + .5f * Mathf.Sin(t * game.Config.FilmLightColorSpeed + FilmIndex));
            Clear(broken ? Color.black : playing ? new Color(.025f, .035f, .09f) : Color.white);
            if (playing && !broken)
            {
                switch (FilmIndex)
                {
                    case 0: Space(t); break;
                    case 1: Love(t); break;
                    case 2: Monster(t); break;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
        }
        private void Clear(Color32 color)
        {
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
        }
        private void Rect(int x, int y, int width, int height, Color32 color)
        {
            for (int yy = Mathf.Max(0, y); yy < Mathf.Min(Height, y + height); yy++)
                for (int xx = Mathf.Max(0, x); xx < Mathf.Min(Width, x + width); xx++) pixels[yy * Width + xx] = color;
        }
        private void Disc(int x, int y, int rx, int ry, Color32 color)
        {
            for (int yy = Mathf.Max(0, y - ry); yy <= Mathf.Min(Height - 1, y + ry); yy++)
                for (int xx = Mathf.Max(0, x - rx); xx <= Mathf.Min(Width - 1, x + rx); xx++)
                    if ((xx - x) * (xx - x) * ry * ry + (yy - y) * (yy - y) * rx * rx <= rx * rx * ry * ry)
                        pixels[yy * Width + xx] = color;
        }
        private void Space(float t)
        {
            for (int i = 0; i < 45; i++)
            {
                float a = i * 2.39996f;
                float r = Mathf.Repeat(i * .073f + t * .17f, 1);
                int x = 96 + (int)(Mathf.Cos(a) * r * r * 112);
                int y = 48 + (int)(Mathf.Sin(a) * r * r * 58);
                Rect(x, y, r > .7f ? 3 : 1, 1, new Color(.7f, .85f, 1));
            }
            int bob = (int)(Mathf.Sin(t * 1.7f) * 9);
            Disc(92, 46 + bob, 17, 7, new Color(.85f, .9f, .95f));
            Disc(97, 47 + bob, 4, 4, new Color(.2f, .7f, .95f));
            Rect(80, 36 + bob, 7, 20, new Color(.9f, .3f, .25f));
            Disc(73, 46 + bob, 5 + (int)(Mathf.Sin(t * 13) * 2), 4, new Color(1, .7f, .2f));
        }
        private void Heart(int x, int y)
        {
            Color32 pink = new Color(1, .3f, .55f);
            Disc(x - 3, y + 2, 4, 4, pink);
            Disc(x + 3, y + 2, 4, 4, pink);
            for (int j = 0; j < 7; j++) Rect(x - j, y - 6 + j, j * 2 + 1, 1, pink);
        }
        private void Love(float t)
        {
            Clear(new Color(.18f, .08f, .23f));
            int distance = 13 + (int)((.5f + .5f * Mathf.Cos(t * .5f)) * 45);
            Disc(96 - distance, 33, 12, 16, new Color(.35f, .7f, 1));
            Rect(86 + distance, 18, 22, 29, new Color(1, .65f, .35f));
            for (int i = 0; i < 5; i++) Heart(64 + i * 16, 53 + (int)Mathf.Repeat(t * 9 + i * 8, 35));
        }
        private void Monster(float t)
        {
            Clear(new Color(.12f, .17f, .3f));
            for (int i = 0; i < 13; i++)
            {
                int h = 13 + i * 19 % 25;
                Rect(i * 16, 0, 14, h, new Color(.04f, .07f, .13f));
                for (int y = 5; y < h - 2; y += 7) Rect(i * 16 + 4, y, 3, 3, new Color(.7f, .6f, .3f));
            }
            int x = (int)Mathf.Repeat(t * 15, 240) - 24;
            int bob = (int)(Mathf.Sin(t * 4) * 2);
            Color32 green = new Color(.35f, .8f, .5f);
            Disc(x, 43 + bob, 18, 24, green);
            Disc(x - 19, 39 + (int)(Mathf.Sin(t * 3) * 7), 7, 5, green);
            Disc(x + 19, 47 + (int)(Mathf.Cos(t * 3) * 7), 7, 5, green);
            Rect(x - 12, 10 + (int)(Mathf.Sin(t * 4) * 3), 9, 18, green);
            Rect(x + 3, 10 - (int)(Mathf.Sin(t * 4) * 3), 9, 18, green);
            Disc(x - 7, 53 + bob, 4, 5, Color.white); Disc(x + 7, 53 + bob, 4, 5, Color.white);
            Disc(x - 6, 53 + bob, 2, 3, Color.black); Disc(x + 8, 53 + bob, 2, 3, Color.black);
            Disc(x, 40 + bob, 7, 4, new Color(.08f, .2f, .15f));
            Rect(x - 7, 42 + bob, 14, 4, green);
        }
        private void OnDestroy()
        {
            if (material != null) Destroy(material);
            if (texture != null) Destroy(texture);
        }
    }
}
