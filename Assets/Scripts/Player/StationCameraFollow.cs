using UnityEngine;

namespace MisrPetroleum.Player
{
    public class StationCameraFollow : MonoBehaviour
    {
        public Transform Target;
        public Vector3 Offset = new Vector3(0f, 16f, -16f);
        public float SmoothSpeed = 6f;

        private void LateUpdate()
        {
            if (Target == null) return;
            Vector3 desired = Target.position + Offset;
            transform.position = Vector3.Lerp(transform.position, desired, Time.deltaTime * SmoothSpeed);
            transform.LookAt(Target.position + new Vector3(0f, 1f, 1.5f));
        }
    }
}
