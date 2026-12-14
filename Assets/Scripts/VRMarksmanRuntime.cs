using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Profiling;

public enum FireMode { Semi, Burst, FullAuto }

[Serializable]
public struct WeaponSettings
{
    public float roundsPerMinute;
    public int magazineSize;
    public int burstCount;
    public float mass;
    public float muzzleVelocity;
    public float recoil;
}


[CreateAssetMenu(menuName = "VR Marksman/Weapon Definition")]
public class WeaponDefinition : ScriptableObject
{
	[Header("Weapon Information")]
	public string weaponName = "Weapon Name";

	[Header("Weapon Settings")]
	public WeaponSettings settings;

	[Header("Ballistics")]
	public GameObject bulletPrefab;
	public float damage = 35f;
	public float bulletLifetime = 5f;

	[Header("Firing")]
	public FireMode defaultFireMode = FireMode.Semi;
}


public sealed class FireModeStateMachine
{
    public FireMode Mode { get; private set; }
    public int ChamberedRound { get; private set; }
    public int MagazineRoundCount { get; private set; }
    public bool IsReloading { get; private set; }
    public bool IsJammed { get; private set; }

    private readonly float roundsPerMinute;
    private readonly int burstCount;
    private readonly int magazineSize;
    private float nextShotTime;
    private int burstRemaining;

    public FireModeStateMachine(FireMode mode, float rpm, int burstCount, int magazineSize)
    {
        Mode = mode;
        this.roundsPerMinute = rpm;
        this.burstCount = burstCount;
        this.magazineSize = magazineSize;
        MagazineRoundCount = magazineSize;
        ChamberedRound = 1;
    }

    public void SetMode(FireMode mode)
    {
        if (!IsReloading)
            Mode = mode;
    }

    public void StartReload()
    {
        if (IsReloading)
            return;
        IsReloading = true;
    }

    public void FinishReload()
    {
        MagazineRoundCount = magazineSize;
        ChamberedRound = 1;
        IsReloading = false;
        IsJammed = false;
    }

    public void RackSlide()
    {
        if (IsJammed)
            IsJammed = false;
        if (ChamberedRound == 0 && MagazineRoundCount > 0)
        {
            ChamberedRound = 1;
            MagazineRoundCount--;
        }
    }

    public bool TryFire(float time)
    {
        if (IsReloading || IsJammed)
            return false;
        if (time < nextShotTime || ChamberedRound <= 0)
            return false;

        float interval = 60f / Mathf.Max(1f, roundsPerMinute);
        if (Mode == FireMode.Semi && burstRemaining != 0)
            return false;

        ChamberedRound = 0;
        MagazineRoundCount = Mathf.Max(0, MagazineRoundCount);

        if (Mode == FireMode.Burst)
        {
            burstRemaining = burstRemaining > 0 ? burstRemaining - 1 : burstCount - 1;
        }

        nextShotTime = time + interval;
        return true;
    }

    public void ConsumeChamber() => ChamberedRound = 0;

    public void OnShotTriggered()
    {
        if (MagazineRoundCount > 0)
        {
            MagazineRoundCount--;
            ChamberedRound = 1;
        }
    }

    public void SimulateJam() => IsJammed = true;
}

public static class BallisticsMath
{
    public static Vector3 CalculateVelocity(Vector3 startVelocity, Vector3 wind, float deltaTime)
    {
        return startVelocity + (Physics.gravity + wind) * deltaTime;
    }

    public static Vector3 CalculatePosition(Vector3 position, Vector3 velocity, float deltaTime)
    {
        return position + velocity * deltaTime;
    }

    public static float DamageAfterSurface(float damage, SurfaceBehavior.SurfaceType surface, bool ricochet)
    {
        float multiplier = surface switch
        {
            SurfaceBehavior.SurfaceType.Wood => 0.75f,
            SurfaceBehavior.SurfaceType.Metal => 0.5f,
            SurfaceBehavior.SurfaceType.Glass => 0.95f,
            _ => 1f
        };
        return ricochet ? damage * multiplier * 0.35f : damage * multiplier;
    }
}

[BurstCompile]
public struct BulletTrajectoryJob : IJobParallelFor
{
    [ReadOnly] public NativeArray<Vector3> startPositions;
    [ReadOnly] public NativeArray<Vector3> startVelocities;
    [ReadOnly] public Vector3 gravity;
    [ReadOnly] public Vector3 wind;
    [WriteOnly] public NativeArray<Vector3> endPositions;
    [WriteOnly] public NativeArray<Vector3> endVelocities;

    public void Execute(int index)
    {
        Vector3 velocity = startVelocities[index] + (gravity + wind) * 0.016666668f;
        endVelocities[index] = velocity;
        endPositions[index] = startPositions[index] + velocity * 0.016666668f;
    }
}

public class SurfaceBehavior : MonoBehaviour
{
    public enum SurfaceType { Default, Wood, Metal, Glass }
    [SerializeField] private SurfaceType surfaceType;

    public SurfaceType Type => surfaceType;

    public bool ResolveHit(Ray ray, Vector3 hitPoint, Vector3 hitNormal)
    {
        bool ricochet = Vector3.Dot(ray.direction, hitNormal) > -0.35f;
        if (ricochet && surfaceType == SurfaceType.Metal)
            return true;
        return surfaceType == SurfaceType.Glass;
    }
}

public sealed class ObjectPool<T> where T : class
{
    private readonly T[] items;
    private readonly bool[] inUse;
    private readonly Func<T> create;
    private int cursor;

    public int Count => items.Length;

    public ObjectPool(int count, Func<T> create)
    {
        items = new T[count];
        inUse = new bool[count];
        this.create = create;
        for (int i = 0; i < count; i++)
            items[i] = create();
    }

    public bool TryGet(out T item)
    {
        for (int i = 0; i < items.Length; i++)
        {
            int index = (cursor + i) % items.Length;
            if (!inUse[index])
            {
                inUse[index] = true;
                cursor = (index + 1) % items.Length;
                item = items[index];
                return true;
            }
        }
        item = null;
        return false;
    }

    public void Return(T item)
    {
        for (int i = 0; i < items.Length; i++)
        {
            if (ReferenceEquals(items[i], item))
            {
                inUse[i] = false;
                return;
            }
        }
    }
}

public class ProfilerScope : IDisposable
{
    private readonly string name;

    public ProfilerScope(string name)
    {
        this.name = name;
        Profiler.BeginSample(name);
    }

    public void Dispose() => Profiler.EndSample();
}
