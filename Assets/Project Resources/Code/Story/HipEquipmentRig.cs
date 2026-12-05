using System.Collections.Generic;
using Oculus.Interaction;
using Oculus.Interaction.Input;
using UnityEngine;

namespace CampfireFriends.Story
{
    public interface IGuardEquipment
    {
        bool Equipped { get; }
        void OnHeldChanged(bool held);
        void OnUsePressed();
        void OnUseReleased(bool cancelled);
    }

    /// <summary>Connects the local Meta grab and snap components to guard equipment actions.</summary>
    public sealed class HipEquipmentRig : MonoBehaviour
    {
        private sealed class Item
        {
            public IGuardEquipment Equipment;
            public GrabInteractable Grab;
            public SnapInteractor Snap;
            public SnapInteractable Socket;
            public Vector3 HipOffset;
            public Quaternion HipRotation;
            public ControllerRef Controller;
            public bool Trigger;
            public bool Using;
        }

        private readonly List<Item> _items = new List<Item>();
        private OVRCameraRig _rig;
        private Quaternion _hipRotation = Quaternion.identity;

        public static void Register(Transform view, IGuardEquipment equipment, Vector3 hipOffset,
            Vector3 hipEuler, float grabRadius, Transform gripPose = null)
        {
            var rig = view.GetComponentInParent<OVRCameraRig>();
            if (rig == null) return;
            var equipmentRig = rig.GetComponent<HipEquipmentRig>();
            if (equipmentRig == null) equipmentRig = rig.gameObject.AddComponent<HipEquipmentRig>();
            equipmentRig._rig = rig;
            equipmentRig.AddItem(view, equipment, hipOffset, hipEuler, grabRadius, gripPose);
        }

        public static bool IsHolding(Component source, bool left, bool radioOnly = false)
        {
            var rig = source.GetComponentInParent<OVRCameraRig>();
            var equipment = rig != null ? rig.GetComponent<HipEquipmentRig>() : null;
            if (equipment == null) return false;
            var hand = left ? Handedness.Left : Handedness.Right;
            foreach (var item in equipment._items)
                if (item.Controller != null && item.Controller.Handedness == hand
                    && (!radioOnly || item.Equipment is RadioPanel)) return true;
            return false;
        }

        private void AddItem(Transform view, IGuardEquipment equipment, Vector3 hipOffset, Vector3 hipEuler,
            float grabRadius, Transform gripPose)
        {
            view.SetParent(transform, true);
            var body = AddKinematicBody(view.gameObject);
            var volume = view.gameObject.AddComponent<SphereCollider>();
            volume.isTrigger = true;
            volume.radius = grabRadius;

            var grabbable = view.gameObject.AddComponent<Grabbable>();
            grabbable.InjectOptionalRigidbody(body);
            grabbable.InjectOptionalThrowWhenUnselected(false);
            var grab = view.gameObject.AddComponent<GrabInteractable>();
            grab.InjectAllGrabInteractable(body);
            grab.InjectOptionalPointableElement(grabbable);
            if (gripPose != null)
            {
                grab.UseClosestPointAsGrabSource = false;
                grab.InjectOptionalGrabSource(gripPose);
            }
            grab.MaxSelectingInteractors = 1;

            var socketObject = new GameObject(view.name + " Hip Socket");
            socketObject.transform.SetParent(transform, false);
            var socket = socketObject.AddComponent<SnapInteractable>();
            socket.InjectAllSnapInteractable(AddKinematicBody(socketObject));
            socket.MaxSelectingInteractors = 1;

            var snap = view.gameObject.AddComponent<SnapInteractor>();
            snap.InjectAllSnapInteractor(grabbable, body);
            snap.DistanceThreshold = 0f;

            var item = new Item
            {
                Equipment = equipment,
                Grab = grab,
                Snap = snap,
                Socket = socket,
                HipOffset = hipOffset,
                HipRotation = Quaternion.Euler(hipEuler)
            };
            _items.Add(item);
            UpdateSocket(item);
            view.SetPositionAndRotation(socket.transform.position, socket.transform.rotation);
            grab.enabled = false;
            snap.enabled = false;

            grab.WhenSelectingInteractorViewAdded += interactor =>
            {
                if (interactor is not GrabInteractor controllerGrab) return;
                item.Controller = controllerGrab.GetComponent<ControllerRef>();
                if (item.Controller == null) return;
                item.Trigger = TriggerPressed(item.Controller);
                equipment.OnHeldChanged(true);
            };
            grab.WhenSelectingInteractorViewRemoved += _ =>
            {
                Release(item);
                if (equipment.Equipped) RequestHolster(item);
            };
        }

        private static Rigidbody AddKinematicBody(GameObject target)
        {
            var body = target.GetComponent<Rigidbody>();
            if (body == null) body = target.AddComponent<Rigidbody>();
            body.useGravity = false;
            body.isKinematic = true;
            return body;
        }

        private void LateUpdate()
        {
            if (_rig == null || _rig.centerEyeAnchor == null) return;
            var forward = Vector3.ProjectOnPlane(_rig.centerEyeAnchor.forward, Vector3.up);
            if (forward.sqrMagnitude > 0.1f) _hipRotation = Quaternion.LookRotation(forward);

            foreach (var item in _items)
            {
                if (item.Grab == null) continue;
                UpdateSocket(item);
                bool equipped = item.Equipment.Equipped;
                if (item.Grab.enabled != equipped)
                {
                    item.Grab.enabled = equipped;
                    item.Snap.enabled = equipped;
                    if (equipped) RequestHolster(item);
                }
                if (item.Controller == null) continue;
                if (!item.Controller.IsConnected)
                {
                    Release(item);
                    continue;
                }

                bool trigger = TriggerPressed(item.Controller);
                if (trigger && !item.Trigger)
                {
                    item.Using = true;
                    item.Equipment.OnUsePressed();
                }
                else if (!trigger && item.Using)
                {
                    item.Using = false;
                    item.Equipment.OnUseReleased(cancelled: false);
                }
                item.Trigger = trigger;
            }
        }

        private void UpdateSocket(Item item)
        {
            if (_rig.centerEyeAnchor == null) return;
            item.Socket.transform.SetPositionAndRotation(
                _rig.centerEyeAnchor.position + _hipRotation * item.HipOffset, _hipRotation * item.HipRotation);
        }

        private static bool TriggerPressed(IController controller) =>
            controller.IsButtonUsageAnyActive(ControllerButtonUsage.TriggerButton);

        private static void RequestHolster(Item item)
        {
            // Use the SDK's selection override so release works even when the hand is far from the hip.
            item.Snap.SetComputeCandidateOverride(() => item.Socket, true);
            item.Snap.SetComputeShouldSelectOverride(() => true, true);
        }

        private static void Release(Item item)
        {
            if (item.Controller == null) return;
            if (item.Using) item.Equipment.OnUseReleased(cancelled: true);
            item.Equipment.OnHeldChanged(false);
            item.Controller = null;
            item.Using = false;
        }

        private void OnDisable()
        {
            foreach (var item in _items) Release(item);
        }
    }
}
