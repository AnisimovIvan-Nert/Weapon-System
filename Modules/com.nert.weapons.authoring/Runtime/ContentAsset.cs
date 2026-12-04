using System;
using UnityEngine;

namespace Nert.Weapons.Authoring;

public abstract class ContentAsset : ScriptableObject
{
    [SerializeField] private string _key;
    [SerializeField] private string _displayName;

    public string Key => _key;
    public string DisplayName => string.IsNullOrEmpty(_displayName) ? name : _displayName;
    public ContentId Id => string.IsNullOrEmpty(_key) ? throw new InvalidOperationException($"Content asset {name} has no key") : ContentId.Of(_key);

    public abstract void AddTo(WeaponCatalog catalog);
}
