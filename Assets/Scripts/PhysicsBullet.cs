using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class PhysicsBullet : MonoBehaviour
{
	[SerializeField] private float lifeTime = 5f;
	[SerializeField] private float damage = 25f;

	public void SetDamage(float newDamage)
	{
		damage = newDamage;
	}

	private void Start()
	{
		Destroy(gameObject, lifeTime);
	}

	private void OnCollisionEnter(Collision collision)
	{
		// The collider may be on a child of the target, so search the parents too.
		MovingObject target = collision.collider.GetComponentInParent<MovingObject>();

		if (target != null)
			target.TakeHit(damage);

		// Bullet is used up on any impact (target or wall).
		Destroy(gameObject);
	}
}