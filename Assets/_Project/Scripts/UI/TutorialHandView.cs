using DG.Tweening;
using UnityEngine;

namespace TinyRoom.UI
{
    public class TutorialHandView : MonoBehaviour
    {
        private const float ShadowAlpha = 0.2353f;

        [SerializeField] private Transform _root;
        [SerializeField] private SpriteRenderer _base;
        [SerializeField] private SpriteRenderer _shadow;
        [SerializeField] private Vector3 _touchOffset = new Vector3(0.2f, -0.2f, 0f);
        [SerializeField] private Vector3 _fingerTip = new Vector3(-0.12f, 0.2f, 0f);

        private Sequence _sequence;

        private void Awake()
        {
            if (_root == null || _base == null)
            {
                Debug.LogError("[TutorialHandView] Missing references.", this);
            }
        }

        public void PlayTouch(Vector3 target, float press = 1f)
        {
            Stop();
            gameObject.SetActive(true);
            Vector3 touch = target - _fingerTip;
            Vector3 away = touch + _touchOffset;
            transform.position = away;
            _root.localScale = Vector3.one;
            SetAlpha(0f);
            _sequence = DOTween.Sequence().SetLink(gameObject, LinkBehaviour.KillOnDisable);
            _sequence.AppendInterval(0.4f);
            _sequence.Append(DOVirtual.Float(0f, 1f, 0.2f, SetAlpha));
            _sequence.Append(transform.DOMove(touch, 0.5f));
            if (press > 0f)
            {
                _sequence.Append(_root.DOScale(0.9f, press * 0.2f));
                _sequence.AppendInterval(press * 0.6f);
                _sequence.Append(_root.DOScale(1f, press * 0.2f));
            }
            _sequence.Append(transform.DOMove(away, 0.5f));
            _sequence.Append(DOVirtual.Float(1f, 0f, 0.2f, SetAlpha));
            _sequence.AppendInterval(0.2f);
            _sequence.SetLoops(-1);
        }

        public void PlayDrag(Vector3 from, Vector3 to, float duration)
        {
            Stop();
            gameObject.SetActive(true);
            Vector3 start = from - _fingerTip;
            Vector3 end = to - _fingerTip;
            Vector3 away = end + _touchOffset;
            transform.position = start + _touchOffset;
            _root.localScale = Vector3.one;
            SetAlpha(0f);
            _sequence = DOTween.Sequence().SetLink(gameObject, LinkBehaviour.KillOnDisable);
            _sequence.Append(DOVirtual.Float(0f, 1f, 0.2f, SetAlpha));
            _sequence.Append(transform.DOMove(start, 0.4f));
            _sequence.Append(_root.DOScale(0.9f, 0.15f));
            _sequence.Append(transform.DOMove(end, duration).SetEase(Ease.InOutSine));
            _sequence.Append(_root.DOScale(1f, 0.15f));
            _sequence.Append(transform.DOMove(away, 0.4f));
            _sequence.Append(DOVirtual.Float(1f, 0f, 0.2f, SetAlpha));
            _sequence.AppendInterval(0.6f);
            _sequence.SetLoops(-1);
        }

        public void Stop()
        {
            _sequence?.Kill();
            _sequence = null;
            gameObject.SetActive(false);
        }

        private void SetAlpha(float alpha)
        {
            Color c = _base.color;
            c.a = alpha;
            _base.color = c;
            if (_shadow != null)
            {
                Color s = _shadow.color;
                s.a = alpha * ShadowAlpha;
                _shadow.color = s;
            }
        }

        private void OnDisable()
        {
            _sequence?.Kill();
            _sequence = null;
        }
    }
}
