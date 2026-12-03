using System.Collections;
using UnityEngine;

public class TrophyConfetti : MonoBehaviour
{
    [SerializeField] ParticleSystem burstPrefab;
    [SerializeField] float repeatDelay = 2.8f;

    ParticleSystem _burst;

    void Start()
    {
        if (burstPrefab == null)
            return;

        _burst = Instantiate(burstPrefab);
        _burst.name = "TrophyConfetti";
        _burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var up = Quaternion.Euler(-90f, 0f, 0f);
        foreach (var ps in _burst.GetComponentsInChildren<ParticleSystem>(true))
        {
            if (ps.transform != _burst.transform)
                ps.transform.localRotation = up;

            var main = ps.main;
            main.scalingMode = ParticleSystemScalingMode.Local;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.6f, 4.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
            main.gravityModifier = new ParticleSystem.MinMaxCurve(0.35f, 0.5f);

            var shape = ps.shape;
            if (shape.enabled && shape.shapeType == ParticleSystemShapeType.Cone)
                shape.radius = 0.28f;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
                renderer.sortingOrder = 15;
        }

        _burst.transform.localScale = Vector3.one;
        StartCoroutine(PlayWhenReady());
    }

    void LateUpdate()
    {
        if (_burst != null)
            _burst.transform.position = MouthWorld();
    }

    Vector3 MouthWorld()
    {
        var rect = (RectTransform)transform;
        float mouth = rect.rect.yMax - rect.rect.height * 0.12f;
        Vector3 pos = rect.TransformPoint(new Vector3(0f, mouth, 0f));
        var cam = Camera.main;
        if (cam != null)
            pos -= cam.transform.forward * 0.5f;
        return pos;
    }

    IEnumerator PlayWhenReady()
    {
        yield return null;
        if (_burst == null)
            yield break;

        _burst.transform.position = MouthWorld();
        _burst.Play(true);

        var wait = new WaitForSeconds(repeatDelay);
        while (isActiveAndEnabled)
        {
            yield return wait;
            if (_burst != null)
                _burst.Play(true);
        }
    }
}
