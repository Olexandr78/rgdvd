using UnityEngine;

namespace RGDVD
{
    public sealed class RaceHUD : MonoBehaviour
    {
        [SerializeField] private VehicleController car;
        private GUIStyle speedStyle;
        private GUIStyle smallStyle;
        private GUIStyle titleStyle;

        public void SetCar(VehicleController value) => car = value;

        private void EnsureStyles()
        {
            if (speedStyle != null) return;
            speedStyle = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
            speedStyle.normal.textColor = Color.white;
            smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleRight };
            smallStyle.normal.textColor = new Color(0.75f, 0.88f, 1f);
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
            titleStyle.normal.textColor = new Color(0.1f, 0.85f, 1f);
        }

        private void OnGUI()
        {
            EnsureStyles();
            GUI.color = new Color(0.015f, 0.025f, 0.06f, 0.78f);
            GUI.Box(new Rect(18, 18, 260, 86), GUIContent.none);
            GUI.color = Color.white;
            GUI.Label(new Rect(34, 24, 220, 30), "RGDVD  /  NIGHT RUN", titleStyle);
            if (car == null) return;
            GUI.color = new Color(0.015f, 0.025f, 0.06f, 0.78f);
            GUI.Box(new Rect(Screen.width - 230, Screen.height - 128, 210, 108), GUIContent.none);
            GUI.color = Color.white;
            GUI.Label(new Rect(Screen.width - 215, Screen.height - 119, 180, 52), Mathf.RoundToInt(car.SpeedKmh).ToString("000"), speedStyle);
            GUI.Label(new Rect(Screen.width - 215, Screen.height - 68, 180, 32), "KM/H     GEAR " + car.Gear, smallStyle);
        }
    }
}
