using System.Collections.Generic;
using TinyRoom.Gameplay.Room;
using TinyRoom.UI;
using UnityEngine;

namespace TinyRoom.Gameplay
{
    public class HintController : MonoBehaviour
    {
        private const float PanDuration = 0.4f;
        private const float ScreenMargin = 0.2f;
        private static readonly int[] Delays = { 10, 15, 20 };

        [SerializeField] private SceneBoard _room;
        [SerializeField] private CollectController _collect;
        [SerializeField] private BoosterController _boosters;
        [SerializeField] private TutorialController _tutorial;
        [SerializeField] private GameInput _input;
        [SerializeField] private TutorialHandView _hand;

        private readonly List<int> _wanted = new List<int>();
        private float _idleTime;
        private int _useCount;
        private bool _isActive;
        private ClutterItem _target;

        public bool IsShowing => _target != null;

        private void Awake()
        {
            if (_room == null || _collect == null || _input == null || _hand == null)
            {
                Debug.LogError("[HintController] Missing references.", this);
                return;
            }
            _input.PointerDown += OnInput;
            _collect.ItemCollected += OnItemCollected;
            _hand.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_input != null) _input.PointerDown -= OnInput;
            if (_collect != null) _collect.ItemCollected -= OnItemCollected;
        }

        public void BeginRound()
        {
            Hide();
            _useCount = 0;
            _idleTime = 0f;
            _isActive = true;
        }

        public void StopRound()
        {
            _isActive = false;
            Hide();
        }

        private void Update()
        {
            if (!_isActive || _target != null || !CanHint())
            {
                return;
            }
            _idleTime += Time.deltaTime;
            if (_idleTime >= Delays[Mathf.Min(_useCount, Delays.Length - 1)])
            {
                ShowHint();
            }
        }

        private bool CanHint()
        {
            if (!_collect.CanAct() || _collect.IsBusy)
            {
                return false;
            }
            if (_tutorial != null && _tutorial.IsShowing)
            {
                return false;
            }
            return _boosters == null || !_boosters.IsHandArmed;
        }

        private void ShowHint()
        {
            ClutterItem target = FindTarget();
            if (target == null)
            {
                _idleTime = Delays[Mathf.Min(_useCount, Delays.Length - 1)] - 1f;
                return;
            }
            _target = target;
            _useCount++;
            if (!IsOnScreen(target))
            {
                _room.PanIntoView(target.Bounds.center, PanDuration);
            }
            if (target.Visual != null)
            {
                target.Visual.SetHighlighted(true);
            }
            _hand.PlayTouch(_room.RoomToWorld(target.Bounds.center));
        }

        private ClutterItem FindTarget()
        {
            _collect.FillWantedTypes(_wanted);
            ClutterItem fallback = null;
            ClutterItem coveredOnScreen = null;
            ClutterItem coveredFallback = null;
            IReadOnlyList<ClutterItem> items = _room.Items;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                ClutterItem item = items[i];
                if (!item.IsActive || !_wanted.Contains(item.Category))
                {
                    continue;
                }
                bool onScreen = IsOnScreen(item);
                if (_room.IsCovered(item))
                {
                    if (onScreen && coveredOnScreen == null)
                    {
                        coveredOnScreen = item;
                    }
                    else if (coveredFallback == null)
                    {
                        coveredFallback = item;
                    }
                    continue;
                }
                if (onScreen)
                {
                    return item;
                }
                if (fallback == null)
                {
                    fallback = item;
                }
            }
            if (fallback != null)
            {
                return fallback;
            }
            return coveredOnScreen != null ? coveredOnScreen : coveredFallback;
        }

        private bool IsOnScreen(ClutterItem item)
        {
            Camera cam = _room.Camera;
            Vector3 world = _room.RoomToWorld(item.Bounds.center);
            float halfH = cam.orthographicSize - ScreenMargin;
            float halfW = cam.orthographicSize * cam.aspect - ScreenMargin;
            Vector3 c = cam.transform.position;
            return Mathf.Abs(world.x - c.x) <= halfW && Mathf.Abs(world.y - c.y) <= halfH;
        }

        private void OnInput()
        {
            _idleTime = 0f;
            Hide();
        }

        private void OnItemCollected(ClutterItem item)
        {
            _idleTime = 0f;
            if (item == _target)
            {
                Hide();
            }
        }

        private void Hide()
        {
            if (_target != null && _target.Visual != null && _target.IsActive && (_boosters == null || !_boosters.IsMarked(_target)))
            {
                _target.Visual.SetHighlighted(false);
            }
            _target = null;
            if (_hand != null)
            {
                _hand.Stop();
            }
        }
    }
}
