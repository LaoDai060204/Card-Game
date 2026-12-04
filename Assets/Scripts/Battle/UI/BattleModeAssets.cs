using System;
using UnityEngine;

namespace Battle.UI
{
    public sealed class BattleModeAssets : ScriptableObject
    {
        [SerializeField] private Font regular;
        [SerializeField] private Font bold;
        [SerializeField] private Sprite[] frames;
        [SerializeField] private Texture2D[] backdrops;
        [SerializeField] private Texture2D[] opponents;
        [SerializeField] private Texture2D[] opponentStandees;
        [SerializeField] private Texture2D[] sleeves;
        [SerializeField] private Texture2D[] playmats;
        [SerializeField] private Texture2D renPortrait;
        [SerializeField] private Texture2D renStandee;
        [SerializeField] private Texture2D storyIllustration;

        internal Font Regular => regular;
        internal Font Bold => bold;
        internal Texture2D[] Opponents => opponents;
        internal Texture2D OpponentStandee(int index)
        {
            var standee = opponentStandees != null && index < opponentStandees.Length
                ? opponentStandees[index] : null;
            return standee != null ? standee : opponents[index];
        }

        internal Texture2D[] Sleeves => sleeves;
        internal Texture2D[] Playmats => playmats;
        internal Texture2D RenStandee => renStandee;
        internal Texture2D StoryIllustration => storyIllustration;
        internal Sprite Frame(string name) => Array.Find(frames, frame => frame.name == name);
        internal Texture2D Backdrop(string name) => Array.Find(backdrops, texture => texture.name == name);

        internal Texture2D Avatar(int index) => index > 0 && index <= opponents.Length
            ? opponents[index - 1] : renPortrait;

        internal Texture2D EquippedAvatar => Avatar(Equipped("Avatars"));

        internal static int Equipped(string category) => PlayerPrefs.GetInt("Battle.Customization." + category, 0);

        internal static void Equip(string category, int index)
        {
            PlayerPrefs.SetInt("Battle.Customization." + category, index);
            PlayerPrefs.Save();
        }
    }
}
