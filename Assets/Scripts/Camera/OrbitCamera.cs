using UnityEngine;

public class OrbitCamera : MonoBehaviour
{
    [SerializeField] private Transform lookAtTransform;
    [SerializeField] private Transform mountainCenter;

    [Header("Offsets")]
    [SerializeField] private float orbitRadius = 15f;
    [SerializeField] private float height = 11f;

    [Header("Camera Settings")]
    [SerializeField] private float angularDeadzone = 20f;
    [SerializeField] private float depthDeadzone = 3f;
    [SerializeField] private float verticalDeadzone = 2.2f;
    [SerializeField] private float verticalSmoothSpeed = 4f;

    [Header("Dialogue Zoom")]
    [SerializeField] private float dialogueZoomRadius = 8f;
    [SerializeField] private float dialogueHeight = 6f;
    [SerializeField] private float zoomTransitionSpeed = 3.5f;

    [Header("Camera Zone")]
    private Transform activeCameraTarget;
    private float zoneMovementSpeed = 3f;
    private float zoneRotationSpeed = 3f;
    private bool isZoneTransitioning = false;

    [SerializeField] private float returnDuration = 1f;

    private float returnElapsed = 0f;
    private Vector3 returnStartPosition;
    private Quaternion returnStartRotation;


    private Transform activeNPC;
    private Vector3 currentFocusPoint;
    private float currentRadius;
    private float currentTargetHeight;

    private float lockedAngleX;
    private Vector3 lockedFocusPoint;
    private float lockedBaseHeight;
    private float currentCameraY;

    /* Videos:
     * https://www.youtube.com/watch?v=9dzBrLUIF8g - Sasquatch B Studios - How to make a camera like hollow knight, not too useful but can teach about direction bias, interpolation, camera ledge detection, etc.
     * https://www.youtube.com/watch?v=LSNQuFEDOyQ - Freya Holm�r - How Lerp works under the hood and why its framerate dependent.
     * 
     * Documentation:
     * https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Vector3.SignedAngle.html
     * https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Mathf.DeltaAngle.html
     * https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Quaternion.Euler.html
     * Also see Freya Holm�r videos in playercontroller.cs
     */

    private void Start()
    {
        if (lookAtTransform == null || mountainCenter == null) return;

        // Initialize the variables with the standard 
        lockedBaseHeight = lookAtTransform.position.y;
        currentCameraY = lockedBaseHeight + height;
        currentRadius = orbitRadius;
        currentTargetHeight = height;
        currentFocusPoint = lookAtTransform.position;

        // Find the starting angle between the mountain center and the player
        Vector3 offset = lookAtTransform.position - mountainCenter.position;
        offset.y = 0;

        lockedFocusPoint = lookAtTransform.position;
        // SignedAngle compares the forward angle from mountain (or 'north') and player offset. the vector3.up tells its that we are measuring flat against the ground.
        lockedAngleX = Vector3.SignedAngle(Vector3.forward, offset, Vector3.up);
    }

    void LateUpdate()
    {
        if (lookAtTransform == null || mountainCenter == null) return;

        // calculates the players current angle around the mountain
        Vector3 offset = lookAtTransform.position - mountainCenter.position;
        offset.y = 0;
        float playerAngle = Vector3.SignedAngle(Vector3.forward, offset, Vector3.up);

        // if player moved outside the angular deadzone then pan the camera.
        // DeltaAngle calculates shortest path between two angles which handles the wrap around motion for the camera
        float angleDifference = Mathf.DeltaAngle(lockedAngleX, playerAngle);
        if (Mathf.Abs(angleDifference) > angularDeadzone)
        {
            float excess = Mathf.Sign(angleDifference) * (Mathf.Abs(angleDifference) - angularDeadzone);
            lockedAngleX += excess;
        }

        // if player is higher than current vertical height limit then pan the camera up, this activeNPC == null is there so it doesnt override the dialogue camera
        if (activeNPC == null)
        {
            float yChange = lookAtTransform.position.y - lockedBaseHeight;
            if (Mathf.Abs(yChange) > verticalDeadzone)
            {
                float excess = Mathf.Sign(yChange) * (Mathf.Abs(yChange) - verticalDeadzone);
                lockedBaseHeight += excess;
            }
        }

        // converts locked angle back into a 3D vector (from center)
        Quaternion angleRotation = Quaternion.Euler(0f, lockedAngleX, 0f);
        Vector3 lockedOutwardDir = angleRotation * Vector3.forward;

        Vector3 focusDiff = lookAtTransform.position - lockedFocusPoint;
        focusDiff.y = 0;

        Vector3 camForward = -lockedOutwardDir;
        Vector3 camRight = Vector3.Cross(Vector3.up, camForward).normalized;

        // Project the player movement onto those axes
        float distZ = Vector3.Dot(focusDiff, camForward);
        float distX = Vector3.Dot(focusDiff, camRight);

        lockedFocusPoint += camRight * distX;

        if (Mathf.Abs(distZ) > depthDeadzone)
        {
            float excess = Mathf.Sign(distZ) * (Mathf.Abs(distZ) - depthDeadzone);
            lockedFocusPoint += camForward * excess;
        }

        Vector3 targetFocusPoint;
        float targetRadius;
        float targetHeightOffset;

        if (activeNPC != null)
        {
            targetFocusPoint = (lookAtTransform.position + activeNPC.position) * 0.5f;
            targetRadius = dialogueZoomRadius;
            targetHeightOffset = dialogueHeight;
        }
        else
        {
            targetFocusPoint = lockedFocusPoint;
            targetFocusPoint.y = lookAtTransform.position.y;

            targetRadius = orbitRadius;
            targetHeightOffset = height;
        }

        currentFocusPoint = Vector3.Lerp(currentFocusPoint, targetFocusPoint, zoomTransitionSpeed * Time.deltaTime);
        currentRadius = Mathf.Lerp(currentRadius, targetRadius, zoomTransitionSpeed * Time.deltaTime);
        currentTargetHeight = Mathf.Lerp(currentTargetHeight, targetHeightOffset, zoomTransitionSpeed * Time.deltaTime);

        // smooth the cameras vertical position to match the baseline + current height offset
        float targetCameraY = lockedBaseHeight + currentTargetHeight;
        currentCameraY = Mathf.Lerp(currentCameraY, targetCameraY, verticalSmoothSpeed * Time.deltaTime);

        // position camera along the outward vector from the smoothed focus point
        Vector3 targetPos = currentFocusPoint + (lockedOutwardDir * currentRadius);
        targetPos.y = currentCameraY;
  

        // aim camera using the smoothed baseline height so small jumps inside deadzone don't tilt the camera
        Vector3 lookTarget = currentFocusPoint;
        lookTarget.y = currentCameraY - currentTargetHeight + 1.2f;

        Quaternion targetRotation = Quaternion.LookRotation(
            lookTarget - targetPos,
            Vector3.up
        );

        //If we are in a camera zone
        if (activeCameraTarget != null)
        {
            //Smooth camera motion towards target
            transform.position = Vector3.Lerp(
                transform.position,
                activeCameraTarget.position,
                zoneMovementSpeed * Time.deltaTime
            );
            //Smooth camrea rotation towards target rotation
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                activeCameraTarget.rotation,
                zoneRotationSpeed * Time.deltaTime
            );
        }
        else if (isZoneTransitioning)
        {
            returnElapsed += Time.deltaTime;

            // Calculate transition progress
            float t = Mathf.Clamp01(returnElapsed / Mathf.Max(0.01f, returnDuration));

            // Smoothly ease in and out
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            // Move toward the normal orbit camera position
            transform.position = Vector3.Lerp(
                returnStartPosition,
                targetPos,
                smoothT
            );

            // Rotate toward the normal orbit camera rotation
            transform.rotation = Quaternion.Slerp(
                returnStartRotation,
                targetRotation,
                smoothT
            );

            // Restore normal orbit behaviour 
            if (t >= 1f)
            {
                isZoneTransitioning = false;
            }
        }
        else //Regular camera movement
        {
            transform.position = targetPos;
            transform.rotation = targetRotation;
        }

        

    }

    public void SetCameraZone(Transform target, float movementSpeed, float rotationSpeed)
    {
        if (target == null) return;
        //get the target for the camera to move to
        activeCameraTarget = target;
        //Prevent movement speed from being too small
        zoneMovementSpeed = Mathf.Max(0.1f, movementSpeed);
        zoneRotationSpeed = Mathf.Max(0.1f, rotationSpeed);
        //start moving the camera to the new target
        isZoneTransitioning = true; 
        Debug.Log("OrbitCamera received camera zone: " + target.name);
    }

    public void ClearCameraZone(Transform target)
    {
        // Only exit if this is the currently active zone
        if (activeCameraTarget != target) return;

        activeCameraTarget = null;

        // Record the camera's position and rotation when exiting
        returnStartPosition = transform.position;
        returnStartRotation = transform.rotation;

        // Reset the timer
        returnElapsed = 0f;

        // Begin returning to normal camera 
        isZoneTransitioning = true;
    }

    public void ResetCamera()
    {
        if (lookAtTransform == null || mountainCenter == null) return;

        ClearDialogueTarget();
        activeCameraTarget = null;
        isZoneTransitioning = false;

        // target heights and focus points directly to the player
        lockedBaseHeight = lookAtTransform.position.y;
        lockedFocusPoint = lookAtTransform.position;
        currentCameraY = lockedBaseHeight + height;
        currentRadius = orbitRadius;
        currentTargetHeight = height;
        currentFocusPoint = lookAtTransform.position;

        // recalculate the angle around the mountain
        Vector3 offset = lookAtTransform.position - mountainCenter.position;
        offset.y = 0;
        lockedAngleX = Vector3.SignedAngle(Vector3.forward, offset, Vector3.up);

        // Force the camera transform to move to the new spot 
        Quaternion angleRotation = Quaternion.Euler(0f, lockedAngleX, 0f);
        Vector3 lockedOutwardDir = angleRotation * Vector3.forward;

        Vector3 targetPos = currentFocusPoint + (lockedOutwardDir * currentRadius);
        targetPos.y = currentCameraY;
        transform.position = targetPos;

        Vector3 lookTarget = currentFocusPoint;
        lookTarget.y = currentCameraY - currentTargetHeight + 1.2f;
        transform.LookAt(lookTarget);
    }

    // sets the dialogue NPC (Noah use these)
    public void SetDialogueTarget(Transform npc)
    {
        activeNPC = npc;
        lockedBaseHeight = (lookAtTransform.position.y + activeNPC.position.y) * 0.5f;

        //Debug.Log($"Camera received target: {npc.name}. Moving to radius: {dialogueZoomRadius}");
    }

    // removes teh dialogue NPC (Noah use these)
    public void ClearDialogueTarget()
    {
        activeNPC = null;
    }
}