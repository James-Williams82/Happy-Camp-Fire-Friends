using UnityEngine;
using PredatorModuleNS;

namespace PredatorModuleNS
{
    public class HideSpot : MonoBehaviour
    {
        public Transform hidePoint;

        bool isHiding = false;
        FPSController controller;
        RaycastHit hit;

        void Update()
        {
            if (isHiding && Input.GetKeyDown(KeyCode.W)) 
            {
                if (Physics.Raycast(controller.playerCamera.transform.position, controller.playerCamera.transform.forward, out hit, 4, Physics.AllLayers)) {
                    return;
                }

                controller.transform.position += controller.playerCamera.transform.forward * 4f;
                controller.HideSpot(false);
                isHiding = false;
            }
        }

        void OnTriggerEnter(Collider col) 
        {
            if (isHiding) return;

            if (col.CompareTag("Player")) {
                controller = col.GetComponent<FPSController>();

                if (controller == null) {
                    return;
                }

                controller.HideSpot(true);
                col.transform.position = hidePoint.position;

                isHiding = true;
            }
        }

        void OnTriggerExit(Collider col) 
        {
            if (col.CompareTag("Player")) {
                controller = null;
            }
        }
    }
}