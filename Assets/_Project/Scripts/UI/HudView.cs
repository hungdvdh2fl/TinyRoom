using DG.Tweening;
using TMPro;
using UnityEngine;

namespace TinyRoom.UI
{
    public class HudView : MonoBehaviour
    {
        [SerializeField] private TextMeshPro _levelText;
        [SerializeField] private string _levelFormat = "Level {0}";
        [SerializeField] private GameObject _timerRoot;
        [SerializeField] private TextMeshPro _minuteText;
        [SerializeField] private TextMeshPro _secondsText;
        [SerializeField] private Transform _timerFill;
        [SerializeField] private SpriteRenderer _timerProgress;
        [SerializeField] private SpriteRenderer[] _timerWarning;
        [SerializeField] private float _warningSeconds = 10f;
        [SerializeField] private SpriteButton _pauseButton;
        [SerializeField] private Transform _toastRoot;
        [SerializeField] private SpriteRenderer _toastBackground;
        [SerializeField] private TextMeshPro _toastText;
        [SerializeField] private GameObject _toastIcon;
        [SerializeField] private Sprite _correctSprite;
        [SerializeField] private float _correctScale = 0.4f;
        [SerializeField] private float _correctRise = 0.14f;
        [SerializeField] private int _fxSortingOrder = 200;
        [SerializeField] private BasketView[] _baskets;
        [SerializeField] private TraySlotView[] _slots;

        private Vector3 _timerFillScale;
        private int _lastSeconds = -1;
        private bool _isWarning;
        private Tween _warningTween;
        private Sequence _toastSequence;
        private Vector3 _toastScale;
        private MaterialPropertyBlock _timerBlock;
        private static readonly int ProgressId = Shader.PropertyToID("_Progress");
        private readonly System.Collections.Generic.Stack<SpriteRenderer> _correctPool = new System.Collections.Generic.Stack<SpriteRenderer>();

        public SpriteButton PauseButton => _pauseButton;
        public BasketView[] Baskets => _baskets;
        public TraySlotView[] Slots => _slots;

        private void Awake()
        {
            if (_levelText == null || _timerRoot == null || _minuteText == null || _secondsText == null || _pauseButton == null ||
                _toastRoot == null || _toastText == null || _baskets == null || _baskets.Length == 0 || _slots == null || _slots.Length == 0)
            {
                Debug.LogError("[HudView] Missing references.", this);
            }
            if (_timerFill != null)
            {
                _timerFillScale = _timerFill.localScale;
            }
            _toastScale = _toastRoot.localScale;
            _toastRoot.gameObject.SetActive(false);
        }

        public void SetLevel(int levelNumber)
        {
            _levelText.text = string.Format(_levelFormat, levelNumber);
        }

        public void SetTimer(float timeLeft, float maxTime)
        {
            _timerRoot.SetActive(true);
            int seconds = Mathf.CeilToInt(Mathf.Max(0f, timeLeft));
            if (seconds != _lastSeconds)
            {
                _lastSeconds = seconds;
                _minuteText.text = (seconds / 60).ToString();
                int rest = seconds % 60;
                _secondsText.text = rest < 10 ? "0" + rest : rest.ToString();
            }
            float ratio = maxTime > 0f ? Mathf.Clamp01(timeLeft / maxTime) : 0f;
            if (_timerProgress != null)
            {
                if (_timerBlock == null)
                {
                    _timerBlock = new MaterialPropertyBlock();
                }
                _timerProgress.GetPropertyBlock(_timerBlock);
                _timerBlock.SetFloat(ProgressId, ratio);
                _timerProgress.SetPropertyBlock(_timerBlock);
            }
            else if (_timerFill != null)
            {
                _timerFill.localScale = new Vector3(_timerFillScale.x * ratio, _timerFillScale.y, _timerFillScale.z);
            }
            SetWarning(timeLeft > 0f && timeLeft <= _warningSeconds);
        }

        public void ResetTimer(float maxTime)
        {
            _lastSeconds = -1;
            SetWarning(false);
            SetTimer(maxTime, maxTime);
        }

        private void SetWarning(bool warning)
        {
            if (warning == _isWarning)
            {
                return;
            }
            _isWarning = warning;
            _warningTween?.Kill();
            _warningTween = null;
            if (_timerWarning == null)
            {
                return;
            }
            foreach (SpriteRenderer glow in _timerWarning)
            {
                Color c = glow.color;
                c.a = 0f;
                glow.color = c;
            }
            if (!warning)
            {
                return;
            }
            Sequence seq = DOTween.Sequence().SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
            foreach (SpriteRenderer glow in _timerWarning)
            {
                seq.Join(glow.DOFade(1f, 0.5f).SetEase(Ease.InOutSine));
            }
            _warningTween = seq;
        }

        public void ShowToast(string message, bool showIcon = true)
        {
            bool wasShown = _toastRoot.gameObject.activeSelf && _toastSequence != null && _toastSequence.IsActive();
            _toastSequence?.Kill();
            _toastSequence = DOTween.Sequence().SetLink(gameObject);
            if (wasShown)
            {
                _toastSequence.Append(_toastRoot.DOScale(Vector3.zero, 0.12f).SetEase(Ease.InQuad));
            }
            else
            {
                _toastRoot.localScale = Vector3.zero;
            }
            _toastSequence.AppendCallback(() =>
            {
                _toastText.text = message;
                if (_toastIcon != null)
                {
                    _toastIcon.SetActive(showIcon);
                }
                _toastRoot.gameObject.SetActive(true);
            });
            _toastSequence.Append(_toastRoot.DOScale(_toastScale, 0.26f).SetEase(Ease.OutBack));
            _toastSequence.AppendInterval(1.2f);
            _toastSequence.Append(_toastRoot.DOScale(Vector3.zero, 0.2f).SetEase(Ease.InBack));
            _toastSequence.OnComplete(HideToast);
        }

        public void PlayCorrect(Vector3 worldPosition)
        {
            if (_correctSprite == null)
            {
                return;
            }
            SpriteRenderer sr = _correctPool.Count > 0 ? _correctPool.Pop() : CreateCorrect();
            sr.gameObject.SetActive(true);
            sr.color = Color.white;
            Transform t = sr.transform;
            t.position = new Vector3(worldPosition.x, worldPosition.y, 0f);
            float size = Mathf.Max(_correctSprite.bounds.size.x, _correctSprite.bounds.size.y, 0.0001f);
            float target = _correctScale / size;
            t.localScale = Vector3.one * target * 0.2f;
            Sequence seq = DOTween.Sequence().SetLink(sr.gameObject, LinkBehaviour.KillOnDisable);
            seq.Join(t.DOScale(Vector3.one * target, 0.18f).SetEase(Ease.OutBack));
            seq.Join(t.DOMoveY(worldPosition.y + _correctRise, 0.6f).SetEase(Ease.OutQuad));
            seq.Insert(0.4f, sr.DOFade(0f, 0.2f));
            seq.OnComplete(() =>
            {
                sr.gameObject.SetActive(false);
                if (_correctPool.Count < 16) _correctPool.Push(sr);
                else Destroy(sr.gameObject);
            });
        }

        private SpriteRenderer CreateCorrect()
        {
            var go = new GameObject("Correct");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _correctSprite;
            sr.sortingOrder = _fxSortingOrder;
            return sr;
        }

        public void HideToast()
        {
            _toastSequence?.Kill();
            _toastSequence = null;
            _toastRoot.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            _warningTween?.Kill();
            _warningTween = null;
            _isWarning = false;
            _toastSequence?.Kill();
            _toastSequence = null;
        }
    }
}
