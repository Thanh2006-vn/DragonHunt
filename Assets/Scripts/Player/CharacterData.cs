using System.Collections.Generic;
using UnityEngine;

namespace KnightsJn.Player
{
    public enum CharacterClass
    {
        Knight,
        Paladin,
        Archer
    }

    public enum WeaponStyle
    {
        SwordSlash,
        LanceThrust,
        BowRanged
    }

    public enum HuntDifficulty
    {
        Easy,
        Normal,
        Hard
    }

    /// <summary>
    /// Data-driven character definition for Knight, Paladin, and Archer.
    /// Can be customized via ScriptableObject assets or loaded from built-in defaults.
    /// </summary>
    [CreateAssetMenu(fileName = "NewCharacterData", menuName = "DragonHunt/Character Data")]
    public class CharacterData : ScriptableObject
    {
        [Header("Identity")]
        public CharacterClass characterClass = CharacterClass.Knight;
        public string displayName = "Knight";
        [TextArea(2, 3)]
        public string summary = "Balanced swordsman.\nSpace: Dash (Invincible)";

        [Header("Stats")]
        public int maxHealth = 100;
        public float moveSpeed = 6f;
        public int attackDamage = 20;
        public float attackCooldown = 0.35f;

        [Header("Combat Style")]
        public WeaponStyle weaponStyle = WeaponStyle.SwordSlash;
        public float attackRange = 1.2f;
        public float attackRadius = 0.65f;
        public float projectileSpeed = 14f;
        public bool canBlockWithSpace = false;
        [Range(0.1f, 1f)] public float blockDamageMultiplier = 0.5f;
        [Range(0.2f, 1f)] public float blockMoveSpeedMultiplier = 0.6f;

        [Header("Visuals")]
        public Color bodyColor = new Color(0.45f, 0.72f, 1f, 1f);
        public Color weaponColor = Color.white;
        public Sprite characterSprite;
    }

    /// <summary>
    /// Holds the currently selected character across scenes (MainMenu -> Forest / DragonFight).
    /// </summary>
    public static class GameSession
    {
        private const string SelectedIndexKey = "DragonHunt_SelectedCharIndex";
        private static List<CharacterData> _cachedRoster;

        public static string PlayAgainSceneName { get; set; }
        public static HuntDifficulty SelectedDifficulty { get; set; } = HuntDifficulty.Normal;
        public static bool IsTutorialMode { get; set; }

        public static int SelectedIndex
        {
            get => PlayerPrefs.GetInt(SelectedIndexKey, 0);
            set
            {
                PlayerPrefs.SetInt(SelectedIndexKey, value);
                PlayerPrefs.Save();
            }
        }

        public static IReadOnlyList<CharacterData> GetRoster()
        {
            if (_cachedRoster != null && _cachedRoster.Count > 0 && _cachedRoster[0] != null)
            {
                return _cachedRoster;
            }

            CharacterData[] loaded = Resources.LoadAll<CharacterData>("Characters");
            if (loaded != null && loaded.Length > 0)
            {
                _cachedRoster = new List<CharacterData>(loaded);
                _cachedRoster.Sort((a, b) => a.characterClass.CompareTo(b.characterClass));
                return _cachedRoster;
            }

            _cachedRoster = CreateDefaultRoster();
            return _cachedRoster;
        }

        public static CharacterData GetSelectedCharacter()
        {
            IReadOnlyList<CharacterData> roster = GetRoster();
            int index = Mathf.Clamp(SelectedIndex, 0, roster.Count - 1);
            return roster[index];
        }

        private static List<CharacterData> CreateDefaultRoster()
        {
            var knight = ScriptableObject.CreateInstance<CharacterData>();
            knight.hideFlags = HideFlags.DontUnloadUnusedAsset;
            knight.characterClass = CharacterClass.Knight;
            knight.displayName = "Knight";
            knight.summary = "A balanced warrior skilled with sword and swift dash.";
            knight.maxHealth = 60;
            knight.moveSpeed = 6f;
            knight.attackDamage = 20;
            knight.attackCooldown = 0.35f;
            knight.weaponStyle = WeaponStyle.SwordSlash;
            knight.attackRange = 1.2f;
            knight.attackRadius = 0.65f;
            knight.canBlockWithSpace = false;
            knight.bodyColor = new Color(0.45f, 0.72f, 1f, 1f);
            knight.weaponColor = Color.white;
            knight.characterSprite = PixelSpriteLibrary.LoadFrame(
                "PixelKnights/Knight_Blue/down/idle_0", new Vector2(0.5f, 5f / 48f), 20f);

            var paladin = ScriptableObject.CreateInstance<CharacterData>();
            paladin.hideFlags = HideFlags.DontUnloadUnusedAsset;
            paladin.characterClass = CharacterClass.Paladin;
            paladin.displayName = "Paladin";
            paladin.summary = "A sturdy defender who can block with a shield.";
            paladin.maxHealth = 100;
            paladin.moveSpeed = 5.8f;
            paladin.attackDamage = 24;
            paladin.attackCooldown = 0.6f;
            paladin.weaponStyle = WeaponStyle.LanceThrust;
            paladin.attackRange = 2.5f;
            paladin.attackRadius = 0.65f;
            paladin.canBlockWithSpace = true;
            paladin.blockDamageMultiplier = 0.4f;
            paladin.blockMoveSpeedMultiplier = 0.7f;
            paladin.bodyColor = new Color(1f, 0.82f, 0.35f, 1f);
            paladin.weaponColor = new Color(0.85f, 0.92f, 1f, 1f);
            paladin.characterSprite = PixelSpriteLibrary.LoadFrame(
                "PixelKnights/Paladin/down/idle_0", new Vector2(0.5f, 5f / 48f), 20f);

            var archer = ScriptableObject.CreateInstance<CharacterData>();
            archer.hideFlags = HideFlags.DontUnloadUnusedAsset;
            archer.characterClass = CharacterClass.Archer;
            archer.displayName = "Archer";
            archer.summary = "A swift ranged fighter, deadly from afar but fragile.";
            archer.maxHealth = 32;
            archer.moveSpeed = 6.7f;
            archer.attackDamage = 24;
            archer.attackCooldown = 0.45f;
            archer.weaponStyle = WeaponStyle.BowRanged;
            archer.attackRange = 7.2f;
            archer.projectileSpeed = 22f;
            archer.canBlockWithSpace = false;
            archer.bodyColor = new Color(0.45f, 0.92f, 0.55f, 1f);
            archer.weaponColor = new Color(0.85f, 0.65f, 0.3f, 1f);
            archer.characterSprite = PixelSpriteLibrary.LoadFrame(
                "PixelKnights/Archer/down/idle_0", new Vector2(0.5f, 5f / 48f), 20f);

            return new List<CharacterData> { knight, paladin, archer };
        }
    }
}
