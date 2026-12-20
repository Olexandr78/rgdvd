using UnityEngine;

namespace RGDVD
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class VehicleController : MonoBehaviour
    {
        [Header("Arcade handling")]
        [SerializeField] private float engineForce = 11500f;
        [SerializeField] private float reverseForce = 6200f;
        [SerializeField] private float steeringTorque = 5200f;
        [SerializeField] private float lateralGrip = 7.5f;
        [SerializeField] private float handbrakeGrip = 2.1f;
        [SerializeField] private float maxSpeedKmh = 245f;
        [SerializeField] private Transform visualChassis;
        [SerializeField] private Transform[] wheels;
        [SerializeField] private Transform[] frontWheels;

        private Rigidbody body;
        private float steer;
        private float throttle;
        private float brake;
        private bool handbrake;
        private float wheelSpin;

        public float SpeedKmh => body == null ? 0f : body.velocity.magnitude * 3.6f;
        public int Gear => Mathf.Clamp(Mathf.FloorToInt(SpeedKmh / 42f) + 1, 1, 6);
        public float Rpm => Mathf.Lerp(900f, 7200f, Mathf.Clamp01((SpeedKmh % 42f) / 42f));

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.mass = 1420f;
            body.drag = 0.035f;
            body.angularDrag = 2.4f;
            body.centerOfMass = new Vector3(0f, -0.42f, 0.05f);
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        private void Update()
        {
            throttle = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f;
            brake = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f;
            float targetSteer = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) targetSteer = -1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) targetSteer = 1f;
            steer = Mathf.MoveTowards(steer, targetSteer, Time.deltaTime * 3.8f);
            handbrake = Input.GetKey(KeyCode.Space);
            UpdateVisuals();
        }

        private void FixedUpdate()
        {
            Vector3 forward = transform.forward;
            float speed = body.velocity.magnitude;
            if (throttle > 0f && SpeedKmh < maxSpeedKmh)
                body.AddForce(forward * engineForce * throttle, ForceMode.Force);
            if (brake > 0f)
            {
                if (Vector3.Dot(body.velocity, forward) > 1f)
                    body.AddForce(-forward * 14500f * brake, ForceMode.Force);
                else
                    body.AddForce(-forward * reverseForce * brake, ForceMode.Force);
            }

            float speedFactor = Mathf.Clamp01(speed / 5f);
            body.AddTorque(Vector3.up * steer * steeringTorque * speedFactor, ForceMode.Force);

            Vector3 localVelocity = transform.InverseTransformDirection(body.velocity);
            float grip = handbrake ? handbrakeGrip : lateralGrip;
            Vector3 lateralCorrection = -transform.right * localVelocity.x * grip * body.mass;
            body.AddForce(lateralCorrection, ForceMode.Force);
            if (handbrake && speed > 3f)
                body.AddTorque(Vector3.up * steer * 1700f, ForceMode.Force);

            body.AddForce(-body.velocity * 0.018f, ForceMode.Force);
        }

        private void UpdateVisuals()
        {
            if (visualChassis != null)
            {
                float speedFactor = Mathf.Clamp01(SpeedKmh / 150f);
                float roll = -steer * speedFactor * (handbrake ? 7f : 3.2f);
                float pitch = (brake - throttle) * speedFactor * 2.2f;
                visualChassis.localRotation = Quaternion.Lerp(
                    visualChassis.localRotation,
                    Quaternion.Euler(pitch, 0f, roll), Time.deltaTime * 5f);
            }

            wheelSpin += SpeedKmh * Time.deltaTime * 2.1f;
            if (wheels != null)
                foreach (Transform wheel in wheels)
                    if (wheel != null) wheel.localRotation = Quaternion.Euler(wheelSpin, 0f, 0f);
            if (frontWheels != null)
                foreach (Transform wheel in frontWheels)
                    if (wheel != null)
                        wheel.localRotation = Quaternion.Euler(wheelSpin, steer * 27f, 0f);
        }
    }
}
