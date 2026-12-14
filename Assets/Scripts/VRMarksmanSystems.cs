using System;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.InputSystem;

public enum TargetType { Strafing, Popping, ZigZag, Armoured }

public sealed class TargetRuntime
{
    public GameObject View;
    public Transform Transform;
    public TargetType Type;
    public Vector3 Anchor;
    public float Phase;
    public float Health;
}

public class TargetPoolManager : MonoBehaviour
{
    [SerializeField] private int targetCount = 300;
    [SerializeField] private Vector3 rangeCenter = new Vector3(0f, 2f, 18f);
    [SerializeField] private Vector3 rangeSize = new Vector3(16f, 5f, 10f);

    private TargetRuntime[] targets;
    private float elapsed;

    private void Awake()
    {
        targets = new TargetRuntime[targetCount];
        for (int i = 0; i < targetCount; i++)
        {
            GameObject view = GameObject.CreatePrimitive(PrimitiveType.Cube);
            view.name = "Target_" + i;
            view.transform.SetParent(transform);
            view.transform.localScale = new Vector3(0.5f, 0.5f, 0.12f);

            float x = ((i % 20) - 9.5f) * 0.8f;
            float y = 0.8f + ((i / 20) % 15) * 0.45f;
            float z = 12f + (i / 300f) * 8f;

            TargetRuntime target = new TargetRuntime
            {
                View = view,
                Transform = view.transform,
                Type = (TargetType)(i % 4),
                Anchor = rangeCenter + new Vector3(x, y, z),
                Phase = i * 0.37f,
                Health = i % 4 == 3 ? 500f : 100f
            };
            view.transform.position = target.Anchor;
            target.View.GetComponent<Renderer>().material.color = TargetColor(target.Type);
            target.View.AddComponent<HitZone>().Configure(target.Type);
            targets[i] = target;
        }
    }

    private void Update()
    {
        using (new ProfilerScope("VRMarksman.TargetMovement"))
        {
            elapsed += Time.deltaTime;
            for (int i = 0; i < targets.Length; i++)
            {
                TargetRuntime target = targets[i];
                Vector3 position = target.Anchor;
                float wave = elapsed + target.Phase;
                switch (target.Type)
                {
                    case TargetType.Strafing:
                        position.x += Mathf.Sin(wave * 1.2f) * 2f;
                        break;
                    case TargetType.Popping:
                        position.y += Mathf.Max(0f, Mathf.Sin(wave * 1.8f)) * 2f;
                        break;
                    case TargetType.ZigZag:
                        position.x += Mathf.Repeat(wave * 2f, 4f) - 2f;
                        position.y += Mathf.Sin(wave * 3f) * 0.8f;
                        break;
                    case TargetType.Armoured:
                        position.x += Mathf.Sin(wave * 0.7f) * 1.2f;
                        break;
                }
                target.Transform.position = position;
            }
        }
    }

    private static Color TargetColor(TargetType type)
    {
        return type switch
        {
            TargetType.Strafing => Color.cyan,
            TargetType.Popping => Color.green,
            TargetType.ZigZag => Color.yellow,
            _ => Color.red
        };
    }

    public void Hit(GameObject targetView, float damage)
    {
        for (int i = 0; i < targets.Length; i++)
        {
            if (targets[i].View == targetView)
            {
                targets[i].Health -= damage * targets[i].View.GetComponent<HitZone>().DamageMultiplier;
                if (targets[i].Health <= 0f)
                {
                    targets[i].Health = targets[i].Type == TargetType.Armoured ? 500f : 100f;
                    targets[i].View.GetComponent<Renderer>().material.color = Color.black;
                }
                return;
            }
        }
    }
}

public class HitZone : MonoBehaviour
{
    public float DamageMultiplier { get; private set; } = 1f;

    public void Configure(TargetType type)
    {
        DamageMultiplier = type == TargetType.Armoured ? 1.2f : 1f;
    }
}

public struct BulletState
{
    public Vector3 Position;
    public Vector3 Velocity;
    public float Damage;
    public float Lifetime;
}

/*public class BulletPoolManager : MonoBehaviour
{
    [SerializeField] private int bulletCount = 500;
    [SerializeField] private Vector3 wind = new Vector3(0.15f, 0f, 0f);

    private BulletState[] bullets;
    private Transform[] visuals;
    private bool[] active;

    private void Awake()
    {
        bullets = new BulletState[bulletCount];
        visuals = new Transform[bulletCount];
        active = new bool[bulletCount];
    }

    private void Start()
    {
        GameObject bulletPrefab = null;
        GrabbableObject[] weapons = FindObjectsByType<GrabbableObject>(FindObjectsSortMode.None);
        for (int i = 0; i < weapons.Length; i++)
        {
            if (weapons[i].BulletPrefab != null)
            {
                bulletPrefab = weapons[i].BulletPrefab;
                break;
            }
        }

        for (int i = 0; i < bulletCount; i++)
        {
            GameObject view = bulletPrefab != null
                ? Instantiate(bulletPrefab, transform)
                : GameObject.CreatePrimitive(PrimitiveType.Sphere);
            view.name = "Bullet_" + i;
            view.transform.SetParent(transform, false);
            if (bulletPrefab == null)
                view.transform.localScale = Vector3.one * 0.025f;

            Collider[] colliders = view.GetComponentsInChildren<Collider>(true);
            for (int colliderIndex = 0; colliderIndex < colliders.Length; colliderIndex++)
                colliders[colliderIndex].enabled = false;
            view.SetActive(false);
            visuals[i] = view.transform;
        }
    }

    public void Spawn(Vector3 position, Vector3 velocity, float damage)
    {
        for (int i = 0; i < bullets.Length; i++)
        {
            if (active[i])
                continue;
            bullets[i] = new BulletState { Position = position, Velocity = velocity, Damage = damage, Lifetime = 5f };
            active[i] = true;
            visuals[i].position = position;
            visuals[i].gameObject.SetActive(true);
            return;
        }
    }

    private void FixedUpdate()
    {
        using (new ProfilerScope("VRMarksman.BulletSimulation"))
        {
            float dt = Time.fixedDeltaTime;
            for (int i = 0; i < bullets.Length; i++)
            {
                if (!active[i])
                    continue;

                Vector3 previous = bullets[i].Position;
                Vector3 velocity = BallisticsMath.CalculateVelocity(bullets[i].Velocity, wind, dt);
                Vector3 next = BallisticsMath.CalculatePosition(previous, velocity, dt);

                if (Physics.Raycast(previous, next - previous, out RaycastHit hit, (next - previous).magnitude + 0.02f))
                {
                    HitSurface(hit, bullets[i].Damage);
                    active[i] = false;
                    visuals[i].gameObject.SetActive(false);
                    continue;
                }

                bullets[i].Position = next;
                bullets[i].Velocity = velocity;
                bullets[i].Lifetime -= dt;
                visuals[i].position = next;
                if (velocity.sqrMagnitude > 0.001f)
                    visuals[i].rotation = Quaternion.LookRotation(velocity);

                if (bullets[i].Lifetime <= 0f || Mathf.Abs(next.y) > 100f)
                {
                    active[i] = false;
                    visuals[i].gameObject.SetActive(false);
                }
            }
        }
    }

    private void HitSurface(RaycastHit hit, float damage)
    {
        HitZone zone = hit.collider.GetComponent<HitZone>();
        TargetPoolManager pool = FindFirstObjectByType<TargetPoolManager>();
        if (zone != null && pool != null)
            pool.Hit(hit.collider.gameObject, damage);

        SurfaceBehavior surface = hit.collider.GetComponent<SurfaceBehavior>();
        if (surface != null)
            _ = BallisticsMath.DamageAfterSurface(damage, surface.Type, surface.ResolveHit(new Ray(hit.point - hit.normal * 0.02f, hit.normal), hit.point, hit.normal));
    }
}*/

public class VRMarksmanBootstrap : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindFirstObjectByType<VRMarksmanBootstrap>() != null)
            return;
        GameObject root = new GameObject("VR Marksman Systems");
        root.AddComponent<TargetPoolManager>();
        root.AddComponent<BulletPoolManager>();
        root.AddComponent<WeaponManager>();
        root.AddComponent<ReplayRecorder>();
        root.AddComponent<NetworkShotServer>();
        root.AddComponent<SettingsStore>();
        DontDestroyOnLoad(root);
    }
}

/*public class WeaponManager : MonoBehaviour
{
    private readonly FireModeStateMachine[] stateMachines = new FireModeStateMachine[2];
    private GrabbableObject[] weapons;
    private BulletPoolManager bulletPool;

    private void Awake()
    {
        stateMachines[0] = new FireModeStateMachine(FireMode.Semi, 600f, 1, 15);
        stateMachines[1] = new FireModeStateMachine(FireMode.Burst, 900f, 3, 30);
    }

    private void Start()
    {
        weapons = FindObjectsByType<GrabbableObject>(FindObjectsSortMode.None);
        bulletPool = FindFirstObjectByType<BulletPoolManager>();
    }

    private void Update()
    {
        Mouse mouse = Mouse.current;
        Keyboard keyboard = Keyboard.current;

        if (mouse != null && mouse.leftButton.isPressed && stateMachines[0].TryFire(Time.time))
        {
            GrabbableObject heldWeapon = null;
            for (int i = 0; i < weapons.Length; i++)
            {
                if (weapons[i] != null && weapons[i].IsGrabbed)
                {
                    heldWeapon = weapons[i];
                    break;
                }
            }

            if (heldWeapon != null)
            {
                heldWeapon.Fire(bulletPool, 120f, 35f);
                stateMachines[0].OnShotTriggered();
            }
            else
            {
                stateMachines[0].ConsumeChamber();
            }
        }
        if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
        {
            stateMachines[0].StartReload();
            stateMachines[0].FinishReload();
        }
        if (keyboard != null && keyboard.jKey.wasPressedThisFrame)
            stateMachines[0].SimulateJam();
    }
}*/
