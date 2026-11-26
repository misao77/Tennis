
using UnityEngine;

public class SlimeSquash : MonoBehaviour
{
    private Vector3 originalScale;
    private Rigidbody rb;

    void Start()
    {
        originalScale = transform.localScale;
        rb = GetComponent<Rigidbody>();
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Floor"))
        {
            // ボールの動きを止める
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;

            // 物理演算を停止する
            rb.isKinematic = true;

            // ベチャッ！
            transform.localScale = new Vector3(
                originalScale.x * 1.4f,
                originalScale.y * 0.6f,
                originalScale.z * 1.4f
            );
        }
    }
}
