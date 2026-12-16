using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace VRCore.UI
{
    // Soft neon glow: a generated falloff texture, 9-sliced, tinted and pulsed at runtime.
    public sealed class LoginGlow
    {
        private struct Preset
        {
            public string ClassName;
            public int Margin;
            public int Radius;
            public Color Tint;
            public float BaseAlpha;
        }

        private struct Item
        {
            public VisualElement Element;
            public Color Tint;
            public float BaseAlpha;
        }

        private static readonly Preset[] Presets =
        {
            new Preset { ClassName = "neon-glow--frame",  Margin = 40, Radius = 24, Tint = new Color(0.13f, 0.83f, 0.93f), BaseAlpha = 0.42f },
            new Preset { ClassName = "neon-glow--field",  Margin = 16, Radius = 14, Tint = new Color(0.13f, 0.83f, 0.93f), BaseAlpha = 0.3f },
            new Preset { ClassName = "neon-glow--button", Margin = 18, Radius = 14, Tint = new Color(1f, 0.69f, 0.13f),   BaseAlpha = 0.4f },
        };

        private static readonly Dictionary<string, Texture2D> s_textures = new Dictionary<string, Texture2D>();

        private readonly List<Item> m_items = new List<Item>();

        public void Apply(VisualElement root)
        {
            m_items.Clear();

            foreach (var preset in Presets)
            {
                Texture2D tex = GetTexture(preset);
                int slice = preset.Margin + preset.Radius;

                root.Query<VisualElement>(className: preset.ClassName).ForEach(e =>
                {
                    e.pickingMode = PickingMode.Ignore;
                    e.style.backgroundImage = Background.FromTexture2D(tex);
                    e.style.unitySliceLeft = slice;
                    e.style.unitySliceRight = slice;
                    e.style.unitySliceTop = slice;
                    e.style.unitySliceBottom = slice;
                    e.style.unityBackgroundImageTintColor = new Color(preset.Tint.r, preset.Tint.g, preset.Tint.b, preset.BaseAlpha);
                    m_items.Add(new Item { Element = e, Tint = preset.Tint, BaseAlpha = preset.BaseAlpha });
                });
            }
        }

        public void Pulse(float time)
        {
            float k = 0.72f + 0.28f * Mathf.Sin(time * 2.2f);
            for (int i = 0; i < m_items.Count; i++)
            {
                Item it = m_items[i];
                it.Element.style.unityBackgroundImageTintColor =
                    new Color(it.Tint.r, it.Tint.g, it.Tint.b, Mathf.Clamp01(it.BaseAlpha * k));
            }
        }

        private static Texture2D GetTexture(Preset p)
        {
            if (s_textures.TryGetValue(p.ClassName, out var cached) && cached != null)
                return cached;

            int slice = p.Margin + p.Radius;
            int size = slice * 2 + 8;
            float sigma = p.Margin * 0.45f;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };

            float half = size * 0.5f;
            float boxHalf = half - p.Margin;
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(x + 0.5f - half);
                    float py = Mathf.Abs(y + 0.5f - half);
                    float qx = px - (boxHalf - p.Radius);
                    float qy = py - (boxHalf - p.Radius);
                    float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
                    float d = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - p.Radius;

                    float a = d > 0f
                        ? Mathf.Exp(-(d * d) / (sigma * sigma))
                        : 0.3f * Mathf.Exp(-(d * d) / (sigma * 0.5f * sigma * 0.5f));

                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            s_textures[p.ClassName] = tex;
            return tex;
        }
    }
}
