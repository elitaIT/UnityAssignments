using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace UnityAssignments
{
    /// <summary>The start room opens the main scene of each practice.</summary>
    public sealed class PracticeRoomMenu : MonoBehaviour
    {
        private static readonly string[] Paths = {
            "Assets/Practices/01-CannonTargets/Scenes/01-CannonTargets.unity",
            "Assets/Practices/02-DroneGateCourse/Scenes/DroneGateCourse.unity",
            "Assets/Practices/03-Plane/Scenes/Kukuruznik.unity",
            "Assets/Practices/04-Kart/KartLab.unity"
        };
        private static readonly string[] Labels = {
            "01     Cannon Targets", "02     Drone Gate Course", "03     Kukuruznik", "04     Kart Lab"
        };
        private GUIStyle kicker, heading, button, hint;
        private bool loading;

        public static string ScenePath(int practice) => Paths[practice];

        public void OpenPractice(int practice)
        {
            if (loading || practice < 0 || practice >= Paths.Length) return;
            var buildIndex = SceneUtility.GetBuildIndexByScenePath(Paths[practice]);
            if (buildIndex < 0) return;
            loading = true;
            SceneManager.LoadSceneAsync(buildIndex, LoadSceneMode.Single);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || loading) return;
            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) OpenPractice(0);
            else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) OpenPractice(1);
            else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) OpenPractice(2);
            else if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) OpenPractice(3);
        }

        private void OnGUI()
        {
            if (kicker == null)
            {
                kicker = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold };
                kicker.normal.textColor = new Color(.38f, .80f, .75f);
                heading = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold };
                heading.normal.textColor = new Color(.96f, .96f, .92f);
                hint = new GUIStyle(GUI.skin.label) { fontSize = 11 };
                hint.normal.textColor = new Color(.64f, .71f, .75f);
                button = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleLeft, fontSize = 13,
                    padding = new RectOffset(11, 8, 0, 0) };
            }
            float scale = Mathf.Clamp(Mathf.Min(Screen.height / 850f, Screen.width / 1200f), .48f, 1.45f);
            var oldMatrix = GUI.matrix;
            var oldColor = GUI.color;
            var oldBackground = GUI.backgroundColor;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float x = 22, y = 22;
            GUI.color = new Color(.032f, .061f, .085f, .94f);
            GUI.DrawTexture(new Rect(x, y, 214, 236), Texture2D.whiteTexture);
            GUI.color = new Color(.32f, .75f, .69f);
            GUI.DrawTexture(new Rect(x, y, 3, 236), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(x + 14, y + 13, 188, 16), "UNITY  /  PHYSICS", kicker);
            GUI.Label(new Rect(x + 13, y + 30, 195, 34), "Practice Lab", heading);
            GUI.backgroundColor = new Color(.36f, .58f, .61f);
            for (var i = 0; i < Labels.Length; i++)
                if (GUI.Button(new Rect(x + 13, y + 74 + i * 32, 188, 27), Labels[i], button))
                    OpenPractice(i);
            GUI.Label(new Rect(x + 14, y + 208, 180, 18), "Keyboard: 1 – 4", hint);
            GUI.matrix = oldMatrix;
            GUI.backgroundColor = oldBackground;
            GUI.color = oldColor;
        }
    }
}

