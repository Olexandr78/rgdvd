using UnityEngine;

namespace RGDVD
{
    public sealed class ChaseCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float distance = 8.5f;
        [SerializeField] private float height = 3.3f;
        [SerializeField] private float lookAhead = 4.2f;
        [SerializeField] private float followSharpness = 5.5f;
        [SerializeField] private float rotationSharpness = 7f;
        private Rigidbody targetBody;
        private Camera cam;

        public void SetTarget(Transform value)
        {
            target = value;
            targetBody = value != null ? value.GetComponent<Rigidbody>() : null;
        }

        private void Awake()
        {
            cam = GetComponent<Camera>();
            if (target != null) targetBody = target.GetComponent<Rigidbody>();
        }

        private void LateUpdate()
        {
            if (target == null) return;
            Vector3 velocity = targetBody != null ? targetBody.velocity : Vector3.zero;
            Vector3 forward = target.forward;
            Vector3 desired = target.position - forward * distance + Vector3.up * height;
            desired += Vector3.ClampMagnitude(velocity, 30f) * 0.10f;
            float positionBlend = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desired, positionBlend);

            Vector3 lookPoint = target.position + forward * lookAhead + Vector3.up * 1.15f;
            Quaternion wantedRotation = Quaternion.LookRotation(lookPoint - transform.position, Vector3.up);
            float rotationBlend = 1f - Mathf.Exp(-rotationSharpness * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, wantedRotation, rotationBlend);

            if (cam != null && targetBody != null)
                cam.fieldOfView = Mathf.Lerp(68f, 82f, Mathf.Clamp01(velocity.magnitude / 48f));
        }
    }
}
