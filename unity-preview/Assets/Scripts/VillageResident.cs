using UnityEngine;

namespace WindyIslands.Preview
{
    public sealed class VillageResident : MonoBehaviour
    {
        public enum Motion { Walk, Hop, Peck, Swim }

        [SerializeField] Vector3[] route;
        [SerializeField] Transform body;
        [SerializeField] Transform head;
        [SerializeField] Transform[] limbs;
        [SerializeField] Motion motion;
        [SerializeField] float speed;
        [SerializeField] float phase;
        [SerializeField] float waterLevel;
        [SerializeField] string greeting;

        int next;
        float pauseUntil;
        float stride;
        float checkGroundAt;
        float ground;
        float idle;

        public bool CanTalk => !string.IsNullOrEmpty(greeting);
        public string Greeting => greeting;

        public void Configure(Vector3[] waypoints, Transform rig, Transform face, Transform[] legs,
            Motion movement, float pace, float offset, string line)
        {
            route = waypoints;
            body = rig;
            head = face;
            limbs = legs;
            motion = movement;
            speed = pace;
            phase = offset;
            greeting = line;
            waterLevel = waypoints[0].y;
            transform.position = waypoints[0];
        }

        void Start()
        {
            next = 1 % route.Length;
            ground = transform.position.y;
            pauseUntil = Time.time + phase * .38f;
        }

        public void Greet(Vector3 visitor)
        {
            pauseUntil = Time.time + 3.5f;
            Vector3 direction = Vector3.ProjectOnPlane(visitor - transform.position, Vector3.up);
            if (direction.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(direction);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float now = Time.time;
            bool walking = now >= pauseUntil && route.Length > 1;
            if (walking)
            {
                Vector3 position = transform.position;
                Vector3 direction = Vector3.ProjectOnPlane(route[next] - position, Vector3.up);
                if (direction.sqrMagnitude < .035f)
                {
                    next = (next + 1) % route.Length;
                    if (motion != Motion.Swim) pauseUntil = now + .45f + Mathf.Repeat(phase + next * .93f, 2.2f);
                }
                else
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), dt * 6f);
                    position += Vector3.ClampMagnitude(direction, speed * dt);
                    if (motion == Motion.Swim) ground = waterLevel;
                    else if (now >= checkGroundAt)
                    {
                        checkGroundAt = now + .12f;
                        if (Physics.Raycast(position + Vector3.up * .6f, Vector3.down, out RaycastHit floor,
                            1.4f, 1, QueryTriggerInteraction.Ignore))
                            ground = floor.point.y;
                    }
                    position.y = Mathf.MoveTowards(position.y, ground, dt * 3f);
                    transform.position = position;
                }
                stride += dt * (motion == Motion.Swim ? 4f : 9f) * speed;
            }

            idle = Mathf.MoveTowards(idle, walking ? 0f : 1f, dt * 5f);
            float swing = Mathf.Sin(stride) * (1f - idle);
            float bob = motion == Motion.Swim ? .023f * Mathf.Sin(now * 4.7f + phase) :
                Mathf.Abs(swing) * (motion == Motion.Hop ? .10f : .031f);
            body.localPosition = Vector3.up * bob;
            for (int limb = 0; limb < limbs.Length; limb++)
            {
                int side = limb % 2 == 0 ? 1 : -1;
                float angle = motion == Motion.Hop ? 29f * swing : side * 27f * swing;
                limbs[limb].localRotation = Quaternion.Euler(limb < 2 ? angle : -angle, 0, 0);
            }

            float nod = motion == Motion.Peck ? idle * Mathf.Pow(Mathf.Max(0, Mathf.Sin(now * 2.3f + phase)), 6f) * 38f : 0f;
            head.localRotation = Quaternion.Euler(nod + Mathf.Sin(now * 1.9f + phase) * 3.5f,
                Mathf.Sin(now * 1.06f + phase) * (5f + idle * 11f), 0f);
        }
    }
}
