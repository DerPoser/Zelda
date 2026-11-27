using UnityEngine;

public sealed class AdventureLimb : MonoBehaviour {
    public float phase;
    public float amplitude;
    public bool weapon;
    public Quaternion rest = Quaternion.identity;
}
