using Oculus.Interaction;
using UnityEngine;

namespace CampfireFriends.Story
{
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public sealed class CourtBasketball : MonoBehaviour
    {
        private Rigidbody _body;
        private PhysicsMaterial _bounce;
        private Vector3 _home;

        private void Awake()
        {
            _home = transform.position;
            _body = GetComponent<Rigidbody>();
            _body.mass = 0.62f;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _body.interpolation = RigidbodyInterpolation.Interpolate;

            _bounce = new PhysicsMaterial("Basketball rubber")
            {
                bounciness = 0.78f,
                dynamicFriction = 0.55f,
                bounceCombine = PhysicsMaterialCombine.Maximum
            };
            GetComponent<SphereCollider>().sharedMaterial = _bounce;

            var grabbable = gameObject.AddComponent<Grabbable>();
            grabbable.InjectOptionalRigidbody(_body);
            var grab = gameObject.AddComponent<GrabInteractable>();
            grab.InjectAllGrabInteractable(_body);
            grab.InjectOptionalPointableElement(grabbable);
            grab.MaxSelectingInteractors = 1;
        }

        private void FixedUpdate()
        {
            if (_body.position.y >= _home.y - 8f) return;
            _body.position = _home;
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (Stories.Running && collision.relativeVelocity.sqrMagnitude >= 2.25f)
                Stories.Current?.Raise(Night01Flag.LeisureNoticed);
        }

        private void OnDestroy()
        {
            if (_bounce != null) Destroy(_bounce);
        }
    }
}
