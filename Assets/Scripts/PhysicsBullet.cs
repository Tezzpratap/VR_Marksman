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
        if (collision.gameObject.CompareTag("Target"))
        {
            MovingObject target = collision.gameObject.GetComponent<MovingObject>();
            if (target != null)
                target.TakeHit(damage);
            else
                Destroy(collision.gameObject);

            Destroy(gameObject);
        }
    }
}