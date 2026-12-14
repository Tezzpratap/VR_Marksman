
using System.Collections.Generic;
using UnityEngine;

public class BulletPoolManager : MonoBehaviour
{
	[Header("Pool Settings")]
	[SerializeField] private int bulletsPerWeapon = 500;

	[Header("Environment")]
	[SerializeField] private Vector3 wind = new Vector3(0.15f, 0f, 0f);

	private class WeaponBulletPool
	{
		public BulletState[] bullets;
		public Transform[] visuals;
		public bool[] active;
		public int cursor;
	}

	private readonly Dictionary<GameObject, WeaponBulletPool> pools =
		new Dictionary<GameObject, WeaponBulletPool>();

	private TargetPoolManager targetPool;

	private void Awake()
	{
		targetPool = FindFirstObjectByType<TargetPoolManager>();
	}

	private void Start()
	{
		// Register every weapon's bullet prefab.
		GrabbableObject[] weapons =
			FindObjectsByType<GrabbableObject>(FindObjectsSortMode.None);

		for (int i = 0; i < weapons.Length; i++)
		{
			WeaponDefinition definition = weapons[i].Definition;

			if (definition == null || definition.bulletPrefab == null)
				continue;

			RegisterPrefab(definition.bulletPrefab);
		}
	}

	private void RegisterPrefab(GameObject prefab)
	{
		if (pools.ContainsKey(prefab))
			return;

		WeaponBulletPool pool = new WeaponBulletPool
		{
			bullets = new BulletState[bulletsPerWeapon],
			visuals = new Transform[bulletsPerWeapon],
			active = new bool[bulletsPerWeapon]
		};

		// Pre-create all bullet objects.
		for (int i = 0; i < bulletsPerWeapon; i++)
		{
			GameObject view = Instantiate(prefab, transform);

			view.name = prefab.name + "_" + i;

			Collider[] colliders =
				view.GetComponentsInChildren<Collider>(true);

			for (int j = 0; j < colliders.Length; j++)
				colliders[j].enabled = false;

			view.SetActive(false);

			pool.visuals[i] = view.transform;
		}

		pools.Add(prefab, pool);

		Debug.Log(
			"Registered bullet pool: " + prefab.name +
			" | Capacity: " + bulletsPerWeapon
		);
	}

	public void Spawn(
	GameObject prefab,
	Vector3 position,
	Vector3 velocity,
	float damage,
	float lifetime)
	{
		Debug.Log("BULLET POOL SPAWN CALLED");

		if (prefab == null)
		{
			Debug.LogError("Bullet prefab is NULL!");
			return;
		}

		if (!pools.TryGetValue(prefab, out WeaponBulletPool pool))
		{
			Debug.LogError(
				"BULLET PREFAB NOT REGISTERED: " + prefab.name
			);
			return;
		}

		Debug.Log("Bullet pool found: " + prefab.name);

		// Keep the rest of your existing Spawn method here.
	}

	private void FixedUpdate()
	{
		float dt = Time.fixedDeltaTime;

		foreach (KeyValuePair<GameObject, WeaponBulletPool> entry in pools)
		{
			WeaponBulletPool pool = entry.Value;

			for (int i = 0; i < pool.bullets.Length; i++)
			{
				if (!pool.active[i])
					continue;

				BulletState bullet = pool.bullets[i];

				Vector3 previous = bullet.Position;

				Vector3 velocity =
					BallisticsMath.CalculateVelocity(
						bullet.Velocity, wind, dt
					);

				Vector3 next =
					previous + velocity * dt;

				Vector3 displacement = next - previous;
				float distance = displacement.magnitude;

				// Swept collision check to reduce tunnelling.
				if (distance > 0.0001f &&
					Physics.Raycast(
						previous,
						displacement / distance,
						out RaycastHit hit,
						distance + 0.02f))
				{
					HitSurface(hit, bullet.Damage);

					ReturnBullet(pool, i);
					continue;
				}

				bullet.Position = next;
				bullet.Velocity = velocity;
				bullet.Lifetime -= dt;

				pool.bullets[i] = bullet;

				pool.visuals[i].position = next;

				if (velocity.sqrMagnitude > 0.001f)
				{
					pool.visuals[i].rotation =
						Quaternion.LookRotation(velocity);
				}

				if (bullet.Lifetime <= 0f ||
					Mathf.Abs(next.y) > 100f)
				{
					ReturnBullet(pool, i);
				}
			}
		}
	}

	private void ReturnBullet(WeaponBulletPool pool, int index)
	{
		pool.active[index] = false;
		pool.visuals[index].gameObject.SetActive(false);
	}

	private void HitSurface(RaycastHit hit, float damage)
	{
		HitZone zone = hit.collider.GetComponent<HitZone>();

		if (zone != null && targetPool != null)
		{
			targetPool.Hit(hit.collider.gameObject, damage);
		}

		SurfaceBehavior surface =
			hit.collider.GetComponent<SurfaceBehavior>();

		if (surface != null)
		{
			surface.ResolveHit(
				new Ray(hit.point - hit.normal * 0.02f, hit.normal),
				hit.point,
				hit.normal
			);
		}
	}
}
