
using UnityEngine;

public class SlimeSquash : MonoBehaviour
{
    private Vector3 originalScale;
    private Rigidbody rb;

    void Start()
    {
        originalScale = transform.localScale;
        rb = GetComponent<Rigidbody>();

        //スライムの色変更
        Renderer renderer = GetComponent<Renderer>();
        renderer.material.color = new Color(0.3f, 0.7f, 1.0f);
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
            Vector3 targetScale = new Vector3(
                originalScale.x * 1.7f,
                originalScale.y * 0.4f,
                originalScale.z * 1.7f
            );

            //球体潰す
            transform.localScale = targetScale;

            //潰れた文だけ下に移動する
            float offsetY = (originalScale.y - targetScale.y) * 0.5f;
            transform.position -= new Vector3(0, offsetY, 0);
        }
    }
}
