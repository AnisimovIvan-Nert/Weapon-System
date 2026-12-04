using System;
using UnityEngine;

namespace Nert.Weapons.Authoring;

public sealed partial class LoadoutAsset
{
    [Serializable]
    public struct StoredItem
    {
        public ContentAsset item;
        [Min(0)] public int rounds;
    }
}
