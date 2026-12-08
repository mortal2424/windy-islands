using UnityEngine;

namespace WindyIslands.Preview
{
    public sealed class AnimalCostumeAttachment : MonoBehaviour
    {
        [SerializeField] Transform bone;

        [SerializeField] Transform visualRoot;
        [SerializeField] Quaternion restBone;
        [SerializeField] Vector3 anchorRest;
        [SerializeField] Vector3 modelRest;

        public void SetBone(Transform joint) => bone = joint;

        public void SetRotationDriver(Transform joint, Transform model)
        {
            bone = joint;
            visualRoot = model;
            restBone = Quaternion.Inverse(transform.parent.rotation) * bone.rotation;
            anchorRest = transform.localPosition;
            modelRest = transform.parent.InverseTransformPoint(model.position);
        }

        void LateUpdate()
        {
            if (!visualRoot)
            {
                transform.SetPositionAndRotation(bone.position, bone.rotation);
                return;
            }

            Transform reference = transform.parent;
            transform.localRotation = Quaternion.Inverse(reference.rotation) * bone.rotation * Quaternion.Inverse(restBone);
            transform.localPosition = anchorRest + reference.InverseTransformPoint(visualRoot.position) - modelRest;
        }
    }
}
