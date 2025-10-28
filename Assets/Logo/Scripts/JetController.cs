using UnityEngine;
using System.Collections;
using System.Collections.Generic;
/// <summary>
/// Jet controller with flight animation and idle floating effects
/// </summary>
public class JetController : MonoBehaviour
{
    [Header("Flight Settings")]
    public float flightDuration = 3f;
    public float rotationSpeed = 5f;
    public AnimationCurve speedCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Idle Floating Settings")]
    public bool enableIdleFloating = true;
    public float floatHeight = 0.2f;
    public float floatSpeed = 1f;
    public float floatRotationAmount = 2f;
    public float floatRotationSpeed = 0.5f;

    [Header("Trail Renderer Settings")]
    public bool enableTrail = true;
    public float trailTime = 0.5f;
    public float trailWidth = 0.2f;
    public Gradient trailColor = new Gradient();
    public Material trailMaterial;

    // Private variables
    private TrailRenderer jetTrail;
    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private bool isFlying = false;
    private bool isIdle = false;
    private float idleTime = 0f;

    void Start()
    {
        // Store original transform
        originalPosition = transform.position;
        originalRotation = transform.rotation;

        // Setup trail renderer
        SetupTrailRenderer();
    }

    void Update()
    {
        // Handle idle floating when not flying
        if (!isFlying && enableIdleFloating && isIdle)
        {
            IdleFloatingEffect();
        }
    }

    void SetupTrailRenderer()
    {
        if (!enableTrail) return;

        jetTrail = GetComponent<TrailRenderer>();
        if (jetTrail == null)
        {
            jetTrail = gameObject.AddComponent<TrailRenderer>();
        }

        // Configure trail settings
        jetTrail.time = trailTime;
        jetTrail.widthMultiplier = trailWidth;
        jetTrail.colorGradient = trailColor;
        jetTrail.material = trailMaterial;
        jetTrail.minVertexDistance = 0.1f;
        jetTrail.autodestruct = false;
        jetTrail.emitting = false;
    }

    void IdleFloatingEffect()
    {
        idleTime += Time.deltaTime;

        // Vertical floating motion
        float verticalFloat = Mathf.Sin(idleTime * floatSpeed) * floatHeight;
        Vector3 newPosition = originalPosition + Vector3.up * verticalFloat;
        transform.position = newPosition;

        // Subtle rotation wobble
        float rotationFloat = Mathf.Sin(idleTime * floatRotationSpeed) * floatRotationAmount;
        Quaternion rotationOffset = Quaternion.Euler(rotationFloat * 0.5f, rotationFloat, rotationFloat * 0.3f);
        transform.rotation = originalRotation * rotationOffset;
    }

    public void StartIdleFloating()
    {
        isIdle = true;
        isFlying = false;
        
        if (jetTrail != null)
        {
            jetTrail.emitting = false;
        }
    }

    public void StopIdleFloating()
    {
        isIdle = false;
        
        // Return to original position and rotation
        transform.position = originalPosition;
        transform.rotation = originalRotation;
        idleTime = 0f;
    }

    public IEnumerator FlyAlongPath(List<Transform> waypoints)
    {
        if (waypoints == null || waypoints.Count < 2)
        {
            Debug.LogWarning("Not enough waypoints for jet flight path");
            yield break;
        }

        isFlying = true;
        isIdle = false;

        // Start trail
        if (jetTrail != null)
        {
            jetTrail.emitting = true;
            jetTrail.Clear();
        }

        // Calculate total path length
        float totalPathLength = CalculateCatmullRomPathLength(waypoints);
        float currentDistance = 0f;
        Vector3 previousPosition = transform.position;

        // Set initial rotation
        if (waypoints.Count > 1)
        {
            Vector3 initialDirection = (waypoints[1].position - transform.position).normalized;
            if (initialDirection != Vector3.zero)
            {
                transform.rotation = Quaternion.LookRotation(initialDirection);
            }
        }

        while (currentDistance < totalPathLength)
        {
            currentDistance += Time.deltaTime * (totalPathLength / flightDuration);
            float t = Mathf.Clamp01(currentDistance / totalPathLength);

            // Apply speed curve
            float curvedT = speedCurve.Evaluate(t);

            // Get position on Catmull-Rom spline
            Vector3 newPosition = GetCatmullRomPosition(waypoints, curvedT);
            
            // Calculate movement direction
            Vector3 moveDirection = (newPosition - previousPosition).normalized;
            
            // Update position
            transform.position = newPosition;

            // Update rotation to face movement direction
            if (moveDirection != Vector3.zero && moveDirection.magnitude > 0.01f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * rotationSpeed);
            }

            previousPosition = newPosition;
            yield return null;
        }

        // Ensure exact final position
        transform.position = waypoints[waypoints.Count - 1].position;
        
        // Update original position for idle floating
        originalPosition = transform.position;
        originalRotation = transform.rotation;

        // Stop trail after brief moment
        yield return new WaitForSeconds(0.5f);
        if (jetTrail != null)
        {
            jetTrail.emitting = false;
        }

        isFlying = false;
        
        // Start idle floating
        if (enableIdleFloating)
        {
            StartIdleFloating();
        }
    }

    Vector3 GetCatmullRomPosition(List<Transform> waypoints, float t)
    {
        int numPoints = waypoints.Count;
        
        float segmentLength = 1f / (numPoints - 1);
        int currentSegment = Mathf.FloorToInt(t / segmentLength);
        float segmentT = (t - (currentSegment * segmentLength)) / segmentLength;

        int p0 = Mathf.Clamp(currentSegment - 1, 0, numPoints - 1);
        int p1 = Mathf.Clamp(currentSegment, 0, numPoints - 1);
        int p2 = Mathf.Clamp(currentSegment + 1, 0, numPoints - 1);
        int p3 = Mathf.Clamp(currentSegment + 2, 0, numPoints - 1);

        Vector3 point0 = waypoints[p0].position;
        Vector3 point1 = waypoints[p1].position;
        Vector3 point2 = waypoints[p2].position;
        Vector3 point3 = waypoints[p3].position;

        return CalculateCatmullRomPoint(point0, point1, point2, point3, segmentT);
    }

    Vector3 CalculateCatmullRomPoint(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;

        return 0.5f * (
            (2f * p1) +
            (-p0 + p2) * t +
            (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
            (-p0 + 3f * p1 - 3f * p2 + p3) * t3
        );
    }

    float CalculateCatmullRomPathLength(List<Transform> waypoints)
    {
        if (waypoints.Count < 2) return 0f;

        float length = 0f;
        int segments = 20;

        for (int i = 0; i < waypoints.Count - 1; i++)
        {
            for (int j = 0; j < segments; j++)
            {
                float t1 = (float)j / segments;
                float t2 = (float)(j + 1) / segments;

                Vector3 point1 = GetCatmullRomPosition(waypoints, t1 * (1f / (waypoints.Count - 1)) + (i * (1f / (waypoints.Count - 1))));
                Vector3 point2 = GetCatmullRomPosition(waypoints, t2 * (1f / (waypoints.Count - 1)) + (i * (1f / (waypoints.Count - 1))));

                length += Vector3.Distance(point1, point2);
            }
        }

        return length;
    }

    // Public method to manually trigger idle floating
    public void SetIdlePosition(Vector3 position, Quaternion rotation)
    {
        originalPosition = position;
        originalRotation = rotation;
        transform.position = position;
        transform.rotation = rotation;
        StartIdleFloating();
    }

    // Cleanup
    void OnDestroy()
    {
        if (Application.isPlaying && jetTrail != null)
        {
            Destroy(jetTrail);
        }
    }
}