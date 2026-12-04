using System;
using UnityEngine;

namespace Battle.UI
{
    [Serializable]
    internal sealed class BattleOpponent
    {
        public string name;
        public string deck;
        [Range(1, 5)] public int difficulty;
        public string frame;
        public Color accent = Color.white;
        public Texture2D portrait;
        public Texture2D standee;

        internal Texture2D CharacterArt => standee != null ? standee : portrait;
    }

    public sealed class BattleModeAssets : ScriptableObject
    {
        [SerializeField] private Font regular;
        [SerializeField] private Font bold;
        [SerializeField] private Sprite[] frames;
        [SerializeField] private Texture2D[] backdrops;
        [SerializeField] private BattleOpponent[] roster;
        [SerializeField] private Texture2D characterHalo;
        [SerializeField] private Texture2D[] sleeves;
        [SerializeField] private Texture2D[] playmats;
        [SerializeField] private Texture2D renPortrait;
        [SerializeField] private Texture2D renStandee;
        [SerializeField] private Texture2D storyIllustration;

        internal Font Regular => regular;
        internal Font Bold => bold;
        internal BattleOpponent[] Roster => roster ?? Array.Empty<BattleOpponent>();
        internal Texture2D CharacterHalo => characterHalo;
        internal Texture2D[] Sleeves => sleeves;
        internal Texture2D[] Playmats => playmats;
        internal Texture2D RenStandee => renStandee;
        internal Texture2D StoryIllustration => storyIllustration;
        internal Sprite Frame(string name) => Array.Find(frames, frame => frame.name == name);
        internal Texture2D Backdrop(string name) => Array.Find(backdrops, texture => texture.name == name);

        internal Texture2D Avatar(int index) => index > 0 && index <= Roster.Length
            ? Roster[index - 1].portrait : renPortrait;

        internal Texture2D EquippedAvatar => Avatar(Equipped("Avatars"));

        internal static int Equipped(string category) => PlayerPrefs.GetInt("Battle.Customization." + category, 0);

        internal static void Equip(string category, int index)
        {
            PlayerPrefs.SetInt("Battle.Customization." + category, index);
            PlayerPrefs.Save();
        }
    }
}
