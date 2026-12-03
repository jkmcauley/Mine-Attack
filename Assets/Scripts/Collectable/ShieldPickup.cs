using System.Collections;
using UnityEngine;

public class ShieldPickup : MonoBehaviour, ICollectable
{
    const int DrawOrder = 6;

    bool _collected;

    private void Awake()
    {
        Benjathemaker.SimpleGemsAnim spin = GetComponent<Benjathemaker.SimpleGemsAnim>();
        if (spin != null)
            spin.isRotating = false;

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            renderer.sortingOrder = DrawOrder;
            Material material = renderer.material;
            if (material.renderQueue < 3000)
                material.renderQueue = 3000;
        }
    }

    private void OnEnable()
    {
        _collected = false;
        Vector3 place = transform.position;
        place.z = -1f;
        transform.position = place;
    }

    public void Collect()
    {
        if (_collected)
            return;

        PlayerShield shield = Object.FindFirstObjectByType<PlayerShield>();
        if (shield == null)
            return;

        _collected = true;
        shield.ActivateShield();
        if (Project.Managers.AudioManager.Instance != null)
            Project.Managers.AudioManager.Instance.PlayShield();
        StartCoroutine(HideAfterTouch());
    }

    private IEnumerator HideAfterTouch()
    {
        yield return new WaitForFixedUpdate();
        gameObject.SetActive(false);
    }
}
