using System.Collections.Generic;
using UnityEngine;

public class MovingObject : MonoBehaviour
{
    public enum TargetMode { Static, Moving, Scaling }

    private static readonly List<MovingObject> ActiveTargets = new List<MovingObject>();
    private static bool winShown;

    [Header("Target Settings")]
    [SerializeField] private TargetMode mode = TargetMode.Moving;
    [SerializeField] private float health = 25f;
    [SerializeField] private GameObject winGamePanel;

    [Header("Moving Settings")]
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private Transform startPoint;
    [SerializeField] private Transform endPoint;

    [Header("Scaling Settings")]
    [SerializeField] private float scaleSpeed = 2f;
    [SerializeField] private Vector3 minScale = new Vector3(0.5f, 0.5f, 0.5f);
    [SerializeField] private Vector3 maxScale = new Vector3(1.5f, 1.5f, 1.5f);

    private Vector3 currentTargetPos;
    private bool movingForward = true;
    private float scaleTimer;
    private bool destroyedByPlayer;

    private void OnEnable()
    {
        if (!ActiveTargets.Contains(this))
            ActiveTargets.Add(this);
    }

    private void OnDisable()
    {
        ActiveTargets.Remove(this);
    }

    private void Start()
    {
        winShown = false;

        if (winGamePanel != null)
            winGamePanel.SetActive(false);

        if (mode == TargetMode.Moving && startPoint != null && endPoint != null)
        {
            transform.position = startPoint.position;
            currentTargetPos = endPoint.position;
        }
    }

    private void Update()
    {
        if (mode == TargetMode.Moving && startPoint != null && endPoint != null)
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                currentTargetPos,
                moveSpeed * Time.deltaTime
            );

            if (Vector3.Distance(transform.position, currentTargetPos) < 0.01f)
            {
                movingForward = !movingForward;
                currentTargetPos = movingForward ? endPoint.position : startPoint.position;
            }
        }
        else if (mode == TargetMode.Scaling)
        {
            scaleTimer += Time.deltaTime * scaleSpeed;
            float t = (Mathf.Sin(scaleTimer) + 1f) * 0.5f;
            transform.localScale = Vector3.Lerp(minScale, maxScale, t);
        }
    }

    public void TakeHit(float amount)
    {
        health -= amount;
        if (health <= 0f && !destroyedByPlayer)
        {
            destroyedByPlayer = true;
            ActiveTargets.Remove(this);

            if (ActiveTargets.Count == 0 && !winShown)
            {
                winShown = true;
                if (winGamePanel != null)
                    winGamePanel.SetActive(true);
            }

            Destroy(gameObject);
        }
    }
}