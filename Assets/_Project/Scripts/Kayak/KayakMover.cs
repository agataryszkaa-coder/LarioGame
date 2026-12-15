using UnityEngine;

namespace CleanWaters.Kayak
{
    /// <summary>
    /// The "boat brain". Knows nothing about paddles or thumbsticks: it only accepts pushes
    /// (<see cref="AddPaddleForce"/>) or a simple-mode drive request (<see cref="SetSimpleDrive"/>),
    /// and keeps the boat behaving like a kayak: no sideways sliding, capped speed and turn rate.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [DefaultExecutionOrder(100)] // after blades and input, so this step's pushes are collected first
    public class KayakMover : MonoBehaviour
    {
        [SerializeField] KayakSettings settings;

        [Tooltip("Set by the chosen character later (Rune gentle, Bob strong). Multiplies push and top speed.")]
        [SerializeField, Min(0.1f)] float speedMultiplier = 1.3f;

        Rigidbody body;
        Vector3 pendingForce;   // pushes collected this physics step
        float pendingTorqueY;
        Vector3 pendingWaterFlow; // moving water under the boat this step (currents, wakes)
        Vector2 simpleDrive;   // x = turn (-1..1), y = forward (-1..1)
        bool hasSimpleDrive;

        public KayakSettings Settings => settings;
        public Rigidbody Body => body;

        public float SpeedMultiplier
        {
            get => speedMultiplier;
            set => speedMultiplier = Mathf.Max(0.3f, value);
        }

        /// <summary>Forward speed in m/s (negative when going backwards).</summary>
        public float ForwardSpeed => Vector3.Dot(body.linearVelocity, transform.forward);

        /// <summary>Turn speed around the vertical axis in degrees per second (positive = turning right).</summary>
        public float TurnSpeed => body.angularVelocity.y * Mathf.Rad2Deg;

        float MaxSpeed => settings.maxSpeed * speedMultiplier;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            if (settings == null)
            {
                Debug.LogError($"{name}: KayakMover has no KayakSettings assigned.", this);
                enabled = false;
                return;
            }

            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate; // VR: without this the world jitters
            body.constraints = RigidbodyConstraints.FreezePositionY
                               | RigidbodyConstraints.FreezeRotationX
                               | RigidbodyConstraints.FreezeRotationZ;
            ApplyBodySettings();
        }

        /// <summary>
        /// Push the boat at a world point (like Rigidbody.AddForceAtPosition). An off-centre push
        /// also turns the boat, which is how "paddle left = turn right" happens for free.
        /// Call from FixedUpdate. Pushes are collected and applied in this script's FixedUpdate,
        /// right before the speed and turn caps, so the caps are never overshot.
        /// </summary>
        public void AddPaddleForce(Vector3 worldPoint, Vector3 force)
        {
            if (!enabled) return;
            force.y = 0f;
            force *= speedMultiplier;
            pendingForce += force;
            pendingTorqueY += Vector3.Cross(worldPoint - body.worldCenterOfMass, force).y;
        }

        /// <summary>
        /// Push or turn from the lake itself (the Colico breeze), not from the player.
        /// Not boosted by the character's speed. Call from FixedUpdate. Callers check the
        /// "waves" comfort setting (<see cref="Core.ComfortSettings.WavesOn"/>) first.
        /// </summary>
        public void AddLakeForce(Vector3 force, float torqueY = 0f)
        {
            if (!enabled || body.isKinematic) return;
            force.y = 0f;
            pendingForce += force;
            pendingTorqueY += torqueY;
        }

        /// <summary>
        /// The water under the boat moves (current, ferry wake), m/s. The boat is carried along with it,
        /// sideways too (the keel grips the water, not the lake bottom); paddling still works on top.
        /// Call from FixedUpdate every step while it applies. Callers check the "waves" comfort setting first.
        /// </summary>
        public void AddWaterFlow(Vector3 velocity)
        {
            if (!enabled || body.isKinematic) return;
            velocity.y = 0f;
            pendingWaterFlow += velocity;
        }

        /// <summary>The water flow applied in the last physics step (tests).</summary>
        public Vector3 LastWaterFlow { get; private set; }

        /// <summary>
        /// Simple mode: ask for a forward speed and turn rate as fractions of the caps.
        /// x = turn (-1 left .. 1 right), y = forward (-1 .. 1). Call every frame while active.
        /// </summary>
        public void SetSimpleDrive(Vector2 input)
        {
            simpleDrive = Vector2.ClampMagnitude(input, 1f);
            hasSimpleDrive = true;
        }

        public void ClearSimpleDrive()
        {
            simpleDrive = Vector2.zero;
            hasSimpleDrive = false;
        }

        /// <summary>True while the boat is held still (sorting dock, cutscenes).</summary>
        public bool IsFrozen => body.isKinematic;

        /// <summary>Hold the boat still (no pushes, no drift) or release it.</summary>
        public void SetFrozen(bool frozen)
        {
            if (frozen)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            body.isKinematic = frozen;
            pendingForce = Vector3.zero;
            pendingTorqueY = 0f;
        }

        /// <summary>
        /// Jump to a new spot. Only do this while the screen is black (fade), never in view:
        /// moving the player's view without them paddling makes people sick.
        /// </summary>
        public void TeleportTo(Vector3 position, Quaternion rotation)
        {
            position.y = transform.position.y;
            float yaw = rotation.eulerAngles.y;
            rotation = Quaternion.Euler(0f, yaw, 0f);

            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            body.position = position;
            body.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
            pendingForce = Vector3.zero;
            pendingTorqueY = 0f;
        }

        void FixedUpdate()
        {
            Vector3 water = pendingWaterFlow;
            pendingWaterFlow = Vector3.zero;
            LastWaterFlow = water;

            if (body.isKinematic)
            {
                pendingForce = Vector3.zero;
                pendingTorqueY = 0f;
                return;
            }

            // Re-applied every step so tuning the settings asset in Play mode takes effect at once.
            ApplyBodySettings();

            ApplyPendingPushes(Time.fixedDeltaTime);

            if (hasSimpleDrive)
                ApplySimpleDrive(Time.fixedDeltaTime);

            // Carried by moving water: balances the drag toward still water, so with no paddling the
            // boat settles at the water's speed.
            if (water != Vector3.zero)
                body.linearVelocity += water * (settings.linearDamping * Time.fixedDeltaTime);

            RemoveSidewaysSlide(Time.fixedDeltaTime, water);
            CapSpeed();
            CapTurn();
        }

        void ApplyBodySettings()
        {
            body.mass = settings.mass;
            body.linearDamping = settings.linearDamping;
            body.angularDamping = settings.angularDamping;
        }

        void ApplyPendingPushes(float dt)
        {
            // Same result as AddForceAtPosition for a boat that can only turn around Y.
            body.linearVelocity += pendingForce / body.mass * dt;
            float inertiaY = Mathf.Max(body.inertiaTensor.y, 0.01f);
            body.angularVelocity += new Vector3(0f, pendingTorqueY / inertiaY * dt, 0f);
            pendingForce = Vector3.zero;
            pendingTorqueY = 0f;
        }

        void ApplySimpleDrive(float dt)
        {
            // Move current forward speed toward the target.
            float targetSpeed = simpleDrive.y * MaxSpeed;
            float newSpeed = Mathf.MoveTowards(ForwardSpeed, targetSpeed, settings.simpleAcceleration * dt);
            Vector3 v = body.linearVelocity;
            v += transform.forward * (newSpeed - ForwardSpeed);
            body.linearVelocity = v;

            // Move current turn speed toward the target.
            float targetTurn = simpleDrive.x * settings.maxTurnSpeed;
            float newTurn = Mathf.MoveTowards(TurnSpeed, targetTurn, settings.simpleTurnAcceleration * dt);
            body.angularVelocity = new Vector3(0f, newTurn * Mathf.Deg2Rad, 0f);
        }

        void RemoveSidewaysSlide(float dt, Vector3 water)
        {
            // The keel grips the water: only sliding sideways THROUGH the water is removed.
            Vector3 local = transform.InverseTransformDirection(body.linearVelocity - water);
            // Frame-rate independent: remove the same share per second whatever the step length.
            float keep = Mathf.Exp(-settings.sidewaysGrip * dt);
            local.x *= keep;
            local.y = 0f;
            body.linearVelocity = transform.TransformDirection(local) + water;
        }

        void CapSpeed()
        {
            Vector3 v = body.linearVelocity;
            float max = MaxSpeed;
            if (v.sqrMagnitude > max * max)
                body.linearVelocity = v.normalized * max;
        }

        void CapTurn()
        {
            float maxRad = settings.maxTurnSpeed * Mathf.Deg2Rad;
            float y = Mathf.Clamp(body.angularVelocity.y, -maxRad, maxRad);
            body.angularVelocity = new Vector3(0f, y, 0f);
        }
    }
}
