namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private bool deathTrackHeld;
        private bool deathSpunUp = true;

        private void DeathAudioStart()
        {
            deathTrackHeld = true; deathSpunUp = false;
            AudioManager.Play("death_screen");
            AudioManager.RampMusicPitch(1f, 0f, AudioManager.DeathPitchSeconds);
        }

        private void DeathAudioLeave()
        {
            if (deathSpunUp) return;
            deathSpunUp = true;
            AudioManager.RampMusicPitch(0f, 1f, AudioManager.ResumePitchSeconds);
        }

    }
}
// Last modified by raymond at 7:34 PM EST December 15th, 2026
