using System;
using UnityEngine;

namespace WindyIslands.Preview
{
    public sealed class UprightAnimal : MonoBehaviour
    {
        [SerializeField] Transform torso;
        [SerializeField] Transform head;
        [SerializeField] Transform leftArm;
        [SerializeField] Transform rightArm;
        [SerializeField] Transform leftLeg;
        [SerializeField] Transform rightLeg;
        [SerializeField] Transform tail;

        [Serializable]
        struct JointPose
        {
            public Quaternion Rest;
            public Quaternion ActorToParent;

            public JointPose(Transform joint, Transform actor)
            {
                Rest = joint.localRotation;
                ActorToParent = Quaternion.Inverse(joint.parent.rotation) * actor.rotation;
            }
        }

        [SerializeField] JointPose[] restPose;

        [SerializeField] Transform modelRoot;
        [SerializeField] Transform leftSole;
        [SerializeField] Transform rightSole;
        [SerializeField] Vector3 groundedRest;
        [SerializeField] float relaxedArmRoll = 11f;

        public Transform ModelRoot => modelRoot;
        public Transform HeadJoint => head;
        public Transform TorsoJoint => torso;

        float gait;
        float strideBlend;
        float groundOffset;

        public void Configure(Transform body, Transform skull, Transform armL, Transform armR,
            Transform legL, Transform legR, Transform raccoonTail, float relaxedArmRoll = 11f)
        {
            torso = body;
            head = skull;
            leftArm = armL;
            rightArm = armR;
            leftLeg = legL;
            rightLeg = legR;
            tail = raccoonTail;
            this.relaxedArmRoll = relaxedArmRoll;
            var joints = tail
                ? new[] { torso, head, leftArm, rightArm, leftLeg, rightLeg, tail }
                : new[] { torso, head, leftArm, rightArm, leftLeg, rightLeg };
            restPose = Array.ConvertAll(joints, joint => new JointPose(joint, transform));
        }

        public void ConfigureGrounding(Transform model, Transform soleL, Transform soleR)
        {
            modelRoot = model;
            leftSole = soleL;
            rightSole = soleR;
            groundedRest = model.localPosition;
        }

        public void PlaceFeet(float dt, bool grounded)
        {
            if (!modelRoot) return;
            float desired = 0;
            if (grounded)
            {
                bool left = TryGroundGap(leftSole, out float leftGap);
                bool right = TryGroundGap(rightSole, out float rightGap);
                if (left || right)
                    desired = Mathf.Clamp(groundOffset + (left && right ? Mathf.Max(leftGap, rightGap)
                        : left ? leftGap : rightGap), -.22f, .22f);
            }

            groundOffset = Mathf.MoveTowards(groundOffset, desired, (grounded ? 4.8f : 3.6f) * dt);
            modelRoot.localPosition = groundedRest + Vector3.up * groundOffset;
        }

        static bool TryGroundGap(Transform sole, out float gap)
        {
            Vector3 point = sole.position;
            if (Physics.Raycast(point + Vector3.up * .27f, Vector3.down, out RaycastHit ground, .52f, 1)
                && ground.normal.y > .65f)
            {
                gap = ground.point.y - point.y;
                return true;
            }
            gap = 0;
            return false;
        }

        public void FitCostume(Transform outfit)
        {
            // Keep the established costume silhouette and attach the moving pieces to their joints.
            Transform headwear = null;
            Transform bootL = null;
            Transform bootR = null;
            var pieces = outfit.GetComponentsInChildren<MeshRenderer>(true);
            foreach (var piece in pieces)
            {
                Transform item = piece.transform;
                Vector3 position = transform.InverseTransformPoint(item.position);
                if (position.y > .98f)
                {
                    if (position.z < .19f)
                        item.position += transform.up * .065f;
                    item.SetParent(headwear ??= Attachment(outfit, head, "Headwear"), true);
                }
                else if (position.y < .24f && position.x < -.10f)
                    item.SetParent(bootL ??= Attachment(outfit, leftLeg, "Left boot"), true);
                else if (position.y < .24f && position.x > .10f)
                    item.SetParent(bootR ??= Attachment(outfit, rightLeg, "Right boot"), true);
            }
        }

        // Each costume owns its renderers, so changing outfit still toggles every accessory.
        Transform Attachment(Transform outfit, Transform bone, string label)
        {
            var attachment = new GameObject(label).transform;
            attachment.SetParent(outfit, false);
            attachment.position = bone.position;
            attachment.rotation = bone.rotation;
            var link = attachment.gameObject.AddComponent<AnimalCostumeAttachment>();
            link.SetBone(bone);
            return attachment;
        }

        public void Animate(float dt, float pace, bool airborne, bool glide)
        {
            strideBlend = Mathf.MoveTowards(strideBlend, airborne ? 0 : Mathf.Clamp01(pace / 3.1f), dt * 8);
            gait = Mathf.Repeat(gait + pace * dt * 2.7f, 2 * Mathf.PI);
            float swing = Mathf.Sin(gait) * strideBlend;
            float lean = glide ? 13 : airborne ? -4 : strideBlend * 1.8f;
            float blend = 1 - Mathf.Exp(-16f * dt);
            SetPose(torso, 0, lean, Mathf.Cos(gait) * strideBlend * 3, swing * 2, blend);
            SetPose(head, 1, glide ? -lean * .25f : -lean * .18f, -swing * 2, -swing * 2, blend);
            float armRoll = glide ? -29 : airborne ? 13 : Mathf.Lerp(relaxedArmRoll, Mathf.Min(6, relaxedArmRoll + 4), strideBlend);
            SetPose(leftArm, 2, glide ? -57 : airborne ? -27 : -4 - swing * 24, 0, -armRoll, blend);
            SetPose(rightArm, 3, glide ? -57 : airborne ? -27 : -4 + swing * 24, 0, armRoll, blend);
            SetPose(leftLeg, 4, glide ? 26 : airborne ? -20 : swing * 31, 0, 0, blend);
            SetPose(rightLeg, 5, glide ? 26 : airborne ? 12 : -swing * 31, 0, 0, blend);
            if (tail) SetPose(tail, 6, glide ? -10 : 0, swing * 16, 0, blend);
        }

        void SetPose(Transform joint, int index, float pitch, float yaw, float roll, float blend)
        {
            JointPose pose = restPose[index];
            Quaternion rotation = pose.ActorToParent * Quaternion.Euler(pitch, yaw, roll)
                * Quaternion.Inverse(pose.ActorToParent) * pose.Rest;
            joint.localRotation = Quaternion.Slerp(joint.localRotation, rotation, blend);
        }
    }
}
