namespace SpriteEditor.Infrastructure;

/// <summary>Keeps the user's choices about how the editor behaves.</summary>
public sealed class PreferencesStore
{
    private readonly string _path;
    private readonly Preferences _preferences;

    /// <summary>Loads the saved choices.</summary>
    /// <param name="path">The location of the choices.</param>
    public PreferencesStore(string path)
    {
        _path = path;
        _preferences = SettingsFile.Load<Preferences>(_path);
    }

    /// <summary>Whether to warn when a palette lacks some of the sprite's colours. Changes are saved at once.</summary>
    public bool WarnAboutPaletteMismatch
    {
        get => !_preferences.HidePaletteMismatchWarning;
        set
        {
            if (WarnAboutPaletteMismatch != value)
            {
                _preferences.HidePaletteMismatchWarning = !value;
                SettingsFile.Save(_path, _preferences);
            }
        }
    }

    /// <summary>Whether to remap a sprite when a palette colour it uses is changed. Changes are saved at once.</summary>
    public RemapChoice Remap
    {
        get => _preferences.Remap;
        set
        {
            if (Remap != value)
            {
                _preferences.Remap = value;
                SettingsFile.Save(_path, _preferences);
            }
        }
    }

    /// <summary>Whether to remember the zoom and preview settings of each image file. Changes are saved at once.</summary>
    public bool RememberViews
    {
        get => !_preferences.ForgetViews;
        set
        {
            if (RememberViews != value)
            {
                _preferences.ForgetViews = !value;
                SettingsFile.Save(_path, _preferences);
            }
        }
    }

    // Everything here is off until the user asks for it, so that a missing file means the usual behaviour.
    private sealed class Preferences
    {
        public bool HidePaletteMismatchWarning { get; set; }
        public RemapChoice Remap { get; set; }
        public bool ForgetViews { get; set; }
    }
}
