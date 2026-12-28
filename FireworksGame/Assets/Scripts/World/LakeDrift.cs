using UnityEngine;

namespace Fireworks
{
    public sealed class LakeDrift : MonoBehaviour
    {
        public int Offset;
        public Vector3 Origin;

        void Update()
        {
            float t = Time.time;
            float y = 9 * (Offset - Mathf.Repeat(t * .064f, 1));
            transform.position = Origin + transform.up*y + transform.right*(.7f*Mathf.Sin(t*.84f));
        }
    }
}
