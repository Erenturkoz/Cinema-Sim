using UnityEngine;
using UnityEngine.UIElements;

namespace Cinema.Game
{
    /// <summary>Icons drawn as vector shapes, so no emoji or font symbols are needed.</summary>
    internal static class UiDraw
    {
        private static readonly Color Gold = new Color32(231, 176, 74, 255);
        private static readonly Color Cream = new Color32(243, 230, 200, 255);
        private static readonly Color Faint = new Color(243 / 255f, 230 / 255f, 200 / 255f, .2f);

        /// <summary>A mouse seen from above with the left button lit: the "hold left click" key cap.</summary>
        public static void MouseIcon(MeshGenerationContext mgc, Rect rect)
        {
            Painter2D p = mgc.painter2D;
            float w = 26f, h = 38f, r = 12f;
            float x = (rect.width - w) * .5f, y = (rect.height - h) * .5f;
            Vector2 mid = new Vector2(x + w * .5f, y);
            float split = y + h * .42f;

            p.fillColor = Gold;
            p.BeginPath();
            p.MoveTo(new Vector2(x + 1.5f, split));
            p.LineTo(new Vector2(x + 1.5f, y + r));
            p.ArcTo(new Vector2(x + 1.5f, y + 1.5f), new Vector2(x + 1.5f + r, y + 1.5f), r - 1.5f);
            p.LineTo(new Vector2(mid.x - 1f, y + 1.5f));
            p.LineTo(new Vector2(mid.x - 1f, split));
            p.ClosePath();
            p.Fill();

            p.strokeColor = Cream;
            p.lineWidth = 3f;
            p.BeginPath();
            p.MoveTo(new Vector2(x, y + r));
            p.ArcTo(new Vector2(x, y), new Vector2(x + r, y), r);
            p.LineTo(new Vector2(x + w - r, y));
            p.ArcTo(new Vector2(x + w, y), new Vector2(x + w, y + r), r);
            p.LineTo(new Vector2(x + w, y + h - r));
            p.ArcTo(new Vector2(x + w, y + h), new Vector2(x + w - r, y + h), r);
            p.LineTo(new Vector2(x + r, y + h));
            p.ArcTo(new Vector2(x, y + h), new Vector2(x, y + h - r), r);
            p.ClosePath();
            p.Stroke();

            p.lineWidth = 2.5f;
            p.BeginPath();
            p.MoveTo(new Vector2(x, split));
            p.LineTo(new Vector2(x + w, split));
            p.MoveTo(mid);
            p.LineTo(new Vector2(mid.x, split));
            p.Stroke();
        }

        /// <summary>Five stars, the first <paramref name="filled"/> of them gold.</summary>
        public static void Stars(MeshGenerationContext mgc, Rect rect, int filled)
        {
            Painter2D p = mgc.painter2D;
            float size = Mathf.Min(rect.height, rect.width / 5f);
            float outer = size * .48f, inner = outer * .45f;
            for (int i = 0; i < 5; i++)
            {
                Vector2 center = new Vector2(size * (i + .5f), rect.height * .5f);
                p.fillColor = i < filled ? Gold : Faint;
                p.BeginPath();
                for (int v = 0; v < 10; v++)
                {
                    float radius = v % 2 == 0 ? outer : inner;
                    float angle = Mathf.PI * (-.5f + v / 5f);
                    var point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                    if (v == 0) p.MoveTo(point); else p.LineTo(point);
                }
                p.ClosePath();
                p.Fill();
            }
        }
    }
}
