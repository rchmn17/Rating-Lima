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
        public static readonly Color ArmyGreen = new Color(0.13f, 0.25f, 0.11f, 1f);
        static GUIStyle label, button;
        static AudioSource clickSrc;
        static AudioClip clickClip;

        public static void SetClick(AudioSource src, AudioClip clip)
        {
            clickSrc = src;
            clickClip = clip;
        }

        public static void PlayClick()
        {
            if (clickSrc != null && clickClip != null)
                clickSrc.PlayOneShot(clickClip, GameSession.sfxVolume);
        }

        public static void Begin()
        {
            float s = Screen.height / H;
            W = Screen.width / s;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, wordWrap = true, richText = true };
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

        public static void Text(Rect r, string s, int size = 24, TextAnchor anchor = TextAnchor.MiddleLeft, Color? col = null, Font font = null, bool shadow = true)
        {
            var prevFont = label.font;
            if (font != null) label.font = font;
            label.fontSize = size;
            label.alignment = anchor;
            if (shadow)
            {
                string plain = s.IndexOf('<') >= 0 ? System.Text.RegularExpressions.Regex.Replace(s, "<.*?>", string.Empty) : s;
                label.normal.textColor = new Color(0, 0, 0, 0.8f);
                GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), plain, label);
            }
            label.normal.textColor = col ?? Color.white;
            GUI.Label(r, s, label);
            label.font = prevFont;
        }

        public static bool SpriteButton(Rect r, Sprite btnSprite, string s, int size = 22, Color? textCol = null, Font font = null)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            if (btnSprite != null)
            {
                Sprite(r, btnSprite, hover ? new Color(1.08f, 1.08f, 1.08f, 1f) : Color.white);
                Text(r, s, size, TextAnchor.MiddleCenter, textCol ?? ArmyGreen, font, false);
                bool clicked = GUI.Button(r, GUIContent.none, GUIStyle.none);
                if (clicked) PlayClick();
                return clicked;
            }
            return Button(r, s, size);
        }

        public static float VolumeSlider(Rect barRect, Sprite barSprite, Sprite wheelSprite, float value)
        {
            value = Mathf.Clamp01(value);
            if (barSprite != null)
            {
                Sprite(barRect, barSprite);
                float pad = barRect.height * 0.22f;
                Fill(new Rect(barRect.x + pad, barRect.y + pad, (barRect.width - pad * 2f) * value, barRect.height - pad * 2f), ArmyGreen);
            }
            else
            {
                Fill(barRect, new Color(0.2f, 0.2f, 0.2f, 0.9f));
                Fill(new Rect(barRect.x, barRect.y, barRect.width * value, barRect.height), ArmyGreen);
            }

            float wh = barRect.height * 1.45f;
            float wx = barRect.x + value * barRect.width - wh * 0.5f;
            float wy = barRect.y + (barRect.height - wh) * 0.5f;
            Rect wheelRect = new Rect(wx, wy, wh, wh);
            if (wheelSprite != null) Sprite(wheelRect, wheelSprite);
            else Fill(wheelRect, Color.white);

            Rect hit = new Rect(barRect.x - wh * 0.5f, barRect.y - wh * 0.3f, barRect.width + wh, barRect.height + wh * 0.6f);
            var ev = Event.current;
            if ((ev.type == EventType.MouseDown || ev.type == EventType.MouseDrag) && ev.button == 0 && hit.Contains(ev.mousePosition))
            {
                if (ev.type == EventType.MouseDown) PlayClick();
                value = Mathf.Clamp01((ev.mousePosition.x - barRect.x) / barRect.width);
                ev.Use();
            }
            return value;
        }

        public static bool Button(Rect r, string s, int size = 26)
        {
            button.fontSize = size;
            bool clicked = GUI.Button(r, s, button);
            if (clicked) PlayClick();
            return clicked;
        }

        public static string Stars(int n, int max)
        {
            n = Mathf.Clamp(n, 0, max);
            return new string('*', n) + new string('-', max - n);
        }
    }
}
