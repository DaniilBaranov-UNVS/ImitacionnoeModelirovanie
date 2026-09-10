using UnityEngine;

public class Force : MonoBehaviour
{
    public Vector3 Vector;
    public Color Color;
    public string Name;

    public Force(Vector3 v, Color c, string n)
    {
        Vector = v;
        Color = c;
        Name = n;
    }
}
