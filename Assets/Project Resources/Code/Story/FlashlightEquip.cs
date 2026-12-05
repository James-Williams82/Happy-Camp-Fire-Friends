using UnityEngine;

namespace CampfireFriends.Story
{
    /// <summary>The guard's flashlight. The beam toggles from the trigger while held.</summary>
    public class FlashlightEquip : MonoBehaviour, IGuardEquipment
    {
        [SerializeField] private GameObject _flashlight;
        [SerializeField] private Vector3 _hipOffset = new Vector3(0.27f, -0.62f, 0.08f);
        [SerializeField] private Vector3 _hipEuler = new Vector3(90f, 0f, 0f);
        [SerializeField, Min(0.01f)] private float _grabRadius = 0.09f;
        [Tooltip("Optional grip pose on the flashlight. Defaults to the flashlight root and its forward beam axis.")]
        [SerializeField] private Transform _gripPose;
        private Light _beam;

        public bool Equipped { get; private set; }

        private void Awake()
        {
            if (_flashlight == null) return;
            _beam = _flashlight.GetComponentInChildren<Light>(true);
            if (_beam != null) _beam.enabled = false;
            _flashlight.SetActive(false);
            HipEquipmentRig.Register(_flashlight.transform, this, _hipOffset, _hipEuler, _grabRadius,
                _gripPose != null ? _gripPose : _flashlight.transform);
        }

        public void Equip()
        {
            Equipped = true;
            if (_flashlight != null) _flashlight.SetActive(true);
        }

        public void OnHeldChanged(bool held)
        {
            if (!held && _beam != null) _beam.enabled = false;
        }

        public void OnUsePressed()
        {
            if (_beam != null) _beam.enabled = !_beam.enabled;
        }

        public void OnUseReleased(bool cancelled) { }
    }
}
