using System;

namespace Nert.Presentation;

internal static class ArrayCopy
{
    public static T[] Add<T>(T[] array, T item)
    {
        var result = new T[array.Length + 1];
        Array.Copy(array, result, array.Length);
        result[array.Length] = item;
        return result;
    }

    public static T[] Remove<T>(T[] array, T item)
        where T : class
    {
        var index = Array.IndexOf(array, item);
        if (index < 0)
        {
            return array;
        }

        if (array.Length == 1)
        {
            return Array.Empty<T>();
        }

        var result = new T[array.Length - 1];
        Array.Copy(array, 0, result, 0, index);
        Array.Copy(array, index + 1, result, index, array.Length - index - 1);
        return result;
    }
}
