using CatSit.Audio;
using CatSit.Core.Audio;
using CatSit.Core.Settings;

namespace CatSit.Core.Tests;

public class AudioServiceTests
{
    [Fact]
    public void UnreadableCustomSound_IsSilentInPreviewAndPlayback()
    {
        var path = Path.Combine(Path.GetTempPath(), $"catsit-{Guid.NewGuid():N}.wav");
        File.WriteAllText(path, "this is not a wave file, just enough text to pass the header length");
        try
        {
            using var audio = new AudioService(new AppSettings { LockSound = LockSound.Custom, CustomLockSoundPath = path });
            audio.PreviewFile(path);
            audio.PlayLock();
        }
        finally
        {
            File.Delete(path);
        }
    }
}
