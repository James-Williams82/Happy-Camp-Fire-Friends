using UnityEngine;

namespace Lumi.Samples
{
    [ExecuteAlways]
    public class PositionConstraint : MonoBehaviour
    {
        public Transform targetParent;

        void Update()
        {
            if (targetParent != null)
            {
                transform.position = targetParent.position;
            }
        }
    } 
}

