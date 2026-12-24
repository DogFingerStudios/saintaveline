using System;
using System.IO;
using UnityEngine;

namespace SaintAveline
{
    public static class GameSettings
    {
        [Serializable]
        public sealed class Values
        {
            public string PlayMode = "Horror Mode";
            public bool Subtitles = true;
            public string DefaultCamera = "Third Person";
            public bool Minimap = true;
            public int MasterVolume = 100;
            public int MusicVolume = 75;
            public int SfxVolume = 90;
            public int UiVolume = 80;
            public string DisplayMode = "Borderless";
            public string Resolution = "Native";
            public string GraphicsQuality = "Medium";
            public string FrameRateLimit = "60 FPS";

            internal Values Copy() => (Values)MemberwiseClone();
        }

        private static Values _current;

        public static string FilePath => Path.Combine(Application.persistentDataPath, "settings.json");

        public static Values Current
        {
            get
            {
                if (_current == null)
                {
                    Load();
                }
                return _current.Copy();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Load()
        {
            _current = new Values();
            try
            {
                var loaded = new Values();
                JsonUtility.FromJsonOverwrite(File.ReadAllText(FilePath), loaded);
                ClampVolumes(loaded);
                _current = loaded;
            }
            catch (FileNotFoundException)
            {
                CreateDefaultsFile();
            }
            catch (DirectoryNotFoundException)
            {
                CreateDefaultsFile();
            }
            catch (Exception error) when (IsStorageError(error))
            {
                Debug.LogWarning($"Could not load settings. Using defaults. {error.Message}");
            }
        }

        private static void CreateDefaultsFile()
        {
            if (!TrySave(_current, out string error))
            {
                Debug.LogWarning($"Could not create settings.json. {error}");
            }
        }

        public static bool TrySave(Values values, out string error)
        {
            var next = values.Copy();
            ClampVolumes(next);
            string path = FilePath;
            string temporary = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                File.WriteAllText(temporary, JsonUtility.ToJson(next, true));
                if (File.Exists(path))
                {
                    File.Replace(temporary, path, null);
                }
                else
                {
                    File.Move(temporary, path);
                }
                _current = next;
                error = null;
                return true;
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                error = exception.Message;
                return false;
            }
        }

        private static void ClampVolumes(Values values)
        {
            values.MasterVolume = Mathf.Clamp(values.MasterVolume, 0, 100);
            values.MusicVolume = Mathf.Clamp(values.MusicVolume, 0, 100);
            values.SfxVolume = Mathf.Clamp(values.SfxVolume, 0, 100);
            values.UiVolume = Mathf.Clamp(values.UiVolume, 0, 100);
        }

        private static bool IsStorageError(Exception error) =>
            error is IOException || error is UnauthorizedAccessException || error is ArgumentException;
    }
}
