using UnityEngine;
using System.Collections.Generic;
public class ExpandingFireRingGroup : MonoBehaviour
{
    public float startRadius = 1f;
    public float endRadius = 12.5f;
    public float expandDuration = 1.5f;
    public bool halfArc = false; // enable for 180 degree front arc

    private float timer;
    private class PSData
    {
        public ParticleSystem ps;
        public ParticleSystem.ShapeModule shape;
    }
    private readonly List<PSData> particleSystems = new();

    void Awake()
    {
        var systems = GetComponentsInChildren<ParticleSystem>(true);
        foreach (var ps in systems)
        {
            var shape = ps.shape;
            if (shape.enabled && shape.shapeType == ParticleSystemShapeType.Circle)
            {
                shape.radius = startRadius;
                if (halfArc) shape.arc = 180f;
                particleSystems.Add(new PSData { ps = ps, shape = shape });
            }
        }
    }

    void OnEnable()
    {
        timer = 0f;
        foreach (var data in particleSystems)
        {
            data.shape.radius = startRadius;
            if (halfArc) data.shape.arc = 180f;
            data.ps.Play(true);
        }
    }

    void Update()
    {
        if (timer >= expandDuration) return;
        timer += Time.deltaTime;
        float t = Mathf.Clamp01(timer / expandDuration);
        float radius = Mathf.Lerp(startRadius, endRadius, t);
        foreach (var data in particleSystems)
            data.shape.radius = radius;
    }
}