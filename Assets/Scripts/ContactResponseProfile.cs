using UnityEngine;

namespace JustSmash
{
    public static class ContactResponseProfile
    {
        public static Vector3 Offset(Vector3 relative, Vector3 incoming, bool overhead, int forward, float skill)
        {
            var delta = new Vector2(relative.x, relative.z);
            var flight = new Vector2(incoming.x, incoming.z);
            float closest = flight.sqrMagnitude > .0001f ? -Vector2.Dot(delta, flight) / flight.sqrMagnitude : 0f;
            float timing = Mathf.Clamp(closest / .20f, -1f, 1f);
            float height = Mathf.Clamp(((overhead ? 2.1f : 1f) - relative.y) / (overhead ? .7f : .9f), -1f, 1f);
            float deficit = 1f - Mathf.Min(Mathf.Clamp01((1.15f - delta.magnitude) / .55f), 1f - Mathf.Abs(height));
            float side = Mathf.Abs(relative.x) < .05f ? 0f : Mathf.Sign(relative.x * forward);
            float scale = Mathf.Clamp(1f - .005f * (skill - 70f), .85f, 1.345f);
            return new Vector3(.25f * timing + .10f * side * deficit, 0, .35f * timing - .20f * height) * (forward * scale);
        }
    }
}
