using UnityEngine;

namespace WindyIslands.Preview
{
    public sealed class VillageWind : MonoBehaviour
    {
        [SerializeField] Transform[] flags;

        public void Configure(Transform[] pennants) => flags = pennants;

        void Update()
        {
            float t = Time.time;
            for (int i = 0; i < flags.Length; i++)
            {
                float phase = i * .48f;
                flags[i].localRotation = Quaternion.Euler(10f + 12f * Mathf.Sin(t * 2.75f + phase),
                    3f * Mathf.Sin(t * 1.6f + phase), 8f * Mathf.Sin(t * 2.1f + phase));
            }
        }
    }
}
