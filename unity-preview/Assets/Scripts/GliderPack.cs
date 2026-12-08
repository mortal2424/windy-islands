using UnityEngine;

namespace WindyIslands.Preview
{
    public sealed class GliderPack : MonoBehaviour
    {
        [SerializeField] Transform backpack;
        [SerializeField] Transform flap;
        [SerializeField] Transform canopy;
        [SerializeField] Transform stowedCostumePack;

        const float OpeningTime = .24f;
        const float ClosingTime = .18f;
        float progress;
        bool previewHidden;

        public bool Deployed { get; private set; }

        public void Configure(Transform pack, Transform lid, Transform wing, Transform costumePack)
        {
            backpack = pack;
            flap = lid;
            canopy = wing;
            stowedCostumePack = costumePack;
            ApplyPose();
        }

        public void SetDeployed(bool value) => Deployed = value;

        public void SetPreviewHidden(bool value)
        {
            if (previewHidden == value) return;
            previewHidden = value;
            ApplyPose();
        }

        public void ResetPack()
        {
            Deployed = false;
            progress = 0f;
            ApplyPose();
        }

        void LateUpdate()
        {
            float target = Deployed ? 1f : 0f;
            if (progress == target) return;
            float duration = Deployed ? OpeningTime : ClosingTime;
            progress = Mathf.MoveTowards(progress, target, Time.deltaTime / duration);
            ApplyPose();
        }

        void ApplyPose()
        {
            bool visible = !previewHidden && (Deployed || progress > 0f);
            backpack.gameObject.SetActive(visible);
            if (stowedCostumePack) stowedCostumePack.gameObject.SetActive(!visible);

            float opening = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.12f, 1f, progress));
            canopy.gameObject.SetActive(opening > 0f);
            canopy.localScale = new Vector3(Mathf.Lerp(.04f, 1f, opening),
                Mathf.Lerp(.08f, 1f, opening), Mathf.Lerp(.05f, 1f, opening));
            flap.localRotation = Quaternion.Euler(110f * Mathf.SmoothStep(0f, 1f,
                Mathf.InverseLerp(0f, .55f, progress)), 0f, 0f);
        }
    }
}
