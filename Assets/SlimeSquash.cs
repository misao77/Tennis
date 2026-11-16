using UnityEngine;

public class SlimeSquash : MonoBehaviour
{
    private Vector3 originalScale;
    private Vector3 targetScale;

    void Start()
    {
        originalScale = transform.localScale;
        targetScale = originalScale;
    }

    void Update()
    {
        // 現在の大きさから目標の大きさへ滑らかに変化させる
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.deltaTime * 15f);
    }

    void OnCollisionEnter(Collision collision)
    {
        // 床に当たった瞬間、縦を縮めて横を広げる（ベチャッ！）
        if (collision.gameObject.CompareTag("Floor"))
        {
            targetScale = new Vector3(originalScale.x * 1.4f, originalScale.y * 0.6f, originalScale.z * 1.4f);
        }
    }

    void OnCollisionExit(Collision collision)
    {
        // 床から離れたら元の球体に戻る目標を設定
        if (collision.gameObject.CompareTag("Floor"))
        {
            targetScale = originalScale;
        }
    }
}