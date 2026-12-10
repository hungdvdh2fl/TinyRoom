using System;
using TinyRoom.Gameplay.Room;
using TinyRoom.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace TinyRoom.Gameplay
{
    public class GameInput : MonoBehaviour
    {
        private const float TapSlopRatio = 0.0076923077f;
        private const float WheelZoomRate = 0.1f;
        private const float MaxRayDistance = 100f;

        [SerializeField] private SceneBoard _room;
        [SerializeField] private Camera _camera;

        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private bool _isPressed;
        private bool _isMoved;
        private bool _isOverHud;
        private bool _wasPinching;
        private Vector2 _pressPosition;
        private Vector2 _lastPosition;
        private float _pinchStartDistance;
        private float _pinchStartZoom;
        private SpriteButton _pressedButton;

        public event Action<Vector2> RoomTapped;
        public event Action PointerDown;
        public event Action Zoomed;

        public bool RoomEnabled { get; set; }

        public Transform ModalRoot { get; set; }

        private void Awake()
        {
            if (_room == null || _camera == null)
            {
                Debug.LogError("[GameInput] Missing references.", this);
            }
        }

        private void OnDisable()
        {
            ResetGesture();
        }

        private void Update()
        {
            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen != null && CountTouches(touchscreen) >= 2)
            {
                UpdatePinch(touchscreen);
                return;
            }
            if (_wasPinching)
            {
                if (!AnyPressed())
                {
                    _wasPinching = false;
                }
                return;
            }

            Pointer pointer = Pointer.current;
            if (pointer == null)
            {
                return;
            }

            Vector2 position = pointer.position.ReadValue();
            if (pointer.press.wasPressedThisFrame)
            {
                TouchDown(position);
            }
            else if (_isPressed && pointer.press.isPressed)
            {
                TouchActive(position);
            }
            if (_isPressed && pointer.press.wasReleasedThisFrame)
            {
                TouchUp(position);
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && RoomEnabled)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f && !IsOverHud(position))
                {
                    _room.ZoomAround(_room.Zoom * (1f + Mathf.Sign(scroll) * WheelZoomRate), _room.ScreenToWorld(position));
                    Zoomed?.Invoke();
                }
            }
        }

        private void TouchDown(Vector2 position)
        {
            PointerDown?.Invoke();
            _isPressed = true;
            _isMoved = false;
            _pressPosition = position;
            _lastPosition = position;
            _pressedButton = FindButton(position, out _isOverHud);
            if (_pressedButton != null)
            {
                _pressedButton.Press();
            }
        }

        private void TouchActive(Vector2 position)
        {
            if (_pressedButton != null || _isOverHud)
            {
                _lastPosition = position;
                return;
            }
            if (!_isMoved && (position - _pressPosition).magnitude > Screen.height * TapSlopRatio)
            {
                _isMoved = true;
            }
            if (_isMoved && RoomEnabled)
            {
                Vector3 previous = _room.ScreenToWorld(_lastPosition);
                Vector3 current = _room.ScreenToWorld(position);
                _room.Pan(current - previous);
            }
            _lastPosition = position;
        }

        private void TouchUp(Vector2 position)
        {
            _isPressed = false;
            if (_pressedButton != null)
            {
                SpriteButton released = FindButton(position, out _);
                SpriteButton pressed = _pressedButton;
                _pressedButton = null;
                pressed.Release(released == pressed);
                return;
            }
            if (!_isMoved && !_isOverHud && RoomEnabled)
            {
                RoomTapped?.Invoke(_room.ScreenToRoom(position));
            }
        }

        private void UpdatePinch(Touchscreen touchscreen)
        {
            TouchControl first = null;
            TouchControl second = null;
            foreach (TouchControl touch in touchscreen.touches)
            {
                if (!touch.press.isPressed)
                {
                    continue;
                }
                if (first == null) first = touch;
                else if (second == null) second = touch;
            }
            if (first == null || second == null)
            {
                return;
            }

            Vector2 a = first.position.ReadValue();
            Vector2 b = second.position.ReadValue();
            float distance = Vector2.Distance(a, b);
            if (!_wasPinching)
            {
                if (_pressedButton != null)
                {
                    _pressedButton.Release(false);
                    _pressedButton = null;
                }
                _wasPinching = true;
                _isPressed = false;
                _pinchStartDistance = Mathf.Max(1f, distance);
                _pinchStartZoom = _room.Zoom;
                _lastPosition = (a + b) * 0.5f;
                return;
            }
            if (!RoomEnabled)
            {
                return;
            }
            Vector2 center = (a + b) * 0.5f;
            _room.Pan(_room.ScreenToWorld(center) - _room.ScreenToWorld(_lastPosition));
            _room.ZoomAround(_pinchStartZoom * distance / _pinchStartDistance, _room.ScreenToWorld(center));
            Zoomed?.Invoke();
            _lastPosition = center;
        }

        private SpriteButton FindButton(Vector2 screenPosition, out bool overHud)
        {
            Ray ray = _camera.ScreenPointToRay(screenPosition);
            int count = Physics.RaycastNonAlloc(ray, _hits, MaxRayDistance, ~0, QueryTriggerInteraction.Collide);
            overHud = count > 0;
            SpriteButton best = null;
            int bestDepth = -1;
            for (int i = 0; i < count; i++)
            {
                if (!_hits[i].collider.TryGetComponent(out SpriteButton button) || !button.isActiveAndEnabled)
                {
                    continue;
                }
                if (ModalRoot != null && !button.transform.IsChildOf(ModalRoot))
                {
                    continue;
                }
                int depth = DepthOf(button.transform);
                if (depth > bestDepth)
                {
                    best = button;
                    bestDepth = depth;
                }
            }
            return best;
        }

        private bool IsOverHud(Vector2 screenPosition)
        {
            Ray ray = _camera.ScreenPointToRay(screenPosition);
            return Physics.RaycastNonAlloc(ray, _hits, MaxRayDistance, ~0, QueryTriggerInteraction.Collide) > 0;
        }

        private static int DepthOf(Transform t)
        {
            int depth = 0;
            while (t.parent != null)
            {
                depth++;
                t = t.parent;
            }
            return depth;
        }

        private static int CountTouches(Touchscreen touchscreen)
        {
            int count = 0;
            foreach (TouchControl touch in touchscreen.touches)
            {
                if (touch.press.isPressed)
                {
                    count++;
                }
            }
            return count;
        }

        private static bool AnyPressed()
        {
            Pointer pointer = Pointer.current;
            return pointer != null && pointer.press.isPressed;
        }

        private void ResetGesture()
        {
            if (_pressedButton != null)
            {
                _pressedButton.Release(false);
                _pressedButton = null;
            }
            _isPressed = false;
            _isMoved = false;
            _wasPinching = false;
        }
    }
}
