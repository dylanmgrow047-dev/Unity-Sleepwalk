using UnityEngine;

public class Player_controller : MonoBehaviour
{
    [SerializeField] private float player_speed = 5f;

    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        // Movement relative to where the player is facing
        Vector3 movement =
            transform.right * horizontal +
            transform.forward * vertical;

        movement.y = 0f;

        rb.MovePosition(
            rb.position + movement.normalized * player_speed * Time.fixedDeltaTime
        );
    }
}