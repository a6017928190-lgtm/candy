using UnityEngine;

public class SquishSpin : MonoBehaviour
{
    public Vector3 axis = Vector3.forward;
    public float speed = 8f;
    void Update() { transform.Rotate(axis, speed * Time.deltaTime, Space.Self); }
}
