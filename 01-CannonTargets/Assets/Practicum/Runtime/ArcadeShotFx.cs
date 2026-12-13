using UnityEngine;

[DisallowMultipleComponent]
public sealed class ArcadeShotFx : MonoBehaviour
{
    [SerializeField] Transform origin;
    [SerializeField] ParticleSystem burst;
    [SerializeField] Light flash;
    [SerializeField] Transform visualBarrel;
    Vector3 resting;
    float effectTime;

    void Awake()
    {
        if (visualBarrel) resting = visualBarrel.localPosition;
        if (flash) flash.intensity = 0;
    }

    public void Play()
    {
        effectTime = .22f;
        if (burst) burst.Play(true);
        if (flash) flash.intensity = 4;
        if (visualBarrel) visualBarrel.localPosition = resting - Vector3.forward * .15f;
    }

    void Update()
    {
        if (effectTime <= 0) return;
        effectTime = Mathf.Max(0, effectTime-Time.deltaTime);
        if (flash) flash.intensity = 4f * Mathf.Clamp01((effectTime-.13f)/.09f);
        if (visualBarrel) visualBarrel.localPosition = resting-Vector3.forward*(.15f*(effectTime/.22f));
    }

    public void Wire(Transform point, ParticleSystem particles, Light glow, Transform cosmeticBarrel)
    {
        origin=point; burst=particles; flash=glow; visualBarrel=cosmeticBarrel;
    }
}

