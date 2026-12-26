namespace SlimeBreaker
{
    /// <summary>Touch control preferences kept in the meta save.</summary>
    public static class ControlSettings
    {
        static bool invertCamera;
        static bool invertLoaded;

        /// <summary>Normal (false, default): drag right turns the view right and drag up looks up. Inverted: both flipped, the world follows the finger.</summary>
        public static bool InvertCamera
        {
            get
            {
                if (!invertLoaded)
                {
                    invertCamera = SaveService.Load().invertCamera;
                    invertLoaded = true;
                }
                return invertCamera;
            }
            set
            {
                invertCamera = value;
                invertLoaded = true;
                var save = SaveService.Load();
                save.invertCamera = value;
                SaveService.Save(save);
            }
        }

        /// <summary>Forgets the cached value so the next read comes from disk (tests, save resets).</summary>
        public static void Reload()
        {
            invertLoaded = false;
        }
    }
}
