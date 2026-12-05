using UnityEngine;

namespace CampfireFriends.Ambience
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class AudioZone : MonoBehaviour
    {
        [SerializeField] private AudioDirector _audio;
        [SerializeField] private Transform _listener;
        [SerializeField] private AudioState _state = AudioState.Uneasy;

        private BoxCollider _box;
        private bool _inside;

        private void Awake() => _box = GetComponent<BoxCollider>();

        private void Update()
        {
            if (!_audio) return;
            if (!_listener)
            {
                var camera = Camera.main;
                if (camera) _listener = camera.transform;
            }

            bool inside = _listener && _listener.gameObject.activeInHierarchy && Contains(_listener.position);
            if (inside == _inside) return;
            _inside = inside;
            if (_inside) _audio.SetState(this, _state);
            else _audio.ClearState(this);
        }

        private bool Contains(Vector3 position)
        {
            Vector3 local = transform.InverseTransformPoint(position) - _box.center;
            Vector3 half = _box.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }

        private void OnDisable()
        {
            if (_audio) _audio.ClearState(this);
            _inside = false;
        }
    }
}
