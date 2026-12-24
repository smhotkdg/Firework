using UnityEngine;

namespace Fireworks
{
    // Individual guests in front, one mesh per distant group. Revenue never waits for animation.
    public sealed class CrowdView : MonoBehaviour
    {
        readonly Transform[] groups = new Transform[38];
        readonly Vector3[] seats = new Vector3[38];
        readonly float[] joined = new float[38];
        int visible;
        readonly Kid[] people = new Kid[23];
        int turn;

        public void Watch(Vector3 bloom, bool manual, int chain)
        {
            if (!manual && chain < 3) return;
            for (int i = 0; i < people.Length && people[i] != null; i++)
            {
                people[i].LookAt(bloom);
                if ((turn + i) % 4 == 0) people[i].React(chain >= 3 ? 1 : i % 3, i % 2 == 0);
            }
            turn++;
        }
        readonly string[] coats = { "#C85563", "#4378AC", "#D99745", "#519695", "#80599C" };

        public void Sync(int guests)
        {
            int target = Mathf.Min(groups.Length, Mathf.Max(0, guests - 2));
            if (guests > 25) target = Mathf.Min(groups.Length, 24 + (int)Mathf.Log(guests - 25, 1.8f));
            for (; visible < target; visible++)
            {
                int i = visible;
                float side = i % 2 == 0 ? -1 : 1;
                var mesh = new MeshBuilder();
                int row = i / 6, col = (i / 2) % 3;
                bool far = i >= 23;
                float z = far ? 10 + (i-23) * 0.75f : 2.03f + 1.23f * row;
                seats[i] = new Vector3(side * (z + 4.8f) * (far ? 0.49f : 0.545f + col * 0.106f + 0.028f * (row % 2)), far ? 0.62f : 0.34f + row * 0.15f, z);
                if (!far)
                {
                    mesh.Box(new Vector3(0,0.08f,0), new Vector3(0.48f,0.16f,0.46f), Mats.Hex("#794232"));
                    groups[i] = mesh.Build("Seat " + i, transform, Mats.Prop).transform;
                    groups[i].localRotation = Quaternion.Euler(0, -side * 18f, 0);
                    var child = new GameObject("Spectator").transform;
                    child.SetParent(groups[i], false);
                    child.localPosition = Vector3.up * 0.16f;
                    child.localScale = Vector3.one * (0.87f + i % 4 * 0.065f);
                    people[i] = child.gameObject.AddComponent<Kid>();
                    people[i].Build(i % 3 != 0, Mats.Hex(coats[i % coats.Length]),
                        Mats.Hex(i % 3 == 0 ? "#744335" : "#30293D"), Mats.Hex("#E4AF80"), Mats.Hex("#303854"));
                    joined[i] = Time.time + i * 0.035f;
                    groups[i].position = seats[i] + Vector3.right * side * 4;
                    continue;
                }
                int count = 6;
                mesh.Box(Vector3.zero, new Vector3(3.9f,0.36f,0.94f), Mats.Hex("#8C4C39"));
                for (int j = 0; j < count; j++)
                {
                    float height = 0.85f + ((i+j)*13 % 7) * 0.046f;
                    Vector3 p = new Vector3((j - (count-1)*0.5f)*0.59f, 0.19f, 0);
                    mesh.Cylinder(p, p + Vector3.up * height, 0.28f, 0.20f, 8, Mats.Hex(coats[(i+j)%coats.Length]));
                    p.y += height + 0.16f;
                    mesh.Sphere(p, new Vector3(0.235f,0.26f,0.23f), 8, Mats.Hex("#DE9E75"));
                    mesh.Sphere(p + new Vector3(0,0.08f,-0.06f), new Vector3(0.25f,0.23f,0.245f), 8,
                        Mats.Hex((i+j)%2==0 ? "#3B2A36" : "#56382D"));
                }
                groups[i] = mesh.Build("Guests " + i, transform, Mats.Prop).transform;
                joined[i] = Time.time + (target-i-1) * 0.04f;
                groups[i].position = seats[i] + Vector3.right * side * 4;
            }
        }

        void Update()
        {
            for (int i = 0; i < visible; i++)
            {
                float t = Mathf.Clamp01((Time.time - joined[i]) / 1.15f);
                var p = seats[i];
                p.x += Mathf.Sign(p.x) * 4 * (1 - Mathf.SmoothStep(0, 1, t));
                p.y += Mathf.Abs(Mathf.Sin(t * 4 * Mathf.PI)) * 0.09f;
                groups[i].position = p;
            }
        }
    }
}
