using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public sealed class VrSettings
{
    public int version = 2;
    public bool leftHanded;
    public bool seated;
    public bool smoothTurn;
    public float turnSpeed = 45f;
    public bool vignette = true;
}

[Serializable]
public sealed class SaveFile
{
    public int version = 2;
    public VrSettings settings = new VrSettings();
    public int highScore;
}

public class SettingsStore : MonoBehaviour
{
    private string path;

    public VrSettings Current { get; private set; } = new VrSettings();

    private void Awake()
    {
        path = Path.Combine(Application.persistentDataPath, "vr_marksman_settings.json");
        Load();
    }

    public void Save()
    {
        if (string.IsNullOrEmpty(path))
            path = Path.Combine(Application.persistentDataPath, "vr_marksman_settings.json");

        SaveFile file = new SaveFile { settings = Current, highScore = 0 };
        File.WriteAllText(path, JsonUtility.ToJson(file, true));
    }

    public void Load()
    {
        if (!File.Exists(path))
            return;

        try
        {
            SaveFile file = JsonUtility.FromJson<SaveFile>(File.ReadAllText(path));
            if (file != null)
            {
                if (file.settings == null)
                    file.settings = new VrSettings();
                if (file.version < 2)
                    file.settings.turnSpeed = Mathf.Max(15f, file.settings.turnSpeed);
                Current = file.settings;
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning("VR Marksman save migration failed: " + exception.Message);
        }
    }

    private void OnApplicationQuit() => Save();
}

public sealed class ReplayFrame
{
    public float Time;
    public Vector3[] PlayerPositions;
    public Vector3[] PlayerRotations;
}

public class ReplayRecorder : MonoBehaviour
{
    [SerializeField] private float recordingLength = 30f;
    [SerializeField] private float framesPerSecond = 20f;

    private readonly Queue<ReplayFrame> frames = new Queue<ReplayFrame>(600);
    private float nextCapture;

    private void Update()
    {
        if (Time.time < nextCapture)
            return;
        nextCapture = Time.time + 1f / framesPerSecond;

        ReplayFrame frame = new ReplayFrame
        {
            Time = Time.time,
            PlayerPositions = new Vector3[] { transform.position },
            PlayerRotations = new Vector3[] { transform.eulerAngles }
        };

        frames.Enqueue(frame);
        float cutoff = Time.time - recordingLength;
        while (frames.Count > 0 && frames.Peek().Time < cutoff)
            frames.Dequeue();
    }

    public int ApproximateKilobytesPerSecond()
    {
        return Mathf.RoundToInt(frames.Count * 48f / Mathf.Max(1f, recordingLength) / 1024f);
    }
}

public class NetworkShotServer : MonoBehaviour
{
    [Serializable]
    public struct ShotRequest
    {
        public Vector3 Origin;
        public Vector3 Direction;
        public float Timestamp;
    }

    [Serializable]
    public struct LagCompensatedHit
    {
        public bool Hit;
        public Vector3 Point;
        public float Damage;
    }

    public LagCompensatedHit ResolveShot(ShotRequest request, float latencySeconds)
    {
        float lag = Mathf.Clamp(latencySeconds, 0f, 0.08f);
        Vector3 compensatedOrigin = request.Origin + request.Direction * request.Timestamp * 0f;
        if (Physics.Raycast(compensatedOrigin, request.Direction, out RaycastHit hit, 500f))
        {
            HitZone zone = hit.collider.GetComponent<HitZone>();
            return new LagCompensatedHit
            {
                Hit = true,
                Point = hit.point,
                Damage = zone == null ? 35f : 35f * zone.DamageMultiplier
            };
        }
        return new LagCompensatedHit { Hit = false };
    }
}

public class VRComfortController : MonoBehaviour
{
    [SerializeField] private Transform turnOrigin;
    [SerializeField] private float snapAngle = 30f;
    [SerializeField] private float smoothSpeed = 45f;

    private SettingsStore store;

    private void Start()
    {
        store = FindFirstObjectByType<SettingsStore>();
    }

    public void SnapTurn(float direction)
    {
        if (turnOrigin != null)
            turnOrigin.Rotate(0f, direction * snapAngle, 0f);
    }

    public void UpdateSmoothTurn(float direction)
    {
        if (store == null || !store.Current.smoothTurn || turnOrigin == null)
            return;
        turnOrigin.Rotate(0f, direction * smoothSpeed * Time.deltaTime, 0f);
    }

    public void SetSeatedFloorOffset(bool seated)
    {
        if (store != null)
            store.Current.seated = seated;
        if (turnOrigin != null)
            turnOrigin.localPosition = seated ? new Vector3(0f, 0.9f, 0f) : Vector3.zero;
    }
}
