using UnityEngine;

// References the imported FBXs directly so Android only includes the selected models.
public sealed class PawKit : ScriptableObject
{
    [System.Serializable]
    public struct Piece
    {
        public GameObject Model;
        public Texture2D Palette;
    }

    public Piece[] Pieces;
    public Texture2D[] Skies;
    public GameObject Cat;
}
