using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR;

public class ApeXPlayer : MonoBehaviour
{
    public Rigidbody playerRigidbody;
    public CapsuleCollider bodyCollider;
    public SphereCollider headCollider;
    [Space]
    public Transform leftHandController;
    public Transform rightHandController;
    [Space]
    public ConfigurableJoint leftHandJoint;
    public ConfigurableJoint rightHandJoint;

    [Header("Strength Settings")]
    [Space]
    public SerializedJointDrive handDrive = new SerializedJointDrive()
    {
        spring = 2500,
        damper = 5,
        useAcceleration = false
    };

    [Header("Drag & Mass")]
    [Space]
    public AnimationCurve dragCurve;
    public AnimationCurve massCurve;
    [Space]
    public float dragMultiplier = 0.2f;
    public float massMultiplier = 0.3f;
    [Space]
    public float dragLength = 3;
    public float massLength = 3;
    [Space]
    public float startingDrag = 0.1f;
    public float startingMass = 2f;

    [Header("Turning")]
    [Space]
    public XRController turnController;

    public float turnSpeed = .2f;
    public float turnTime = .1f;
    public float turnThreshold = .1f;

    public TurningMode turningMode = TurningMode.smooth;

    // time since last turn
    float lastTimeTurned;

    Rigidbody leftRb;
    Rigidbody rightRb;

    private void Start()
    {
        leftRb = leftHandJoint.GetComponent<Rigidbody>();
        rightRb = rightHandJoint.GetComponent<Rigidbody>();

        SetDrives(leftHandJoint);
        SetDrives(rightHandJoint);
    }

    void FixedUpdate()
    {
        bodyCollider.transform.eulerAngles = new Vector3(0, headCollider.transform.eulerAngles.y, 0);

        HandleDrag(leftRb);
        HandleDrag(rightRb);

        MapJoint(leftHandJoint, leftHandController);
        MapJoint(rightHandJoint, rightHandController);

        Turn(turningMode, turnController, turnSpeed);
    }

    void Turn(TurningMode mode, XRController controller, float speed)
    {
        InputDevices.GetDeviceAtXRNode(controller.controllerNode).TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 value);

        switch (mode)
        {
            case TurningMode.none:
                break;

            case TurningMode.smooth:
                if (Mathf.Abs(value.x) > turnThreshold)
                    transform.RotateAround(headCollider.transform.position, transform.up, 180 * (speed * value.x));
                break;

            case TurningMode.snap:
                if (Mathf.Abs(value.x) > turnThreshold && Time.realtimeSinceStartup - lastTimeTurned >= turnTime)
                {
                    transform.RotateAround(headCollider.transform.position, transform.up, value.x > 0 ? (180 * speed) : (-180 * speed));
                    lastTimeTurned = Time.realtimeSinceStartup;
                }
                break;
        }
    }

    void HandleDrag(Rigidbody rb)
    {
        rb.mass = startingMass + (massCurve.Evaluate(rb.linearVelocity.magnitude / massLength) * massMultiplier);
        rb.linearDamping = startingDrag + (dragCurve.Evaluate(rb.linearVelocity.magnitude / dragLength) * dragMultiplier);
    }

    void MapJoint(ConfigurableJoint joint, Transform target)
    {
        joint.targetPosition = target.localPosition;
        joint.targetRotation = target.localRotation;
    }

    public void SetDrives(ConfigurableJoint joint)
    {
        joint.xDrive = handDrive.drive();
        joint.yDrive = handDrive.drive();
        joint.zDrive = handDrive.drive();
        joint.slerpDrive = handDrive.drive();
    }
}

public enum TurningMode
{
    none = 0,
    snap = 1,
    smooth = 2,
}

[System.Serializable]
public class SerializedJointDrive
{
    public float spring;
    public float damper;
    public bool useAcceleration;

    public JointDrive drive()
    {
        JointDrive tempDrive = new();

        tempDrive.maximumForce = Mathf.Infinity;
        tempDrive.positionSpring = spring;
        tempDrive.positionDamper = damper;
        tempDrive.useAcceleration = useAcceleration;

        return tempDrive;
    }
}
