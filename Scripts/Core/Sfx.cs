using System;

namespace Sleepwalk.Core
{
    /// <summary>
    /// A tiny "play this sound" switchboard. Game code calls Sfx.Play("pickup"); the audio step (coming later)
    /// listens to Sfx.Played and plays the real sound. Until then nothing happens, so it is safe to call.
    /// Ids used so far: pickup, pickup_special, door_unlock, sleep.
    /// </summary>
    public static class Sfx
    {
        public static event Action<string> Played;

        public static void Play(string id)
        {
            Action<string> handler = Played;
            if (handler != null) handler(id);
        }
    }
}
