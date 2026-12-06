using UnityEngine;

namespace Rating5
{
    /// <summary>Pembuat kotak placeholder. Jika sprite custom diberikan, dipakai dan diskalakan ke ukuran yang sama.</summary>
    public static class Box
    {
        static Sprite square;
        static Material mat;

        public static Sprite Square
        {
            get
            {
                if (square == null)
                {
                    var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    tex.SetPixel(0, 0, Color.white);
                    tex.Apply();
                    tex.filterMode = FilterMode.Point;
                    square = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
                }
                return square;
            }
        }

        static Material Mat
        {
            get
            {
                if (mat == null)
                {
                    Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                    if (sh == null) sh = Shader.Find("Sprites/Default");
                    if (sh != null) mat = new Material(sh);
                }
                return mat;
            }
        }

        public static SpriteRenderer Make(string name, Color color, Vector2 size, Vector3 pos, int order, Sprite custom = null)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            if (Mat != null) sr.sharedMaterial = Mat;
            sr.sortingOrder = order;
            if (custom != null)
            {
                ApplySprite(sr, custom, size, Color.white);
            }
            else
            {
                sr.sprite = Square;
                sr.color = color;
                go.transform.localScale = new Vector3(size.x, size.y, 1f);
            }
            return sr;
        }

        public static void ApplySprite(SpriteRenderer sr, Sprite custom, Vector2 size, Color color)
        {
            sr.sprite = custom;
            sr.color = color;
            Vector2 b = custom.bounds.size;
            float sx = size.x / b.x, sy = size.y / b.y;
            if (Mathf.Abs(b.x - b.y) > 0.01f && size.x < 4f && size.y < 4f)
            {
                float u = sy;
                sr.transform.localScale = new Vector3(u, u, 1f);
            }
            else
            {
                sr.transform.localScale = new Vector3(sx, sy, 1f);
            }
        }
    }

    /// <summary>Helper UI IMGUI (tanpa aset). Layout virtual tinggi 720.</summary>
    public static class Ui
    {
        public const float H = 720f;
        public static float W;
        static GUIStyle label, button;

        public static void Begin()
        {
            float s = Screen.height / H;
            W = Screen.width / s;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, wordWrap = true };
                button = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };
            }
        }

        public static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        public static void Sprite(Rect r, Sprite s, Color? tint = null)
        {
            if (s == null || s.texture == null) return;
            Rect tr = s.textureRect;
            Rect uv = new Rect(tr.x / s.texture.width, tr.y / s.texture.height, tr.width / s.texture.width, tr.height / s.texture.height);
            var old = GUI.color;
            if (tint.HasValue) GUI.color = tint.Value;
            GUI.DrawTextureWithTexCoords(r, s.texture, uv, true);
            GUI.color = old;
        }

        public static void SpriteFillVertical(Rect r, Sprite s, float fill01)
        {
            fill01 = Mathf.Clamp01(fill01);
            if (fill01 <= 0f || s == null || s.texture == null) return;
            Rect tr = s.textureRect;
            float th = tr.height * fill01;
            Rect drawR = new Rect(r.x, r.y + r.height * (1f - fill01), r.width, r.height * fill01);
            Rect uv = new Rect(tr.x / s.texture.width, tr.y / s.texture.height, tr.width / s.texture.width, th / s.texture.height);
            GUI.DrawTextureWithTexCoords(drawR, s.texture, uv, true);
        }

        public static void SpriteFillHorizontal(Rect r, Sprite s, float fill01)
        {
            fill01 = Mathf.Clamp01(fill01);
            if (fill01 <= 0f || s == null || s.texture == null) return;
            Rect tr = s.textureRect;
            float tw = tr.width * fill01;
            Rect drawR = new Rect(r.x, r.y, r.width * fill01, r.height);
            Rect uv = new Rect(tr.x / s.texture.width, tr.y / s.texture.height, tw / s.texture.width, tr.height / s.texture.height);
            GUI.DrawTextureWithTexCoords(drawR, s.texture, uv, true);
        }

        public static void Text(Rect r, string s, int size = 24, TextAnchor anchor = TextAnchor.MiddleLeft, Color? col = null, Font font = null)
        {
            var prevFont = label.font;
            if (font != null) label.font = font;
            label.fontSize = size;
            label.alignment = anchor;
            label.normal.textColor = new Color(0, 0, 0, 0.8f);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), s, label);
            label.normal.textColor = col ?? Color.white;
            GUI.Label(r, s, label);
            label.font = prevFont;
        }

        public static bool Button(Rect r, string s, int size = 26)
        {
            button.fontSize = size;
            return GUI.Button(r, s, button);
        }

        public static string Stars(int n, int max)
        {
            n = Mathf.Clamp(n, 0, max);
            return new string('*', n) + new string('-', max - n);
        }
    }
}
