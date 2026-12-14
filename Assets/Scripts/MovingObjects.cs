
using UnityEngine;

public class MovingObject : MonoBehaviour
{
	[Header("Movement Settings")]
	[SerializeField] private float moveSpeed = 3f;
	[SerializeField] private Vector3 moveDirection = Vector3.right;

	[Header("Movement Points")]
	[SerializeField] private Transform startPoint;
	[SerializeField] private Transform endPoint;

	private Vector3 currentTarget;
	private bool movingForward = true;

	private void Start()
	{
		if (startPoint == null || endPoint == null)
		{
			Debug.LogError("Please assign Start Point and End Point!");
			enabled = false;
			return;
		}

		transform.position = startPoint.position;
		currentTarget = endPoint.position;

		moveDirection.Normalize();
	}

	private void Update()
	{
		// Move towards the current target
		transform.position = Vector3.MoveTowards(
			transform.position,
			currentTarget,
			moveSpeed * Time.deltaTime
		);

		// Check if destination is reached
		if (Vector3.Distance(transform.position, currentTarget) < 0.01f)
		{
			movingForward = !movingForward;

			// Reverse direction by 180 degrees
			moveDirection = -moveDirection;

			// Switch target
			currentTarget = movingForward
				? endPoint.position
				: startPoint.position;
		}
	}
}
