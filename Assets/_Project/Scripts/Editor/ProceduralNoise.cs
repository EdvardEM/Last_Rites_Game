using UnityEngine;

/// <summary>
/// Shared noise for the editor art bakers (stone floor, gothic pillars, void fog).
/// 2D functions are periodic over u, v in [0, 1) so baked textures tile. Noise3 is plain 3D value
/// noise (not periodic) for mesh displacement.
/// </summary>
public static class ProceduralNoise
{
    public static int Mod(int a, int m) => ((a % m) + m) % m;

    public static float Smooth(float a, float b, float t)
    {
        t = Mathf.Clamp01((t - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    public static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / 16777215f;
        }
    }

    /// <summary>Value noise with period <paramref name="period"/> cells over u, v in [0, 1).</summary>
    public static float ValueNoise(float u, float v, int period, int seed)
    {
        float x = u * period, y = v * period;
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        int ax = Mod(x0, period), bx = Mod(x0 + 1, period);
        int ay = Mod(y0, period), by = Mod(y0 + 1, period);
        float a = Hash(ax, ay, seed), b = Hash(bx, ay, seed);
        float c = Hash(ax, by, seed), d = Hash(bx, by, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    /// <summary>Tileable fractal noise, 0..1.</summary>
    public static float Fbm(float u, float v, int basePeriod, int octaves, int seed)
    {
        float sum = 0f, amp = 0.5f, norm = 0f;
        int period = basePeriod;
        for (int o = 0; o < octaves; o++)
        {
            sum += amp * ValueNoise(u, v, period, seed + o * 101);
            norm += amp;
            amp *= 0.5f;
            period *= 2;
        }
        return sum / norm;
    }

    public static float Hash3(int x, int y, int z, int seed) => Hash(x * 73856093 ^ z * 19349663, y, seed);

    /// <summary>3D value noise, 0..1. Same position -> same value (split vertices stay welded).</summary>
    public static float Noise3(Vector3 p, int seed)
    {
        int x0 = Mathf.FloorToInt(p.x), y0 = Mathf.FloorToInt(p.y), z0 = Mathf.FloorToInt(p.z);
        float fx = p.x - x0, fy = p.y - y0, fz = p.z - z0;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        fz = fz * fz * (3f - 2f * fz);
        float Lx(int y, int z) => Mathf.Lerp(Hash3(x0, y, z, seed), Hash3(x0 + 1, y, z, seed), fx);
        float a = Mathf.Lerp(Lx(y0, z0), Lx(y0 + 1, z0), fy);
        float b = Mathf.Lerp(Lx(y0, z0 + 1), Lx(y0 + 1, z0 + 1), fy);
        return Mathf.Lerp(a, b, fz);
    }

    /// <summary>3D fractal noise, 0..1.</summary>
    public static float Fbm3(Vector3 p, int octaves, int seed)
    {
        float sum = 0f, amp = 0.5f, norm = 0f;
        for (int o = 0; o < octaves; o++)
        {
            sum += amp * Noise3(p, seed + o * 101);
            norm += amp;
            amp *= 0.5f;
            p *= 2.03f;
        }
        return sum / norm;
    }
}
