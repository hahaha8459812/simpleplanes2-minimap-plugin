using UnityEngine;

namespace SimplePlanes2Minimap
{
    internal sealed partial class MinimapWindow
    {
        private void DrawPanelBackground(Rect windowRect)
        {
            DrawRect(new Rect(0f, 0f, windowRect.width, windowRect.height), BorderColor);
            DrawRect(new Rect(4f, 4f, windowRect.width - 8f, windowRect.height - 8f), PanelDarkColor);
        }

        private void DrawLine(Vector2 start, Vector2 end, float width, Color color)
        {
            if (Mathf.Abs(end.x - start.x) <= 0.01f)
            {
                float yMin = Mathf.Min(start.y, end.y);
                float yMax = Mathf.Max(start.y, end.y);
                DrawRect(new Rect(start.x - width * 0.5f, yMin, width, yMax - yMin), color);
                return;
            }

            if (Mathf.Abs(end.y - start.y) <= 0.01f)
            {
                float xMin = Mathf.Min(start.x, end.x);
                float xMax = Mathf.Max(start.x, end.x);
                DrawRect(new Rect(xMin, start.y - width * 0.5f, xMax - xMin, width), color);
                return;
            }

            Matrix4x4 previousMatrix = GUI.matrix;
            float angle = Mathf.Atan2(end.y - start.y, end.x - start.x) * Mathf.Rad2Deg;
            float length = Vector2.Distance(start, end);

            GUIUtility.RotateAroundPivot(angle, start);
            DrawRect(new Rect(start.x, start.y - width * 0.5f, length, width), color);
            GUI.matrix = previousMatrix;
        }

        private void DrawClippedLine(Rect clipRect, Vector2 start, Vector2 end, float width, Color color)
        {
            Vector2 clippedStart;
            Vector2 clippedEnd;
            if (!MapLineClipper.TryClipLineToRect(clipRect, start, end, out clippedStart, out clippedEnd))
            {
                return;
            }

            DrawLine(clippedStart, clippedEnd, width, color);
        }

        private void DrawRect(Rect rect, Color color)
        {
            Color previousColor = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, GetPixelTexture());
            GUI.color = previousColor;
        }

        private void DrawFilledCircle(Vector2 center, float radius, Color color)
        {
            int roundedRadius = Mathf.CeilToInt(radius);
            for (int y = -roundedRadius; y <= roundedRadius; y++)
            {
                float halfWidth = Mathf.Sqrt(Mathf.Max(0f, radius * radius - y * y));
                DrawRect(
                    new Rect(center.x - halfWidth, center.y + y, halfWidth * 2f, 1f),
                    color);
            }
        }

        private Texture2D GetPixelTexture()
        {
            if (_pixelTexture == null)
            {
                _pixelTexture = new Texture2D(1, 1);
                _pixelTexture.SetPixel(0, 0, Color.white);
                _pixelTexture.Apply();
            }

            return _pixelTexture;
        }

        private Texture2D GetCollapsedButtonTexture()
        {
            if (_buttonTexture == null)
            {
                _buttonTexture = CreateRoundedTexture(
                    96,
                    12,
                    ColorFromHex(0x28, 0x59, 0x9e, 0.98f),
                    ColorFromHex(0x20, 0x49, 0x83, 1f));
            }

            return _buttonTexture;
        }

        private Texture2D GetCollapsedButtonActiveTexture()
        {
            if (_buttonActiveTexture == null)
            {
                _buttonActiveTexture = CreateRoundedTexture(
                    96,
                    12,
                    ColorFromHex(0x32, 0x6f, 0xc6, 0.98f),
                    ColorFromHex(0x28, 0x5c, 0xa5, 1f));
            }

            return _buttonActiveTexture;
        }

        private static Texture2D CreateRoundedTexture(int size, int radius, Color fill, Color border)
        {
            Texture2D texture = new Texture2D(size, size);
            float centerMax = size - radius - 1;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cornerX = Mathf.Clamp(x, radius, centerMax);
                    float cornerY = Mathf.Clamp(y, radius, centerMax);
                    float distance = Vector2.Distance(new Vector2(x, y), new Vector2(cornerX, cornerY));

                    if (distance > radius)
                    {
                        texture.SetPixel(x, y, Color.clear);
                    }
                    else if (x < 4 || y < 4 || x >= size - 4 || y >= size - 4 || distance > radius - 4)
                    {
                        texture.SetPixel(x, y, border);
                    }
                    else
                    {
                        texture.SetPixel(x, y, fill);
                    }
                }
            }

            texture.Apply();
            return texture;
        }

        private GUIStyle GetWindowStyle()
        {
            if (_windowStyle == null)
            {
                _windowStyle = new GUIStyle();
                _windowStyle.padding = new RectOffset(0, 0, 0, 0);
            }

            return _windowStyle;
        }

        private GUIStyle GetTitleStyle()
        {
            if (_titleStyle == null)
            {
                _titleStyle = new GUIStyle(GUI.skin.label);
                _titleStyle.normal.textColor = Color.white;
                _titleStyle.alignment = TextAnchor.MiddleCenter;
                _titleStyle.fontStyle = FontStyle.Bold;
                _titleStyle.fontSize = 18;
            }

            return _titleStyle;
        }

        private GUIStyle GetCollapsedButtonTopStyle()
        {
            if (_collapsedButtonTopStyle == null)
            {
                _collapsedButtonTopStyle = new GUIStyle(GUI.skin.label);
                _collapsedButtonTopStyle.alignment = TextAnchor.MiddleCenter;
                _collapsedButtonTopStyle.normal.textColor = Color.white;
                _collapsedButtonTopStyle.fontStyle = FontStyle.Bold;
            }

            _collapsedButtonTopStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(ButtonSize * 0.28f), 10, 26);
            return _collapsedButtonTopStyle;
        }

        private GUIStyle GetCollapsedButtonBottomStyle()
        {
            if (_collapsedButtonBottomStyle == null)
            {
                _collapsedButtonBottomStyle = new GUIStyle(GUI.skin.label);
                _collapsedButtonBottomStyle.alignment = TextAnchor.MiddleCenter;
                _collapsedButtonBottomStyle.normal.textColor = new Color(0.86f, 0.94f, 1f, 1f);
                _collapsedButtonBottomStyle.fontStyle = FontStyle.Bold;
            }

            _collapsedButtonBottomStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(ButtonSize * 0.18f), 8, 18);
            return _collapsedButtonBottomStyle;
        }

        private GUIStyle GetLabelStyle()
        {
            if (_labelStyle == null)
            {
                _labelStyle = new GUIStyle(GUI.skin.label);
                _labelStyle.normal.textColor = Color.white;
                _labelStyle.alignment = TextAnchor.MiddleLeft;
            }

            return _labelStyle;
        }

        private GUIStyle GetSmallLabelStyle()
        {
            if (_smallLabelStyle == null)
            {
                _smallLabelStyle = new GUIStyle(GUI.skin.label);
                _smallLabelStyle.normal.textColor = new Color(0.86f, 0.94f, 0.96f, 1f);
                _smallLabelStyle.fontSize = 11;
                _smallLabelStyle.clipping = TextClipping.Clip;
            }

            return _smallLabelStyle;
        }

        private GUIStyle GetTinyLabelStyle()
        {
            if (_tinyLabelStyle == null)
            {
                _tinyLabelStyle = new GUIStyle(GUI.skin.label);
                _tinyLabelStyle.normal.textColor = new Color(0.86f, 0.94f, 0.96f, 1f);
                _tinyLabelStyle.fontSize = 9;
                _tinyLabelStyle.clipping = TextClipping.Clip;
            }

            return _tinyLabelStyle;
        }

        private GUIStyle GetCenterLabelStyle()
        {
            if (_centerLabelStyle == null)
            {
                _centerLabelStyle = new GUIStyle(GUI.skin.label);
                _centerLabelStyle.normal.textColor = new Color(0.86f, 0.94f, 0.96f, 1f);
                _centerLabelStyle.alignment = TextAnchor.MiddleCenter;
                _centerLabelStyle.fontStyle = FontStyle.Bold;
            }

            return _centerLabelStyle;
        }

        private GUIStyle GetButtonStyle()
        {
            if (_buttonStyle == null)
            {
                _buttonStyle = new GUIStyle(GUI.skin.button);
                _buttonStyle.alignment = TextAnchor.MiddleCenter;
                _buttonStyle.fontStyle = FontStyle.Bold;
            }

            return _buttonStyle;
        }

        private GUIStyle GetToolbarButtonStyle()
        {
            if (_toolbarButtonStyle == null)
            {
                _toolbarButtonStyle = new GUIStyle(GUI.skin.button);
                _toolbarButtonStyle.alignment = TextAnchor.MiddleCenter;
                _toolbarButtonStyle.fontSize = 11;
                _toolbarButtonStyle.fontStyle = FontStyle.Bold;
            }

            return _toolbarButtonStyle;
        }

        private GUIStyle GetToggleStyle()
        {
            if (_toggleStyle == null)
            {
                _toggleStyle = new GUIStyle(GUI.skin.toggle);
                _toggleStyle.normal.textColor = Color.white;
                _toggleStyle.onNormal.textColor = Color.white;
            }

            return _toggleStyle;
        }
    }
}
