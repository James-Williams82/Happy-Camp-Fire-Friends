using Oculus.Interaction;
using UnityEngine;

namespace CampfireFriends.Story
{
    /// <summary>A Meta grab target for a gate whose hinge state is shared through the story.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class GateGrabHandle : StoryListener
    {
        [SerializeField] private long _opens;
        [SerializeField] private long _requires;
        [SerializeField] private SwingOnFlag[] _leaves;
        [SerializeField] private GameObject _latch;
        private GrabInteractable _grab;
        private bool _opened;

        private void Awake()
        {
            var body = gameObject.AddComponent<Rigidbody>();
            body.useGravity = false;
            body.isKinematic = true;
            var pointer = gameObject.AddComponent<PointableElement>();
            _grab = gameObject.AddComponent<GrabInteractable>();
            _grab.InjectAllGrabInteractable(body);
            _grab.InjectOptionalPointableElement(pointer);
            _grab.MaxSelectingInteractors = 1;
            _grab.WhenSelectingInteractorViewAdded += _ => RequestOpen();
        }

        private void RequestOpen()
        {
            if (_opened) return;
            if (Stories.Running)
            {
                if (Story != null && Story.State.Has((Night01Flag)_requires))
                    Story.Raise((Night01Flag)_opens);
            }
            else
            {
                foreach (var leaf in _leaves) leaf.Open(true);
                Complete();
            }
        }

        protected override void OnFlag(Night01Flag flag, bool live)
        {
            if (flag == (Night01Flag)_opens) Complete();
        }

        private void Complete()
        {
            _opened = true;
            if (_latch != null) _latch.SetActive(false);
        }

        private void LateUpdate()
        {
            if (_opened) gameObject.SetActive(false);
        }
    }
}
