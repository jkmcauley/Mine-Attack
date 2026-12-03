using UnityEngine;

[DisallowMultipleComponent]

public class PooledObject : MonoBehaviour

{

    private ObjectPool _owner;

    private bool _isSpawned;

    public bool IsSpawned => _isSpawned;

    internal void Init(ObjectPool owner)

    {

        _owner = owner;

    }

    internal void MarkSpawned()

    {

        _isSpawned = true;

    }

    public void ReturnToPool()

    {

        if (!_isSpawned)

            return;

        _isSpawned = false;

        _owner.Release(this);

    }

}
