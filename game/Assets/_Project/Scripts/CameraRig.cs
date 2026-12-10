#nullable enable
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace RotK.Game
{
    /// <summary>
    /// Orbit camera over the board. Mouse: left-drag pans, right-drag orbits, wheel zooms.
    /// Touch: one finger pans, two fingers pinch to zoom. Follow mode glides to the current token.
    /// </summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public Vector3 Pivot;
        public float Yaw, Pitch = 58f, Distance = 9.5f;
        public bool Follow = true;
        public bool Attract; // slow turn behind the title screen
        public Transform? Target;

        Vector3 _pivotGoal;
        float _distGoal = 9.5f;
        bool _dragging;
        float _lastPinch;

        public const float MinDist = 1.6f, MaxDist = 13f;

        public static CameraRig Create()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
                cam = go.GetComponent<Camera>();
            }
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 100f;
            cam.fieldOfView = 40f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.04f, 0.04f);
            return cam.gameObject.GetComponent<CameraRig>() ?? cam.gameObject.AddComponent<CameraRig>();
        }

        public void Overview()
        {
            _pivotGoal = new Vector3(0, 0, 0.3f);
            _distGoal = 10.5f;
            Pitch = 62f;
            Yaw = 0;
            Target = null;
        }

        public void FocusOn(Transform t, float distance = 5.5f)
        {
            Target = t;
            if (Follow) _distGoal = Mathf.Min(_distGoal, distance);
        }

        void LateUpdate()
        {
            HandleInput();
            if (Attract) Yaw += Time.deltaTime * 4f;
            if (Follow && Target != null && !Attract) _pivotGoal = Target.position;
            Pivot = Vector3.Lerp(Pivot, _pivotGoal, 1f - Mathf.Exp(-Time.deltaTime * 4f));
            Distance = Mathf.Lerp(Distance, _distGoal, 1f - Mathf.Exp(-Time.deltaTime * 6f));
            var rot = Quaternion.Euler(Pitch, Yaw, 0);
            transform.position = Pivot + rot * new Vector3(0, 0, -Distance);
            transform.rotation = rot;
        }

        static bool OverUi()
        {
            var es = EventSystem.current;
            return es != null && es.IsPointerOverGameObject();
        }

        void HandleInput()
        {
            if (Attract) return;
            var ts = Touchscreen.current;
            if (ts != null && ts.touches.Count > 0)
            {
                int active = 0;
                foreach (var t in ts.touches) if (t.isInProgress) active++;
                if (active >= 2)
                {
                    var a = ts.touches[0].position.ReadValue();
                    var b = ts.touches[1].position.ReadValue();
                    float d = Vector2.Distance(a, b);
                    if (_lastPinch > 0) Zoom((_lastPinch - d) * 0.02f);
                    _lastPinch = d;
                    return;
                }
                _lastPinch = 0;
                if (active == 1)
                {
                    var t = ts.primaryTouch;
                    if (t.press.wasPressedThisFrame) _dragging = !OverUi();
                    if (_dragging) Pan(t.delta.ReadValue());
                    return;
                }
                _dragging = false;
            }

            var m = Mouse.current;
            if (m == null) return;
            if (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame) _dragging = !OverUi();
            if (!m.leftButton.isPressed && !m.rightButton.isPressed) _dragging = false;
            var delta = m.delta.ReadValue();
            if (_dragging && m.leftButton.isPressed) Pan(delta);
            if (_dragging && m.rightButton.isPressed)
            {
                Yaw += delta.x * 0.25f;
                Pitch = Mathf.Clamp(Pitch - delta.y * 0.2f, 25f, 88f);
            }
            float wheel = m.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > 0.01f && !OverUi()) Zoom(-Mathf.Sign(wheel) * _distGoal * 0.12f);
        }

        void Pan(Vector2 screenDelta)
        {
            if (screenDelta.sqrMagnitude < 0.01f) return;
            Follow = false;
            float scale = Distance * 0.0016f;
            var right = Quaternion.Euler(0, Yaw, 0) * Vector3.right;
            var fwd = Quaternion.Euler(0, Yaw, 0) * Vector3.forward;
            _pivotGoal -= (right * screenDelta.x + fwd * screenDelta.y) * scale;
            _pivotGoal.x = Mathf.Clamp(_pivotGoal.x, -4f, 4f);
            _pivotGoal.z = Mathf.Clamp(_pivotGoal.z, -4.5f, 4.5f);
            Pivot = Vector3.Lerp(Pivot, _pivotGoal, 0.5f);
        }

        void Zoom(float amount) => _distGoal = Mathf.Clamp(_distGoal + amount, MinDist, MaxDist);
    }
}
