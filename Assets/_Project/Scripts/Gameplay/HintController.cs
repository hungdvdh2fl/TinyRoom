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

        [SerializeField] private RoomView _room;
        [SerializeField] private CollectController _collect;
        [SerializeField] private BoosterController _boosters;
        [SerializeField] private TutorialController _tutorial;
        [SerializeField] private GameInput _input;
        [SerializeField] private TutorialHandView _hand;

        private readonly List<int> _wanted = new List<int>();
        private float _idleTime;
        private int _useCount;
        private bool _isActive;
        private RoomItemModel _target;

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
            RoomItemModel target = FindTarget();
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
            if (target.View != null)
            {
                target.View.SetHighlighted(true);
            }
            _hand.PlayTouch(_room.RoomToWorld(target.Bounds.center));
        }

        private RoomItemModel FindTarget()
        {
            _collect.FillWantedTypes(_wanted);
            RoomItemModel fallback = null;
            IReadOnlyList<RoomItemModel> items = _room.Items;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                RoomItemModel item = items[i];
                if (!item.Alive || !_wanted.Contains(item.Type) || _room.IsCovered(item))
                {
                    continue;
                }
                if (IsOnScreen(item))
                {
                    return item;
                }
                if (fallback == null)
                {
                    fallback = item;
                }
            }
            return fallback;
        }

        private bool IsOnScreen(RoomItemModel item)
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

        private void OnItemCollected(RoomItemModel item)
        {
            _idleTime = 0f;
            if (item == _target)
            {
                Hide();
            }
        }

        private void Hide()
        {
            if (_target != null && _target.View != null && _target.Alive)
            {
                _target.View.SetHighlighted(false);
            }
            _target = null;
            if (_hand != null)
            {
                _hand.Stop();
            }
        }
    }
}
