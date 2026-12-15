using UnityEngine;

namespace CleanWaters.Hazards
{
    /// <summary>
    /// Where floating trash may be pushed (wakes, currents): the open water of the greybox lake,
    /// never onto the town shore (z ≈ 54+) or past the mountains.
    /// </summary>
    public static class LakeBounds
    {
        public const float MaxX = 85f;
        public const float MinZ = -85f;
        public const float MaxZ = 50f;

        public static Vector3 Clamp(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, -MaxX, MaxX);
            p.z = Mathf.Clamp(p.z, MinZ, MaxZ);
            return p;
        }
    }
}
