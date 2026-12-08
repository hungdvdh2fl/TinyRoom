using System.Collections.Generic;
using DG.Tweening;
using TinyRoom.Core;
using TinyRoom.Gameplay.Room;
using TinyRoom.UI;
using UnityEngine;

namespace TinyRoom.Gameplay
{
    public enum BoosterType
    {
        Magnifier = 0,
        MagicHand = 1,
        MagicWand = 2
    }

    public class BoosterController : MonoBehaviour
    {
        [SerializeField] private RoomView _room;
        [SerializeField] private CollectController _collect;
        [SerializeField] private HudView _hud;
        [SerializeField] private BoosterButtonView _magnifierButton;
        [SerializeField] private BoosterButtonView _magicHandButton;
        [SerializeField] private BoosterButtonView _magicWandButton;
        [SerializeField] private Transform _wandStar;
        [SerializeField] private int _startCount = 3;
        [SerializeField] private float _handTouchRadius = 40f;
        [SerializeField] private float _panDuration = 0.4f;
        [SerializeField] private string _handArmedToast = "Tap an item from the boxes";
        [SerializeField] private string _noTargetToast = "Nothing to find right now";

        private readonly int[] _counts = new int[3];
        private readonly List<RoomItemModel> _marked = new List<RoomItemModel>();
        private readonly List<int> _wanted = new List<int>();
        private readonly List<RoomItemModel> _wandTargets = new List<RoomItemModel>();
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
            foreach (RoomItemModel item in _marked)
            {
                if (item.View != null) item.View.SetHighlighted(false);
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
            RoomItemModel target = FindHandItem(roomPoint);
            if (target == null)
            {
                _magicHandButton.PlayDeny();
                return true;
            }
            if (_collect.CollectByBooster(target))
            {
                Consume(BoosterType.MagicHand);
                SetHandArmed(false);
            }
            return true;
        }

        public void CancelArmed()
        {
            SetHandArmed(false);
        }

        private void OnMagnifierClicked()
        {
            if (!CanUse(BoosterType.Magnifier, _magnifierButton))
            {
                return;
            }
            RoomItemModel target = FindMagnifierTarget();
            if (target == null)
            {
                _magnifierButton.PlayDeny();
                _hud.ShowToast(_noTargetToast);
                return;
            }
            _marked.Add(target);
            target.View.SetHighlighted(true);
            target.View.PlayPunch(0.2f, 0.4f);
            _room.PanIntoView(target.Position, _panDuration);
            _magnifierButton.PlayUse();
            Consume(BoosterType.Magnifier);
        }

        private void OnMagicHandClicked()
        {
            if (_isHandArmed)
            {
                SetHandArmed(false);
                return;
            }
            if (!CanUse(BoosterType.MagicHand, _magicHandButton))
            {
                return;
            }
            SetHandArmed(true);
            _hud.ShowToast(_handArmedToast);
        }

        private void OnMagicWandClicked()
        {
            if (!CanUse(BoosterType.MagicWand, _magicWandButton))
            {
                return;
            }
            RoomItemModel target = FindWandTarget();
            if (target == null)
            {
                _magicWandButton.PlayDeny();
                _hud.ShowToast(_noTargetToast);
                return;
            }
            _wandTargets.Add(target);
            _magicWandButton.PlayUse();
            Consume(BoosterType.MagicWand);
            if (_wandStar == null)
            {
                FinishWand(target);
                return;
            }
            Transform star = _wandStar.transform;
            Vector3 from = _magicWandButton.IconPosition;
            Vector3 to = _room.RoomToWorld(target.Position);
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

        private void FinishWand(RoomItemModel target)
        {
            _wandTargets.Remove(target);
            if (target.Alive)
            {
                _collect.CollectByBooster(target);
            }
        }

        private bool CanUse(BoosterType type, BoosterButtonView button)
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
            if (type != BoosterType.MagicHand)
            {
                SetHandArmed(false);
            }
            return true;
        }

        private void Consume(BoosterType type)
        {
            _counts[(int)type] = Mathf.Max(0, _counts[(int)type] - 1);
            RefreshButtons();
        }

        private void RefreshButtons()
        {
            _magnifierButton.SetCount(_counts[(int)BoosterType.Magnifier]);
            _magicHandButton.SetCount(_counts[(int)BoosterType.MagicHand]);
            _magicWandButton.SetCount(_counts[(int)BoosterType.MagicWand]);
        }

        private void SetHandArmed(bool armed)
        {
            _isHandArmed = armed;
            if (_magicHandButton != null)
            {
                _magicHandButton.SetArmed(armed);
            }
        }

        private RoomItemModel FindMagnifierTarget()
        {
            _collect.FillWantedTypes(_wanted);
            RoomItemModel coveredFallback = null;
            IReadOnlyList<RoomItemModel> items = _room.Items;
            foreach (int type in _wanted)
            {
                for (int i = items.Count - 1; i >= 0; i--)
                {
                    RoomItemModel item = items[i];
                    if (!item.Alive || item.Type != type || _marked.Contains(item) || _wandTargets.Contains(item))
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

        private RoomItemModel FindWandTarget()
        {
            _collect.FillWantedTypes(_wanted);
            foreach (RoomItemModel item in _marked)
            {
                if (item.Alive && _wanted.Contains(item.Type) && !_wandTargets.Contains(item))
                {
                    return item;
                }
            }
            RoomItemModel fallback = null;
            IReadOnlyList<RoomItemModel> items = _room.Items;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                RoomItemModel item = items[i];
                if (!item.Alive || !_wanted.Contains(item.Type) || _wandTargets.Contains(item))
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

        private RoomItemModel FindHandItem(Vector2 roomPoint)
        {
            _collect.FillWantedTypes(_wanted);
            IReadOnlyList<RoomItemModel> items = _room.Items;
            RoomItemModel best = null;
            float bestDistance = _handTouchRadius;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                RoomItemModel item = items[i];
                if (!item.Alive || !_wanted.Contains(item.Type) || _wandTargets.Contains(item))
                {
                    continue;
                }
                if (item.Contains(roomPoint))
                {
                    return item;
                }
                float distance = RoomGeometry.DistanceTo(roomPoint, item.Poly);
                if (distance < bestDistance)
                {
                    best = item;
                    bestDistance = distance;
                }
            }
            return best;
        }

        private void OnItemCollected(RoomItemModel item)
        {
            if (_marked.Remove(item) && item.View != null)
            {
                item.View.SetHighlighted(false);
            }
        }
    }
}
