using UnityEngine;

namespace SkiBall
{
    /// <summary>"+50" popup that floats up and fades.</summary>
    public class FloatingText : MonoBehaviour
    {
        TextMesh tm;
        float t;
        Color baseCol;

        public static void Spawn(string text, Vector3 pos, Color col)
        {
            var go = new GameObject("Popup");
            go.transform.position = pos + Vector3.up * 0.1f;
            var tm = SkiBallSetup.MakeText(go.transform, text, 0.03f, col);
            var ft = go.AddComponent<FloatingText>();
            ft.tm = tm;
            ft.baseCol = col;
        }

        void Update()
        {
            t += Time.deltaTime;
            transform.position += Vector3.up * 0.25f * Time.deltaTime;
            var cam = Camera.main;
            if (cam) transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
            var c = baseCol; c.a = Mathf.Clamp01(1.5f - t);
            tm.color = c;
            if (t > 1.5f) Destroy(gameObject);
        }
    }
}
