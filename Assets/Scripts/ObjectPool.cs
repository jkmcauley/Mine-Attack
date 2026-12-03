using System.Collections.Generic;

using UnityEngine;

public class ObjectPool : MonoBehaviour

{

    [SerializeField] private PooledObject _prefab;

    [SerializeField, Min(0)] private int _initialSize = 5;

    private readonly Queue<PooledObject> _available = new();

    private Transform _storage;

    private void Awake()

    {

        PreparePool();

    }

    private void PreparePool()

    {

        if (_storage != null)

            return;

        GameObject storage = new GameObject("Inactive Objects");

        storage.SetActive(false);

        storage.transform.SetParent(transform, false);

        _storage = storage.transform;

        for (int i = 0; i < _initialSize; i++)

            _available.Enqueue(CreateInstance());

    }

    private PooledObject CreateInstance()

    {

        PooledObject instance = Instantiate(_prefab, _storage);

        instance.gameObject.SetActive(false);

        instance.Init(this);

        return instance;

    }

    public PooledObject Spawn(Vector3 position, Quaternion rotation)

    {

        PreparePool();

        if (!_available.TryDequeue(out PooledObject instance))

            instance = CreateInstance();

        instance.transform.SetParent(transform, false);

        instance.transform.SetPositionAndRotation(position, rotation);

        instance.MarkSpawned();

        instance.gameObject.SetActive(true);

        return instance;

    }

    internal void Release(PooledObject instance)

    {

        instance.gameObject.SetActive(false);

        instance.transform.SetParent(_storage, false);

        _available.Enqueue(instance);

    }

}
