using System.Collections.Generic;
using DG.Tweening;
using TinyRoom.Core;
using TinyRoom.Gameplay.Room;
using TinyRoom.UI;
using UnityEngine;

namespace TinyRoom.Gameplay
{
    public enum PowerUpKind
    {
        Lens = 0,
        Grab = 1,
        Wand = 2
    }

    public class BoosterController : MonoBehaviour
    {
        [SerializeField] private SceneBoard _room;
        [SerializeField] private CollectController _collect;
        [SerializeField] private HudView _hud;
        [SerializeField] private PowerUpButtonView _magnifierButton;
        [SerializeField] private PowerUpButtonView _magicHandButton;
        [SerializeField] private PowerUpButtonView _magicWandButton;
        [SerializeField] private Transform _wandStar;
        [SerializeField] private int _startCount = 3;
        [SerializeField] private float _handTouchRadius = 40f;
        [SerializeField] private float _panDuration = 0.4f;
        [SerializeField] private string _handArmedToast = "Tap an item from the boxes";
        [SerializeField] private string _noTargetToast = "Nothing to find right now";

        private readonly int[] _counts = new int[3];
        private readonly List<ClutterItem> _marked = new List<ClutterItem>();
        private readonly List<int> _wanted = new List<int>();
        private readonly List<ClutterItem> _wandTargets = new List<ClutterItem>();
        private bool _isHandArmed;
        private Sequence _wandSequence;

        public bool IsHandArmed => _isHandArmed;

        private void Awake()
        {
            if (_room == null || _collect == null || _hud == null || _magnifierButton == null || _magicHandButton == null || _magicWandButton == null)
            {
                Debug.LogError("[BoosterController] Missing references.", this);
                return;
            }
            _magnifierButton.Button.Clicked += OnMagnifierClicked;
            _magicHandButton.Button.Clicked += OnMagicHandClicked;
            _magicWandButton.Button.Clicked += OnMagicWandClicked;
            _collect.ItemCollected += OnItemCollected;
            if (_wandStar != null)
            {
                _wandStar.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            _wandSequence?.Kill();
            if (_magnifierButton != null) _magnifierButton.Button.Clicked -= OnMagnifierClicked;
            if (_magicHandButton != null) _magicHandButton.Button.Clicked -= OnMagicHandClicked;
            if (_magicWandButton != null) _magicWandButton.Button.Clicked -= OnMagicWandClicked;
            if (_collect != null) _collect.ItemCollected -= OnItemCollected;
        }

        public void ResetForRound()
        {
            _wandSequence?.Kill();
            _wandSequence = null;
            _wandTargets.Clear();
            if (_wandStar != null)
            {
                _wandStar.gameObject.SetActive(false);
            }
            foreach (ClutterItem item in _marked)
            {
                if (item.Visual != null) item.Visual.SetHighlighted(false);
            }
            _marked.Clear();
            for (int i = 0; i < _counts.Length; i++)
            {
                _counts[i] = Mathf.Max(0, _startCount);
            }
            SetHandArmed(false);
            RefreshButtons();
        }

        public bool TapArmed(Vector2 roomPoint)
        {
            if (!_isHandArmed || !_collect.CanAct())
            {
                return false;
            }
            ClutterItem target = FindHandItem(roomPoint);
            if (target == null)
            {
                _magicHandButton.PlayDeny();
                return true;
            }
            if (_collect.CollectByBooster(target))
            {
                Consume(PowerUpKind.Grab);
                SetHandArmed(false);
            }
            return true;
        }

        public void CancelArmed()
        {
            SetHandArmed(false);
        }

        public bool IsMarked(ClutterItem item)
        {
            return _marked.Contains(item);
        }

        private void OnMagnifierClicked()
        {
            if (!CanUse(PowerUpKind.Lens, _magnifierButton))
            {
                return;
            }
            ClutterItem target = FindMagnifierTarget();
            if (target == null)
            {
                _magnifierButton.PlayDeny();
                _hud.ShowToast(_noTargetToast);
                return;
            }
            _marked.Add(target);
            target.Visual.SetHighlighted(true);
            target.Visual.PlayBounce(0.2f, 0.4f);
            _room.PanIntoView(target.Pos, _panDuration);
            _magnifierButton.PlayUse();
            Consume(PowerUpKind.Lens);
        }

        private void OnMagicHandClicked()
        {
            if (_isHandArmed)
            {
                SetHandArmed(false);
                return;
            }
            if (!CanUse(PowerUpKind.Grab, _magicHandButton))
            {
                return;
            }
            SetHandArmed(true);
            _hud.ShowToast(_handArmedToast);
        }

        private void OnMagicWandClicked()
        {
            if (!CanUse(PowerUpKind.Wand, _magicWandButton))
            {
                return;
            }
            ClutterItem target = FindWandTarget();
            if (target == null)
            {
                _magicWandButton.PlayDeny();
                _hud.ShowToast(_noTargetToast);
                return;
            }
            _wandTargets.Add(target);
            _magicWandButton.PlayUse();
            Consume(PowerUpKind.Wand);
            if (_wandStar == null)
            {
                FinishWand(target);
                return;
            }
            Transform star = _wandStar.transform;
            Vector3 from = _magicWandButton.IconPosition;
            Vector3 to = _room.RoomToWorld(target.Pos);
            _wandStar.gameObject.SetActive(true);
            star.position = new Vector3(from.x, from.y, 0f);
            _wandSequence?.Kill(true);
            _wandSequence = DOTween.Sequence().SetLink(gameObject);
            AudioService.Play(SfxType.BoosterWandStart);
            _wandSequence.AppendCallback(() => AudioService.Play(SfxType.BoosterWandSwoosh));
            _wandSequence.Append(star.DOJump(new Vector3(to.x, to.y, 0f), 0.8f, 1, 0.45f).SetEase(Ease.InOutQuad));
            _wandSequence.Join(star.DORotate(new Vector3(0f, 0f, 360f), 0.45f, RotateMode.FastBeyond360));
            _wandSequence.OnComplete(() =>
            {
                _wandStar.gameObject.SetActive(false);
                AudioService.Play(SfxType.BoosterWandHit);
                FinishWand(target);
            });
        }

        private void FinishWand(ClutterItem target)
        {
            _wandTargets.Remove(target);
            if (target.IsActive)
            {
                _collect.CollectByBooster(target);
            }
        }

        private bool CanUse(PowerUpKind type, PowerUpButtonView button)
        {
            if (!_collect.CanAct() || _counts[(int)type] <= 0)
            {
                button.PlayDeny();
                return false;
            }
            _collect.FillWantedTypes(_wanted);
            if (_wanted.Count == 0)
            {
                button.PlayDeny();
                return false;
            }
            if (type != PowerUpKind.Grab)
            {
                SetHandArmed(false);
            }
            return true;
        }

        private void Consume(PowerUpKind type)
        {
            _counts[(int)type] = Mathf.Max(0, _counts[(int)type] - 1);
            RefreshButtons();
        }

        private void RefreshButtons()
        {
            _magnifierButton.SetCount(_counts[(int)PowerUpKind.Lens]);
            _magicHandButton.SetCount(_counts[(int)PowerUpKind.Grab]);
            _magicWandButton.SetCount(_counts[(int)PowerUpKind.Wand]);
        }

        private void SetHandArmed(bool armed)
        {
            _isHandArmed = armed;
            if (_magicHandButton != null)
            {
                _magicHandButton.SetArmed(armed);
            }
        }

        private ClutterItem FindMagnifierTarget()
        {
            _collect.FillWantedTypes(_wanted);
            ClutterItem coveredFallback = null;
            IReadOnlyList<ClutterItem> items = _room.Items;
            foreach (int type in _wanted)
            {
                for (int i = items.Count - 1; i >= 0; i--)
                {
                    ClutterItem item = items[i];
                    if (!item.IsActive || item.Category != type || _marked.Contains(item) || _wandTargets.Contains(item))
                    {
                        continue;
                    }
                    if (!_room.IsCovered(item))
                    {
                        return item;
                    }
                    if (coveredFallback == null)
                    {
                        coveredFallback = item;
                    }
                }
            }
            return coveredFallback;
        }

        private ClutterItem FindWandTarget()
        {
            _collect.FillWantedTypes(_wanted);
            foreach (ClutterItem item in _marked)
            {
                if (item.IsActive && _wanted.Contains(item.Category) && !_wandTargets.Contains(item))
                {
                    return item;
                }
            }
            ClutterItem fallback = null;
            IReadOnlyList<ClutterItem> items = _room.Items;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                ClutterItem item = items[i];
                if (!item.IsActive || !_wanted.Contains(item.Category) || _wandTargets.Contains(item))
                {
                    continue;
                }
                if (_room.IsCovered(item))
                {
                    if (fallback == null) fallback = item;
                    continue;
                }
                return item;
            }
            return fallback;
        }

        private ClutterItem FindHandItem(Vector2 roomPoint)
        {
            _collect.FillWantedTypes(_wanted);
            IReadOnlyList<ClutterItem> items = _room.Items;
            ClutterItem best = null;
            float bestDistance = _handTouchRadius;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                ClutterItem item = items[i];
                if (!item.IsActive || !_wanted.Contains(item.Category) || _wandTargets.Contains(item))
                {
                    continue;
                }
                if (item.HitTest(roomPoint))
                {
                    return item;
                }
                float distance = ShapeMath.DistanceToShape(roomPoint, item.Poly);
                if (distance < bestDistance)
                {
                    best = item;
                    bestDistance = distance;
                }
            }
            return best;
        }

        private void OnItemCollected(ClutterItem item)
        {
            if (_marked.Remove(item) && item.Visual != null)
            {
                item.Visual.SetHighlighted(false);
            }
        }
    }
}
