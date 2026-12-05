using UnityEngine;

namespace Lumi.Samples
{
    public class Rotator : MonoBehaviour
    {
        public Vector3 axis;
        public float amount = 1f;
        void Update()
        {
            transform.Rotate(axis, Time.deltaTime * amount);
        }
    } 
}

