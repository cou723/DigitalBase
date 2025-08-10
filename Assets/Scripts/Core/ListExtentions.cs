using System.Collections.Generic;

namespace MusicGame.Core
{
    public static class ListExtensions
    {
        public static T? SafeGet<T>(this List<T> list, int index) where T : class
        {
            return (index >= 0 && index < list.Count) ? list[index] : null;
        }
    }
}