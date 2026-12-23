
using UnityEngine;

public class SlimeHit : MonoBehaviour
{
    [Header("打つ強さ")]
    public float hitForce = 8f;
    public float upwardForce = 2f;

    private Rigidbody rb;
    private bool canHit = true;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!canHit) return;

        if (other.CompareTag("Racket"))
        {
            Vector3 direction = other.transform.forward;

            Vector3 force =
                direction * hitForce +
                Vector3.up * upwardForce;

            rb.isKinematic = false;
            rb.linearVelocity = Vector3.zero;
            rb.AddForce(force, ForceMode.Impulse);

            canHit = false;
            Invoke(nameof(EnableHit), 0.3f);
        }
    }

    private void EnableHit()
    {
        canHit = true;
    }
}
