using UnityEngine;

namespace SimplePlanes2Minimap
{
    internal sealed partial class MinimapWindow
    {
        private string FormatSpeed(float metersPerSecond)
        {
            float value = ConvertSpeed(metersPerSecond);
            return string.Format("{0:0} {1}", value, GetSpeedUnitLabel());
        }

        private string FormatSignedSpeed(float metersPerSecond)
        {
            float value = ConvertSpeed(metersPerSecond);
            return string.Format("{0:+0;-0;0} {1}", value, GetSpeedUnitLabel());
        }

        private string FormatAltitude(float meters)
        {
            if (_useImperialUnits.Value)
            {
                return string.Format("{0:0} ft", meters * 3.2808399f);
            }

            return string.Format("{0:0} m", meters);
        }

        private float ConvertSpeed(float metersPerSecond)
        {
            if (_useImperialUnits.Value)
            {
                return _useAlternateSpeedUnit.Value ? metersPerSecond * 2.2369363f : metersPerSecond * 3.2808399f;
            }

            return _useAlternateSpeedUnit.Value ? metersPerSecond * 3.6f : metersPerSecond;
        }

        private string GetSpeedUnitLabel()
        {
            if (_useImperialUnits.Value)
            {
                return _useAlternateSpeedUnit.Value ? "mph" : "ft/s";
            }

            return _useAlternateSpeedUnit.Value ? "km/h" : "m/s";
        }

        private void DrawDataBar(Rect dataRect, MinimapTargetState targetState)
        {
            GUIStyle dataLabelStyle = dataRect.width < 300f ? GetTinyLabelStyle() : GetSmallLabelStyle();
            if (dataRect.width >= 420f)
            {
                DrawWideDataBar(dataRect, targetState, dataLabelStyle);
                return;
            }

            DrawNarrowDataBar(dataRect, targetState, dataLabelStyle);
        }

        private void DrawWideDataBar(Rect dataRect, MinimapTargetState targetState, GUIStyle dataLabelStyle)
        {
            float columnWidth = (dataRect.width - 24f) * 0.5f;

            DrawDataLabel(new Rect(dataRect.x + 8f, dataRect.y + 6f, columnWidth, 18f), FormatLinearSpeedText(targetState), dataLabelStyle);
            DrawDataLabel(new Rect(dataRect.x + 16f + columnWidth, dataRect.y + 6f, columnWidth, 18f), FormatGroundSpeedText(targetState), dataLabelStyle);
            DrawDataLabel(new Rect(dataRect.x + 8f, dataRect.y + 29f, columnWidth, 18f), FormatVerticalSpeedText(targetState), dataLabelStyle);
            DrawDataLabel(new Rect(dataRect.x + 16f + columnWidth, dataRect.y + 29f, columnWidth, 18f), FormatAltitudeText(targetState), dataLabelStyle);
            DrawDataLabel(new Rect(dataRect.x + 8f, dataRect.y + 52f, dataRect.width - 16f, 18f), FormatPositionText(targetState), dataLabelStyle);
            if (_debugMode.Value)
            {
                DrawDataLabel(new Rect(dataRect.x + 8f, dataRect.y + 75f, dataRect.width - 16f, 18f), FormatMapDebugText(), dataLabelStyle);
            }
        }

        private void DrawNarrowDataBar(Rect dataRect, MinimapTargetState targetState, GUIStyle dataLabelStyle)
        {
            float lineHeight = dataRect.height >= 100f ? 18f : 15f;
            Rect lineRect = new Rect(dataRect.x + 8f, dataRect.y + 5f, dataRect.width - 16f, lineHeight);

            DrawDataLabel(lineRect, FormatLinearSpeedText(targetState), dataLabelStyle);
            lineRect.y += lineHeight;
            DrawDataLabel(lineRect, FormatGroundSpeedText(targetState), dataLabelStyle);
            lineRect.y += lineHeight;
            DrawDataLabel(lineRect, FormatVerticalSpeedText(targetState), dataLabelStyle);
            lineRect.y += lineHeight;
            DrawDataLabel(lineRect, FormatAltitudeText(targetState), dataLabelStyle);
            lineRect.y += lineHeight;
            DrawDataLabel(lineRect, FormatPositionText(targetState), dataLabelStyle);
            if (_debugMode.Value)
            {
                lineRect.y += lineHeight;
                DrawDataLabel(lineRect, FormatMapDebugText(), dataLabelStyle);
            }
        }

        private void DrawDataLabel(Rect labelRect, string text, GUIStyle labelStyle)
        {
            GUI.Label(labelRect, text, labelStyle);
        }

        private string FormatLinearSpeedText(MinimapTargetState targetState)
        {
            string speedText = targetState.HasLinearSpeed ? FormatSpeed(targetState.LinearSpeedMetersPerSecond) : "--";
            return FormatDataValue(Translate("Linear speed", "线速度"), speedText);
        }

        private string FormatGroundSpeedText(MinimapTargetState targetState)
        {
            string speedText = targetState.HasGroundSpeed ? FormatSpeed(targetState.GroundSpeedMetersPerSecond) : "--";
            return FormatDataValue(Translate("Ground speed", "地速"), speedText);
        }

        private string FormatVerticalSpeedText(MinimapTargetState targetState)
        {
            string speedText = targetState.HasVerticalSpeed ? FormatSignedSpeed(targetState.VerticalSpeedMetersPerSecond) : "--";
            return FormatDataValue(Translate("Vertical speed", "垂直速度"), speedText);
        }

        private string FormatAltitudeText(MinimapTargetState targetState)
        {
            string altitudeText = targetState.HasAltitude ? FormatAltitude(targetState.AltitudeMeters) : "--";
            return FormatDataValue(Translate("Altitude", "海拔"), altitudeText);
        }

        private static string FormatDataValue(string label, string value)
        {
            return label + ": " + value;
        }

        private string FormatPositionText(MinimapTargetState targetState)
        {
            Vector3 position = targetState.HasDisplayPosition
                ? targetState.DisplayPosition
                : targetState.FocusPosition;

            return string.Format(
                "{0}  X:{1:0} Y:{2:0} Z:{3:0}",
                targetState.SourceName,
                position.x,
                position.y,
                position.z);
        }

        private string FormatMapDebugText()
        {
            return string.Format(
                "{0}: {1}  {2}: {3}",
                Translate("Map refreshes", "底图刷新"),
                _terrainMapRenderCount,
                Translate("Texture", "纹理"),
                _terrainMapTextureSizeValue > 0 ? _terrainMapTextureSizeValue.ToString() : "--");
        }
    }
}
