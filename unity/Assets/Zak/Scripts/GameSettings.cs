using UnityEngine;

namespace Zak
{
    /// <summary>Réglages du joueur, gardés sur l'appareil.</summary>
    public class GameSettings
    {
        public static readonly string[] QualityNames = { "Économie", "Normal", "Beau" };

        public float musicVolume = 0.35f; // plus bas par défaut : la musique était trop forte
        public float sfxVolume = 0.8f;
        public float joySensitivity = 1f;
        public int quality = 2;
        public bool showPath = true;

        public static GameSettings Load()
        {
            return new GameSettings
            {
                musicVolume = PlayerPrefs.GetFloat("zak.music", 0.35f),
                sfxVolume = PlayerPrefs.GetFloat("zak.sfx", 0.8f),
                joySensitivity = PlayerPrefs.GetFloat("zak.joy", 1f),
                quality = Mathf.Clamp(PlayerPrefs.GetInt("zak.quality", 2), 0, 2),
                showPath = PlayerPrefs.GetInt("zak.path", 1) == 1,
            };
        }

        public void Save()
        {
            PlayerPrefs.SetFloat("zak.music", musicVolume);
            PlayerPrefs.SetFloat("zak.sfx", sfxVolume);
            PlayerPrefs.SetFloat("zak.joy", joySensitivity);
            PlayerPrefs.SetInt("zak.quality", quality);
            PlayerPrefs.SetInt("zak.path", showPath ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// <summary>Applique la qualité graphique (les volumes serviront quand les sons seront portés).</summary>
        public void Apply()
        {
            int n = QualitySettings.names.Length;
            if (n > 0) QualitySettings.SetQualityLevel(Mathf.RoundToInt(quality / 2f * (n - 1)), true);
        }
    }
}
