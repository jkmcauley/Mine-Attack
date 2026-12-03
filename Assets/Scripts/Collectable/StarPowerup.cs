using System.Collections;
using UnityEngine;

public class StarPowerup : MonoBehaviour, ICollectable
{
    bool _used;

    private void OnEnable()
    {
        _used = false;
    }

    public void Collect()
    {
        if (_used)
            return;

        _used = true;
        PlayerCollector.GrantStarPower();
        StartCoroutine(HideAfterTouch());
    }

    private IEnumerator HideAfterTouch()
    {
        yield return new WaitForFixedUpdate();
        gameObject.SetActive(false);
    }
}
