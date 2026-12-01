using UnityEngine;

namespace JustSmash
{
    public static class HitEnvelope
    {
        // Gameplay calibration from the original production rig in Boot; never sample the equipped mesh.
        const float MaxReach = .573949456f + .38f - .012f;
        public static string Failure(Transform actorRoot, Vector3 point, string stroke)
        {
            Vector3 p = actorRoot.InverseTransformPoint(point);
            bool high = stroke == "Smash" || stroke == "Clear" || stroke == "Drop";
            if (p.y < (high ? 1.45f : .25f)) return "Kok terlalu rendah untuk " + Label(stroke);
            if (p.y > (high ? 2.8f : 1.9f)) return "Kok terlalu tinggi untuk " + Label(stroke);
            float sx = p.x < -.1f ? Mathf.Lerp(.183f, -.05f, Mathf.Clamp01((-p.x - .1f) / .45f)) : .183f;
            float sz = p.z < 0 ? Mathf.Lerp(-.018f, -.05f, Mathf.Clamp01(-p.z / .45f)) : -.018f;
            var shoulder = actorRoot.TransformPoint(new Vector3(sx, high ? 1.46f : 1.34f, sz));
            return Vector3.Distance(point, shoulder) < MaxReach ? "" : "Di luar jangkauan";
        }
        static string Label(string stroke) => stroke == "Clear" ? "lob" : stroke.ToLowerInvariant();
    }
}
