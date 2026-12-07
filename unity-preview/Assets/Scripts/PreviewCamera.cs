using UnityEngine;

namespace WindyIslands.Preview
{
    public sealed class PreviewCamera : MonoBehaviour
    {
        [SerializeField] Vector3 raccoon;
        [SerializeField] Vector3 capybara;
        int view;
        float yaw;
        float zoom = 1f;
        Vector2 previousPointer;

        public void Configure(Vector3 first, Vector3 second)
        {
            raccoon = first;
            capybara = second;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) Select(0);
            if (Input.GetKeyDown(KeyCode.Alpha2)) Select(1);
            if (Input.GetKeyDown(KeyCode.Alpha3)) Select(2);
            if (Input.GetMouseButtonDown(0)) previousPointer = Input.mousePosition;
            if (Input.GetMouseButton(0))
            {
                Vector2 current = Input.mousePosition;
                if (current.y < Screen.height - 90)
                    yaw += (current.x - previousPointer.x) * 0.24f;
                previousPointer = current;
            }
            zoom = Mathf.Clamp(zoom - Input.mouseScrollDelta.y * 0.075f, 0.72f, 1.55f);
            Place(view, yaw, zoom);
        }

        void Select(int index)
        {
            view = index;
            yaw = 0;
            zoom = 1;
            Place(view, yaw, zoom);
        }

        public void Place(int index, float angle, float scale)
        {
            Vector3 target;
            Vector3 offset;
            if (index == 2)
            {
                target = (raccoon + capybara) * 0.5f + Vector3.up * 0.78f;
                offset = new Vector3(2.3f, 1.34f, 3.75f);
            }
            else
            {
                target = (index == 0 ? raccoon : capybara) + Vector3.up * 0.96f;
                offset = new Vector3(index == 0 ? 0.42f : -0.42f, 0.30f, 1.7f);
            }
            transform.position = target + Quaternion.Euler(0, angle, 0) * offset * scale;
            transform.LookAt(target);
        }

        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(14, 14, Mathf.Min(Screen.width - 28, 465), 74), GUI.skin.box);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Енот", GUILayout.Height(44))) Select(0);
            if (GUILayout.Button("Капибара", GUILayout.Height(44))) Select(1);
            if (GUILayout.Button("Оба героя", GUILayout.Height(44))) Select(2);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }
    }
}
