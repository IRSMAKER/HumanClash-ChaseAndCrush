using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AnimateObject : MonoBehaviour
{
    // Movement Variables
    public float moveSpeed = 1.0f;
    public float moveDistance = 1.0f;
    public float initialYPosition;

    // Rotation Variables
    public float rotationSpeed = 100.0f;

    private void Start()
    {
        // Store the initial Y position of the object
        initialYPosition = transform.position.y;
    }

    private void Update()
    {
        // Animate the object up and down
        float newYPosition = initialYPosition + Mathf.Sin(Time.time * moveSpeed) * moveDistance;
        transform.position = new Vector3(transform.position.x, newYPosition, transform.position.z);

        // Rotate the object clockwise
        transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime);
    }
}