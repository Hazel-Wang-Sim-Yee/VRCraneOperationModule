/*
    This script controls the swinging of the load (aka pivoting from a certain point).
    Created by: Claude
*/
using UnityEngine;

public class Pivot : MonoBehaviour
{
    // on the pivot that holds the load mesh
    Vector2 angle, angVel;
    [SerializeField] float stiffness = 20f, damping = 2f, kick = 0.15f, maxAngle = 15f;
    [SerializeField] float maxAccel = 5f;
    [SerializeField] float maxAngVel = 30f;
    Vector3 lastPos, prevVelocity, smoothVel;
    public float SwingAmount => Mathf.Max(Mathf.Abs(angle.x), Mathf.Abs(angle.y));
    
    void Start()
    {
        lastPos = transform.position;
    }
    void FixedUpdate()
    {
        Vector3 v = (transform.position - lastPos) / Time.fixedDeltaTime;
        lastPos = transform.position;
        
        smoothVel = Vector3.Lerp(smoothVel, v, 0.2f);
        Vector3 accel = (smoothVel - prevVelocity) / Time.fixedDeltaTime;
        prevVelocity = smoothVel;

        // horizontal acceleration only, in the pivot's parent space
        Vector3 localAccel = transform.parent != null
            ? transform.parent.InverseTransformDirection(accel)
            : accel;
        localAccel = Vector3.ClampMagnitude(localAccel, maxAccel);

        // sideways (x) swings around z, front/back (z) swings around x
        float fx = -stiffness * angle.x - damping * angVel.x - localAccel.x * kick;
        float fz = -stiffness * angle.y - damping * angVel.y + localAccel.z * kick;

        angVel.x += fx * Time.fixedDeltaTime;
        angVel.y += fz * Time.fixedDeltaTime;

        angVel.x = Mathf.Clamp(angVel.x, -maxAngVel, maxAngVel);
        angVel.y = Mathf.Clamp(angVel.y, -maxAngVel, maxAngVel);
        
        angle.x = Mathf.Clamp(angle.x + angVel.x * Time.fixedDeltaTime, -maxAngle, maxAngle);
        angle.y = Mathf.Clamp(angle.y + angVel.y * Time.fixedDeltaTime, -maxAngle, maxAngle);

        transform.localRotation = Quaternion.Euler(angle.y, 0f, angle.x);
    }
}
