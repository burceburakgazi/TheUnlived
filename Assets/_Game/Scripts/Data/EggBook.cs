using System;
using UnityEngine;

// Names and story lines of the Easter eggs, in the order of MuseumEasterEggs.Egg.
[CreateAssetMenu(menuName = "The Unlived/Easter Egg Book")]
public sealed class EggBook : ScriptableObject
{
    [Serializable]
    public struct Page
    {
        public string title;
        [TextArea] public string line;
    }

    public Page[] pages;
}
